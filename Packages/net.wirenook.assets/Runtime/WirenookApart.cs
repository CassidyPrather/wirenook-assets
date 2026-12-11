using UnityEngine;

namespace Wirenook.Assets
{
    /// <summary>
    /// Marks a renderer that is not part of the wearer's figure: something
    /// set down in the world, or shown to an audience of its own. A feature
    /// that hides the whole avatar or redraws all of it
    /// (<see cref="WirenookAvatarRenderers"/>) leaves it alone, so a game
    /// master who has gone unseen still has their zone markers standing,
    /// and somebody who turns invisible leaves their campfire burning.
    ///
    /// What it draws is then the business of whoever marked it: nothing
    /// else on the avatar will hide it for them, or draw it as a spectre
    /// with them. Something the wearer carries for part of the time and
    /// leaves standing for the rest (a lantern) has to go with the figure
    /// by its own means while it is carried.
    ///
    /// On an object that holds no renderer itself, with
    /// <see cref="withChildren"/>, it marks every renderer below: for an
    /// anchor whose prop is built under it afterwards.
    ///
    /// Avatar-wide material properties (<see cref="WirenookAvatarMaterials"/>:
    /// the signature colour, say) still reach it; the ones that draw the
    /// figure as a spectre do not.
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("Wirenook/Wirenook Apart")]
    public sealed class WirenookApart : MonoBehaviour, IWirenookEditorOnly
    {
        [Tooltip("Every renderer under this object stands apart as well: for an anchor in the world whose prop is built below it.")]
        public bool withChildren;
    }
}
