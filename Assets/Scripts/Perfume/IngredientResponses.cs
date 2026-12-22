using System.Collections.Generic;
using UnityEngine;

namespace Perfume
{
    /// <summary>
    /// The ingredient responses running in the world this visit (base notes step 3). Each starts once, at the first
    /// pick-up of its ingredient, blends in over its own time and then holds; it is laid over whatever tone shows,
    /// and several stack (their tints and factors multiply). A response bound to one tone (the naseberry, 2026-12-21:
    /// <see cref="IngredientResponse.onlyInLayer"/>) shows only while that tone shows: it fades out over its
    /// fadeOutSeconds when the tone is left and blends in again on return (its sound is not repeated: that is
    /// <see cref="Begin"/>'s, once per visit). Plain C#, so the rules can be tested without a scene.
    /// </summary>
    public sealed class IngredientResponses
    {
        sealed class Entry
        {
            public IngredientResponse Data;
            public float Weight;
            public float Owed;
            public bool Ended;
            public bool Leaving;
        }

        readonly List<Entry> m_Entries = new List<Entry>();

        public int Count => m_Entries.Count;

        public bool Has(string ingredient) => Find(ingredient) != null;

        /// <summary>True once a response that ends when its tone is left has been left (it stays off).</summary>
        public bool Ended(string ingredient) => Find(ingredient)?.Ended ?? false;

        /// <summary>0 before the response starts, 1 once it has fully blended in.</summary>
        public float Weight(string ingredient) => Find(ingredient)?.Weight ?? 0f;

        Entry Find(string ingredient)
        {
            foreach (var e in m_Entries)
            {
                if (e.Data.name == ingredient)
                    return e;
            }

            return null;
        }

        /// <summary>Starts <paramref name="response"/>. Returns false if it already runs: a second pick-up starts nothing.</summary>
        public bool Begin(IngredientResponse response)
        {
            if (response == null || Has(response.name))
                return false;
            m_Entries.Add(new Entry { Data = response });
            return true;
        }

        /// <summary>True when <paramref name="response"/> may show while <paramref name="layer"/> shows (0 top, 1 heart, 2 base).</summary>
        public static bool ShowsIn(IngredientResponse response, int layer) =>
            response != null && (response.onlyInLayer < 0 || response.onlyInLayer == layer);

        /// <summary>
        /// Moves every blend on by <paramref name="deltaTime"/>, towards 1 while its tone shows (or for every tone) and towards
        /// 0 otherwise. True while any blend still moved this step.
        /// </summary>
        public bool Step(float deltaTime, int layer = -1)
        {
            var moved = false;
            foreach (var e in m_Entries)
            {
                var shows = layer < 0 || ShowsIn(e.Data, layer);
                // One that ends when its tone is left (the magnolia) does not come back.
                if (!shows && e.Data.endsWhenToneLeft && e.Weight > 0f)
                    e.Ended = true;
                var target = shows && !e.Ended ? 1f : 0f;
                e.Leaving = target <= 0f;
                if (Mathf.Approximately(e.Weight, target))
                {
                    e.Weight = target;
                    continue;
                }

                var seconds = target > e.Weight ? e.Data.blendSeconds : e.Data.fadeOutSeconds;
                e.Weight = Mathf.MoveTowards(e.Weight, target, deltaTime / Mathf.Max(0.05f, seconds));
                moved = true;
            }

            return moved;
        }

        static Color Tint(Color tint, float weight)
        {
            var t = Color.Lerp(Color.white, tint, weight);
            t.a = 1f;
            return t;
        }

        /// <summary>Lays every running response over a tone's sun, ambient light and fog.</summary>
        public void ApplyTo(ref Color sun, ref float intensity, ref Color ambient, ref Color fog, ref float fogStart, ref float fogEnd)
        {
            foreach (var e in m_Entries)
            {
                var r = e.Data;
                var w = Mathf.SmoothStep(0f, 1f, e.Weight);
                sun *= Tint(r.sunTint, w);
                intensity *= Mathf.Lerp(1f, r.sunIntensity, w);
                ambient *= Tint(r.ambientTint, w);
                fog *= Tint(r.fogTint, w);
                var distance = Mathf.Lerp(1f, r.fogDistance, w);
                fogStart *= distance;
                fogEnd *= distance;
            }
        }

        /// <summary>The tint every running response lays over the sky photo together (white when none runs).</summary>
        public Color SkyTint()
        {
            var tint = Color.white;
            foreach (var e in m_Entries)
                tint *= Tint(e.Data.skyTint, Mathf.SmoothStep(0f, 1f, e.Weight));
            return tint;
        }

        /// <summary>
        /// The plants coming back to life (naseberry, 2026-12-21): the radius round the standing spot, the colour and how
        /// far towards it, from the strongest running response that has one (amount 0 when none).
        /// </summary>
        public void Revive(out float radius, out Color tint, out float amount, out float saturation)
        {
            radius = 0f;
            tint = Color.white;
            amount = 0f;
            saturation = 1f;
            foreach (var e in m_Entries)
            {
                var r = e.Data;
                var a = r.reviveRadius > 0f ? r.reviveAmount * Mathf.SmoothStep(0f, 1f, e.Weight) : 0f;
                if (a <= amount)
                    continue;
                radius = r.reviveRadius;
                tint = r.reviveTint;
                amount = a;
                saturation = r.reviveSaturation;
            }
        }

        /// <summary>
        /// How many motes each response should emit this step (its rate, scaled by its blend), kept as fractions in between.
        /// None while it fades out: a mote started then would outlive the response.
        /// </summary>
        public int MotesToEmit(string ingredient, float deltaTime)
        {
            var e = Find(ingredient);
            if (e == null || e.Leaving || e.Data.particles == null || e.Data.particles.rate <= 0f)
                return 0;
            e.Owed += e.Data.particles.rate * Mathf.SmoothStep(0f, 1f, e.Weight) * deltaTime;
            var count = Mathf.FloorToInt(e.Owed);
            e.Owed -= count;
            return count;
        }

        /// <summary>The hint glow shows while the world shows the ingredient's tone and it has not been picked up in this visit.</summary>
        public static bool GlowOn(bool inWorld, int currentLayer, int ingredientLayer, bool pickedUp) =>
            inWorld && currentLayer == ingredientLayer && !pickedUp;

        /// <summary>0..1..0 over <paramref name="period"/> seconds, starting dark.</summary>
        public static float Pulse(float time, float period) => 0.5f - 0.5f * Mathf.Cos(time / Mathf.Max(0.1f, period) * 2f * Mathf.PI);

        /// <summary>The hint glow never goes fully dark while on (2026-12-21): it breathes between this share and full.</summary>
        public const float HintFloor = 0.25f;

        /// <summary>The hint glow's breath, <see cref="HintFloor"/>..1, starting low (the same in every world).</summary>
        public static float HintPulse(float time, float period) => HintFloor + (1f - HintFloor) * Pulse(time, period);
    }
}
