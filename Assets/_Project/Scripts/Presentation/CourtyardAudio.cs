using UnityEngine;

namespace LyokhaVR
{
    /// <summary>Ambience, physical rubbish and personal item sounds for one run.</summary>
    public sealed class CourtyardAudio : MonoBehaviour
    {
        const float CityVolume = .29f, DuckedCityVolume = .085f;
        readonly AudioClip[] rummageClips = new AudioClip[4];
        AudioClip eat, drink;
        AudioSource city, rummage, consumption;
        int previousRummage = -1;
        public bool SirenActive { get; set; }

        void Awake()
        {
            city = CreateSource("City ambience", 0, 205, CityVolume);
            city.clip = Resources.Load<AudioClip>("GameplayAudio/City");
            city.loop = true;
            if (city.clip) city.Play();

            rummage = CreateSource("Rubbish movement", 1, 150, .72f);
            rummage.rolloffMode = AudioRolloffMode.Linear;
            rummage.minDistance = .9f;
            rummage.maxDistance = 5f;
            for (int i = 0; i < rummageClips.Length; i++)
                rummageClips[i] = Resources.Load<AudioClip>("GameplayAudio/Rummage" + (i + 1));

            consumption = CreateSource("Item consumption", 0, 95, .63f);
            eat = Resources.Load<AudioClip>("GameplayAudio/Eat");
            drink = Resources.Load<AudioClip>("GameplayAudio/Drink");
        }

        void Update()
        {
            float target = SirenActive ? DuckedCityVolume : CityVolume;
            city.volume = Mathf.Lerp(city.volume, target, 1 - Mathf.Exp(-Time.unscaledDeltaTime * 9));
        }

        public void PlayRummage(Vector3 position)
        {
            // Held physics bodies can register several contacts during one movement.
            if (rummage.isPlaying) return;
            int next = Random.Range(0, rummageClips.Length - (previousRummage >= 0 ? 1 : 0));
            if (previousRummage >= 0 && next >= previousRummage) next++;
            previousRummage = next;
            rummage.clip = rummageClips[next];
            if (!rummage.clip) return;
            rummage.transform.position = position;
            rummage.pitch = Random.Range(.94f, 1.06f);
            rummage.Play();
        }

        public void PlayConsumption(bool isDrink)
        {
            var clip = isDrink ? drink : eat;
            if (!clip) return;
            consumption.Stop();
            consumption.clip = clip;
            consumption.Play();
        }

        AudioSource CreateSource(string sourceName, float spatialBlend, int priority, float volume)
        {
            var child = new GameObject(sourceName);
            child.transform.SetParent(transform, false);
            var source = child.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = spatialBlend;
            source.dopplerLevel = 0;
            source.priority = priority;
            source.volume = volume;
            return source;
        }
    }
}
