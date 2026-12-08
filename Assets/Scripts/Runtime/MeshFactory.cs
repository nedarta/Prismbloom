using System.Collections.Generic;
using UnityEngine;

namespace Prismbloom
{
    /// <summary>
    /// Procedural low-poly meshes for the 3D presentation: bevelled slabs, cylinders,
    /// triangular prisms, crystals, tori, cones and beam quads. Flat shaded with one
    /// normal per face, which suits the minimalist style and keeps vertex counts low.
    /// </summary>
    public static class MeshFactory
    {
        // ------------------------------------------------------------ public shapes

        public static Mesh Slab(float width, float depth, float height, float bevel)
        {
            var b = new Builder();
            Extrude(b, RoundedRect(width, depth, Mathf.Min(width, depth) * 0.16f), height, bevel);
            return b.ToMesh("Slab");
        }

        /// <summary>True rectangular box. Slab is chamfered, which leaves gaps between adjacent floor tiles.</summary>
        public static Mesh Box(float width, float depth, float height)
        {
            var b = new Builder();
            var hw = width * 0.5f;
            var hd = depth * 0.5f;
            var outline = new List<Vector2>
            {
                new Vector2(hw, hd), new Vector2(hw, -hd),
                new Vector2(-hw, -hd), new Vector2(-hw, hd)
            };
            Extrude(b, outline, height, 0f);
            return b.ToMesh("Box");
        }

        public static Mesh Cylinder(float radius, float height, int segments = 12)
        {
            var b = new Builder();
            Extrude(b, Circle(radius, segments), height, 0f);
            return b.ToMesh("Cylinder");
        }

        public static Mesh TriangularPrism(float radius, float height)
        {
            var b = new Builder();
            var outline = new List<Vector2>();
            for (var i = 0; i < 3; i++)
            {
                var a = Mathf.PI * 0.5f + i * Mathf.PI * 2f / 3f;
                outline.Add(new Vector2(Mathf.Cos(a) * radius, Mathf.Sin(a) * radius));
            }
            Extrude(b, outline, height, Mathf.Min(radius * 0.12f, height * 0.2f));
            return b.ToMesh("TriangularPrism");
        }

        public static Mesh Crystal(float radius, float height, int sides = 6, float waist = 0.42f)
        {
            var b = new Builder();
            var center = new Vector3(0f, height * 0.5f, 0f);
            var ring = new Vector3[sides];
            for (var i = 0; i < sides; i++)
            {
                var a = i * Mathf.PI * 2f / sides;
                ring[i] = new Vector3(Mathf.Cos(a) * radius, height * waist, Mathf.Sin(a) * radius);
            }
            var top = new Vector3(0f, height, 0f);
            var bottom = Vector3.zero;
            for (var i = 0; i < sides; i++)
            {
                var a = ring[i];
                var c = ring[(i + 1) % sides];
                b.Tri(a, c, top, center);
                b.Tri(c, a, bottom, center);
            }
            return b.ToMesh("Crystal");
        }

        public static Mesh Torus(float radius, float tube, int segments = 16, int tubeSegments = 6)
        {
            var b = new Builder();
            Vector3 Point(int i, int j)
            {
                var u = i * Mathf.PI * 2f / segments;
                var v = j * Mathf.PI * 2f / tubeSegments;
                var normal = new Vector3(Mathf.Cos(u) * Mathf.Cos(v), Mathf.Sin(v), Mathf.Sin(u) * Mathf.Cos(v));
                return new Vector3(Mathf.Cos(u) * radius, 0f, Mathf.Sin(u) * radius) + normal * tube;
            }
            for (var i = 0; i < segments; i++)
            {
                for (var j = 0; j < tubeSegments; j++)
                {
                    var a = Point(i, j);
                    var bb = Point(i + 1, j);
                    var c = Point(i + 1, j + 1);
                    var d = Point(i, j + 1);
                    var u = (i + 0.5f) * Mathf.PI * 2f / segments;
                    var v = (j + 0.5f) * Mathf.PI * 2f / tubeSegments;
                    var normal = new Vector3(Mathf.Cos(u) * Mathf.Cos(v), Mathf.Sin(v), Mathf.Sin(u) * Mathf.Cos(v));
                    b.Quad(a, bb, c, d, normal);
                }
            }
            return b.ToMesh("Torus");
        }

        public static Mesh Cone(float radius, float height, int segments = 10)
        {
            var b = new Builder();
            var apex = new Vector3(0f, height, 0f);
            var center = new Vector3(0f, height * 0.3f, 0f);
            for (var i = 0; i < segments; i++)
            {
                var a0 = i * Mathf.PI * 2f / segments;
                var a1 = (i + 1) * Mathf.PI * 2f / segments;
                var p0 = new Vector3(Mathf.Cos(a0) * radius, 0f, Mathf.Sin(a0) * radius);
                var p1 = new Vector3(Mathf.Cos(a1) * radius, 0f, Mathf.Sin(a1) * radius);
                b.Tri(p0, p1, apex, center);
                b.Tri(p1, p0, Vector3.zero, new Vector3(0f, -1f, 0f));
            }
            return b.ToMesh("Cone");
        }

        /// <summary>Unit quad in the XZ plane, UV u along Z (length) and v across X.</summary>
        public static Mesh Quad()
        {
            var b = new Builder();
            var a = new Vector3(-0.5f, 0f, -0.5f);
            var c = new Vector3(0.5f, 0f, -0.5f);
            var d = new Vector3(0.5f, 0f, 0.5f);
            var e = new Vector3(-0.5f, 0f, 0.5f);
            // Clockwise seen from above so the face normal points up (+Y).
            b.QuadUv(a, e, d, c, Vector3.up,
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f));
            return b.ToMesh("Quad");
        }

