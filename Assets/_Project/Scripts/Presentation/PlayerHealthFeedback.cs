using System;
using System.Linq;
using UnityEngine;

namespace LyokhaVR
{
    /// <summary>Health reactions affect rendering and sound only; tracking and locomotion stay untouched.</summary>
    public sealed class PlayerHealthFeedback : MonoBehaviour
    {
        public Material EffectMaterial { get; private set; }
        public bool HasEffect => EffectMaterial && (red > .001f || blur > .001f || drunkenness > .001f);
        CourtyardSession session;
        GameRules rules;
        AudioSource voice;
        AudioClip pain, vomit, critical;
        float criticalAfter, drunkUntil, drunkenness;
        const float DrunkSeconds = 10;
        float damageRemaining, poisonRemaining, red, blur;
        static readonly int Red = Shader.PropertyToID("_RedStrength"), Blur = Shader.PropertyToID("_BlurStrength");

        static readonly int Drunkenness = Shader.PropertyToID("_Drunkenness"), SwayScale = Shader.PropertyToID("_SwayScale");

        public void Initialize(CourtyardSession owner)
        {
            if (rules != null) rules.Changed -= React;
            session = owner; rules = owner.Rules;
            if (!EffectMaterial)
            {
                var template = Resources.Load<Material>("HealthFeedback");
                if (template)
                {
                    EffectMaterial = new Material(template) { name = "Session health feedback" };
                    EffectMaterial.SetFloat(SwayScale, session.Demo.VRMode ? .48f : 1);
                }
            }
            if (!voice)
            {
                voice = gameObject.AddComponent<AudioSource>();
                voice.playOnAwake = false; voice.loop = false; voice.spatialBlend = 0;
                voice.dopplerLevel = 0; voice.volume = .5f;
                pain = MakePainReaction();
                vomit = Resources.Load<AudioClip>("GameplayAudio/Vomit");
                critical = Resources.Load<AudioClip>("GameplayAudio/CriticalHealth");
                voice.priority = 55;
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
                if (poisoned)
                {
                    poisonRemaining = 1.9f;
                    if (session.Voices) session.Voices.ReactToPoisoning();
                }
                bool criticalHealth = rules.State.Health == 1 && critical;
                criticalAfter = 0;
                if (poisoned && vomit)
                {
                    PlayReaction(vomit, 1);
                    if (criticalHealth) criticalAfter = Time.unscaledTime + vomit.length;
                }
                else PlayReaction(criticalHealth ? critical : pain, criticalHealth ? 1 : UnityEngine.Random.Range(.94f, 1.04f));
            }
            else if (result.HealthDelta > 0)
            {
                damageRemaining = poisonRemaining = criticalAfter = 0;
                voice.Stop();
            }
        }

        public void Intoxicate() => drunkUntil = Time.unscaledTime + DrunkSeconds;

        void PlayReaction(AudioClip clip, float pitch)
        {
            voice.Stop();
            voice.clip = clip;
            voice.pitch = pitch;
            voice.Play();
        }

        void LateUpdate()
        {
            if (rules == null) return;
            float now = Time.unscaledTime;
            if (criticalAfter > 0 && now >= criticalAfter)
            {
                criticalAfter = 0;
                if (rules.State.Health == 1 && !rules.State.IsFinished) PlayReaction(critical, 1);
            }
            if (!EffectMaterial) return;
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
            float remaining = Mathf.Clamp(drunkUntil - now, 0, DrunkSeconds);
            drunkenness = alive && !session.MenuOpen
                ? Mathf.SmoothStep(0, 1, Mathf.Clamp01((DrunkSeconds - remaining) / .7f)) *
                  Mathf.SmoothStep(0, 1, Mathf.Clamp01(remaining / 2.2f))
                : 0;
            float targetBlur = alive ? Mathf.Max(Mathf.Max(lowBlur, poisoned * .65f), drunkenness * .77f) : 0;
            float response = 1f - Mathf.Exp(-dt / (targetRed > red ? .045f : .23f));
            red = Mathf.Lerp(red, targetRed, response);
            blur = Mathf.Lerp(blur, targetBlur, 1f - Mathf.Exp(-dt / .18f));
            // Preserve sharp UI while the inventory is open. Red edges remain visible.
            EffectMaterial.SetFloat(Red, red);
            EffectMaterial.SetFloat(Blur, session.MenuOpen ? 0 : blur);
            EffectMaterial.SetFloat(Drunkenness, drunkenness);
        }

        static AudioClip MakePainReaction()
        {
            const int rate = 22050;
            const float duration = .42f;
            var samples = new float[Mathf.CeilToInt(rate * duration)];
            var random = new System.Random(804);
            double phase = 0; float filtered = 0;
            for (int i = 0; i < samples.Length; i++)
            {
                float t = (float)i / rate;
                float n = (float)(random.NextDouble() * 2 - 1);
                filtered = Mathf.Lerp(filtered, n, .16f);
                float frequency = Mathf.Lerp(145, 92, t / duration);
                phase += 2 * Math.PI * frequency / rate;
                float x = ((float)Math.Sin(phase) * .3f + (float)Math.Sin(phase * 2) * .14f
                    + (float)Math.Sin(phase * 5) * .055f + filtered * .45f) * Mathf.Exp(-t * 5);
                float envelope = Mathf.Clamp01(t * 65) * Mathf.Clamp01((duration - t) * 18);
                samples[i] = Mathf.Clamp(x * envelope, -.75f, .75f);
            }
            var clip = AudioClip.Create("Original pain reaction", samples.Length, 1, rate, false);
            clip.SetData(samples, 0); return clip;
        }

        void OnDestroy()
        {
            if (rules != null) rules.Changed -= React;
            if (EffectMaterial) Destroy(EffectMaterial);
            if (pain) Destroy(pain);
        }
    }
}
