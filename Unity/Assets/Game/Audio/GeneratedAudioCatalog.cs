using System;
using UnityEngine;

namespace YuanQi3D.Audio
{
    [Serializable]
    public sealed class GeneratedAudioCue
    {
        public string id;
        public string eventName;
        public string skill;
        public string resource;
        public string sha256;
        public bool loop;
        public bool enabled;
        public string listening;
        public string releaseStatus;
    }

    [Serializable]
    public sealed class GeneratedAudioCatalog
    {
        public int schema = 1;
        public GeneratedAudioCue[] cues = Array.Empty<GeneratedAudioCue>();

        public static GeneratedAudioCatalog Load()
        {
            var text = Resources.Load<TextAsset>("GeneratedAudio/catalog");
            if (text == null) return new GeneratedAudioCatalog();
            var result = JsonUtility.FromJson<GeneratedAudioCatalog>(text.text);
            if (result == null || result.schema != 1 || result.cues == null)
                throw new InvalidOperationException("Unsupported generated audio catalog.");
            return result;
        }

        public GeneratedAudioCue Find(string id, bool includeDisabled = false)
        {
            foreach (var cue in cues)
                if (cue.id == id && (cue.enabled || includeDisabled)) return cue;
            return null;
        }

        public AudioClip Resolve(string skill, string eventName, string fallbackId = null)
        {
            foreach (var cue in cues)
                if (cue.enabled && cue.skill == skill && cue.eventName == eventName)
                {
                    var clip = Resources.Load<AudioClip>(cue.resource);
                    if (clip != null) return clip;
                }
            var fallback = Find(fallbackId);
            return fallback == null ? null : Resources.Load<AudioClip>(fallback.resource);
        }
    }
}
