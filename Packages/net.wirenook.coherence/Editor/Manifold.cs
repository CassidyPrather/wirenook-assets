using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Wirenook.Coherence.Editor
{
    /// <summary>
    /// The meshes of the manifolds that Shaders/Manifold.cginc turns: the surface z1^n + z2^n = 1 in two
    /// complex dimensions, as Andrew Hanson first drew it, about a metre across. All four real
    /// dimensions are kept: the real parts of z1 and z2 in the position's x and z, the imaginary
    /// parts in the second texture coordinate.
    /// </summary>
    public static class Manifold
    {
        /// <summary>The five colours its patches take in turn, all from wirenook.net's palette.</summary>
        private static readonly string[] Swatches = { "#b9a8ff", "#5aa8dc", "#ffd6f5", "#73f4ff", "#d7fbff" };

        private const float Scale = 0.5f / 1.6f;

        /// <summary>Makes one, or makes it again where it is. Each patch is so many faces across and along.</summary>
        public static Mesh Save(string path, int degree, int across, int along)
        {
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            bool fresh = mesh == null;
            if (fresh) mesh = new Mesh();
            mesh.Clear();

            var vertices = new List<Vector3>();
            var imaginary = new List<Vector2>();
            var colours = new List<Color>();
            var triangles = new List<int>();
            const double rim = 1.1;
            for (int k1 = 0; k1 < degree; k1++)
            {
                for (int k2 = 0; k2 < degree; k2++)
                {
                    int start = vertices.Count;
                    ColorUtility.TryParseHtmlString(Swatches[(k1 * degree + k2) % Swatches.Length], out Color colour);
                    for (int j = 0; j <= along; j++)
                    {
                        for (int i = 0; i <= across; i++)
                        {
                            (double r1, double i1, double r2, double i2) = Point(degree, k1, k2, Math.PI / 2.0 * i / across, -rim + 2.0 * rim * j / along);
                            vertices.Add(new Vector3((float)r1, 0f, (float)r2) * Scale);
                            imaginary.Add(new Vector2((float)i1, (float)i2) * Scale);
                            colours.Add(colour.linear);
                        }
                    }

                    for (int j = 0; j < along; j++)
                    {
                        for (int i = 0; i < across; i++)
                        {
                            int a = start + j * (across + 1) + i, b = a + 1, c = a + across + 1, d = c + 1;
                            triangles.AddRange(new[] { a, c, b, b, c, d });
                        }
                    }
                }
            }

            mesh.indexFormat = vertices.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, imaginary);
            mesh.SetUVs(1, imaginary);
            mesh.SetColors(colours);
            mesh.SetTriangles(triangles, 0);
            // However it is turned, no point comes farther from the middle than it is in all four dimensions.
            float reach = 0f;
            for (int i = 0; i < vertices.Count; i++) reach = Mathf.Max(reach, Mathf.Sqrt(vertices[i].sqrMagnitude + imaginary[i].sqrMagnitude));
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * (reach * 2f));
            if (fresh) AssetDatabase.CreateAsset(mesh, path);
            else EditorUtility.SetDirty(mesh);
            return mesh;
        }

        /// <summary>z1 = e^(2 pi i k1/n) cos(x+iy)^(2/n), z2 = e^(2 pi i k2/n) sin(x+iy)^(2/n): their real and imaginary parts.</summary>
        private static (double, double, double, double) Point(int n, int k1, int k2, double x, double y)
        {
            // cos(x+iy) = cos x cosh y - i sin x sinh y; sin(x+iy) = sin x cosh y + i cos x sinh y.
            (double, double) Root(double re, double im, int k)
            {
                double length = Math.Pow(Math.Sqrt(re * re + im * im), 2.0 / n);
                double phase = Math.Atan2(im, re) * 2.0 / n + 2.0 * Math.PI * k / n;
                return (length * Math.Cos(phase), length * Math.Sin(phase));
            }
            (double r1, double i1) = Root(Math.Cos(x) * Math.Cosh(y), -Math.Sin(x) * Math.Sinh(y), k1);
            (double r2, double i2) = Root(Math.Sin(x) * Math.Cosh(y), Math.Cos(x) * Math.Sinh(y), k2);
            return (r1, i1, r2, i2);
        }
    }
}
