using System;
using UnityEngine;
using Random = UnityEngine.Random;

namespace LyokhaVR
{
    /// <summary>Occasional voices from fixed façade positions and a neighbor who reacts to loud events.</summary>
    public sealed class CourtyardVoices : MonoBehaviour
    {
        const float WindowGain = .62f;
        public Transform[] Windows;

        CourtyardSession session;
        AudioSource chatter, shout;
        AudioClip[] lines = Array.Empty<AudioClip>();
        AudioClip sirenShout, muffledShout, pendingShout;
        float nextChatterAt, shoutAt, shoutGain, nextShoutAt;
        int previousLine = -1;
        Transform lastWindow;

        public void Initialize(CourtyardSession owner)
        {
            if (Windows == null || Windows.Length == 0) return;
            session = owner;
            lines = Resources.LoadAll<AudioClip>("GameplayAudio/YardVoices/Window");
            sirenShout = Resources.Load<AudioClip>("GameplayAudio/YardVoices/DistantShout");
            muffledShout = Resources.Load<AudioClip>("GameplayAudio/YardVoices/MuffledShout");
            chatter = CreateSource("Distant window conversation", 172);
            chatter.spatialBlend = .89f;
            chatter.minDistance = 6.5f;
            chatter.volume = WindowGain;
            shout = CreateSource("Distant neighbor shout", 141);
            nextChatterAt = Time.time + Random.Range(12f, 22f);
        }

        public void ReactToSiren() => QueueShout(sirenShout, 1.65f, .64f);
        public void ReactToPoisoning() => QueueShout(muffledShout, .42f, .51f);

        void QueueShout(AudioClip clip, float delay, float gain)
        {
            if (!clip || !shout || pendingShout || shout.isPlaying || Time.time < nextShoutAt) return;
            pendingShout = clip;
            shoutAt = Time.time + delay;
            shoutGain = gain;
        }

        void Update()
        {
            if (!session || GameSceneFlow.IsTransitioning) return;
            float now = Time.time;
            if (pendingShout && now >= shoutAt)
            {
                PlayFromWindow(shout, pendingShout, shoutGain);
                pendingShout = null;
                nextShoutAt = now + 5f;
            }

            bool listeningForWarning = session.Audio.SirenActive || shout.isPlaying || pendingShout;
            float target = listeningForWarning ? WindowGain * .18f : WindowGain;
            chatter.volume = Mathf.Lerp(chatter.volume, target, 1 - Mathf.Exp(-Time.unscaledDeltaTime * 12));
            if (now < nextChatterAt || lines.Length == 0 || session.Rules.State.IsFinished) return;
            if (listeningForWarning)
            {
                nextChatterAt = now + Random.Range(5f, 11f);
                return;
            }

            int index = Random.Range(0, lines.Length - (previousLine >= 0 ? 1 : 0));
            if (previousLine >= 0 && index >= previousLine) index++;
            previousLine = index;
            PlayFromWindow(chatter, lines[index], WindowGain);
            ScheduleConversation(now);
        }

        void ScheduleConversation(float now) => nextChatterAt = now + Random.Range(38f, 65f);

        void PlayFromWindow(AudioSource source, AudioClip clip, float gain)
        {
            Vector3 listener = session.View.transform.position;
            bool conversation = source == chatter;
            float preferredDistance = conversation ? 8f : 11f;
            Transform best = null;
            float bestScore = float.PositiveInfinity;
            foreach (var window in Windows)
            {
                if (!window) continue;
                float distance = Vector3.Distance(listener, window.position);
                bool behindWall = Physics.Linecast(listener, window.position, 1, QueryTriggerInteraction.Ignore);
                float score = Mathf.Abs(distance - preferredDistance) + (behindWall ? (conversation ? 9f : 6f) : 0) + (window == lastWindow ? 4f : 0)
                    + Random.Range(0f, 2.4f);
                if (score >= bestScore) continue;
                best = window;
                bestScore = score;
            }

            if (!best) return;
            lastWindow = best;
            source.transform.position = best.position;
            source.clip = clip;
            source.volume = gain;
            source.Play();
        }

        AudioSource CreateSource(string sourceName, int priority)
        {
            var child = new GameObject(sourceName);
            child.transform.SetParent(transform, false);
            var source = child.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 1;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = 3.5f;
            source.maxDistance = 29f;
            source.priority = priority;
            source.dopplerLevel = 0;
            return source;
        }
    }
}
