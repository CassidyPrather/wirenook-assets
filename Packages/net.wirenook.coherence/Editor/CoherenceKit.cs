using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Wirenook.Coherence.Editor
{
    /// <summary>
    /// Makes the kit: a mesh and a prefab for each machine, and the two materials. Run it from
    /// Tools > Wirenook > Build Coherence Kit after changing a machine; what it writes is committed,
    /// and keeps its identity, so whatever uses a machine goes on using it.
    /// The package's README says what each machine is for.
    /// </summary>
    public static class CoherenceKit
    {
        public const string Root = "Packages/net.wirenook.coherence";

        // The kit's colours, all from wirenook.net's palette.
        private const string Case = "#242949", Dark = "#13153f", Pale = "#b0aed5", Frame = "#645e77", Trim = "#e0b65a", Light = "#73f4ff", Ice = "#d7fbff", Alarm = "#ff00e6";

        private static readonly Dictionary<string, Action<KitShape>> Machines = new Dictionary<string, Action<KitShape>>
        {
            { "quorum", Quorum }, { "keep", Keep }, { "moderator", Moderator }, { "pylon", Pylon }, { "hush", shape => Hush(shape, Vector3.zero, 0.2f, 0.9f) },
            { "usher", Usher }, { "concordometer", Concordometer }, { "witness", Witness }, { "outlet", Outlet }, { "hatch", Hatch },
            { "line", Straight }, { "line-bend", Bend }, { "line-end", End }, { "seep", Seep }, { "rip", Rip },
        };

        public static IEnumerable<string> Names => Machines.Keys;

        public static Mesh Mesh(string name) => AssetDatabase.LoadAssetAtPath<Mesh>($"{Root}/Meshes/{name}.asset");

        public static Material Material(bool rip = false) => AssetDatabase.LoadAssetAtPath<Material>($"{Root}/Materials/coherence-{(rip ? "rip" : "kit")}.mat");

        public static GameObject Prefab(string name) => AssetDatabase.LoadAssetAtPath<GameObject>($"{Root}/Prefabs/{name}.prefab");

        [MenuItem("Tools/Wirenook/Build Coherence Kit")]
        public static void BuildFromMenu() => Debug.Log(Build());

        public static string Build()
        {
            foreach (string folder in new[] { "Meshes", "Materials", "Prefabs" }) Directory.CreateDirectory($"{Root}/{folder}");
            AssetDatabase.Refresh();
            Material kit = Make("coherence-kit", "Wirenook/Coherence/Kit"), rip = Make("coherence-rip", "Wirenook/Coherence/Rip");
            int triangles = 0;
            foreach (KeyValuePair<string, Action<KitShape>> machine in Machines)
            {
                var shape = new KitShape();
                machine.Value(shape);
                Mesh mesh = shape.Save($"{Root}/Meshes/{machine.Key}.asset");
                triangles += mesh.triangles.Length / 3;
                SavePrefab(machine.Key, mesh, machine.Key == "rip" || machine.Key == "seep" ? rip : kit);
            }

            Material lacquer = Make("coherence-manifold", "Wirenook/Coherence/Manifold");
            foreach (int degree in new[] { 3, 4, 5 })
                SavePrefab("manifold-" + degree, Manifold.Save($"{Root}/Meshes/manifold-{degree}.asset", degree, 14 - degree, 16 - degree), lacquer);

            AssetDatabase.SaveAssets();
            return $"coherence kit: {Machines.Count} machines, {triangles} triangles";
        }

        private static Material Make(string name, string shader)
        {
            string path = $"{Root}/Materials/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null) return material;
            material = new Material(Shader.Find(shader)) { enableInstancing = true };
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static void SavePrefab(string name, Mesh mesh, Material material)
        {
            string path = $"{Root}/Prefabs/{name}.prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) != null) return; // it has the mesh by reference
            var made = new GameObject(name);
            made.AddComponent<MeshFilter>().sharedMesh = mesh;
            made.AddComponent<MeshRenderer>().sharedMaterial = material;
            PrefabUtility.SaveAsPrefabAsset(made, path);
            UnityEngine.Object.DestroyImmediate(made);
        }

        private static Vector3 Round(float degrees, float radius, float y = 0f)
        {
            return new Vector3(Mathf.Sin(degrees * Mathf.Deg2Rad) * radius, y, Mathf.Cos(degrees * Mathf.Deg2Rad) * radius);
        }

        // ---- generation ----

        /// <summary>
        /// Three rings, each with a witness on it, turn about one thing and watch it. While all three
        /// see the same thing, there is one. 3.4 m tall.
        /// </summary>
        private static void Quorum(KitShape shape)
        {
            shape.In(Dark).Prism(6, Vector3.zero, 1.9f, 1.8f, 0.18f);
            shape.In(Case).Prism(6, Vector3.up * 0.18f, 1.6f, 1.2f, 0.3f);
            shape.In(Trim).Hoop(24, Vector3.up * 0.5f, 0.82f, 0.9f, 0.05f);
            // Three legs, bowed out round the rings.
            var heart = new Vector3(0f, 2f, 0f);
            for (int i = 0; i < 3; i++)
            {
                float turn = i * 120f + 60f;
                Vector3 foot = Round(turn, 1.3f, 0.35f), knee = Round(turn, 1.72f, 1.1f), top = Round(turn, 1.6f, 2f);
                shape.In(Case).Strut(foot, knee, 0.2f);
                shape.Strut(knee, top, 0.16f);
                shape.In(Trim).Ball(knee, 0.16f);
                shape.Ball(top, 0.13f);
                shape.In(Light, 1f).Line(new[] { Round(turn, 1.86f, 0.1f), Round(turn, 1.5f, 0.42f), Round(turn, 1.9f, 1.1f), Round(turn, 1.73f, 1.95f) }, 0.04f);
            }

            float[] size = { 1.46f, 1.18f, 0.92f };
            Vector3[] axes = { new Vector3(0.9f, 0f, 0.4f), new Vector3(0.1f, 0.5f, 1f), new Vector3(0.5f, 1f, -0.3f) };
            float[] speed = { 0.05f, -0.083f, 0.13f };
            for (int i = 0; i < 3; i++)
            {
                shape.Turning(heart, axes[i], speed[i]);
                shape.At(heart, new Vector3(i * 60f, i * 47f, 0f));
                shape.In(i == 1 ? Pale : Frame).Hoop(30, Vector3.zero, size[i] - 0.07f, size[i], 0.14f);
                shape.In(Light, 0.9f).Hoop(30, Vector3.zero, size[i] - 0.09f, size[i] - 0.06f, 0.04f);
                // The witness: a box on the ring, its eye on the middle; and across from it, what balances it.
                shape.In(Case).Box(new Vector3(0f, 0f, size[i] - 0.06f), new Vector3(0.26f, 0.26f, 0.2f));
                shape.In(Trim).Box(new Vector3(0f, 0f, size[i] - 0.18f), new Vector3(0.2f, 0.2f, 0.06f));
                shape.In(Light, 1.4f).Box(new Vector3(0f, 0f, size[i] - 0.215f), new Vector3(0.11f, 0.11f, 0.03f));
                shape.In(Frame).Box(new Vector3(0f, 0f, -size[i] + 0.04f), new Vector3(0.2f, 0.2f, 0.12f));
                shape.Home();
            }

            // The thing they agree about.
            shape.Turning(heart, Vector3.up, 0.02f, 0.03f);
            shape.In(Ice, 0.8f).Ball(heart, 0.2f);
            shape.In(Light, 1.2f).BallFrame(heart, 0.34f, 0.02f);
            shape.Still();
        }

        // ---- storage ----

        /// <summary>A jar that holds a moment still until it is wanted. 1.9 m tall.</summary>
        private static void Keep(KitShape shape)
        {
            shape.In(Dark).Prism(8, Vector3.zero, 0.55f, 0.5f, 0.14f);
            shape.In(Case).Prism(8, Vector3.up * 0.14f, 0.46f, 0.42f, 0.16f);
            shape.Prism(8, Vector3.up * 1.5f, 0.42f, 0.46f, 0.14f, 0f, true);
            shape.In(Dark).Prism(8, Vector3.up * 1.64f, 0.5f, 0.2f, 0.16f, 0f, true);
            shape.In(Trim).Prism(8, Vector3.up * 1.8f, 0.08f, 0.08f, 0.1f);
            for (int i = 0; i < 8; i++) shape.In(i % 2 == 0 ? Trim : Frame).Strut(Round(i * 45f, 0.4f, 0.28f), Round(i * 45f, 0.4f, 1.52f), i % 2 == 0 ? 0.04f : 0.02f);
            shape.In(Trim).Hoop(16, Vector3.up * 0.9f, 0.39f, 0.42f, 0.03f);
            var middle = new Vector3(0f, 0.9f, 0f);
            string[] shells = { Ice, Light, Pale };
            for (int i = 0; i < 3; i++)
            {
                shape.Turning(middle, new Vector3(i - 1f, 1.5f, 0.6f * i), 0.06f + 0.05f * i, 0.04f);
                if (i == 0) shape.In(shells[i], 1f).Ball(middle, 0.1f);
                else shape.In(shells[i], 0.7f).BallFrame(middle, 0.1f + 0.1f * i, 0.012f);
            }

            shape.Still();
        }

        // ---- transmission ----

        /// <summary>A stack of discs a line passes through, so that nothing near it gets to look at it.</summary>
        private static void Hush(KitShape shape, Vector3 foot, float radius, float height)
        {
            int discs = Mathf.Max(3, Mathf.RoundToInt(height / 0.15f));
            shape.In(Frame).Prism(8, foot, radius * 0.4f, radius * 0.4f, height);
            for (int i = 0; i < discs; i++)
                shape.In(i % 2 == 0 ? Pale : Ice).Prism(10, foot + Vector3.up * (height * (i + 0.25f) / discs), radius * (1f - 0.3f * i / discs), radius * (0.8f - 0.3f * i / discs), height * 0.5f / discs, 0f, true);
            shape.In(Trim).Prism(8, foot + Vector3.up * height, radius * 0.5f, radius * 0.3f, 0.06f, 0f, true);
        }

        /// <summary>Steps coherence down to what a room can bear: a cube in a cube in a cube, turning against each other. 2.6 m tall.</summary>
        private static void Moderator(KitShape shape)
        {
            shape.In(Dark).Box(new Vector3(0f, 0.12f, 0f), new Vector3(2.1f, 0.24f, 1.5f));
            shape.In(Case).Box(new Vector3(0f, 0.94f, 0f), new Vector3(1.8f, 1.4f, 1.2f));
            for (int i = 0; i < 9; i++) // its fins
            {
                foreach (int side in new[] { -1, 1 })
                    shape.In(Frame).Box(new Vector3(-0.8f + i * 0.2f, 0.94f, side * 0.68f), new Vector3(0.05f, 1.2f, 0.2f));
            }

            shape.In(Trim).Box(new Vector3(0f, 1.67f, 0f), new Vector3(1.9f, 0.06f, 1.3f));
            Hush(shape, new Vector3(-0.6f, 1.7f, 0f), 0.18f, 0.7f);
            Hush(shape, new Vector3(0.6f, 1.7f, 0f), 0.18f, 0.7f);
            var middle = new Vector3(0f, 2.15f, 0f);
            for (int i = 0; i < 3; i++)
            {
                shape.Turning(middle, i == 1 ? new Vector3(1f, 1f, 0f) : new Vector3(0f, 1f, i * 0.4f), i % 2 == 0 ? 0.09f : -0.14f);
                shape.In(i == 0 ? Ice : i == 1 ? Light : Pale, i == 2 ? 0.4f : 1f);
                if (i == 0) shape.Box(middle, Vector3.one * 0.14f);
                else Cage(shape, middle, 0.08f + 0.08f * i, 0.02f);
            }

            shape.Still();
        }

        private static void Cage(KitShape shape, Vector3 middle, float half, float thick)
        {
            for (int a = -1; a <= 1; a += 2)
            {
                for (int b = -1; b <= 1; b += 2)
                {
                    shape.Strut(middle + new Vector3(-half, a * half, b * half), middle + new Vector3(half, a * half, b * half), thick);
                    shape.Strut(middle + new Vector3(a * half, -half, b * half), middle + new Vector3(a * half, half, b * half), thick);
                    shape.Strut(middle + new Vector3(a * half, b * half, -half), middle + new Vector3(a * half, b * half, half), thick);
                }
            }
        }

        /// <summary>Carries a line over a distance: three legs and a ring the line goes through and never touches. The line crosses at (0, 4.6, 0), along Z. 5.4 m tall.</summary>
        private static void Pylon(KitShape shape)
        {
            var ring = new Vector3(0f, 4.6f, 0f);
            for (int i = 0; i < 3; i++)
            {
                float turn = i * 120f, on = turn + 120f;
                Vector3 foot = Round(turn, 1.1f), hip = Round(turn, 0.18f, 3.5f), nextFoot = Round(on, 1.1f), nextHip = Round(on, 0.18f, 3.5f);
                shape.In(Case).Strut(foot, hip, 0.16f);
                shape.In(Dark).Prism(6, foot, 0.22f, 0.18f, 0.12f);
                foreach (float up in new[] { 0.35f, 0.68f }) shape.In(Frame).Strut(Vector3.Lerp(foot, hip, up), Vector3.Lerp(nextFoot, nextHip, up), 0.06f);
            }

            shape.In(Trim).Prism(6, new Vector3(0f, 3.42f, 0f), 0.28f, 0.22f, 0.14f, 0f, true);
            Hush(shape, new Vector3(0f, 3.56f, 0f), 0.14f, 0.36f);
            shape.At(ring, new Vector3(90f, 0f, 0f));
            shape.In(Case).Hoop(20, Vector3.zero, 0.58f, 0.68f, 0.2f);
            shape.In(Light, 0.8f).Hoop(20, Vector3.zero, 0.555f, 0.59f, 0.06f);
            shape.Home();
            for (int i = 0; i < 4; i++) // four points hold the line in the middle: none reaches it
            {
                shape.At(ring, new Vector3(0f, 0f, i * 90f + 45f));
                shape.In(Pale).Prism(6, new Vector3(0f, 0.2f, 0f), 0.015f, 0.07f, 0.38f, 0f, true);
                shape.Home();
            }
        }

        // ---- redistribution ----

        /// <summary>A street cabinet: what comes in by one line goes out by six. 1.7 m tall.</summary>
        private static void Usher(KitShape shape)
        {
            shape.In(Dark).Prism(6, Vector3.zero, 0.5f, 0.46f, 0.12f, 30f);
            shape.In(Case).Prism(6, Vector3.up * 0.12f, 0.4f, 0.36f, 1.2f, 30f);
            shape.In(Trim).Prism(6, Vector3.up * 1.32f, 0.44f, 0.4f, 0.06f, 30f, true);
            shape.In(Dark).Prism(6, Vector3.up * 1.38f, 0.36f, 0.08f, 0.22f, 30f);
            shape.In(Light, 1f).Prism(6, Vector3.up * 1.6f, 0.05f, 0.05f, 0.12f);
            for (int i = 0; i < 6; i++)
            {
                shape.At(Vector3.zero, new Vector3(0f, i * 60f, 0f));
                shape.In(Frame).Box(new Vector3(0f, 0.95f, 0.335f), new Vector3(0.24f, 0.24f, 0.06f));
                shape.In(Light, 1f).Box(new Vector3(0f, 0.95f, 0.37f), new Vector3(0.1f, 0.1f, 0.02f));
                shape.In(Trim).Box(new Vector3(0f, 0.72f, 0.345f), new Vector3(0.16f, 0.02f, 0.06f));
                shape.In(Pale).Box(new Vector3(0f, 0.4f, 0.36f), new Vector3(0.2f, 0.02f, 0.06f));
                shape.Box(new Vector3(0f, 0.34f, 0.362f), new Vector3(0.2f, 0.02f, 0.06f));
                shape.Home();
            }
        }

        /// <summary>Where a room takes its share: a plate on a wall with an iris in it. Its back is at z = 0 and it looks towards -Z. 0.36 m across.</summary>
        private static void Outlet(KitShape shape)
        {
            shape.At(Vector3.zero, new Vector3(-90f, 0f, 0f));
            shape.In(Frame).Prism(8, Vector3.zero, 0.18f, 0.16f, 0.03f, 22.5f);
            shape.In(Trim).Hoop(16, Vector3.up * 0.035f, 0.09f, 0.11f, 0.03f);
            shape.In(Light, 1f).Prism(8, Vector3.up * 0.02f, 0.05f, 0.05f, 0.02f);
            shape.Home();
            var iris = new Vector3(0f, 0f, -0.05f);
            for (int i = 0; i < 6; i++)
            {
                shape.Turning(iris, Vector3.forward, 0.03f);
                shape.At(iris, new Vector3(0f, 0f, i * 60f));
                shape.In(Case).Box(new Vector3(0.02f, 0.062f, 0f), new Vector3(0.075f, 0.045f, 0.008f));
                shape.Home();
            }

            shape.Still();
        }

        // ---- measuring and watching ----

        /// <summary>Two needles, one for each opinion. While they lie on each other, there is one. 1.3 m tall, read from -Z.</summary>
        private static void Concordometer(KitShape shape)
        {
            shape.In(Dark).Prism(6, Vector3.zero, 0.24f, 0.2f, 0.08f);
            shape.In(Case).Prism(6, Vector3.up * 0.08f, 0.06f, 0.05f, 0.9f);
            var face = new Vector3(0f, 1.1f, 0f);
            var tilt = new Vector3(-72f, 0f, 0f);
            shape.At(face, tilt);
            shape.In(Case).Prism(20, new Vector3(0f, -0.06f, 0f), 0.22f, 0.24f, 0.06f, 0f, true);
            shape.In(Ice, 0.3f).Prism(20, Vector3.zero, 0.2f, 0.2f, 0.005f);
            shape.In(Trim).Hoop(20, new Vector3(0f, 0.01f, 0f), 0.2f, 0.245f, 0.03f);
            for (int i = 0; i < 12; i++) shape.In(i % 3 == 0 ? Alarm : Dark).Box(Round(i * 30f, 0.17f, 0.007f), Vector3.one * (i % 3 == 0 ? 0.02f : 0.012f));
            shape.Home();
            Vector3 axis = Quaternion.Euler(tilt) * Vector3.up;
            for (int i = 0; i < 2; i++)
            {
                // At nearly the same rate: the jerks of a failing part are its rate's own (see the shader).
                shape.Turning(face, axis, 0.008f + 0.0000001f * i);
                shape.At(face, tilt);
                shape.In(i == 0 ? Alarm : Dark).Box(new Vector3(0f, 0.02f + 0.01f * i, 0.07f), new Vector3(0.014f, 0.006f, 0.17f));
                shape.Home();
            }

            shape.Still();
        }

        /// <summary>The smallest generator: one lens on three legs, looking at whatever it was pointed at, which is thereby there. Looks towards -Z. 1.6 m tall.</summary>
        private static void Witness(KitShape shape)
        {
            var head = new Vector3(0f, 1.35f, 0f);
            Vector3 eye = head + new Vector3(0f, 0.05f, -0.14f);
            for (int i = 0; i < 3; i++) shape.In(Case).Strut(Round(i * 120f, 0.42f), head + Vector3.down * 0.12f, 0.05f);
            shape.In(Trim).Ball(head + Vector3.down * 0.12f, 0.07f);
            shape.In(Case).Box(head + new Vector3(0f, 0.05f, 0.04f), new Vector3(0.26f, 0.26f, 0.36f));
            shape.In(Pale).Box(head + new Vector3(0f, 0.2f, 0.06f), new Vector3(0.2f, 0.05f, 0.26f));
            shape.At(eye, new Vector3(-90f, 0f, 0f));
            shape.In(Frame).Prism(12, Vector3.down * 0.02f, 0.11f, 0.13f, 0.12f);
            shape.In(Dark).Prism(12, Vector3.up * 0.09f, 0.12f, 0.12f, 0.02f);
            shape.In(Light, 1.2f).Prism(12, Vector3.up * 0.1f, 0.05f, 0.05f, 0.02f);
            shape.Home();
            shape.Turning(eye, Vector3.forward, 0.06f);
            shape.At(eye + Vector3.back * 0.1f, new Vector3(90f, 0f, 0f));
            shape.In(Trim).Hoop(12, Vector3.zero, 0.135f, 0.155f, 0.03f);
            shape.In(Light, 1f).Box(new Vector3(0f, 0f, 0.16f), Vector3.one * 0.03f);
            shape.Home();
            shape.Still();
        }

        /// <summary>The lid of a way down to a line. 1 m across, flush.</summary>
        private static void Hatch(KitShape shape)
        {
            shape.In(Dark).Prism(16, Vector3.zero, 0.52f, 0.5f, 0.03f);
            shape.In(Frame).Prism(16, Vector3.up * 0.02f, 0.44f, 0.43f, 0.03f);
            for (int i = 0; i < 3; i++) shape.In(Light, 0.6f).Box(Round(i * 120f, 0.24f, 0.05f), new Vector3(0.1f, 0.02f, 0.1f));
            shape.In(Trim).Hoop(16, Vector3.up * 0.05f, 0.36f, 0.38f, 0.02f);
            shape.Ball(Vector3.up * 0.06f, 0.04f);
        }

        // ---- lines ----

        /// <summary>A collar that holds a line.</summary>
        private static void Collar(KitShape shape, Vector3 at, Vector3 angles)
        {
            shape.At(at, angles);
            shape.In(Case).Hoop(8, Vector3.zero, 0.055f, 0.13f, 0.12f);
            shape.In(Trim).Hoop(8, Vector3.zero, 0.1f, 0.145f, 0.03f);
            shape.Home();
        }

        /// <summary>Two metres of line along Z from the origin. Laid end to end, its pulses meet when two metres is a whole number of them.</summary>
        private static void Straight(KitShape shape)
        {
            shape.In(Light).Line(new[] { Vector3.zero, Vector3.forward, Vector3.forward * 2f }, 0.06f);
            Collar(shape, Vector3.forward, new Vector3(90f, 0f, 0f));
        }

        /// <summary>A quarter turn from +Z to +X, a metre each way.</summary>
        private static void Bend(KitShape shape)
        {
            var path = new List<Vector3>();
            for (int i = 0; i <= 6; i++) path.Add(new Vector3(1f - Mathf.Cos(i * Mathf.PI / 12f), 0f, Mathf.Sin(i * Mathf.PI / 12f)));
            shape.In(Light).Line(path, 0.06f);
            Collar(shape, path[3], new Vector3(90f, 45f, 0f));
        }

        /// <summary>The end of a line that goes nowhere, capped. It comes from -Z.</summary>
        private static void End(KitShape shape)
        {
            shape.In(Light).Line(new[] { Vector3.back * 0.3f, Vector3.zero }, 0.06f);
            shape.At(Vector3.zero, new Vector3(90f, 0f, 0f));
            shape.In(Case).Prism(8, Vector3.down * 0.06f, 0.13f, 0.1f, 0.16f, 0f, true);
            shape.In(Alarm, 0.8f).Prism(8, Vector3.up * 0.09f, 0.05f, 0.02f, 0.04f);
            shape.Home();
        }

        // ---- what goes wrong ----

        /// <summary>What grows where a line leaks: lumps of picture nobody drew. For the Rip material.</summary>
        private static void Seep(KitShape shape)
        {
            for (int i = 0; i < 9; i++)
            {
                float far = i == 0 ? 0f : 0.12f * Mathf.Sqrt(i) + 0.03f, tall = 0.75f / (1f + i * 0.35f), wide = 0.16f * (1f - i * 0.05f);
                shape.At(Round(i * 137.5f, far), new Vector3(far * 60f * Mathf.Cos(i * 2.4f), i * 40f, far * 60f * Mathf.Sin(i * 2.4f)));
                shape.Box(new Vector3(0f, tall * 0.5f, 0f), new Vector3(wide, tall, wide), 0.6f);
                shape.Home();
            }
        }

        /// <summary>A tear in the air, about 2 m tall, seen from both sides: for the Rip material.</summary>
        private static void Rip(KitShape shape)
        {
            const int steps = 11;
            Vector3 left = default, right = default;
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps, wide = Mathf.Sin(t * Mathf.PI) * 0.42f;
                float jag = (Mathf.Sin(i * 12.9f) + Mathf.Sin(i * 78.2f)) * 0.09f;
                Vector3 l = new Vector3(-wide + jag, t * 2f, 0f), r = new Vector3(wide * 0.8f + jag * 0.4f + 0.01f, t * 2f + 0.04f * Mathf.Sin(i * 5f), 0f);
                if (i > 0) shape.Face(new[] { left, l, r, right }, (l + r) * 0.5f + Vector3.forward);
                left = l;
                right = r;
            }
        }
    }
}
