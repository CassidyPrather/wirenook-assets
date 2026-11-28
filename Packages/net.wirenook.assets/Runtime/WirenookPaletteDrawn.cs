using UnityEngine;

namespace Wirenook.Assets
{
    /// <summary>
    /// On a renderer whose mesh is coloured by the wirenook palette, on its
    /// main UV set: it may be drawn from the avatar's own texture instead,
    /// where the avatar says where the swatches are (<see cref="WirenookSwatches"/>).
    ///
    /// Stripped from the upload.
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("Wirenook/Wirenook Palette Drawn")]
    public sealed class WirenookPaletteDrawn : MonoBehaviour, IWirenookEditorOnly
    {
    }
}
