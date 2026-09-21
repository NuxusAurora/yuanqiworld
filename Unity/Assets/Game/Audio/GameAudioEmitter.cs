using UnityEngine;

namespace YuanQi3D.Audio
{
    /// <summary>Animation Events and scene triggers can call PlayCue with a catalog ID.</summary>
    [DisallowMultipleComponent]
    public sealed class GameAudioEmitter : MonoBehaviour
    {
        [SerializeField, Range(0, 1)] private float volume = .65f;
        [SerializeField, Range(0, 1)] private float spatialBlend;
        private AudioSource oneShots;
        private AudioSource looping;
        private GeneratedAudioCatalog catalog;

        private void Awake()
        {
            catalog = GeneratedAudioCatalog.Load();
            oneShots = CreateSource();
            looping = CreateSource();
            looping.loop = true;
        }

        private AudioSource CreateSource()
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.volume = volume;
            source.spatialBlend = spatialBlend;
            return source;
        }

        public void PlayCue(string id)
        {
            var cue = catalog.Find(id);
            if (cue == null) return;
            var clip = Resources.Load<AudioClip>(cue.resource);
            if (clip == null) return;
            if (cue.loop)
            {
                if (looping.clip == clip && looping.isPlaying) return;
                looping.clip = clip;
                looping.Play();
            }
            else oneShots.PlayOneShot(clip);
        }

        public void StopAudio()
        {
            if (oneShots != null) oneShots.Stop();
            if (looping != null) looping.Stop();
        }

        private void OnDisable() => StopAudio();
    }
}
