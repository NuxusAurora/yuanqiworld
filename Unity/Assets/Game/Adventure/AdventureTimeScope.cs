using System;
using System.Collections.Generic;
using UnityEngine;
using YuanQi3D.Battle;

namespace YuanQi3D.Adventure
{
    /// <summary>One scene owner restores all global clock and per-actor clock overrides on disposal.</summary>
    public sealed class AdventureTimeScope : IDisposable
    {
        private readonly float originalScale = Time.timeScale, originalFixed = Time.fixedDeltaTime;
        private readonly Dictionary<Animator, AnimatorUpdateMode> animators = new Dictionary<Animator, AnimatorUpdateMode>();
        private readonly Dictionary<CombatantPresentation, bool> actors = new Dictionary<CombatantPresentation, bool>();
        public void SetScale(float scale)
        { Time.timeScale = scale; Time.fixedDeltaTime = originalFixed * (scale > 0 ? scale : 1f); }
        public void AnimateRound(IReadOnlyList<Transform> participants)
        {
            RestoreActors();
            foreach (var participant in participants)
            {
                var actor = participant.GetComponent<CombatantPresentation>();
                if (actor != null) { actors[actor] = actor.UseUnscaledTime; actor.UseUnscaledTime = true; }
                foreach (var animator in participant.GetComponentsInChildren<Animator>())
                { animators[animator] = animator.updateMode; animator.updateMode = AnimatorUpdateMode.UnscaledTime; }
            }
        }
        public void RestoreActors()
        {
            foreach (var pair in actors) if (pair.Key != null) pair.Key.UseUnscaledTime = pair.Value;
            foreach (var pair in animators) if (pair.Key != null) pair.Key.updateMode = pair.Value;
            actors.Clear(); animators.Clear();
        }
        public void Dispose() { RestoreActors(); Time.timeScale = originalScale; Time.fixedDeltaTime = originalFixed; }
    }
}
