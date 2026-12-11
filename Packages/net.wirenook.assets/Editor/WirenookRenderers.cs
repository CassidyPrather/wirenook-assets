using System;
using System.Collections.Generic;
using System.Linq;
using nadena.dev.modular_avatar.core;
using nadena.dev.ndmf.animator;
using UnityEditor;
using UnityEngine;
using VRC.Dynamics;

namespace Wirenook.Assets.Editor
{
    /// <summary>
    /// The build steps behind three marks: <see cref="WirenookAvatarRenderers"/>
    /// (a feature animates one stand-in, and every renderer on the avatar
    /// follows), <see cref="WirenookFreeHead"/> (a rig whose humanoid head
    /// bone may be moved) and <see cref="WirenookBoneTarget"/> (a constraint
    /// that moves one of the avatar's bones).
    /// </summary>
    public static class WirenookRenderers
    {
        /// <summary>The property a renderer's first material slot is animated by; the others differ in the number.</summary>
        public const string FirstSlot = "m_Materials.Array.data[0]";

        private static string Slot(int index) => "m_Materials.Array.data[" + index + "]";

        /// <summary>
        /// On a rig marked <see cref="WirenookFreeHead"/>, sends everything
        /// that features attach to the head to the bone that carries the
        /// head people see. Before Modular Avatar moves anything.
        /// </summary>
        public static void HeadProps(GameObject avatar)
        {
            var free = avatar.GetComponent<WirenookFreeHead>();
            if (free == null || free.visual == null) return;

            foreach (var proxy in avatar.GetComponentsInChildren<ModularAvatarBoneProxy>(true))
            {
                if (proxy.boneReference != HumanBodyBones.Head || !string.IsNullOrEmpty(proxy.subPath)) continue;
                proxy.target = free.visual;
                // The proxy remembers the bone it last resolved to.
                proxy.ResolveReferences();
            }
        }

        /// <summary>
        /// Points every constraint marked <see cref="WirenookBoneTarget"/>
        /// at its bone. One that would move the head of a rig not built for
        /// it is removed, object and all.
        /// </summary>
        public static void AimAtBones(GameObject avatar)
        {
            var animator = avatar.GetComponent<Animator>();
            var freeHead = avatar.GetComponent<WirenookFreeHead>() != null;

            foreach (var mark in avatar.GetComponentsInChildren<WirenookBoneTarget>(true))
            {
                if (mark == null) continue;
                var bone = animator != null && animator.isHuman ? animator.GetBoneTransform(mark.bone) : null;
                var constraints = mark.GetComponents<VRCConstraintBase>();
                var refused = mark.bone == HumanBodyBones.Head && !freeHead;
                if (bone == null || refused || constraints.Length == 0)
                {
                    Debug.LogWarning("[wirenook] " + mark.name + " moves the avatar's " + mark.bone + " bone, which " +
                                     (refused ? "this rig does not allow: its head bone carries the head (no WirenookFreeHead on the avatar's root)"
                                         : bone == null ? "this avatar does not have" : "needs a VRChat constraint beside the mark") +
                                     ". Left out of the build.");
                    UnityEngine.Object.DestroyImmediate(mark.gameObject);
                    continue;
                }

                foreach (var constraint in constraints) constraint.TargetTransform = bone;
            }
        }

        /// <summary>
        /// Gives every renderer under an object marked
        /// <see cref="WirenookApart"/> with
        /// <see cref="WirenookApart.withChildren"/> a mark of its own.
        /// Before Modular Avatar moves anything: from here on a renderer
        /// that stands apart says so itself, wherever the build puts it.
        /// </summary>
        public static void MarkApart(GameObject avatar)
        {
            foreach (var mark in avatar.GetComponentsInChildren<WirenookApart>(true).Where(mark => mark.withChildren).ToList())
            foreach (var renderer in mark.GetComponentsInChildren<Renderer>(true))
                if (renderer.GetComponent<WirenookApart>() == null)
                    renderer.gameObject.AddComponent<WirenookApart>();
        }

