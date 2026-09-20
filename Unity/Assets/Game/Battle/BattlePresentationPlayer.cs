using System;
using System.Collections;
using UnityEngine;
using YuanQi.Battle.Skills;

namespace YuanQi3D.Battle
{
    public sealed class BattlePresentationPlayer : MonoBehaviour
    {
        private CombatantPresentation player;
        private CombatantPresentation enemy;
        private BattleAudioLibrary clips;
        private Material projectileMaterial;
        private AudioSource audioSource;
        private GameObject projectile;
        private float resolutionAudioEndsAt;
        public bool IsPlaying { get; private set; }

        public void Initialize(CombatantPresentation playerActor, CombatantPresentation enemyActor,
            BattleAudioLibrary library, Material shotMaterial)
        {
            if (playerActor == null || enemyActor == null || library == null || shotMaterial == null)
                throw new InvalidOperationException("Battle presentation references must be configured in the scene.");
            library.Validate();
            player = playerActor;
            enemy = enemyActor;
            clips = library;
            projectileMaterial = shotMaterial;
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 0f;
        }

        public void PlaySelection() => audioSource.PlayOneShot(clips.Selection);

        public void Play(SliceBattle battle, Action completed)
        {
            Cancel();
            var results = new SliceResolution[battle.LastResults.Count];
            var defeated = new bool[results.Length];
            for (int i = 0; i < results.Length; i++)
            {
                results[i] = battle.LastResults[i];
                defeated[i] = results[i].TargetId != 0 && battle.Health(results[i].TargetId) == 0;
            }
            IsPlaying = true;
            StartCoroutine(PlaySnapshot(results, defeated, completed));
        }

        private IEnumerator PlaySnapshot(SliceResolution[] results, bool[] defeated, Action completed)
        {
            foreach (var result in results)
                if (result.Skill == SliceSkill.Energy)
                {
                    PlayResolutionAudio(clips.Charge);
                    Actor(result.CasterId).PlayCharge();
                }
            for (int i = 0; i < results.Length; i++)
            {
                var result = results[i];
                if (result.SkillId == SkillId.DoubleBlade)
                {
                    Actor(result.CasterId).PlayDoubleBlade();
                    yield return new WaitForSeconds(.55f);
                    if (result.Outcome == SliceOutcome.Hit && result.TargetId != 0)
                        Actor(result.TargetId).PlayHit(defeated[i]);
                    continue;
                }
                if (result.Skill != SliceSkill.SingleGun) continue;
                var origin = Actor(result.CasterId);
                origin.PlayGunDraw();
                yield return new WaitForSeconds(.28f);
                for (int shot = 0; shot < result.ShotCount; shot++)
                {
                    PlayResolutionAudio(clips.Shot);
                    Vector3 from = origin.MuzzleWorldPosition;
                    Vector3 to = result.TargetId == 0 ? from + origin.transform.forward * 5f : Actor(result.TargetId).transform.position + Vector3.up * 1.15f;
                    origin.PlayFire(to);
                    from = origin.MuzzleWorldPosition;
                    projectile = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    projectile.name = "SingleGun projectile";
                    projectile.transform.SetParent(transform, true);
                    projectile.transform.localScale = Vector3.one * .22f;
                    projectile.transform.position = from;
                    projectile.GetComponent<Renderer>().sharedMaterial = projectileMaterial;
                    Destroy(projectile.GetComponent<Collider>());
                    for (float t = 0; t < .24f; t += Time.deltaTime)
                    {
                        projectile.transform.position = Vector3.Lerp(from, to, t / .24f);
                        yield return null;
                    }
                    Destroy(projectile);
                    projectile = null;
                }
                if (result.Outcome == SliceOutcome.Hit)
                {
                    if (defeated[i]) PlayResolutionAudio(clips.Death);
                    Actor(result.TargetId).PlayHit(defeated[i]);
                }
            }
            yield return new WaitForSeconds(.75f);
            // In batch mode AudioSource.isPlaying can remain true after the clip's expected end.
            // The one-shot audio continues on its own; it need not hold the result screen open.
            while (Time.time < resolutionAudioEndsAt)
                yield return null;
            IsPlaying = false;
            completed?.Invoke();
        }

        private CombatantPresentation Actor(int id) => id == 1 ? player : enemy;

        private void PlayResolutionAudio(AudioClip clip)
        {
            resolutionAudioEndsAt = Mathf.Max(resolutionAudioEndsAt, Time.time + clip.length);
            audioSource.PlayOneShot(clip);
        }

        public void Cancel()
        {
            StopAllCoroutines();
            IsPlaying = false;
            resolutionAudioEndsAt = 0f;
            if (projectile != null) Destroy(projectile);
            projectile = null;
            if (audioSource != null) audioSource.Stop();
            if (player != null) player.CancelEffects();
            if (enemy != null) enemy.CancelEffects();
        }

        private void OnDisable() => Cancel();
    }
}
