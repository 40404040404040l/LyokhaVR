using System.Collections;
using UnityEngine;

namespace LyokhaVR
{
    /// <summary>Victory music plays in the bus over the cabin and the brief celebration.</summary>
    public sealed class VictoryAudio : MonoBehaviour
    {
        const float MusicVolume = .59f;
        AudioSource engine, cheers, music;

        IEnumerator Start()
        {
            engine = AddSource("Bus engine ambience", "VictoryBus", .16f, 180);
            engine.loop = true;
            if (engine.clip) engine.Play();

            if (!GameSceneFlow.LastVictory.HasValue) yield break;
            music = AddSource("Returning home music", "ReturningHome", 0, 68);
            while (GameSceneFlow.IsTransitioning) yield return null;
            if (music.clip) music.Play();
            cheers = AddSource("Victory celebration", "VictoryCheers", .34f, 84);
            if (cheers.clip) cheers.Play();
        }

        void Update()
        {
            if (!engine) return;
            bool leaving = GameSceneFlow.IsTransitioning;
            bool musicPlaying = music && music.isPlaying;
            float target = leaving || musicPlaying || (cheers && cheers.isPlaying) ? .16f : .37f;
            engine.volume = Mathf.Lerp(engine.volume, target, 1 - Mathf.Exp(-Time.unscaledDeltaTime * 5));
            if (music)
            {
                float musicTarget = leaving || !musicPlaying ? 0 : MusicVolume;
                music.volume = Mathf.MoveTowards(music.volume, musicTarget, Time.unscaledDeltaTime * (leaving ? 2f : .85f));
            }
        }

        AudioSource AddSource(string sourceName, string clipName, float volume, int priority)
        {
            var child = new GameObject(sourceName);
            child.transform.SetParent(transform, false);
            var source = child.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0;
            source.volume = volume;
            source.priority = priority;
            source.clip = Resources.Load<AudioClip>("GameplayAudio/" + clipName);
            return source;
        }
    }
}
