using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Wirenook.Assets.Editor
{
    /// <summary>
    /// The build step behind <see cref="WirenookSwatches"/>: props drawn in
    /// the wirenook palette are moved onto the avatar's own texture and
    /// material, so that once they are joined to the avatar's mesh they
    /// share its material slot. That matters most on Android and iOS,
    /// where a single slot more can take an avatar down a rank.
    ///
    /// Each vertex's main UV is the centre of a palette swatch; it is moved
    /// to where the avatar has painted that swatch. A prop with a vertex on
    /// a swatch the avatar does not have is left as it was, and the build
    /// says so.
    /// </summary>
    public static class PaletteProps
    {
        public static void Apply(GameObject avatar)
        {
            var map = avatar.GetComponent<WirenookSwatches>();
            if (map == null || map.material == null) return;
            var wanted = new Dictionary<string, Vector2>();
            for (var index = 0; index < Mathf.Min(map.names.Count, map.uvs.Count); index++) wanted[map.names[index]] = map.uvs[index];

            foreach (var marker in avatar.GetComponentsInChildren<WirenookPaletteDrawn>(true))
            {
                var renderer = marker.GetComponent<Renderer>();
                var skinned = renderer as SkinnedMeshRenderer;
                var filter = marker.GetComponent<MeshFilter>();
                var mesh = skinned != null ? skinned.sharedMesh : filter != null ? filter.sharedMesh : null;
                if (renderer == null || mesh == null) continue;

                var uvs = mesh.uv;
                var moved = new Vector2[uvs.Length];
                var missing = new HashSet<string>();
                for (var vertex = 0; vertex < uvs.Length; vertex++)
                {
                    var swatch = WirenookPalette.Nearest(uvs[vertex]);
                    if (wanted.TryGetValue(swatch, out var uv)) moved[vertex] = uv;
                    else missing.Add(swatch);
                }

                if (missing.Count > 0)
                {
                    Debug.LogWarning("[wirenook] " + marker.name + " is drawn in " + string.Join(", ", missing.OrderBy(name => name)) +
                                     ", which " + avatar.name + "'s texture does not have; it keeps a material of its own.");
                    continue;
                }

                var copy = Object.Instantiate(mesh);
                copy.name = mesh.name + " (on " + map.material.name + ")";
                copy.uv = moved;
                if (skinned != null) skinned.sharedMesh = copy;
                else filter.sharedMesh = copy;
                renderer.sharedMaterials = Enumerable.Repeat(map.material, Mathf.Max(1, mesh.subMeshCount)).ToArray();
            }
        }
    }
}
