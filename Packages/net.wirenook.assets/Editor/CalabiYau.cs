using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Wirenook.Assets.Core;

namespace Wirenook.Assets.Editor
{
    /// <summary>
    /// The four directions of a picture of the surface: the three it is
    /// drawn along and the one it leaves out (<see cref="CalabiYauCurve.Axes"/>).
    /// </summary>
    public enum CalabiYauAxis
    {
        /// <summary>Unity's x: the real part of z1.</summary>
        Right = 0,

        /// <summary>Unity's y: the imaginary parts, mixed at the picture's angle.</summary>
        Up = 1,

        /// <summary>Unity's z: the real part of z2.</summary>
        Forward = 2,

        /// <summary>What the picture leaves out: the imaginary parts mixed the other way.</summary>
        Hidden = 3,
    }

    /// <summary>Which surface <see cref="CalabiYau"/> draws, and how finely.</summary>
    public sealed class CalabiYauOptions
    {
        /// <summary>
        /// The power in z1^n + z2^n = 1. Five is the picture everyone
        /// knows: a slice of the quintic threefold. Four is the same slice
        /// of a K3 surface, three of a torus.
        /// </summary>
        public int Degree = 5;

        /// <summary>
        /// The surface lives in four dimensions and is drawn in three: two
        /// are the real parts of z1 and z2, and the third is the imaginary
        /// parts, mixed at this angle in degrees (0 is all z1's, 90 all z2's).
        /// </summary>
        public float Turn = 45f;

        /// <summary>Faces across a patch (round the surface) and along it (out to its rims).</summary>
        public int Across = 6, Along = 8;

        /// <summary>How far out the rims are, in the patch's own measure. Past 1 they flare wide.</summary>
        public float Reach = 1f;

        /// <summary>Metres from its middle to its farthest point.</summary>
        public float Radius = 0.5f;

        /// <summary>The palette's swatches the patches are coloured in, in turn.</summary>
        public string[] Swatches = { "cyan", "signal-blue", "indigo", "magenta", "lavender" };

        /// <summary>Which of <see cref="Swatches"/> a patch takes, from its two turns (each 0 to Degree - 1). Left out, their sum.</summary>
        public Func<int, int, int> Colour;

        /// <summary>
        /// The plane a moving surface turns in (<see cref="CalabiYau.Moving"/>):
        /// what lies along <see cref="From"/> goes towards <see cref="To"/>.
        /// A plane that holds <see cref="CalabiYauAxis.Hidden"/> turns the
        /// surface through the dimension the picture leaves out, which
        /// changes its shape; the other three planes turn the picture as a
        /// solid thing, which a bone does for nothing. Hidden towards up is
        /// the mixing angle swept, every point rising and falling where it
        /// stands.
        /// </summary>
        public CalabiYauAxis From = CalabiYauAxis.Hidden, To = CalabiYauAxis.Up;

        /// <summary>
        /// Any other plane, in place of <see cref="From"/> and <see cref="To"/>:
        /// two directions of unit length, square to each other, in the four
        /// dimensions of <see cref="CalabiYauCurve.Four"/>.
        /// </summary>
        public (double[] from, double[] to)? Plane;
    }

    /// <summary>
    /// The picture of a Calabi–Yau manifold: the surface z1^n + z2^n = 1 in
    /// two complex dimensions, which for n = 5 is a two-dimensional slice of
    /// the quintic threefold, drawn in three dimensions the way Andrew
    /// Hanson first drew it (<see cref="CalabiYauCurve"/> has the
    /// arithmetic). It is n x n patches, each the same square of
    /// parameters turned through one of n angles in z1 and one of n in z2,
    /// meeting along their edges and at 2n points where n of them wind
    /// round.
    ///
    /// Three ways to have it: the points themselves (<see cref="Shape"/>),
    /// added to a <see cref="ShapeMesh"/> on a bone, in the shared palette
    /// (<see cref="Add"/>), or as a mesh asset of its own for anything that
    /// stands still (<see cref="Rebuild"/>, <see cref="MeshPath"/>).
    ///
    /// And it moves. A picture in three dimensions is one shadow of a
    /// surface that lives in four, and turning the picture round shows that
    /// one shadow from every side and nothing else. Turning the surface in
    /// a plane that holds the fourth direction changes the shadow itself
    /// (<see cref="Moving"/>). Every point of it is then at
    /// still + cos(angle) ahead + sin(angle) aside, which is two blendshapes
    /// whose weights follow the cosine and the sine (<see cref="Weights"/>,
    /// <see cref="Curves"/>): exact at every angle, with no shader of its
    /// own. <see cref="Add"/> and <see cref="Mesh"/> both take them.
    /// </summary>
    public static class CalabiYau
    {
        public const string Folder = WirenookMaterials.Package + "/Generated/Manifolds";

