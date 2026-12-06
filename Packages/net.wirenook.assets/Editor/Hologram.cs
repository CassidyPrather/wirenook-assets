using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Wirenook.Assets.Editor
{
    /// <summary>
    /// Holograms: one thing of a mesh that holds many, drawn as a spectre
    /// while the rest are drawn as they are. For something that only the
    /// person putting it down can see yet.
    ///
    /// The mesh says which thing each vertex belongs to (<see cref="Tag"/>),
    /// and the material is told which thing to draw so by animating
    /// <see cref="Property"/> to that thing's number. Only the avatar's toon
    /// shader (Wirenook/lilToon) draws it; on a shader without it, which is
    /// every shader Android and iOS allow, the thing is drawn as it is.
    /// A renderer that holds one thing alone needs no tags: animate
    /// <see cref="Spectral"/> instead.
    /// </summary>
    public static class Hologram
    {
        /// <summary>The material property: the number of the thing to draw as a spectre, 0 for none.</summary>
        public const string Property = "_WirenookHologram";

        /// <summary>The material property that draws the whole surface as a spectre.</summary>
        public const string Spectral = "_WirenookSpectral";

        /// <summary>The UV set a vertex's thing is kept in, as (-thing, <see cref="Marker"/>).</summary>
        public const int Channel = 1;

        public const float Marker = -2f;

        /// <summary>
        /// Tags every vertex of <paramref name="renderer"/>'s mesh with the
        /// thing it belongs to: the first bone, from the one that moves the
        /// vertex up through its parents, that <paramref name="thingOf"/>
        /// gives a number above 0. Other vertices are left with the UV set
        /// they had, or none.
        ///
        /// A mesh this repository wrote (a .asset) is tagged where it is.
        /// A model's is copied to <paramref name="copyPath"/>, afresh from
        /// the model each time, and the renderer given the copy; the copy
        /// keeps its asset id from one build to the next.
        /// </summary>
        public static void Tag(SkinnedMeshRenderer renderer, Func<Transform, int> thingOf, string copyPath = null)
        {
            var mesh = renderer.sharedMesh;
            if (copyPath != null)
            {
                // Copied afresh each time from the model's own mesh, so a re-exported model is taken up.
                var source = PrefabUtility.GetCorrespondingObjectFromSource(renderer);
                var original = source != null ? source.sharedMesh : mesh;
                if (original == null || AssetDatabase.GetAssetPath(original) == copyPath)
                    throw new InvalidOperationException(renderer.name + " has no mesh of a model's to copy to " + copyPath + ".");
                var copy = AssetDatabase.LoadAssetAtPath<Mesh>(copyPath);
                if (copy == null)
                {
                    AssetFolders.Ensure(System.IO.Path.GetDirectoryName(copyPath));
                    copy = UnityEngine.Object.Instantiate(original);
                    AssetDatabase.CreateAsset(copy, copyPath);
                }
                else
                {
                    EditorUtility.CopySerialized(original, copy);
                }

                // An asset's main object goes by its file's name.
                copy.name = System.IO.Path.GetFileNameWithoutExtension(copyPath);
                mesh = copy;
                renderer.sharedMesh = copy;
                EditorUtility.SetDirty(renderer);
            }
            else
            {
                var path = AssetDatabase.GetAssetPath(mesh);
                if (mesh == null || !path.EndsWith(".asset", StringComparison.OrdinalIgnoreCase) || AssetDatabase.LoadMainAssetAtPath(path) != mesh)
                    throw new InvalidOperationException(renderer.name + "'s mesh is not one this repository wrote; give a path for a tagged copy.");
            }

            var bones = renderer.bones;
            var things = new int[bones.Length];
            for (var bone = 0; bone < bones.Length; bone++)
            {
                for (var at = bones[bone]; at != null; at = at.parent)
                {
                    var thing = thingOf(at);
                    if (thing <= 0) continue;
                    things[bone] = thing;
                    break;
                }
            }

            var weights = mesh.boneWeights;
            var uvs = new List<Vector2>();
            mesh.GetUVs(Channel, uvs);
            if (uvs.Count != mesh.vertexCount)
            {
                uvs.Clear();
                for (var vertex = 0; vertex < mesh.vertexCount; vertex++) uvs.Add(Vector2.zero);
            }

            for (var vertex = 0; vertex < weights.Length; vertex++)
            {
                // The bone that moves it most: the things here are rigid, one bone to a vertex.
                var weight = weights[vertex];
                var bone = weight.boneIndex0;
                var most = weight.weight0;
                if (weight.weight1 > most) (bone, most) = (weight.boneIndex1, weight.weight1);
                if (weight.weight2 > most) (bone, most) = (weight.boneIndex2, weight.weight2);
                if (weight.weight3 > most) bone = weight.boneIndex3;
                if (bone >= 0 && bone < things.Length && things[bone] > 0) uvs[vertex] = new Vector2(-things[bone], Marker);
            }

            mesh.SetUVs(Channel, uvs);
            EditorUtility.SetDirty(mesh);
            AssetDatabase.SaveAssetIfDirty(mesh);
        }
    }
}
