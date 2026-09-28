using UnityEngine;

namespace YuanQi3D.Audio
{
    /// <summary>Outdoor gunshots retain their body across the beach's encounter distances.</summary>
    public static class GunshotAudio
    {
        public const float GuardVolume = .6f;
        public static void Configure(AudioSource source)
        {
            source.playOnAwake = false;
            source.spatialBlend = 1f;
            source.dopplerLevel = 0f;
            source.minDistance = 8f;
            source.maxDistance = 180f;
            source.rolloffMode = AudioRolloffMode.Custom;
            // Distances are metres / maxDistance. Retain the report at 24-60 m,
            // then fade smoothly to silence across the remaining audible range.
            var curve = new AnimationCurve(
                new Keyframe(0f, 1f), new Keyframe(12f / 180f, .92f),
                new Keyframe(30f / 180f, .68f), new Keyframe(60f / 180f, .43f),
                new Keyframe(120f / 180f, .18f), new Keyframe(1f, 0f));
            source.SetCustomCurve(AudioSourceCurveType.CustomRolloff, curve);
        }

        public static AudioClip GuardClip(AudioClip fallback) =>
            Resources.Load<AudioClip>("Audio/Locomotion/GuardShot") ?? fallback;
    }
}