        /// <summary>The powers kept as mesh assets.</summary>
        public static readonly int[] Kept = { 3, 4, 5 };

        /// <summary>The mesh asset for a power: a metre across, about its own middle, in the palette's UVs, seen from both sides.</summary>
        public static string MeshPath(int degree) => Folder + "/calabi-yau-" + degree + ".asset";

        /// <summary>A surface's points and the way it faces at each, patch by patch.</summary>
        public sealed class Surface
        {
            public int Degree, Across, Along;
            public Vector3[] Points, Normals;

            public int Patches => Degree * Degree;
            public int PerPatch => (Across + 1) * (Along + 1);
            public int Index(int patch, int column, int row) => patch * PerPatch + row * (Across + 1) + column;
            public Vector3 Point(int patch, int column, int row) => Points[Index(patch, column, row)];
            public Vector3 Normal(int patch, int column, int row) => Normals[Index(patch, column, row)];
        }

        /// <summary>
        /// A surface turning in a plane of the four dimensions it lives in
        /// (<see cref="CalabiYauOptions.From"/>): where each point is, and
        /// the way the surface faces there, at every angle of the turn.
        /// Angle 0 is the picture <see cref="CalabiYauOptions.Turn"/> draws.
        /// </summary>
        public sealed class Motion
        {
            public int Degree, Across, Along;

            /// <summary>A point is at Still + cos(angle) Ahead + sin(angle) Aside.</summary>
            public Vector3[] Still, Ahead, Aside;

            /// <summary>
            /// The way it faces, the same way: NormalStill + cos(angle)
            /// NormalAhead + sin(angle) NormalAside, not of unit length (it
            /// is longer where the faces round a point are larger). In a
            /// plane of the hidden direction and one the picture is drawn
            /// along, where points move along one line, that is exact; in
            /// any other plane it is the nearest that two blendshapes come.
            /// </summary>
            public Vector3[] NormalStill, NormalAhead, NormalAside;

            /// <summary>Metres from the middle to the farthest any point comes at any angle, in any plane.</summary>
            public float Radius;

            public int Patches => Degree * Degree;
            public int PerPatch => (Across + 1) * (Along + 1);
            public int Index(int patch, int column, int row) => patch * PerPatch + row * (Across + 1) + column;

            public Vector3 Point(int index, double radians) =>
                Still[index] + (float)Math.Cos(radians) * Ahead[index] + (float)Math.Sin(radians) * Aside[index];

            public Vector3 Normal(int index, double radians) =>
                (NormalStill[index] + (float)Math.Cos(radians) * NormalAhead[index] + (float)Math.Sin(radians) * NormalAside[index]).normalized;

            /// <summary>
            /// Where a point is with both blendshapes at no weight, which is
            /// what the mesh holds: Still - Ahead - Aside. It is not a
            /// picture of the surface (no angle has a cosine and a sine of
            /// -1 together), so something drawn with them rests at the
            /// weights of an angle instead (<see cref="Weights"/>).
            /// </summary>
            public Vector3 RestPoint(int index) => Still[index] - Ahead[index] - Aside[index];

            public Vector3 RestNormal(int index) => NormalStill[index] - NormalAhead[index] - NormalAside[index];
        }

        /// <summary>The blendshapes of a moving surface made by <see cref="Mesh"/>: the cosine's and the sine's.</summary>
        public const string ShapeAhead = "Turn Cos", ShapeAside = "Turn Sin";

        /// <summary>
        /// The weights of a moving surface's two blendshapes at an angle of
        /// its turn, each from 0 to 100: the cosine and the sine, moved up
        /// from -1..1, because a weight below 0 or above 100 is not to be
        /// relied on.
        /// </summary>
        public static (float ahead, float aside) Weights(double radians) =>
            (50f * (1f + (float)Math.Cos(radians)), 50f * (1f + (float)Math.Sin(radians)));