        /// <summary>Whether a renderer of a prefab stands apart: by its own mark, or by one above it that takes in what is below.</summary>
        public static bool StandsApart(Renderer renderer)
        {
            if (renderer == null) return false;
            if (renderer.GetComponent<WirenookApart>() != null) return true;
            for (var at = renderer.transform.parent; at != null; at = at.parent)
            {
                var mark = at.GetComponent<WirenookApart>();
                if (mark != null && mark.withChildren) return true;
            }

            return false;
        }

        /// <summary>
        /// The material properties that draw the wearer's figure as a
        /// spectre. An animation gives them to the whole avatar through a
        /// <see cref="WirenookAvatarMaterials"/> stand-in, and they are the
        /// ones that stop at a renderer that stands apart
        /// (<see cref="WirenookApart"/>): what is left standing in the world
        /// is no more a spectre because its owner is one than it is hidden
        /// because they are.
        /// </summary>
        public static readonly string[] OfTheFigure = { Hologram.Spectral, SpectralLook.Property };

        /// <summary>
        /// Moves what a feature has animated on a
        /// <see cref="WirenookAvatarRenderers"/> stand-in onto every
        /// renderer of the avatar: whether it is enabled, its materials
        /// (every slot), and material properties. Each renderer is given the
        /// same curves, which also keeps them alike for an optimiser that
        /// merges meshes.
        ///
        /// A stand-in whose material swaps are for mobile
        /// (<see cref="WirenookAvatarRenderers.swapsAreForMobile"/>) loses
        /// them in a PC build, and the material properties animated beside
        /// them, which are there to steer the material swapped in. On Android and iOS a material that is
        /// swapped in has to have one of VRChat's mobile shaders, or the
        /// build stops: VRChat would refuse the avatar, or draw it with
        /// nothing.
        /// </summary>
        public static void Spread(GameObject avatar, AnimatorServicesContext animators)
        {
            // The marks are taken off before the build is done; a check that
            // runs afterwards asks here which renderers carried one.
            StandingApart[avatar.GetInstanceID()] = avatar.GetComponentsInChildren<WirenookApart>(true)
                .Select(mark => mark.GetComponent<Renderer>())
                .Where(renderer => renderer != null)
                .ToList();

            var standIns = avatar.GetComponentsInChildren<WirenookAvatarRenderers>(true);
            if (standIns.Length == 0) return;

            // Not the ones that stand apart from the figure: those are their feature's to show and hide.
            var renderers = avatar.GetComponentsInChildren<Renderer>(true)
                .Where(renderer => renderer.GetComponent<WirenookApart>() == null)
                .Select(renderer => (renderer, path: animators.ObjectPathRemapper.GetVirtualPathForObject(renderer.gameObject)))
                .ToList();

            if (standIns.Any(standIn => standIn.restHidden))
            {
                foreach (var (renderer, _) in renderers) renderer.enabled = false;
                RestingHidden.Add(avatar.GetInstanceID());
            }

            // For after the optimiser, by when the stand-ins are gone.
            Spectres.Remove(avatar.GetInstanceID());
            var spectre = standIns.Select(standIn => standIn.spectre).FirstOrDefault(material => material != null);
            if (spectre != null) Spectres[avatar.GetInstanceID()] = spectre;

            foreach (var standIn in standIns)
            {
                var path = animators.ObjectPathRemapper.GetVirtualPathForObject(standIn.gameObject);
                foreach (var clip in animators.AnimationIndex.GetClipsForObjectPath(path).ToList())
                {
                    foreach (var binding in clip.GetFloatCurveBindings().ToList())
                    {
                        if (binding.path != path || binding.type != typeof(SkinnedMeshRenderer)) continue;
                        var curve = clip.GetFloatCurve(binding);
                        clip.SetFloatCurve(binding, null);
                        // What steers a material that only mobile builds swap in is theirs alone too.
                        if (standIn.swapsAreForMobile && !WirenookPlatform.IsMobile &&
                            binding.propertyName.StartsWith("material.", StringComparison.Ordinal)) continue;
                        foreach (var (renderer, rendererPath) in renderers)
                            clip.SetFloatCurve(rendererPath, renderer.GetType(), binding.propertyName, curve);
                    }

                    foreach (var binding in clip.GetObjectCurveBindings().ToList())
                    {
                        if (binding.path != path || binding.type != typeof(SkinnedMeshRenderer) || binding.propertyName != FirstSlot) continue;
                        var keys = clip.GetObjectCurve(binding);
                        clip.SetObjectCurve(binding, null);
                        if (keys == null) continue;
                        if (WirenookPlatform.IsMobile) Allowed(keys, standIn);
                        else if (standIn.swapsAreForMobile) continue;

                        foreach (var (renderer, rendererPath) in renderers)
                            for (var slot = 0; slot < renderer.sharedMaterials.Length; slot++)
                                clip.SetObjectCurve(rendererPath, renderer.GetType(), Slot(slot), keys);
                    }
                }
            }
        }

