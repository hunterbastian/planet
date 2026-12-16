using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Untitled
{
    sealed class IslandMesh
    {
        readonly List<Vector3> vertices = new List<Vector3>();
        readonly List<Vector3> normals = new List<Vector3>();
        readonly List<int> indices = new List<int>();
        readonly List<Color> colors = new List<Color>();
        readonly List<Vector2> uv = new List<Vector2>();
        readonly List<Vector2> breeze = new List<Vector2>();

        public int Count { get { return vertices.Count; } }

        public void Vertex(Vector3 position, Vector3 normal, Color color, float wind = 0f, float phase = 0f, Vector2 texcoord = default)
        {
            vertices.Add(position);
            normals.Add(normal);
            colors.Add(color);
            uv.Add(texcoord);
            breeze.Add(new Vector2(wind, phase));
        }

        public void Triangle(int a, int b, int c)
        {
            indices.Add(a);
            indices.Add(b);
            indices.Add(c);
        }

        public void LeafCard(Vector3 center, Vector3 right, Vector3 up, Color shade, Color tip, float wind)
        {
            int first = Count;
            float phase = center.x * 0.45f + center.z * 0.32f;
            Vector3 normal = (Vector3.Cross(right, up).normalized + Vector3.up).normalized;
            Vertex(center - right - up, normal, shade, wind * 0.4f, phase, Vector2.zero);
            Vertex(center + right - up, normal, shade, wind * 0.4f, phase, Vector2.right);
            Vertex(center + right + up, normal, tip, wind, phase, Vector2.one);
            Vertex(center - right + up, normal, tip, wind, phase, Vector2.up);
            Triangle(first, first + 1, first + 2);
            Triangle(first, first + 2, first + 3);
        }

        public void Stamp(Shape shape, Vector3 position, Quaternion rotation, Vector3 scale, Color color, float wind = 0f)
        {
            int offset = Count;
            for (int i = 0; i < shape.Vertices.Length; i++)
            {
                Vector3 v = shape.Vertices[i], n = shape.Normals[i];
                Vertex(position + rotation * Vector3.Scale(v, scale),
                    (rotation * new Vector3(n.x / scale.x, n.y / scale.y, n.z / scale.z)).normalized,
                    color * Mathf.Lerp(0.87f, 1.06f, Mathf.SmoothStep(0f, 1f, (v.y + 0.5f))),
                    wind * Mathf.Max(0f, v.y + 0.15f), position.x * 0.45f + position.z * 0.32f);
            }
            foreach (int index in shape.Indices) indices.Add(index + offset);
        }

        public Mesh Build(string name, bool recalculateNormals = false)
        {
            var mesh = new Mesh { name = name };
            mesh.MarkDynamic();
            if (Count > 65535) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(vertices);
            mesh.SetTriangles(indices, 0);
            mesh.SetColors(colors);
            mesh.SetUVs(0, uv);
            mesh.SetUVs(1, breeze);
            if (recalculateNormals) mesh.RecalculateNormals();
            else mesh.SetNormals(normals);
            mesh.RecalculateBounds();
            return mesh;
        }

        public sealed class Shape
        {
            public readonly Vector3[] Vertices, Normals;
            public readonly int[] Indices;

            public Shape(Vector3[] vertices, Vector3[] normals, int[] indices)
            {
                Vertices = vertices;
                Normals = normals;
                Indices = indices;
            }

            public static Shape Grass()
            {
                var vertices = new Vector3[9];
                var normals = new Vector3[9];
                var indices = new int[18];
                for (int i = 0; i < 3; i++)
                {
                    float a = i * 2.4f, x = Mathf.Cos(a), z = Mathf.Sin(a);
                    int j = i * 3, k = i * 6;
                    vertices[j] = new Vector3(x * 0.08f - z * 0.07f, 0, z * 0.08f + x * 0.07f);
                    vertices[j + 1] = new Vector3(x * 0.08f + z * 0.07f, 0, z * 0.08f - x * 0.07f);
                    vertices[j + 2] = new Vector3(x * 0.34f, 1 - i * 0.18f, z * 0.34f);
                    normals[j] = normals[j + 1] = normals[j + 2] = Vector3.up;
                    indices[k] = indices[k + 3] = j;
                    indices[k + 1] = indices[k + 5] = j + 1;
                    indices[k + 2] = indices[k + 4] = j + 2;
                }
                return new Shape(vertices, normals, indices);
            }

            public static Shape Round(int subdivisions, bool facets)
            {
                var vertices = new List<Vector3> { Vector3.up };
                var indices = new List<int>();
                const int sides = 5;
                for (int row = 0; row < 2; row++)
                {
                    for (int i = 0; i < sides; i++)
                    {
                        float a = (i + row * 0.5f) * Mathf.PI * 2 / sides;
                        vertices.Add(new Vector3(Mathf.Sin(a) * 0.894427f, row == 0 ? 0.447214f : -0.447214f, Mathf.Cos(a) * 0.894427f));
                    }
                }
                vertices.Add(Vector3.down);
                for (int i = 0; i < sides; i++)
                {
                    int u = 1 + i, un = 1 + (i + 1) % sides;
                    int l = 6 + i, ln = 6 + (i + 1) % sides;
                    indices.AddRange(new[] { 0, u, un, u, l, un, un, l, ln, 11, ln, l });
                }
                for (int level = 0; level < subdivisions; level++)
                {
                    var refined = new List<int>();
                    var shared = new Dictionary<int, int>();
                    for (int i = 0; i < indices.Count; i += 3)
                    {
                        int a = indices[i], b = indices[i + 1], c = indices[i + 2];
                        int ab = Midpoint(vertices, shared, a, b), bc = Midpoint(vertices, shared, b, c), ca = Midpoint(vertices, shared, c, a);
                        refined.AddRange(new[] { a, ab, ca, ab, b, bc, ca, bc, c, ab, bc, ca });
                    }
                    indices = refined;
                }
                for (int i = 0; i < indices.Count; i += 3)
                {
                    Vector3 a = vertices[indices[i]], b = vertices[indices[i + 1]], c = vertices[indices[i + 2]];
                    if (Vector3.Dot(Vector3.Cross(b - a, c - a), a + b + c) < 0)
                    {
                        int j = indices[i + 1];
                        indices[i + 1] = indices[i + 2];
                        indices[i + 2] = j;
                    }
                }
                if (!facets) return new Shape(vertices.ToArray(), vertices.ToArray(), indices.ToArray());
                var flat = new Vector3[indices.Count];
                var normals = new Vector3[indices.Count];
                var triangles = new int[indices.Count];
                for (int i = 0; i < indices.Count; i += 3)
                {
                    flat[i] = vertices[indices[i]];
                    flat[i + 1] = vertices[indices[i + 1]];
                    flat[i + 2] = vertices[indices[i + 2]];
                    normals[i] = normals[i + 1] = normals[i + 2] =
                        Vector3.Cross(flat[i + 1] - flat[i], flat[i + 2] - flat[i]).normalized;
                    triangles[i] = i;
                    triangles[i + 1] = i + 1;
                    triangles[i + 2] = i + 2;
                }
                return new Shape(flat, normals, triangles);
            }

            static int Midpoint(List<Vector3> vertices, Dictionary<int, int> shared, int a, int b)
            {
                int key = Mathf.Min(a, b) * 65536 + Mathf.Max(a, b);
                if (shared.TryGetValue(key, out int index)) return index;
                index = vertices.Count;
                vertices.Add((vertices[a] + vertices[b]).normalized);
                shared.Add(key, index);
                return index;
            }
        }
    }
}
