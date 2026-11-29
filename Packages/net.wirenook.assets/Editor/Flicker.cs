using UnityEngine;

namespace Wirenook.Assets.Editor
{
    /// <summary>
    /// A flame that is never still, by the scale of the bone it hangs from:
    /// it leaps up and sinks back, a little thinner as it leaps, at no rate
    /// the eye can follow. Transform curves only, so it works on every
    /// platform and with any shader, and costs neither a material slot nor
    /// a renderer. The bone's rotation is left alone, so a flame that is
    /// held upright by a constraint stays upright.
    /// </summary>
    public static class Flicker
    {
        /// <summary>How long a flicker runs before it repeats.</summary>
        public const float Seconds = 1.5f;

        /// <summary>
        /// Adds looping scale curves for the bone at <paramref name="path"/>
        /// to <paramref name="clip"/> and makes the clip loop.
        /// </summary>
        /// <param name="size">The flame's size at rest; it flickers about this.</param>
        /// <param name="leap">How far it stretches up and sinks, as a share of its height.</param>
        /// <param name="seed">Two flames with different seeds flicker out of step.</param>
        /// <param name="up">Which way the flame stands in the bone's own axes; the nearest axis is the one it leaps along. Y when left out.</param>
        public static ClipBuilder Add(ClipBuilder clip, string path, float size = 1f, float leap = 0.18f, int seed = 0, Vector3? up = null)
        {
            var along = 1;
            if (up.HasValue)
            {
                var u = up.Value;
                along = Mathf.Abs(u.x) >= Mathf.Abs(u.y) && Mathf.Abs(u.x) >= Mathf.Abs(u.z) ? 0 : Mathf.Abs(u.y) >= Mathf.Abs(u.z) ? 1 : 2;
            }

            var tall = new AnimationCurve();
            var wide = new AnimationCurve();
            var random = new System.Random(7919 + seed);
            var time = 0f;
            var first = 0f;
            while (time < Seconds - 0.05f)
            {
                // Between a fifteenth and an eighth of a second apart, high and low by turns.
                var high = tall.length % 2 == 0;
                var reach = (float)random.NextDouble();
                var height = high ? 1f + leap * (0.4f + 0.6f * reach) : 1f - leap * (0.2f + 0.6f * reach);
                if (tall.length == 0) first = height;
                tall.AddKey(time, size * height);
                // Thinner as it reaches, fuller as it sinks: it keeps about its volume.
                wide.AddKey(time, size / Mathf.Sqrt(height));
                time += 0.065f + 0.06f * (float)random.NextDouble();
            }

            // Back where it started, so the loop has no seam.
            tall.AddKey(Seconds, size * first);
            wide.AddKey(Seconds, size / Mathf.Sqrt(first));
            for (var key = 0; key < tall.length; key++)
            {
                tall.SmoothTangents(key, 0f);
                wide.SmoothTangents(key, 0f);
            }

            for (var axis = 0; axis < 3; axis++)
                clip.Curve(path, typeof(Transform), "m_LocalScale." + "xyz"[axis], axis == along ? tall : wide);
            return clip.Loop();
        }
    }
}
