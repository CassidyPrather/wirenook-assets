using UnityEngine;

namespace Wirenook.Assets
{
    /// <summary>
    /// On an avatar's root: which look a spectre of this avatar has. A
    /// spectre is what the wearer is drawn as for the few who may see them
    /// while most people cannot: for themself while they are invisible, and
    /// for the people backstage with them.
    ///
    /// The looks are the avatar's toon shader's (Wirenook/lilToon, its
    /// <c>_WirenookSpectralLook</c>): 0 the hologram, which is what an
    /// avatar without this mark gets; 1 the utilitarian one; 2 the mist.
    /// The build gives the number to every animation that draws a spectre
    /// and names no look of its own. Android and iOS have none of them:
    /// a spectre there is one material, whatever this says.
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("Wirenook/Wirenook Spectral Look")]
    public sealed class WirenookSpectralLook : MonoBehaviour, IWirenookEditorOnly
    {
        [Tooltip("0 the hologram (bands of light), 1 the utilitarian one (dots of stage black with level marks), 2 the mist (drifting cloud and motes).")]
        public int look;
    }
}