        /// <summary>
        /// The two weights as curves over a clip that loops: <paramref name="turns"/>
        /// whole turns in <paramref name="seconds"/> (negative for the other
        /// way), starting from <paramref name="startRadians"/>. Each key has
        /// the slope the wave has there, so the curve between keys is off
        /// the true one by less than a ten-thousandth of its height, and
        /// the last key meets the first in place and in slope.
        /// </summary>
        public static (AnimationCurve ahead, AnimationCurve aside) Curves(float seconds, int turns, double startRadians = 0.0, int keysATurn = 16)
        {
            if (turns == 0) throw new ArgumentException("A turning surface turns at least once in its clip.", nameof(turns));
            var count = Math.Abs(turns) * keysATurn;
            var rate = 2.0 * Math.PI * turns / seconds;
            var ahead = new Keyframe[count + 1];
            var aside = new Keyframe[count + 1];
            for (var key = 0; key <= count; key++)
            {
                var time = seconds * key / count;
                // The same angle at both ends, to the last bit.
                var angle = startRadians + rate * (key == count ? 0.0 : time);
                var slopeAhead = (float)(-50.0 * Math.Sin(angle) * rate);
                var slopeAside = (float)(50.0 * Math.Cos(angle) * rate);
                var (w, a) = Weights(angle);
                ahead[key] = new Keyframe(time, w, slopeAhead, slopeAhead);
                aside[key] = new Keyframe(time, a, slopeAside, slopeAside);
            }

            return (new AnimationCurve(ahead), new AnimationCurve(aside));
        }

        /// <summary>
        /// The surface turning in the plane the options name, sized so that
        /// no point comes farther from the middle than
        /// <see cref="CalabiYauOptions.Radius"/> at any angle: the size is
        /// taken in four dimensions, where a turn changes no length, and a
        /// shadow is never longer than what casts it. The picture at rest
        /// is within a third of a hundredth of the size <see cref="Shape"/>
        /// gives it.
        /// </summary>
        public static Motion Moving(CalabiYauOptions options)
        {
            if (options.Degree < 2) throw new ArgumentException("The power is 2 or more.");
            var motion = new Motion { Degree = options.Degree, Across = options.Across, Along = options.Along, Radius = options.Radius };
            var count = motion.Patches * motion.PerPatch;
            var axes = CalabiYauCurve.Axes(options.Turn);
            var (from, to) = options.Plane ?? (axes[(int)options.From], axes[(int)options.To]);
            if (Math.Abs(CalabiYauCurve.Dot(from, from) - 1.0) > 1e-9 || Math.Abs(CalabiYauCurve.Dot(to, to) - 1.0) > 1e-9 ||
                Math.Abs(CalabiYauCurve.Dot(from, to)) > 1e-9)
                throw new ArgumentException("A plane to turn in is two directions of unit length, square to each other.");

            var four = new double[count][];
            for (var k1 = 0; k1 < options.Degree; k1++)
            for (var k2 = 0; k2 < options.Degree; k2++)
            for (var row = 0; row <= options.Along; row++)
            for (var column = 0; column <= options.Across; column++)
            {
                var x = Math.PI / 2.0 * column / options.Across;
                var y = options.Reach * (2.0 * row / options.Along - 1.0);
                four[motion.Index(k1 * options.Degree + k2, column, row)] = CalabiYauCurve.Four(options.Degree, k1, k2, x, y);
            }

            // About its middle, and sized by its farthest point, in four dimensions.
            var middle = new double[4];
            foreach (var point in four)
                for (var axis = 0; axis < 4; axis++)
                    middle[axis] += point[axis] / count;
            var farthest = 0.0;
            foreach (var point in four)
            {
                for (var axis = 0; axis < 4; axis++) point[axis] -= middle[axis];
                farthest = Math.Max(farthest, Math.Sqrt(CalabiYauCurve.Dot(point, point)));
            }

            var size = options.Radius / farthest;
            Vector3 Drawn(double[] point) => new Vector3((float)(CalabiYauCurve.Dot(point, axes[0]) * size),
                (float)(CalabiYauCurve.Dot(point, axes[1]) * size), (float)(CalabiYauCurve.Dot(point, axes[2]) * size));

            motion.Still = new Vector3[count];
            motion.Ahead = new Vector3[count];
            motion.Aside = new Vector3[count];
            for (var index = 0; index < count; index++)
            {
                var (still, ahead, aside) = CalabiYauCurve.Parts(four[index], from, to);
                motion.Still[index] = Drawn(still);
                motion.Ahead[index] = Drawn(ahead);
                motion.Aside[index] = Drawn(aside);
            }

            // Patches meet along their edges, where each has half of what
            // surrounds a point: which vertices are one place is asked in
            // four dimensions, where the surface never passes through itself.
            var grain = farthest * 1e-7;
            var places = new Dictionary<(long, long, long, long), int>();
            var placeOf = new int[count];
            for (var index = 0; index < count; index++)
            {
                var point = four[index];
                var key = ((long)Math.Round(point[0] / grain), (long)Math.Round(point[1] / grain),
                    (long)Math.Round(point[2] / grain), (long)Math.Round(point[3] / grain));
                if (!places.TryGetValue(key, out var place)) places[key] = place = places.Count;
                placeOf[index] = place;
            }

            // The way it faces at a place is its faces' normals summed, at
            // each of eight angles; the three parts are read off those (a
            // face's normal has the angle in it twice over at most, so
            // eight are more than enough to tell the parts apart). Every
            // patch is the same square of parameters under a map that
            // keeps its handedness, so the patches agree which side is
            // the front without being asked, at every angle.
            const int Angles = 8;
            motion.NormalStill = new Vector3[count];
            motion.NormalAhead = new Vector3[count];
            motion.NormalAside = new Vector3[count];
            var points = new Vector3[count];
            var sums = new Vector3[places.Count];
            for (var step = 0; step < Angles; step++)
            {
                var angle = 2.0 * Math.PI * step / Angles;
                for (var index = 0; index < count; index++) points[index] = motion.Point(index, angle);
                Array.Clear(sums, 0, sums.Length);
                for (var patch = 0; patch < motion.Patches; patch++)
                for (var row = 0; row < options.Along; row++)
                for (var column = 0; column < options.Across; column++)
                {
                    int a = motion.Index(patch, column, row), b = motion.Index(patch, column + 1, row),
                        c = motion.Index(patch, column + 1, row + 1), d = motion.Index(patch, column, row + 1);
                    var face = Vector3.Cross(points[b] - points[a], points[d] - points[a]) + Vector3.Cross(points[d] - points[c], points[b] - points[c]);
                    sums[placeOf[a]] += face;
                    sums[placeOf[b]] += face;
                    sums[placeOf[c]] += face;
                    sums[placeOf[d]] += face;
                }

                float cos = (float)Math.Cos(angle), sin = (float)Math.Sin(angle);
                for (var index = 0; index < count; index++)
                {
                    var normal = sums[placeOf[index]];
                    motion.NormalStill[index] += normal / Angles;
                    motion.NormalAhead[index] += normal * (2f * cos / Angles);
                    motion.NormalAside[index] += normal * (2f * sin / Angles);
                }
            }

            return motion;
        }