        /// <summary>Where the material that draws nothing is kept.</summary>
        public const string NothingMaterialPath = "Packages/net.wirenook.assets/Generated/nothing.mat";

        /// <summary>Where its texture is kept: four texels of no colour at all.</summary>
        public const string NothingTexturePath = "Packages/net.wirenook.assets/Generated/nothing.asset";

        /// <summary>
        /// The shader of that material. VRChat's additive particle shader
        /// adds its texture to what is behind it, and the texture is black:
        /// nothing changes on the screen, no depth is written and no shadow
        /// cast. Android and iOS allow it.
        /// </summary>
        public const string NothingShader = "VRChat/Mobile/Particles/Additive";

        /// <summary>
        /// The material a renderer is given so as to draw nothing while it
        /// stays switched on (see <see cref="StayOn"/>).
        /// </summary>
        public static Material Nothing()
        {
            var shader = Shader.Find(NothingShader);
            if (shader == null) throw new InvalidOperationException("The VRChat SDK's shader " + NothingShader + " is missing.");

            var texture = AssetFolders.LoadOrCreate(NothingTexturePath, () =>
            {
                var made = new Texture2D(2, 2, TextureFormat.RGBA32, false) { name = "nothing" };
                made.SetPixels(new[] { Color.clear, Color.clear, Color.clear, Color.clear });
                made.Apply(false, false);
                return made;
            });
            var material = AssetFolders.LoadOrCreate(NothingMaterialPath, () => new Material(shader) { name = "nothing" });
            if (material.shader != shader || material.mainTexture != texture)
            {
                material.shader = shader;
                material.mainTexture = texture;
                EditorUtility.SetDirty(material);
            }

            return material;
        }

