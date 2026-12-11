using System;
using System.Linq;
using nadena.dev.ndmf.animator;
using UnityEngine;

namespace Wirenook.Assets.Editor
{
    /// <summary>
    /// The looks a spectre has. A spectre is the wearer's figure drawn for
    /// the few who may see it while most people cannot (their own view of
    /// themself while invisible, the people backstage with them): the
    /// avatar's toon shader draws it, by <see cref="Hologram.Spectral"/>,
    /// and <see cref="Property"/> says in which look.
    ///
    /// Who chooses:
    ///
    /// <list type="bullet">
    /// <item>An animation that draws a spectre animates <see cref="Property"/>
    /// beside <see cref="Hologram.Spectral"/>, through the same stand-in
    /// (<see cref="FeaturePrefab.AvatarMaterials"/>). A feature with a look
    /// of its own names it there (a vanishing in a puff of smoke is the
    /// mist, whatever the avatar).</item>
    /// <item>One that names none animates it at <see cref="Default"/>, and
    /// the build puts the avatar's own look there instead: the number on a
    /// <see cref="WirenookSpectralLook"/> on the avatar's root
    /// (<see cref="Choose"/>). An avatar without one keeps the hologram.</item>
    /// </list>
    ///
    /// Android and iOS draw with VRChat's shaders, which have no such
    /// property: a spectre there is one swapped material
    /// (<see cref="WirenookAvatarRenderers.spectre"/>) in every look.
    /// </summary>
    public static class SpectralLook
    {
        /// <summary>The material property of Wirenook/lilToon: a whole number, one of the looks below.</summary>
        public const string Property = "_WirenookSpectralLook";

        /// <summary>Light of the signature colour in climbing bands. What a hologram of one thing is always drawn in.</summary>
        public const int Hologram = 0;

        /// <summary>Dots of stage black, denser where the figure turns away, signature-coloured at its outline, with a thin level mark every 20 cm; still.</summary>
        public const int Utility = 1;

        /// <summary>A dust of pale drifting cloud that thins away at the edges, with golden motes rising through it.</summary>
        public const int Mist = 2;

        /// <summary>What an animation asks for to be given the avatar's own look.</summary>
        public const int Default = Hologram;

        /// <summary>The looks by name, as a spec names them; the place in the list is the number.</summary>
        public static readonly string[] Names = { "hologram", "utility", "mist" };

        /// <summary>The number of the look a spec calls <paramref name="name"/>.</summary>
        public static int Named(string name)
        {
            var look = Array.IndexOf(Names, name);
            if (look < 0) throw new ArgumentException("\"" + name + "\" is not a look a spectre has; there are " + string.Join(", ", Names) + ".");
            return look;
        }

        private const string Curve = "material." + Property;

        /// <summary>
        /// The build step: where the avatar's root names a look
        /// (<see cref="WirenookSpectralLook"/>), every animation that asks
        /// for <see cref="Default"/> is given that one. An animation that
        /// names another look keeps it. Before the stand-ins are spread, so
        /// the curve is still one curve.
        /// </summary>
        public static void Choose(GameObject avatar, AnimatorServicesContext animators)
        {
            var mark = avatar.GetComponent<WirenookSpectralLook>();
            if (mark == null || mark.look == Default) return;
            if (mark.look < 0 || mark.look >= Names.Length)
                throw new InvalidOperationException(avatar.name + " asks for spectral look " + mark.look + "; there are " + Names.Length + ".");

            var clips = animators.ControllerContext.GetAllControllers()
                .SelectMany(controller => controller.AllReachableNodes()).OfType<VirtualClip>().Distinct();
            foreach (var clip in clips)
            {
                foreach (var binding in clip.GetFloatCurveBindings().Where(binding => binding.propertyName == Curve).ToList())
                {
                    var curve = clip.GetFloatCurve(binding);
                    if (curve == null || curve.length == 0) continue;
                    if (curve.keys.Any(key => Mathf.RoundToInt(key.value) != Default)) continue;
                    var seconds = Mathf.Max(curve[curve.length - 1].time, 1f / 60f);
                    clip.SetFloatCurve(binding, AnimationCurve.Constant(0f, seconds, mark.look));
                }
            }
        }
    }
}