        /// <summary>The surface, sized and centred, with one normal for each place however many patches meet there.</summary>
        public static Surface Shape(CalabiYauOptions options)
        {
            if (options.Degree < 2) throw new ArgumentException("The power is 2 or more.");
            var surface = new Surface { Degree = options.Degree, Across = options.Across, Along = options.Along };
            var points = new Vector3[surface.Patches * surface.PerPatch];
            for (var k1 = 0; k1 < options.Degree; k1++)
            for (var k2 = 0; k2 < options.Degree; k2++)
            for (var row = 0; row <= options.Along; row++)
            for (var column = 0; column <= options.Across; column++)
            {
                var x = Math.PI / 2.0 * column / options.Across;
                var y = options.Reach * (2.0 * row / options.Along - 1.0);
                var point = CalabiYauCurve.Point(options.Degree, k1, k2, x, y, options.Turn);
                points[surface.Index(k1 * options.Degree + k2, column, row)] = new Vector3((float)point.x, (float)point.y, (float)point.z);
            }

            var middle = points.Aggregate(Vector3.zero, (sum, point) => sum + point) / points.Length;
            var farthest = points.Max(point => (point - middle).magnitude);
            for (var index = 0; index < points.Length; index++) points[index] = (points[index] - middle) * (options.Radius / farthest);
            surface.Points = points;

            // Each patch's own normals, from its faces.
            var own = new Vector3[points.Length];
            for (var patch = 0; patch < surface.Patches; patch++)
            for (var row = 0; row < options.Along; row++)
            for (var column = 0; column < options.Across; column++)
            {
                int a = surface.Index(patch, column, row), b = surface.Index(patch, column + 1, row),
                    c = surface.Index(patch, column + 1, row + 1), d = surface.Index(patch, column, row + 1);
                var face = Vector3.Cross(points[b] - points[a], points[d] - points[a]) + Vector3.Cross(points[d] - points[c], points[b] - points[c]);
                foreach (var corner in new[] { a, b, c, d }) own[corner] += face;
            }

            // Patches meet along their edges, where each has only half of
            // what surrounds a point: the normal there is all of theirs
            // together. Two patches need not agree which side is the front,
            // so each is turned to the first's before it is added, and
            // every point takes the sum back turned to its own.
            var grain = options.Radius * 1e-4f;
            var shared = new Dictionary<Vector3Int, (Vector3 first, Vector3 sum)>();
            Vector3Int Place(Vector3 point) => new Vector3Int(Mathf.RoundToInt(point.x / grain), Mathf.RoundToInt(point.y / grain), Mathf.RoundToInt(point.z / grain));
            for (var index = 0; index < points.Length; index++)
            {
                var place = Place(points[index]);
                if (!shared.TryGetValue(place, out var entry)) entry = (own[index], Vector3.zero);
                entry.sum += Vector3.Dot(own[index], entry.first) < 0f ? -own[index] : own[index];
                shared[place] = entry;
            }

            surface.Normals = new Vector3[points.Length];
            for (var index = 0; index < points.Length; index++)
            {
                var sum = shared[Place(points[index])].sum;
                if (sum.sqrMagnitude < 1e-20f) sum = own[index];
                surface.Normals[index] = (Vector3.Dot(sum, own[index]) < 0f ? -sum : sum).normalized;
            }

            return surface;
        }