        /// <summary>
        /// After the optimiser: makes whatever hides the wearer's figure do
        /// it without switching a renderer off.
        ///
        /// VRChat does not run the animator of somebody else's avatar while
        /// none of its renderers is in view, and a renderer that is switched
        /// off is never in view. An animator that switches off every
        /// renderer it has therefore stops, and cannot switch them on
        /// again: the avatar stays undrawn on that client whatever its
        /// wearer does. So nothing of the figure is switched off, ever. A
        /// renderer that is not to be drawn keeps its place and its bounds
        /// and is given, in every slot, a material that draws nothing
        /// (<see cref="Nothing"/>).
        ///
        /// The clips that hide are the ones that write
        /// <see cref="WirenookSignals.Drawn"/>, and its value there says how
        /// the figure is drawn in that clip: 0 not at all, 1 as it is, 2 as
        /// a spectre, 3 as an apparition. Up to here they switch the
        /// stand-in's renderers on and off (<see cref="Spread"/>), so that
        /// the optimiser, which merges only meshes that are animated alike
        /// and will not merge any whose materials are animated, has merged
        /// what it would. Here each such switch becomes materials, slot by
        /// slot: nothing, or the renderer's own. On Android and iOS a
        /// spectre is a material too, the one a stand-in named
        /// (<see cref="WirenookAvatarRenderers.spectre"/>); on PC the
        /// avatar's own shader draws spectres and apparitions, by a
        /// property those clips animate.
        ///
        /// An avatar that rests undrawn (<see cref="WirenookAvatarRenderers.restHidden"/>)
        /// rests switched on, with nothing in every slot.
        /// </summary>
        public static void StayOn(GameObject avatar, AnimatorServicesContext animators)
        {
            bool Raises(VirtualClip clip, string parameter) => clip.GetFloatCurve("", typeof(Animator), parameter) != null;

            var hides = animators.AnimationIndex.GetClipsForObjectPath("")
                .Where(clip => Raises(clip, WirenookSignals.Drawn))
                .Distinct()
                .ToList();
            var restsHidden = RestingHidden.Contains(avatar.GetInstanceID());
            RestMaterials.Remove(avatar.GetInstanceID());

            // A trick that makes its wearer vanish only says that it has (WirenookSignals.Vanished):
            // the figure is hidden by whatever draws it, which has to be listening. Once nothing was,
            // and the trick played its smoke for months round a wearer who stood there in plain sight.
            var vanishes = animators.AnimationIndex.GetClipsForObjectPath("").Any(clip => Raises(clip, WirenookSignals.Vanished));
            if (vanishes && !animators.ControllerContext.GetAllControllers()
                    .SelectMany(controller => controller.AllReachableNodes()).OfType<VirtualTransitionBase>()
                    .Any(transition => transition.Conditions.Any(condition => condition.parameter == WirenookSignals.Vanished)))
                throw new InvalidOperationException(avatar.name + " has a trick that makes its wearer vanish (" + WirenookSignals.Vanished +
                    ") and nothing that hides the figure when it says so. Add the invisible switch, Wirenook Unseen of " +
                    "net.wirenook.adventure-tools: it draws the figure, and hides it for the trick.");

            if (hides.Count == 0) return;

            bool Switches(EditorCurveBinding binding, string path) =>
                binding.path == path &&
                (binding.propertyName == "m_Enabled" && typeof(Renderer).IsAssignableFrom(binding.type) ||
                 binding.propertyName == "m_IsActive" && binding.type == typeof(GameObject));
            bool Slotted(EditorCurveBinding binding, string path) =>
                binding.path == path && typeof(Renderer).IsAssignableFrom(binding.type) &&
                binding.propertyName.StartsWith("m_Materials.Array.data[", StringComparison.Ordinal);

            var nothing = Nothing();
            Material spectre = null;
            if (WirenookPlatform.IsMobile && Spectres.TryGetValue(avatar.GetInstanceID(), out spectre) &&
                !spectre.shader.name.StartsWith("VRChat/Mobile/", StringComparison.Ordinal))
                throw new InvalidOperationException("The spectre's material " + spectre.name + " (" + spectre.shader.name + ") is one Android and iOS builds may not use.");
            var rest = new List<(Renderer renderer, Material[] materials)>();
            foreach (var renderer in avatar.GetComponentsInChildren<Renderer>(true))
            {
                var path = animators.ObjectPathRemapper.GetVirtualPathForObject(renderer.gameObject);
                if (!hides.Any(clip => clip.GetFloatCurveBindings().Any(binding => Switches(binding, path)))) continue;

                var own = renderer.sharedMaterials;
                var byObject = hides.Any(clip => clip.GetFloatCurveBindings().Any(binding => Switches(binding, path) && binding.type == typeof(GameObject)));

                foreach (var clip in hides)
                {
                    var drawn = Mathf.RoundToInt(clip.GetFloatCurve("", typeof(Animator), WirenookSignals.Drawn).Evaluate(0f));
                    var seconds = 0f;
                    foreach (var binding in clip.GetFloatCurveBindings().Where(binding => Switches(binding, path)).ToList())
                    {
                        var curve = clip.GetFloatCurve(binding);
                        if (curve != null && curve.length > 0) seconds = Mathf.Max(seconds, curve[curve.length - 1].time);
                        clip.SetFloatCurve(binding, null);
                    }

                    // One layer alone says what a slot holds: a swap these clips already made gives way.
                    foreach (var binding in clip.GetObjectCurveBindings().Where(binding => Slotted(binding, path)).ToList())
                        clip.SetObjectCurve(binding, null);

                    for (var slot = 0; slot < own.Length; slot++)
                    {
                        if (own[slot] == null) continue;
                        var material = drawn == 0 ? nothing : drawn == 2 && spectre != null ? spectre : own[slot];
                        clip.SetObjectCurve(path, renderer.GetType(), Slot(slot), new[]
                        {
                            new ObjectReferenceKeyframe { time = 0f, value = material },
                            new ObjectReferenceKeyframe { time = Mathf.Max(seconds, 1f / 60f), value = material },
                        });
                    }
                }

                // An avatar that rests undrawn was left switched off for the
                // optimiser to see (Spread); it rests switched on, with nothing
                // to draw. What a feature keeps switched off for reasons of its
                // own stays so.
                if (!restsHidden) continue;
                renderer.enabled = true;
                if (byObject && !renderer.gameObject.activeSelf) renderer.gameObject.SetActive(true);
                rest.Add((renderer, own));
                renderer.sharedMaterials = own.Select(material => material == null ? null : nothing).ToArray();
            }

            if (restsHidden) RestMaterials[avatar.GetInstanceID()] = rest;
        }

