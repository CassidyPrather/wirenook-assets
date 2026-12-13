using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Wirenook.Coherence.Editor
{
    /// <summary>
    /// A low-poly mesh in the making, for the Kit shader: flat faces with a colour each, how much
    /// they glow, how far along a line they are, and what they turn about. Say <see cref="In"/> what
    /// colour and <see cref="Turning"/> about what, then add pieces; both apply to what comes after.
    /// </summary>
    public sealed class KitShape
    {
        public Color Colour = Color.white;
        public float Glow;

        /// <summary>Which supply a line carries: 1 to 4, or 0 for coherence itself. Cut off, its pulses stop.</summary>
        public int Supply;

        private readonly List<Vector3> _vertices = new List<Vector3>(), _normals = new List<Vector3>();
        private readonly List<Color> _colours = new List<Color>();
        private readonly List<Vector3> _glow = new List<Vector3>();
        private readonly List<Vector4> _pivot = new List<Vector4>(), _axis = new List<Vector4>();
        private readonly List<int> _triangles = new List<int>();
        private Matrix4x4 _at = Matrix4x4.identity;
        private Vector4 _turnAbout, _turnAxis;
        private bool _anyTurns;

        /// <summary>Where the pieces added next go.</summary>
        public KitShape At(Vector3 position, Vector3 angles = default, float scale = 1f)
        {
            _at = Matrix4x4.TRS(position, Quaternion.Euler(angles), Vector3.one * scale);
            return this;
        }

        public KitShape Home()
        {
            _at = Matrix4x4.identity;
            return this;
        }

        /// <summary>The pieces added next turn about that point and axis (of the whole mesh), so many times a second, bobbing so many metres along it.</summary>
        public KitShape Turning(Vector3 about, Vector3 axis, float turnsPerSecond, float bob = 0f)
        {
            axis.Normalize();
            _turnAbout = new Vector4(about.x, about.y, about.z, turnsPerSecond);
            _turnAxis = new Vector4(axis.x, axis.y, axis.z, bob);
            _anyTurns = true;
            return this;
        }

        public KitShape Still()
        {
            _turnAbout = _turnAxis = Vector4.zero;
            return this;
        }

        public KitShape In(string hex, float glow = 0f)
        {
            ColorUtility.TryParseHtmlString(hex, out Colour);
            Glow = glow;
            return this;
        }

        /// <summary>A flat face seen from the side away from <paramref name="inside"/>. <paramref name="along"/> gives each corner's distance along a line.</summary>
        public void Face(Vector3[] corners, Vector3 inside, float[] along = null)
        {
            var placed = new Vector3[corners.Length];
            for (int i = 0; i < corners.Length; i++) placed[i] = _at.MultiplyPoint3x4(corners[i]);
            Vector3 within = _at.MultiplyPoint3x4(inside), normal = Vector3.zero;
            for (int i = 1; i + 1 < placed.Length && normal.sqrMagnitude < 1e-14f; i++)
                normal = Vector3.Cross(placed[i] - placed[0], placed[i + 1] - placed[0]);
            if (normal.sqrMagnitude < 1e-14f) return;
            normal.Normalize();
            bool flip = Vector3.Dot(normal, placed[0] - within) < 0f;
            if (flip) normal = -normal;
            float lit = Glow > 0f ? 1f : 0.86f + 0.14f * (0.5f + 0.5f * Vector3.Dot(normal, new Vector3(0.24f, 0.93f, -0.28f)));
            Color tint = Colour.linear * lit;
            tint.a = 1f;
            int first = _vertices.Count;
            for (int i = 0; i < placed.Length; i++)
            {
                _vertices.Add(placed[i]);
                _normals.Add(normal);
                _colours.Add(tint);
                _glow.Add(new Vector3(Glow, along == null ? -1f : along[i], Supply));
                _pivot.Add(_turnAbout);
                _axis.Add(_turnAxis);
            }

            for (int i = 1; i + 1 < placed.Length; i++)
            {
                _triangles.Add(first);
                _triangles.Add(first + (flip ? i + 1 : i));
                _triangles.Add(first + (flip ? i : i + 1));
            }
        }

        /// <summary>A box about a centre; <paramref name="taper"/> scales its top face.</summary>
        public void Box(Vector3 centre, Vector3 size, float taper = 1f)
        {
            Vector3 h = size * 0.5f;
            Vector3 P(int x, int y, int z) => centre + new Vector3(x * h.x * (y > 0 ? taper : 1f), y * h.y, z * h.z * (y > 0 ? taper : 1f));
            Face(new[] { P(-1, -1, -1), P(-1, 1, -1), P(1, 1, -1), P(1, -1, -1) }, centre);
            Face(new[] { P(-1, -1, 1), P(-1, 1, 1), P(1, 1, 1), P(1, -1, 1) }, centre);
            Face(new[] { P(-1, -1, -1), P(-1, 1, -1), P(-1, 1, 1), P(-1, -1, 1) }, centre);
            Face(new[] { P(1, -1, -1), P(1, 1, -1), P(1, 1, 1), P(1, -1, 1) }, centre);
            Face(new[] { P(-1, 1, -1), P(-1, 1, 1), P(1, 1, 1), P(1, 1, -1) }, centre);
            Face(new[] { P(-1, -1, -1), P(-1, -1, 1), P(1, -1, 1), P(1, -1, -1) }, centre);
        }

        /// <summary>An upright column on <paramref name="foot"/>; a radius of nothing makes a point.</summary>
        public void Prism(int sides, Vector3 foot, float bottom, float top, float height, float turn = 0f, bool floor = false)
        {
            var low = new Vector3[sides];
            var high = new Vector3[sides];
            for (int i = 0; i < sides; i++)
            {
                float angle = (turn + 360f * i / sides) * Mathf.Deg2Rad;
                var outward = new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle));
                low[i] = foot + outward * bottom;
                high[i] = foot + Vector3.up * height + outward * top;
            }

            Vector3 middle = foot + Vector3.up * (height * 0.5f);
            for (int i = 0; i < sides; i++)
            {
                int next = (i + 1) % sides;
                if (top <= 0f) Face(new[] { low[i], low[next], high[i] }, middle);
                else if (bottom <= 0f) Face(new[] { low[i], high[next], high[i] }, middle);
                else Face(new[] { low[i], low[next], high[next], high[i] }, middle);
            }

            if (top > 0f) Face(high, middle);
            if (floor && bottom > 0f) Face(low, middle);
        }

        /// <summary>A hoop round Y with a square section: so many sides, from one radius to another, so thick.</summary>
        public void Hoop(int sides, Vector3 centre, float inner, float outer, float thick)
        {
            Vector3 up = Vector3.up * (thick * 0.5f);
            for (int i = 0; i < sides; i++)
            {
                float a = i * Mathf.PI * 2f / sides, b = (i + 1) * Mathf.PI * 2f / sides;
                Vector3 p = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)), q = new Vector3(Mathf.Sin(b), 0f, Mathf.Cos(b));
                Vector3 middle = centre + (p + q) * ((inner + outer) * 0.25f);
                Face(new[] { centre + p * outer - up, centre + p * outer + up, centre + q * outer + up, centre + q * outer - up }, middle);
                Face(new[] { centre + p * inner - up, centre + p * inner + up, centre + q * inner + up, centre + q * inner - up }, middle);
                Face(new[] { centre + p * inner + up, centre + p * outer + up, centre + q * outer + up, centre + q * inner + up }, middle);
                Face(new[] { centre + p * inner - up, centre + p * outer - up, centre + q * outer - up, centre + q * inner - up }, middle);
            }
        }

        /// <summary>A square bar from one place to another.</summary>
        public void Strut(Vector3 from, Vector3 to, float thick)
        {
            Vector3 along = (to - from).normalized;
            Vector3 side = Vector3.Cross(along, Mathf.Abs(along.y) > 0.9f ? Vector3.right : Vector3.up).normalized * (thick * 0.5f);
            Vector3 up = Vector3.Cross(along, side);
            Vector3[] ring = { side + up, side - up, -side - up, -side + up };
            Vector3 middle = (from + to) * 0.5f;
            for (int i = 0; i < 4; i++) Face(new[] { from + ring[i], from + ring[(i + 1) % 4], to + ring[(i + 1) % 4], to + ring[i] }, middle);
            Face(new[] { from + ring[0], from + ring[1], from + ring[2], from + ring[3] }, middle);
            Face(new[] { to + ring[0], to + ring[1], to + ring[2], to + ring[3] }, middle);
        }

        /// <summary>A twenty-sided ball.</summary>
        public void Ball(Vector3 centre, float radius)
        {
            foreach (Vector3[] face in Icosahedron())
                Face(new[] { centre + face[0] * radius, centre + face[1] * radius, centre + face[2] * radius }, centre);
        }

        /// <summary>The edges of a twenty-sided ball, as bars.</summary>
        public void BallFrame(Vector3 centre, float radius, float thick)
        {
            foreach (Vector3[] face in Icosahedron())
            {
                for (int i = 0; i < 3; i++)
                {
                    // Every edge belongs to two faces, which go along it opposite ways: draw it for one.
                    Vector3 a = face[i], b = face[(i + 1) % 3];
                    if (a.x * 100f + a.y * 10f + a.z < b.x * 100f + b.y * 10f + b.z) Strut(centre + a * radius, centre + b * radius, thick);
                }
            }
        }

        private static IEnumerable<Vector3[]> Icosahedron()
        {
            float t = (1f + Mathf.Sqrt(5f)) / 2f;
            Vector3[] corners =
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
            for (int i = 0; i < faces.Length; i += 3)
                yield return new[] { corners[faces[i]].normalized, corners[faces[i + 1]].normalized, corners[faces[i + 2]].normalized };
        }

        /// <summary>
        /// A line through those places, pulses running along it from <paramref name="start"/> metres.
        /// Returns how far along its end is, so that the next line can carry on in step.
        /// </summary>
        public float Line(IList<Vector3> path, float radius, float start = 0f, int sides = 8)
        {
            float at = start;
            Vector3[] last = null;
            for (int i = 0; i < path.Count; i++)
            {
                Vector3 before = i > 0 ? (path[i] - path[i - 1]).normalized : (path[1] - path[0]).normalized;
                Vector3 after = i + 1 < path.Count ? (path[i + 1] - path[i]).normalized : before;
                Vector3 along = (before + after).normalized;
                // Mitred, so that a bend stays as thick as the rest.
                float wide = radius / Mathf.Max(0.4f, Vector3.Dot(along, before));
                Vector3 side = Vector3.Cross(along, Mathf.Abs(along.y) > 0.9f ? Vector3.forward : Vector3.up).normalized, up = Vector3.Cross(along, side);
                var ring = new Vector3[sides];
                for (int s = 0; s < sides; s++)
                {
                    float angle = s * Mathf.PI * 2f / sides;
                    ring[s] = path[i] + (side * Mathf.Cos(angle) + up * Mathf.Sin(angle)) * wide;
                }

                float next = i > 0 ? at + Vector3.Distance(path[i], path[i - 1]) : at;
                if (last != null)
                {
                    Vector3 middle = (path[i] + path[i - 1]) * 0.5f;
                    for (int s = 0; s < sides; s++)
                        Face(new[] { last[s], last[(s + 1) % sides], ring[(s + 1) % sides], ring[s] }, middle, new[] { at, at, next, next });
                }

                at = next;
                last = ring;
            }

            return at;
        }

        /// <summary>Writes the mesh at that path, over the one that is there, keeping its identity.</summary>
        public Mesh Save(string path)
        {
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            bool fresh = mesh == null;
            if (fresh) mesh = new Mesh();
            mesh.Clear();
            mesh.SetVertices(_vertices);
            mesh.SetNormals(_normals);
            mesh.SetColors(_colours);
            mesh.SetUVs(0, _glow);
            // Always all three: for one a mesh has not, Unity hands the shader the one before it.
            mesh.SetUVs(1, _pivot);
            mesh.SetUVs(2, _axis);

            mesh.SetTriangles(_triangles, 0);
            mesh.RecalculateBounds();
            if (_anyTurns)
            {
                // What turns is not where the mesh has it: leave it room, or it is culled too soon.
                Bounds bounds = mesh.bounds;
                bounds.Expand(bounds.size.magnitude * 0.25f);
                mesh.bounds = bounds;
            }

            if (fresh) AssetDatabase.CreateAsset(mesh, path);
            else EditorUtility.SetDirty(mesh);
            return mesh;
        }
    }
}