        private static int ColourOf(CalabiYauOptions options, int k1, int k2)
        {
            var pick = options.Colour != null ? options.Colour(k1, k2) : k1 + k2;
            return ((pick % options.Swatches.Length) + options.Swatches.Length) % options.Swatches.Length;
        }

        /// <summary>
        /// Adds the surface to a mesh, about the place shapes are being put
        /// at, on the bone that carries them, seen from both sides. The
        /// mesh's colour is left at the last patch's.
        /// </summary>
        public static void Add(ShapeMesh mesh, CalabiYauOptions options)
        {
            var surface = Shape(options);
            for (var k1 = 0; k1 < options.Degree; k1++)
            for (var k2 = 0; k2 < options.Degree; k2++)
            {
                var patch = k1 * options.Degree + k2;
                mesh.Colour(options.Swatches[ColourOf(options, k1, k2)])
                    .Sheet(options.Across, options.Along, (column, row) => surface.Point(patch, column, row), (column, row) => surface.Normal(patch, column, row));
            }
        }

        /// <summary>
        /// Adds the surface as one that turns in four dimensions: the same
        /// faces as <see cref="Add(ShapeMesh, CalabiYauOptions)"/>, and two
        /// blendshapes of the mesh, named here, that between them put it at
        /// any angle of its turn (<see cref="Weights"/>, <see cref="Curves"/>).
        /// With both at no weight it is not a picture of the surface: give
        /// the renderer the weights of an angle to rest at.
        /// </summary>
        /// <returns>The motion, for whoever wants to know where it goes.</returns>
        public static Motion Add(ShapeMesh mesh, CalabiYauOptions options, string shapeAhead, string shapeAside)
        {
            var motion = Moving(options);
            for (var k1 = 0; k1 < options.Degree; k1++)
            for (var k2 = 0; k2 < options.Degree; k2++)
            {
                var patch = k1 * options.Degree + k2;
                mesh.Colour(options.Swatches[ColourOf(options, k1, k2)])
                    .Sheet(options.Across, options.Along,
                        (column, row) => motion.RestPoint(motion.Index(patch, column, row)),
                        (column, row) => motion.RestNormal(motion.Index(patch, column, row)),
                        true,
                        new SheetMove
                        {
                            Name = shapeAhead,
                            By = (column, row) => 2f * motion.Ahead[motion.Index(patch, column, row)],
                            NormalBy = (column, row) => 2f * motion.NormalAhead[motion.Index(patch, column, row)],
                        },
                        new SheetMove
                        {
                            Name = shapeAside,
                            By = (column, row) => 2f * motion.Aside[motion.Index(patch, column, row)],
                            NormalBy = (column, row) => 2f * motion.NormalAside[motion.Index(patch, column, row)],
                        });
            }

            return motion;
        }