        // ------------------------------------------------------------ helpers

        private static List<Vector2> Circle(float radius, int segments)
        {
            var pts = new List<Vector2>();
            for (var i = 0; i < segments; i++)
            {
                var a = i * Mathf.PI * 2f / segments;
                pts.Add(new Vector2(Mathf.Cos(a) * radius, Mathf.Sin(a) * radius));
            }
            return pts;
        }

        private static List<Vector2> RoundedRect(float width, float depth, float radius)
        {
            var hw = width * 0.5f;
            var hd = depth * 0.5f;
            var r = Mathf.Min(radius, Mathf.Min(hw, hd));
            return new List<Vector2>
            {
                new Vector2(hw - r, hd), new Vector2(hw, hd - r),
                new Vector2(hw, -hd + r), new Vector2(hw - r, -hd),
                new Vector2(-hw + r, -hd), new Vector2(-hw, -hd + r),
                new Vector2(-hw, hd - r), new Vector2(-hw + r, hd)
            };
        }

        private static Vector2 Inset(Vector2 p, float amount)
        {
            if (amount <= 0f) return p;
            var dir = p.sqrMagnitude > 1e-8f ? p.normalized : Vector2.up;
            return p - dir * amount;
        }

        private static void Extrude(Builder b, IList<Vector2> outline, float height, float bevel)
        {
            var n = outline.Count;
            bevel = Mathf.Clamp(bevel, 0f, Mathf.Min(height * 0.45f, 0.2f));

            var bottom = new Vector2[n];
            var top = new Vector2[n];
            for (var i = 0; i < n; i++)
            {
                bottom[i] = Inset(outline[i], bevel);
                top[i] = Inset(outline[i], bevel);
            }

            for (var i = 0; i < n; i++)
            {
                var j = (i + 1) % n;
                var outward2 = (outline[i] + outline[j]) * 0.5f;
                var outward = new Vector3(outward2.x, 0f, outward2.y).normalized;

                if (bevel > 0.0001f)
                {
                    b.Quad(new Vector3(bottom[i].x, 0f, bottom[i].y), new Vector3(bottom[j].x, 0f, bottom[j].y),
                        new Vector3(outline[j].x, bevel, outline[j].y), new Vector3(outline[i].x, bevel, outline[i].y), outward);
                    b.Quad(new Vector3(outline[i].x, bevel, outline[i].y), new Vector3(outline[j].x, bevel, outline[j].y),
                        new Vector3(top[j].x, height, top[j].y), new Vector3(top[i].x, height, top[i].y), outward);
                }
                else
                {
                    b.Quad(new Vector3(bottom[i].x, 0f, bottom[i].y), new Vector3(bottom[j].x, 0f, bottom[j].y),
                        new Vector3(top[j].x, height, top[j].y), new Vector3(top[i].x, height, top[i].y), outward);
                }

                var topCenter = new Vector3(0f, height, 0f);
                b.Tri(new Vector3(top[i].x, height, top[i].y), new Vector3(top[j].x, height, top[j].y),
                    topCenter, Vector3.up);
                b.Tri(new Vector3(bottom[j].x, 0f, bottom[j].y), new Vector3(bottom[i].x, 0f, bottom[i].y),
                    Vector3.zero, Vector3.down);
            }
        }

        private sealed class Builder
        {
            private readonly List<Vector3> _vertices = new List<Vector3>();
            private readonly List<Vector3> _normals = new List<Vector3>();
            private readonly List<Vector2> _uvs = new List<Vector2>();
            private readonly List<int> _triangles = new List<int>();

            public void Tri(Vector3 a, Vector3 c, Vector3 d, Vector3 outward)
            {
                var normal = Vector3.Cross(c - a, d - a);
                if (normal.sqrMagnitude < 1e-12f) return;
                normal.Normalize();
                if (outward.sqrMagnitude > 1e-8f && Vector3.Dot(normal, outward) < 0f)
                {
                    var tmp = c;
                    c = d;
                    d = tmp;
                    normal = -normal;
                }
                var index = _vertices.Count;
                _vertices.Add(a);
                _vertices.Add(c);
                _vertices.Add(d);
                _normals.Add(normal);
                _normals.Add(normal);
                _normals.Add(normal);
                _uvs.Add(new Vector2(a.x, a.z));
                _uvs.Add(new Vector2(c.x, c.z));
                _uvs.Add(new Vector2(d.x, d.z));
                _triangles.Add(index);
                _triangles.Add(index + 1);
                _triangles.Add(index + 2);
            }

            public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 outward)
            {
                Tri(a, b, c, outward);
                Tri(a, c, d, outward);
            }

            public void QuadUv(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 outward,
                Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud)
            {
                var normal = outward.normalized;
                AddUv(a, ua, normal);
                AddUv(b, ub, normal);
                AddUv(c, uc, normal);
                AddUv(d, ud, normal);
                var i = _vertices.Count - 4;
                _triangles.Add(i);
                _triangles.Add(i + 1);
                _triangles.Add(i + 2);
                _triangles.Add(i);
                _triangles.Add(i + 2);
                _triangles.Add(i + 3);
            }

            private void AddUv(Vector3 p, Vector2 uv, Vector3 n)
            {
                _vertices.Add(p);
                _uvs.Add(uv);
                _normals.Add(n);
            }

            public Mesh ToMesh(string name)
            {
                var mesh = new Mesh { name = name };
                mesh.SetVertices(_vertices);
                mesh.SetNormals(_normals);
                mesh.SetUVs(0, _uvs);
                mesh.SetTriangles(_triangles, 0);
                mesh.RecalculateBounds();
                return mesh;
            }
        }
    }
}
