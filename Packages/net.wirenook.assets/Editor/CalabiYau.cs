using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Wirenook.Assets.Core;

namespace Wirenook.Assets.Editor
{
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

        /// <summary>The surface as a mesh of its own, for the shared material (<see cref="WirenookMaterials.Solid"/>) or any that reads the palette.</summary>
        public static Mesh Mesh(CalabiYauOptions options, Mesh into = null)
        {
            var surface = Shape(options);
            var positions = new List<Vector3>();
            var normals = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();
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
            mesh.indexFormat = positions.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
            mesh.SetVertices(positions);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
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
