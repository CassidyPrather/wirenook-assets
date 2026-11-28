using System.Collections.Generic;
using UnityEngine;

namespace Wirenook.Assets
{
    /// <summary>
    /// On an avatar's root: the avatar's own material, and where on its
    /// texture each of some wirenook palette swatches is painted. A prop
    /// drawn in the palette (<see cref="WirenookPaletteDrawn"/>) is then
    /// drawn from the avatar's texture instead, in the avatar's material,
    /// and costs no material slot of its own once it is joined to the
    /// avatar's mesh. A prop that asks for a swatch the avatar does not
    /// have keeps its own material.
    ///
    /// Stripped from the upload.
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("Wirenook/Wirenook Swatches")]
    public sealed class WirenookSwatches : MonoBehaviour, IWirenookEditorOnly
    {
        [Tooltip("The material props are to be drawn in.")]
        public Material material;

        [Tooltip("Palette swatch names, as in the wirenook palette.")]
        public List<string> names = new List<string>();

        [Tooltip("Where each of those swatches is on the material's main texture, in the same order.")]
        public List<Vector2> uvs = new List<Vector2>();
    }
}
