using UnityEngine;

namespace HexaWarrior.World
{
    /// <summary>
    /// Pointy-top hexes on the XZ plane, addressed with axial coordinates (x = q, y = r).
    /// "radius" is the distance from the centre of a hex to one of its corners.
    /// </summary>
    public static class HexMath
    {
        private const float Sqrt3 = 1.7320508f;

        public static Vector3 ToWorld(Vector2Int hex, float radius)
        {
            return new Vector3(radius * Sqrt3 * (hex.x + hex.y * 0.5f), 0f, radius * 1.5f * hex.y);
        }

        public static Vector2Int FromWorld(Vector3 position, float radius)
        {
            float r = position.z / (radius * 1.5f);
            float q = position.x / (radius * Sqrt3) - r * 0.5f;
            return Round(q, r);
        }

        public static Vector2Int ChunkOf(Vector2Int hex, int chunkSize)
        {
            return new Vector2Int(FloorDivide(hex.x, chunkSize), FloorDivide(hex.y, chunkSize));
        }

        public static int FloorDivide(int value, int divisor)
        {
            int result = value / divisor;
            return value % divisor < 0 ? result - 1 : result;
        }

        private static Vector2Int Round(float q, float r)
        {
            float s = -q - r;
            int roundedQ = Mathf.RoundToInt(q);
            int roundedR = Mathf.RoundToInt(r);
            int roundedS = Mathf.RoundToInt(s);

            float errorQ = Mathf.Abs(roundedQ - q);
            float errorR = Mathf.Abs(roundedR - r);
            float errorS = Mathf.Abs(roundedS - s);

            if (errorQ > errorR && errorQ > errorS) roundedQ = -roundedR - roundedS;
            else if (errorR > errorS) roundedR = -roundedQ - roundedS;

            return new Vector2Int(roundedQ, roundedR);
        }
    }
}