        /// <summary>The surface as a mesh of its own, for the shared material (<see cref="WirenookMaterials.Solid"/>) or any that reads the palette.</summary>
        /// <param name="moving">
        /// With the two blendshapes that turn it in four dimensions
        /// (<see cref="ShapeAhead"/>, <see cref="ShapeAside"/>), for a skinned
        /// renderer; such a mesh rests at the weights of an angle
        /// (<see cref="Weights"/>), not at none.
        /// </param>
        public static Mesh Mesh(CalabiYauOptions options, Mesh into = null, bool moving = false)
        {
            var motion = moving ? Moving(options) : null;
            var surface = moving
                ? new Surface
                {
                    Degree = options.Degree,
                    Across = options.Across,
                    Along = options.Along,
                    Points = Enumerable.Range(0, motion.Still.Length).Select(motion.RestPoint).ToArray(),
                    Normals = Enumerable.Range(0, motion.Still.Length).Select(index => motion.RestNormal(index).normalized).ToArray(),
                }
                : Shape(options);
            var positions = new List<Vector3>();
            var normals = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();
            // For each vertex, the surface's point it is and which side it faces.
            var sources = new List<(int index, float side)>();
            for (var side = 0; side < 2; side++)
            for (var k1 = 0; k1 < options.Degree; k1++)
            for (var k2 = 0; k2 < options.Degree; k2++)
            {
                var patch = k1 * options.Degree + k2;
                var uv = WirenookPalette.Uv(options.Swatches[ColourOf(options, k1, k2)]);
                var first = positions.Count;
                for (var row = 0; row <= options.Along; row++)
                for (var column = 0; column <= options.Across; column++)
                {
                    positions.Add(surface.Point(patch, column, row));
                    normals.Add(side == 0 ? surface.Normal(patch, column, row) : -surface.Normal(patch, column, row));
                    uvs.Add(uv);
                    sources.Add((surface.Index(patch, column, row), side == 0 ? 1f : -1f));
                }

                int Index(int column, int row) => first + row * (options.Across + 1) + column;
                for (var row = 0; row < options.Along; row++)
                for (var column = 0; column < options.Across; column++)
                {
                    int a = Index(column, row), b = Index(column + 1, row), c = Index(column + 1, row + 1), d = Index(column, row + 1);
                    var around = Vector3.Cross(positions[b] - positions[a], positions[d] - positions[a]) +
                                 Vector3.Cross(positions[d] - positions[c], positions[b] - positions[c]);
                    // Unity's front faces are wound clockwise.
                    var flip = Vector3.Dot(around, normals[a] + normals[b] + normals[c] + normals[d]) < 0f;
                    triangles.AddRange(flip ? new[] { a, c, b, a, d, c } : new[] { a, b, c, a, c, d });
                }
            }

            var mesh = into != null ? into : new Mesh();
            mesh.Clear();
            mesh.ClearBlendShapes();
            mesh.indexFormat = positions.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
            mesh.SetVertices(positions);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            if (moving)
            {
                foreach (var (name, by, normalBy) in new[] { (ShapeAhead, motion.Ahead, motion.NormalAhead), (ShapeAside, motion.Aside, motion.NormalAside) })
                {
                    // A normal is kept at unit length, so what is added to it is measured against the length it had.
                    mesh.AddBlendShapeFrame(name, 100f,
                        sources.Select(source => 2f * by[source.index]).ToArray(),
                        sources.Select(source => 2f * source.side * normalBy[source.index] / Mathf.Max(motion.RestNormal(source.index).magnitude, 1e-12f)).ToArray(),
                        null);
                }

                // Wherever it goes: no point comes farther out than this at any angle.
                mesh.bounds = new Bounds(Vector3.zero, Vector3.one * (2f * motion.Radius));
                return mesh;
            }

            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>Writes the kept powers as mesh assets, finer than an avatar would carry.</summary>
        [MenuItem("Tools/Wirenook/Assets/Rebuild Manifolds")]
        public static void Rebuild()
        {
            AssetFolders.Ensure(Folder);
            foreach (var degree in Kept)
            {
                var path = MeshPath(degree);
                var mesh = AssetFolders.LoadOrCreate(path, () => new Mesh());
                Mesh(new CalabiYauOptions { Degree = degree, Across = 10, Along = 14 }, mesh);
                mesh.name = System.IO.Path.GetFileNameWithoutExtension(path);
                EditorUtility.SetDirty(mesh);
            }

            AssetDatabase.SaveAssets();
        }
    }
}
