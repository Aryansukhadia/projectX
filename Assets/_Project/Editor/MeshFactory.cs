using System.Collections.Generic;
using UnityEngine;

namespace ProjectX.EditorTools
{
    /// <summary>Procedural greybox meshes. Faces use their own vertices so shading stays flat.</summary>
    internal static class MeshFactory
    {
        sealed class Builder
        {
            public readonly List<Vector3> Vertices = new();
            public readonly List<int> Triangles = new();

            /// <summary>Adds a quad wound so that it faces the given direction.</summary>
            public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 facing)
            {
                int i = Vertices.Count;
                Vertices.Add(a); Vertices.Add(b); Vertices.Add(c); Vertices.Add(d);
                bool flip = Vector3.Dot(Vector3.Cross(b - a, c - a), facing) < 0f;
                if (flip) Triangles.AddRange(new[] { i, i + 2, i + 1, i, i + 3, i + 2 });
                else Triangles.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
            }

            public void Triangle(Vector3 a, Vector3 b, Vector3 c, Vector3 facing)
            {
                int i = Vertices.Count;
                Vertices.Add(a); Vertices.Add(b); Vertices.Add(c);
                bool flip = Vector3.Dot(Vector3.Cross(b - a, c - a), facing) < 0f;
                if (flip) Triangles.AddRange(new[] { i, i + 2, i + 1 });
                else Triangles.AddRange(new[] { i, i + 1, i + 2 });
            }

            public Mesh Build(string name)
            {
                var mesh = new Mesh { name = name };
                mesh.SetVertices(Vertices);
                mesh.SetTriangles(Triangles, 0);
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                return mesh;
            }
        }

        /// <summary>
        /// Curved walls around the origin. Each arc is (start, end) in degrees with end greater than start.
        /// An arc of 360 degrees is a closed ring with no end caps.
        /// </summary>
        public static Mesh ArcWalls(string name, float radius, float thickness, float height, IList<Vector2> arcs,
            float stepDegrees)
        {
            var b = new Builder();
            float inner = radius - thickness * 0.5f, outer = radius + thickness * 0.5f;
            foreach (var arc in arcs)
            {
                float span = arc.y - arc.x;
                if (span <= 0.01f) continue;
                int steps = Mathf.Max(1, Mathf.CeilToInt(span / stepDegrees));
                for (int k = 0; k < steps; k++)
                {
                    float a0 = arc.x + span * k / steps, a1 = arc.x + span * (k + 1) / steps;
                    Vector3 d0 = Gen.Polar(a0, 1f), d1 = Gen.Polar(a1, 1f), mid = Gen.Polar((a0 + a1) * 0.5f, 1f);
                    Vector3 up = Vector3.up * height;
                    Vector3 i0 = d0 * inner, i1 = d1 * inner, o0 = d0 * outer, o1 = d1 * outer;
                    b.Quad(o0, o0 + up, o1 + up, o1, mid);
                    b.Quad(i0, i0 + up, i1 + up, i1, -mid);
                    b.Quad(i0 + up, o0 + up, o1 + up, i1 + up, Vector3.up);
                }
                if (span < 359.9f)
                {
                    Cap(b, arc.x, inner, outer, height, -1f);
                    Cap(b, arc.y, inner, outer, height, 1f);
                }
            }
            return b.Build(name);
        }

        static void Cap(Builder b, float angle, float inner, float outer, float height, float sign)
        {
            Vector3 d = Gen.Polar(angle, 1f);
            Vector3 tangent = new Vector3(-d.z, 0f, d.x) * sign;
            Vector3 up = Vector3.up * height;
            b.Quad(d * inner, d * inner + up, d * outer + up, d * outer, tangent);
        }

        /// <summary>A full ring with one gap centred on an angle. A gap of zero gives a closed ring.</summary>
        public static Mesh RingWall(string name, float radius, float thickness, float height, float gapCentre,
            float gapArc, float stepDegrees = 3f)
        {
            var arcs = new List<Vector2>();
            if (gapArc <= 0.01f) arcs.Add(new Vector2(0f, 360f));
            else arcs.Add(new Vector2(gapCentre + gapArc * 0.5f, gapCentre - gapArc * 0.5f + 360f));
            return ArcWalls(name, radius, thickness, height, arcs, stepDegrees);
        }

        /// <summary>A ring with evenly spaced gaps: the rotating shell of a gate.</summary>
        public static Mesh PicketShell(string name, float radius, float thickness, float height, int gapCount,
            float gapArc, float firstGapCentre, float stepDegrees = 3f)
        {
            var arcs = new List<Vector2>();
            float spacing = 360f / gapCount;
            for (int g = 0; g < gapCount; g++)
            {
                float centre = firstGapCentre + spacing * g;
                arcs.Add(new Vector2(centre + gapArc * 0.5f, centre + spacing - gapArc * 0.5f));
            }
            return ArcWalls(name, radius, thickness, height, arcs, stepDegrees);
        }

        /// <summary>Open cone with its base on the ground, for tents.</summary>
        public static Mesh Cone(string name, float radius, float height, int sides)
        {
            var b = new Builder();
            Vector3 apex = Vector3.up * height;
            for (int s = 0; s < sides; s++)
            {
                float a0 = 360f * s / sides, a1 = 360f * (s + 1) / sides;
                Vector3 p0 = Gen.Polar(a0, radius), p1 = Gen.Polar(a1, radius);
                b.Triangle(p0, apex, p1, Gen.Polar((a0 + a1) * 0.5f, 1f) + Vector3.up * 0.5f);
            }
            return b.Build(name);
        }
    }
}
