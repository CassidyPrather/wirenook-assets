using UnityEngine;

namespace Wirenook.Assets
{
    /// <summary>
    /// Marks one skinned mesh that the build may merge into the avatar's own
    /// mesh, as <see cref="WirenookFeature.joinAvatarMesh"/> does for every
    /// skinned mesh of a feature: for a feature whose other meshes are left
    /// standing in the world and must not be merged.
    ///
    /// Merged, the mesh is drawn whenever the avatar's body is, and not
    /// otherwise. That suits something the wearer alone sees, about their
    /// own hands and where they are pointing (a placer's mark and button):
    /// the wearer sees it whenever they see their own hands.
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("Wirenook/Wirenook Join Avatar Mesh")]
    public sealed class WirenookJoinAvatarMesh : MonoBehaviour, IWirenookEditorOnly
    {
    }
}