        private static readonly Dictionary<int, Material> Spectres = new Dictionary<int, Material>();

        private static readonly Dictionary<int, List<(Renderer renderer, Material[] materials)>> RestMaterials =
            new Dictionary<int, List<(Renderer renderer, Material[] materials)>>();

        private static readonly HashSet<int> RestingHidden = new HashSet<int>();
        private static readonly Dictionary<int, List<Renderer>> StandingApart = new Dictionary<int, List<Renderer>>();

        /// <summary>
        /// The renderers the last build of this avatar found marked
        /// <see cref="WirenookApart"/>: not part of the wearer's figure, and
        /// so left alone by whatever hides or redraws the whole avatar.
        /// </summary>
        public static IReadOnlyList<Renderer> Apart(GameObject avatar)
        {
            return StandingApart.TryGetValue(avatar.GetInstanceID(), out var apart)
                ? apart.Where(renderer => renderer != null).ToList()
                : new List<Renderer>();
        }

        /// <summary>
        /// Draws again an avatar that its last build left undrawn at rest
        /// (<see cref="WirenookAvatarRenderers.restHidden"/>), for a picture
        /// of one that the upload leaves undrawn until its animator says who
        /// may see it. True when the avatar was one.
        ///
        /// By now an optimiser may have merged the renderers this build
        /// disabled into one of its own, and switched that off by its
        /// object instead. So everything of the figure is switched on: every
        /// renderer, and the object of every renderer that is switched off.
        /// A renderer of the figure that rests switched off for a reason of
        /// its own shows in such a picture too; one that stands apart
        /// (<see cref="WirenookApart"/>) is left as it rests.
        /// </summary>
        public static bool DrawAtRest(GameObject avatar)
        {
            if (!RestingHidden.Remove(avatar.GetInstanceID())) return false;
            if (RestMaterials.TryGetValue(avatar.GetInstanceID(), out var rest))
            {
                foreach (var (renderer, materials) in rest)
                    if (renderer != null) renderer.sharedMaterials = materials;
                RestMaterials.Remove(avatar.GetInstanceID());
            }

            // Not what stands apart from the figure: the build never switched
            // those off, and each rests as its own feature has it.
            var apart = Apart(avatar);
            foreach (var renderer in avatar.GetComponentsInChildren<Renderer>(true))
            {
                if (apart.Contains(renderer)) continue;
                renderer.enabled = true;
                if (!renderer.gameObject.activeSelf) renderer.gameObject.SetActive(true);
            }

            return true;
        }

        private static void Allowed(ObjectReferenceKeyframe[] keys, Component standIn)
        {
            foreach (var key in keys)
            {
                if (key.value is Material material && !material.shader.name.StartsWith("VRChat/Mobile/", StringComparison.Ordinal))
                    throw new InvalidOperationException(standIn.name + " swaps in the material " + material.name + " (" + material.shader.name +
                                                        "), which Android and iOS builds may not use.");
            }
        }
    }
}
