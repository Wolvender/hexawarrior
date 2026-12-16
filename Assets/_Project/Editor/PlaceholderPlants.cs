using System.Collections.Generic;
using UnityEngine;

namespace HexaWarrior.EditorTools
{
    /// <summary>Low-poly stand-ins for plants. One mesh per plant keeps each at a single draw.</summary>
    internal static class PlaceholderPlants
    {
        public static Mesh Bush()
        {
            var vertices = new List<Vector3>();
            AddBlob(vertices, new Vector3(0f, 0.22f, 0f), new Vector3(0.32f, 0.28f, 0.32f));
            AddBlob(vertices, new Vector3(0.24f, 0.15f, 0.1f), new Vector3(0.22f, 0.2f, 0.22f));
            AddBlob(vertices, new Vector3(-0.2f, 0.14f, -0.14f), new Vector3(0.24f, 0.19f, 0.24f));
            return Build("Bush", vertices);
        }

        /// <summary>A clump of bare twigs.</summary>
        public static Mesh DeadPlant()
        {
            var vertices = new List<Vector3>();
            AddTwig(vertices, Vector3.zero, new Vector3(0.04f, 0.7f, 0.02f), 0.07f);
            AddTwig(vertices, Vector3.zero, new Vector3(0.36f, 0.42f, 0.08f), 0.05f);
            AddTwig(vertices, Vector3.zero, new Vector3(-0.32f, 0.48f, 0.12f), 0.05f);
            AddTwig(vertices, Vector3.zero, new Vector3(-0.1f, 0.36f, -0.34f), 0.05f);
            AddTwig(vertices, Vector3.zero, new Vector3(0.14f, 0.3f, 0.3f), 0.045f);
            AddTwig(vertices, new Vector3(0.02f, 0.34f, 0.01f), new Vector3(-0.18f, 0.62f, -0.12f), 0.035f);
            return Build("DeadPlant", vertices);
        }

        /// <summary>An icosahedron, stretched to the given size.</summary>
        private static void AddBlob(List<Vector3> vertices, Vector3 centre, Vector3 size)
        {
            float t = (1f + Mathf.Sqrt(5f)) / 2f;
            Vector3[] p =
            {
                new Vector3(-1, t, 0), new Vector3(1, t, 0), new Vector3(-1, -t, 0), new Vector3(1, -t, 0),
                new Vector3(0, -1, t), new Vector3(0, 1, t), new Vector3(0, -1, -t), new Vector3(0, 1, -t),
                new Vector3(t, 0, -1), new Vector3(t, 0, 1), new Vector3(-t, 0, -1), new Vector3(-t, 0, 1),
            };
            int[] faces =
            {
                0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11, 1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8,
                3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9, 4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1,
            };
            foreach (int index in faces) vertices.Add(centre + Vector3.Scale(p[index].normalized, size));
        }

        /// <summary>A three-sided spike from base to tip.</summary>
        private static void AddTwig(List<Vector3> vertices, Vector3 from, Vector3 to, float width)
        {
            Vector3 along = (to - from).normalized;
            Vector3 side = Vector3.Cross(along, Vector3.forward).normalized * width;
            var corners = new Vector3[3];
            for (int i = 0; i < 3; i++) corners[i] = from + Quaternion.AngleAxis(i * 120f, along) * side;
            for (int i = 0; i < 3; i++)
            {
                vertices.Add(corners[i]);
                vertices.Add(corners[(i + 1) % 3]);
                vertices.Add(to);
            }
        }

        // Every face has its own vertices, which gives the flat blockout look.
        private static Mesh Build(string name, List<Vector3> vertices)
        {
            var triangles = new int[vertices.Count];
            for (int i = 0; i < triangles.Length; i++) triangles[i] = i;

            var mesh = new Mesh { name = name };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
