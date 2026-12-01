using System;
using System.Linq;
using UnityEngine;

namespace LyokhaVR
{
    /// <summary>Health reactions affect rendering and sound only; tracking and locomotion stay untouched.</summary>
    public sealed class PlayerHealthFeedback : MonoBehaviour
    {
        public Material EffectMaterial { get; private set; }
        public bool HasEffect => EffectMaterial && (red > .001f || blur > .001f);
        CourtyardSession session;
        GameRules rules;
        AudioSource voice;
        AudioClip pain, stomach;
        float damageRemaining, poisonRemaining, red, blur;
        static readonly int Red = Shader.PropertyToID("_RedStrength"), Blur = Shader.PropertyToID("_BlurStrength");

        public void Initialize(CourtyardSession owner)
        {
            if (rules != null) rules.Changed -= React;
            session = owner; rules = owner.Rules;
            if (!EffectMaterial)
            {
                var template = Resources.Load<Material>("HealthFeedback");
                if (template) EffectMaterial = new Material(template) { name = "Session health feedback" };
            }
            if (!voice)
            {
                voice = gameObject.AddComponent<AudioSource>();
                voice.playOnAwake = false; voice.loop = false; voice.spatialBlend = 0;
                voice.dopplerLevel = 0; voice.volume = .5f;
                pain = MakeReaction(false); stomach = MakeReaction(true);
            }
            rules.Changed += React;
        }

        void React(ActionResult result)
        {
            if (!result.Success) return;
            if (result.HealthDelta < 0)
            {
                bool poisoned = result.Items.Any(i => i.IsTrashFood);
                damageRemaining = 1f;
                if (poisoned) poisonRemaining = 1.9f;
                // One reaction per actual health loss, never for refused item use or inspection.
                voice.Stop(); voice.clip = poisoned ? stomach : pain;
                voice.pitch = poisoned ? 1f : UnityEngine.Random.Range(.94f, 1.04f);
                voice.Play();
            }
            else if (result.HealthDelta > 0)
            {
                damageRemaining = poisonRemaining = 0;
                voice.Stop();
            }
        }

        void LateUpdate()
        {
            if (rules == null || !EffectMaterial) return;
            float dt = Time.unscaledDeltaTime;
            damageRemaining = Mathf.Max(0, damageRemaining - dt);
            poisonRemaining = Mathf.Max(0, poisonRemaining - dt);
            bool alive = !rules.State.IsFinished;
            float pulse = .88f + .12f * Mathf.Sin(Time.unscaledTime * 2.6f);
            float lowRed = rules.State.Health == 1 ? .23f * pulse : rules.State.Health == 2 ? .085f : 0;
            float lowBlur = rules.State.Health == 1 ? .32f : 0;
            float flash = .29f * Mathf.SmoothStep(0, 1, damageRemaining);
            float poisoned = Mathf.SmoothStep(0, 1, Mathf.Clamp01(poisonRemaining / .65f));
            float targetRed = alive ? Mathf.Min(.42f, lowRed + flash) : 0;
            float targetBlur = alive ? Mathf.Max(lowBlur, poisoned * .65f) : 0;
            float response = 1f - Mathf.Exp(-dt / (targetRed > red ? .045f : .23f));
            red = Mathf.Lerp(red, targetRed, response);
            blur = Mathf.Lerp(blur, targetBlur, 1f - Mathf.Exp(-dt / .18f));
            // Preserve sharp UI while the inventory is open. Red edges remain visible.
            EffectMaterial.SetFloat(Red, red);
            EffectMaterial.SetFloat(Blur, session.MenuOpen ? 0 : blur);
        }

        static AudioClip MakeReaction(bool gut)
        {
            const int rate = 22050;
            float duration = gut ? 1.25f : .42f;
            var samples = new float[Mathf.CeilToInt(rate * duration)];
            var random = new System.Random(gut ? 805 : 804);
            double phase = 0; float filtered = 0;
            for (int i = 0; i < samples.Length; i++)
            {
                float t = (float)i / rate;
                float n = (float)(random.NextDouble() * 2 - 1);
                filtered = Mathf.Lerp(filtered, n, gut ? .035f : .16f);
                float x;
                if (gut)
                {
                    float bubbles = Mathf.Pow(Mathf.Max(0, Mathf.Sin(t * 21f + Mathf.Sin(t * 7f))), 4);
                    phase += 2 * Math.PI * (55 + 50 * bubbles + 9 * Mathf.Sin(t * 31)) / rate;
                    x = ((float)Math.Sin(phase) * .36f + filtered * 1.7f) * (.12f + .88f * bubbles);
                    // Short strained, breathy release after the stomach reaction.
                    float release = Mathf.Exp(-Mathf.Pow((t - .88f) / .16f, 2));
                    x += (filtered * .7f + Mathf.Sin(t * 2 * Mathf.PI * 115) * .1f) * release;
                }
                else
                {
                    float f = Mathf.Lerp(145, 92, t / duration);
                    phase += 2 * Math.PI * f / rate;
                    // Harmonic, breathy grunt instead of the old impact beep/noise.
                    x = ((float)Math.Sin(phase) * .3f + (float)Math.Sin(phase * 2) * .14f
                       + (float)Math.Sin(phase * 5) * .055f + filtered * .45f) * Mathf.Exp(-t * 5);
                }
                float envelope = Mathf.Clamp01(t * 65) * Mathf.Clamp01((duration - t) * 18);
                samples[i] = Mathf.Clamp(x * envelope, -.75f, .75f);
            }
            var clip = AudioClip.Create(gut ? "Original stomach reaction" : "Original pain reaction", samples.Length, 1, rate, false);
            clip.SetData(samples, 0); return clip;
        }

        void OnDestroy()
        {
            if (rules != null) rules.Changed -= React;
            if (EffectMaterial) Destroy(EffectMaterial);
            if (pain) Destroy(pain);
            if (stomach) Destroy(stomach);
        }
    }
}
