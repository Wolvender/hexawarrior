using System.Collections.Generic;
using UnityEngine;

namespace HexaWarrior.World
{
    /// <summary>Finds the chunks an orthographic camera can see, for ground between two heights.</summary>
    public static class ChunkVisibility
    {
        public readonly struct View
        {
            public readonly Vector3 Position;
            public readonly Quaternion Rotation;
            public readonly float HalfWidth;
            public readonly float HalfHeight;

            public View(Vector3 position, Quaternion rotation, float halfWidth, float halfHeight)
            {
                Position = position;
                Rotation = rotation;
                HalfWidth = halfWidth;
                HalfHeight = halfHeight;
            }

            public static View From(Camera camera)
            {
                Transform t = camera.transform;
                float halfHeight = camera.orthographicSize;
                return new View(t.position, t.rotation, halfHeight * camera.aspect, halfHeight);
            }
        }

        /// <summary>Fills results with every chunk within "margin" metres of the screen.</summary>
        public static void Collect(in View view, float margin, float hexRadius, int chunkSize, List<Vector2Int> results,
            float minHeight = 0f, float maxHeight = 0f)
        {
            results.Clear();

            Vector3 right = view.Rotation * Vector3.right;
            Vector3 up = view.Rotation * Vector3.up;
            Vector3 forward = view.Rotation * Vector3.forward;
            if (forward.y > -0.01f) return; // the camera must look down at the ground

            float chunkRadius = BoundingRadius(hexRadius, chunkSize);
            float reachX = view.HalfWidth + margin + chunkRadius;
            float reachY = view.HalfHeight + margin + chunkRadius;

            Vector2Int min = new Vector2Int(int.MaxValue, int.MaxValue);
            Vector2Int max = new Vector2Int(int.MinValue, int.MinValue);
            for (int corner = 0; corner < 8; corner++)
            {
                float x = (corner & 1) == 0 ? -reachX : reachX;
                float y = (corner & 2) == 0 ? -reachY : reachY;
                Vector3 origin = view.Position + right * x + up * y;
                float height = (corner & 4) == 0 ? minHeight : maxHeight;
                Vector3 ground = origin - forward * ((origin.y - height) / forward.y);
                Vector2Int chunk = HexMath.ChunkOf(HexMath.FromWorld(ground, hexRadius), chunkSize);
                min = Vector2Int.Min(min, chunk);
                max = Vector2Int.Max(max, chunk);
            }

            for (int cy = min.y - 1; cy <= max.y + 1; cy++)
            {
                for (int cx = min.x - 1; cx <= max.x + 1; cx++)
                {
                    var chunk = new Vector2Int(cx, cy);
                    Vector3 offset = ChunkCentre(chunk, hexRadius, chunkSize) - view.Position;
                    float low = Vector3.Dot(offset, up) + minHeight * up.y;
                    float high = Vector3.Dot(offset, up) + maxHeight * up.y;
                    if (Mathf.Abs(Vector3.Dot(offset, right)) <= reachX && low <= reachY && high >= -reachY)
                    {
                        results.Add(chunk);
                    }
                }
            }
        }

        public static Vector3 ChunkCentre(Vector2Int chunk, float hexRadius, int chunkSize)
        {
            Vector3 first = HexMath.ToWorld(chunk * chunkSize, hexRadius);
            Vector3 last = HexMath.ToWorld(chunk * chunkSize + new Vector2Int(chunkSize - 1, chunkSize - 1), hexRadius);
            return (first + last) * 0.5f;
        }

        /// <summary>Radius of a circle around the chunk centre that covers all its hexes.</summary>
        public static float BoundingRadius(float hexRadius, int chunkSize)
        {
            // The far corners of the rhombus are the first and last hex.
            return HexMath.ToWorld(new Vector2Int(chunkSize - 1, chunkSize - 1), hexRadius).magnitude * 0.5f + hexRadius;
        }
    }
}
