using System;
using UnityEngine;

namespace YuanQi3D.Audio
{
    /// <summary>Consumes real grounded movement; owns only sound cadence and its audio source.</summary>
    [DisallowMultipleComponent]
    public sealed class FootstepAudio : MonoBehaviour
    {
        private AudioSource source;
        private AudioClip left, right;
        private float distance;
        private int step;
        private bool guard;
        public event Action<AudioClip, float> StepPlayed;

        private void Awake()
        {
            source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 1f;
            source.dopplerLevel = 0f;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = 3f;
            source.maxDistance = 18f;
            left = Resources.Load<AudioClip>("Audio/Locomotion/FootstepLeft");
            right = Resources.Load<AudioClip>("Audio/Locomotion/FootstepRight");
        }

        public static FootstepAudio Attach(GameObject actor, bool isGuard = false)
        {
            var audio = actor.GetComponent<FootstepAudio>() ?? actor.AddComponent<FootstepAudio>();
            audio.guard = isGuard;
            return audio;
        }

        public void ReportMotion(Vector3 displacement, bool grounded, float deltaTime)
        {
            float metres = new Vector2(displacement.x, displacement.z).magnitude;
            // Teleports, disabled control, blocked movement and air time never generate steps.
            if (!isActiveAndEnabled || !grounded || deltaTime <= 0f || metres < .0001f ||
                metres > 8f * deltaTime + .05f)
            { ResetMotion(); return; }
            bool running = !guard && metres / deltaTime > 1.5f;
            float stride = running ? 1.3526f : .5569f;
            distance += metres;
            if (distance < stride) return;
            // At most one step per rendered frame, without a delayed backlog after a hitch.
            distance %= stride;
            AudioClip clip = (step++ % 2 == 0) ? left : right;
            if (clip == null) return;
            source.pitch = step % 2 == 0 ? 1.025f : .985f;
            float gain = guard ? .48f : running ? .85f : .68f;
            source.PlayOneShot(clip, gain);
            StepPlayed?.Invoke(clip, gain);
        }

        public void ResetMotion()
        {
            distance = 0f;
            if (source != null) source.Stop();
        }

        private void OnDisable() => ResetMotion();
    }
}
