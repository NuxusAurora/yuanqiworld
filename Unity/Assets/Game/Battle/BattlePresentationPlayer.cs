using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using YuanQi.Battle.Skills;
using YuanQi.Battle.Resolution;
using YuanQi3D.Audio;

namespace YuanQi3D.Battle
{
    public sealed class BattlePresentationPlayer : MonoBehaviour
    {
        private CombatantPresentation player;
        private CombatantPresentation enemy;
        private BattleAudioLibrary clips;
        private GeneratedAudioCatalog generatedAudio;
        private Material projectileMaterial;
        private AudioSource audioSource;
        private AudioSource selectionAudio;
        private IReadOnlyList<Transform> actors;
        private Coroutine gunSelection;
        private Coroutine resolution;
        private readonly List<Coroutine> actionCoroutines = new List<Coroutine>();
        private readonly List<GameObject> projectiles = new List<GameObject>();
        private bool[] frozenActors;
        public bool IsPreparingGun { get; private set; }
        public bool IsGunReady { get; private set; }
        public bool GunAimActive => IsGunReady && player != null && player.IsGunDrawn && !player.IsCocking && !player.IsHolstering;
        private float resolutionAudioEndsAt;
        public bool IsPlaying { get; private set; }
        public event Action<string, AudioClip> AudioPlayed;

        public void Initialize(CombatantPresentation playerActor, CombatantPresentation enemyActor,
            BattleAudioLibrary library, Material shotMaterial)
        {
            if (playerActor == null || enemyActor == null || library == null || shotMaterial == null)
                throw new InvalidOperationException("Battle presentation references must be configured in the scene.");
            library.Validate();
            player = playerActor;
            enemy = enemyActor;
            clips = library;
            generatedAudio = GeneratedAudioCatalog.Load();
            projectileMaterial = shotMaterial;
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 0f;
            selectionAudio = gameObject.AddComponent<AudioSource>();
            selectionAudio.playOnAwake = false;
            selectionAudio.spatialBlend = 0f;
            selectionAudio.clip = generatedAudio.Resolve("SingleGun", "prepare", "battle.selection") ?? clips.Selection;
        }

        public void SetActors(IReadOnlyList<Transform> combatants) => actors = combatants;

        public void PrepareGunSelection()
        {
            CancelGunSelection(false);
            player.CancelEffects();
            IsPreparingGun = true;
            gunSelection = StartCoroutine(PrepareSelectedGun());
        }

        private IEnumerator PrepareSelectedGun()
        {
            player.PlayGunDraw(true);
            yield return new WaitForSeconds(CombatantPresentation.GunDrawDuration);
            player.PlayGunCock(() =>
            {
                selectionAudio.Play();
                AudioPlayed?.Invoke("prepare", selectionAudio.clip);
            });
            yield return new WaitUntil(() => !player.IsCocking);
            IsPreparingGun = false;
            IsGunReady = true;
            gunSelection = null;
        }

        public void CancelGunSelection(bool animate = true)
        {
            if (gunSelection != null) StopCoroutine(gunSelection);
            gunSelection = null;
            bool hadSelection = IsPreparingGun || IsGunReady;
            IsPreparingGun = IsGunReady = false;
            if (selectionAudio != null) selectionAudio.Stop();
            if (hadSelection && player != null)
            {
                if (animate) player.PlayGunHolster();
                else player.CancelEffects();
            }
        }

        public void Play(SliceBattle battle, Action completed)
        {
            // Preserve an in-flight selection preparation when the user
            // confirms quickly. Resolution waits for it instead of drawing twice.
            if (resolution != null) StopCoroutine(resolution);
            StopActions();
            audioSource.Stop();
            resolutionAudioEndsAt = 0;
            var results = new SliceResolution[battle.LastResults.Count];
            var defeated = new bool[results.Length];
            var defeatedActors = new bool[battle.ParticipantCount + 1];
            frozenActors = CaptureFrozen(battle);
            bool playerCastsElement = false;
            for (int id = 1; id <= battle.ParticipantCount; id++)
                defeatedActors[id] = battle.Health(id) == 0;
            for (int i = 0; i < results.Length; i++)
            {
                results[i] = battle.LastResults[i];
                defeated[i] = results[i].TargetId != 0 && defeatedActors[results[i].TargetId];
                playerCastsElement |= results[i].CasterId == 1 &&
                    HasFeaturedElementPresentation(results[i].SkillId);
            }
            if (!IsPreparingGun && !IsGunReady && !playerCastsElement) player.CancelEffects();
            enemy.CancelEffects();
            IsPlaying = true;
            resolution = StartCoroutine(PlaySnapshot(results, defeated, defeatedActors, completed));
        }

        public void PlayInheritedAudioOnly(SliceBattle battle, Action completed)
        {
            if (resolution != null) StopCoroutine(resolution);
            StopActions();
            CancelGunSelection();
            audioSource.Stop();
            resolutionAudioEndsAt = 0f;
            IsPlaying = true;
            var results = new SliceResolution[battle.LastResults.Count];
            var defeatedActors = new bool[battle.ParticipantCount + 1];
            frozenActors = CaptureFrozen(battle);
            for (int id = 1; id <= battle.ParticipantCount; id++)
                defeatedActors[id] = battle.Health(id) == 0;
            for (int i = 0; i < results.Length; i++) results[i] = battle.LastResults[i];
            resolution = StartCoroutine(PlayInheritedAudioSnapshot(results, defeatedActors, completed));
        }

        private IEnumerator PlayInheritedAudioSnapshot(SliceResolution[] results,
            bool[] defeatedActors, Action completed)
        {
            foreach (var result in results)
                if (HasInheritedResolutionAudio(result.SkillId))
                    PlayOptionalSkillAudio(result.SkillId, "release");
            int remaining = results.Length;
            foreach (var result in results)
                actionCoroutines.Add(StartCoroutine(PlayActionAndComplete(
                    PlayInheritedAction(result, IsTrapCounter(result, results), defeatedActors[result.CasterId],
                        result.TargetId != 0 && defeatedActors[result.TargetId]),
                    () => remaining--)));
            yield return new WaitUntil(() => remaining == 0);
            actionCoroutines.Clear();
            ApplyFrozenSnapshot();
            while (Time.time < resolutionAudioEndsAt)
                yield return null;
            IsPlaying = false;
            resolution = null;
            completed?.Invoke();
        }

        public static bool HasInheritedResolutionAudio(SkillId skill) =>
            skill == SkillId.Light || skill == SkillId.Dark;

        public static bool HasFeaturedElementPresentation(SkillId skill) =>
            HasInheritedResolutionAudio(skill) || skill == SkillId.Lightning ||
            skill == SkillId.Thunderbolt || skill == SkillId.Trap || skill == SkillId.Ice;

        private IEnumerator PlaySnapshot(SliceResolution[] results, bool[] defeated,
            bool[] defeatedActors, Action completed)
        {
            foreach (var result in results)
                if (HasInheritedResolutionAudio(result.SkillId))
                    PlayOptionalSkillAudio(result.SkillId, "release");
            foreach (var result in results)
                if (result.Skill == SliceSkill.Energy)
                {
                    PlayResolutionAudio(generatedAudio.Resolve(result.SkillId.ToString(), "charge", "battle.charge") ?? clips.Charge, "charge");
                    Actor(result.CasterId).PlayCharge();
                }
            int remaining = results.Length;
            for (int i = 0; i < results.Length; i++)
            {
                int index = i;
                bool trapCounter = IsTrapCounter(results[index], results);
                actionCoroutines.Add(StartCoroutine(PlayActionAndComplete(
                    PlayAction(results[index], defeated[index], trapCounter,
                        defeatedActors[results[index].CasterId]), () => remaining--)));
            }
            yield return new WaitUntil(() => remaining == 0);
            actionCoroutines.Clear();
            ApplyFrozenSnapshot();
            // Area and unanimated skills can kill without an explicit impact target.
            // Reuse the established Hit -> Defeat animation for those actors too.
            for (int id = 1; id < defeatedActors.Length; id++)
                if (defeatedActors[id]) Actor(id)?.PlayHit(true);
            yield return new WaitForSeconds(.75f);
            // In batch mode AudioSource.isPlaying can remain true after the clip's expected end.
            // The one-shot audio continues on its own; it need not hold the result screen open.
            while (Time.time < resolutionAudioEndsAt)
                yield return null;
            IsPlaying = false;
            IsGunReady = false;
            resolution = null;
            completed?.Invoke();
        }

        private static IEnumerator PlayActionAndComplete(IEnumerator action, Action completed)
        {
            yield return action;
            completed();
        }

        private static bool IsTrapCounter(SliceResolution result, SliceResolution[] results) =>
            result.ResolutionType == ResolutionType.CounterKill && result.TargetId != 0 &&
            Array.Exists(results, other => other.CasterId == result.TargetId && other.SkillId == SkillId.Trap);

        private IEnumerator PlayInheritedAction(SliceResolution result, bool trapCounter,
            bool counterVictimDefeated, bool targetDefeated)
        {
            if (result.SkillId == SkillId.Light)
                yield return PlayLight(result.CasterId);
            else if (result.SkillId == SkillId.Dark)
                yield return PlayDark(result, false, trapCounter, counterVictimDefeated);
            else if (result.SkillId == SkillId.Lightning)
            {
                PlayOptionalSkillAudio(result.SkillId, "release");
                yield return PlayLightning(result, false);
            }
            else if (result.SkillId == SkillId.Thunderbolt)
            {
                PlayOptionalSkillAudio(result.SkillId, "release");
                yield return PlayThunderbolt(result, targetDefeated);
            }
            else if (result.SkillId == SkillId.Ice)
            {
                PlayOptionalSkillAudio(result.SkillId, "release");
                yield return PlayIce(result, targetDefeated);
            }
            else if (result.SkillId == SkillId.Trap)
                yield return PlayTrap(result.CasterId);
            else if (result.SkillId == SkillId.SingleGun && trapCounter)
                yield return PlayAction(result, false, true, counterVictimDefeated);
        }

        private IEnumerator PlayAction(SliceResolution result, bool isDefeated,
            bool trapCounter, bool counterVictimDefeated)
        {
            if (result.Skill == SliceSkill.Energy) yield break;
            if (result.SkillId == SkillId.Light)
            {
                yield return PlayLight(result.CasterId);
                yield break;
            }
            if (result.SkillId == SkillId.Dark)
            {
                yield return PlayDark(result, isDefeated, trapCounter, counterVictimDefeated);
                yield break;
            }
            if (result.SkillId == SkillId.Trap)
            {
                PlayOptionalSkillAudio(result.SkillId, "release");
                yield return PlayTrap(result.CasterId);
                yield break;
            }
            if (result.SkillId == SkillId.Lightning)
            {
                PlayOptionalSkillAudio(result.SkillId, "release");
                yield return PlayLightning(result, isDefeated);
                yield break;
            }
            if (result.SkillId == SkillId.Thunderbolt)
            {
                PlayOptionalSkillAudio(result.SkillId, "release");
                yield return PlayThunderbolt(result, isDefeated);
                yield break;
            }
            if (result.SkillId == SkillId.Ice)
            {
                PlayOptionalSkillAudio(result.SkillId, "release");
                yield return PlayIce(result, isDefeated);
                yield break;
            }
            if (result.SkillId == SkillId.DoubleBlade)
            {
                PlayOptionalSkillAudio(result.SkillId, "release", "battle.blade");
                Actor(result.CasterId).PlayDoubleBlade();
                yield return new WaitForSeconds(.55f);
                if (result.Outcome == SliceOutcome.Hit && result.TargetId != 0)
                {
                    PlayOptionalSkillAudio(result.SkillId, "impact", "battle.impact");
                    Actor(result.TargetId).PlayHit(isDefeated);
                }
                yield break;
            }
            if (result.Skill != SliceSkill.SingleGun)
            {
                if (!HasInheritedResolutionAudio(result.SkillId))
                    PlayOptionalSkillAudio(result.SkillId, "release");
                if (result.Outcome == SliceOutcome.Hit && result.TargetId != 0)
                    PlayOptionalSkillAudio(result.SkillId, "impact");
                yield break;
            }
                var origin = Actor(result.CasterId);
                if (origin == player && IsPreparingGun)
                    yield return new WaitUntil(() => !IsPreparingGun);
                if (!origin.IsGunDrawn)
                {
                    origin.PlayGunDraw(true);
                    yield return new WaitForSeconds(CombatantPresentation.GunDrawDuration);
                }
                for (int shot = 0; shot < result.ShotCount; shot++)
                {
                    PlayResolutionAudio(generatedAudio.Resolve(result.SkillId.ToString(), "fire", "battle.shot") ?? clips.Shot, "fire");
                    Vector3 from = origin.MuzzleWorldPosition;
                    Vector3 to = result.TargetId == 0 ? from + origin.transform.forward * 5f :
                        trapCounter ? TrapPortalPoint(Actor(result.TargetId)) : Actor(result.TargetId).HeadAimPoint;
                    origin.PlayFire(to);
                    from = origin.MuzzleWorldPosition;
                    var projectile = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    projectiles.Add(projectile);
                    projectile.name = "SingleGun projectile";
                    projectile.transform.SetParent(transform, true);
                    projectile.transform.localScale = new Vector3(.045f, .045f, .24f);
                    projectile.transform.rotation = Quaternion.LookRotation((to-from).normalized);
                    projectile.transform.position = from;
                    projectile.GetComponent<Renderer>().sharedMaterial = projectileMaterial;
                    Destroy(projectile.GetComponent<Collider>());
                    var trail = projectile.AddComponent<TrailRenderer>();
                    trail.sharedMaterial = projectileMaterial;
                    trail.time = .065f;
                    trail.startWidth = .045f;
                    trail.endWidth = 0f;
                    trail.minVertexDistance = .025f;
                    trail.startColor = new Color(.6f, 1f, .95f, .85f);
                    trail.endColor = new Color(.1f, .65f, .7f, 0f);
                    for (float t = 0; t < .24f; t += Time.deltaTime)
                    {
                        projectile.transform.position = Vector3.Lerp(from, to, t / .24f);
                        yield return null;
                    }
                    Destroy(projectile);
                    projectiles.Remove(projectile);
                    if (trapCounter)
                    {
                        Vector3 returnTarget = origin.HeadAimPoint;
                        var reflected = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                        projectiles.Add(reflected);
                        reflected.name = "Trap reflected bullet";
                        reflected.transform.SetParent(transform, true);
                        reflected.transform.localScale = new Vector3(.055f, .055f, .27f);
                        reflected.transform.rotation = Quaternion.LookRotation((returnTarget - to).normalized);
                        reflected.transform.position = to;
                        reflected.GetComponent<Renderer>().sharedMaterial = projectileMaterial;
                        Destroy(reflected.GetComponent<Collider>());
                        var returnTrail = reflected.AddComponent<TrailRenderer>();
                        returnTrail.sharedMaterial = projectileMaterial;
                        returnTrail.time = .12f;
                        returnTrail.startWidth = .075f;
                        returnTrail.endWidth = 0f;
                        returnTrail.startColor = new Color(.42f, .24f, .69f, .95f);
                        returnTrail.endColor = new Color(.07f, .025f, .15f, 0f);
                        for (float t = 0; t < .3f; t += Time.deltaTime)
                        {
                            reflected.transform.position = Vector3.Lerp(to, returnTarget, t / .3f);
                            yield return null;
                        }
                        Destroy(reflected);
                        projectiles.Remove(reflected);
                        origin.PlayImpact(returnTarget, (to - returnTarget).normalized);
                        origin.PlayHit(counterVictimDefeated);
                        continue;
                    }
                    if (result.Outcome == SliceOutcome.Hit && result.TargetId != 0)
                    {
                        PlayOptionalSkillAudio(result.SkillId, "impact", "battle.impact");
                        Actor(result.TargetId).PlayImpact(to, (from-to).normalized);
                    }
                }
                if (result.Outcome == SliceOutcome.Hit && !trapCounter)
                {
                    if (isDefeated) PlayResolutionAudio(generatedAudio.Resolve(result.SkillId.ToString(), "death", "battle.death") ?? clips.Death, "death");
                    Actor(result.TargetId).PlayHit(isDefeated);
                }
        }

        private CombatantPresentation Actor(int id) => actors != null && id > 0 && id <= actors.Count
            ? actors[id - 1].GetComponent<CombatantPresentation>() : id == 1 ? player : enemy;

        private IEnumerator PlayLight(int casterId)
        {
            Actor(casterId).PlayLightCast();
            yield return new WaitForSeconds(LightSkillVfx.Duration);
        }

        private static Vector3 TrapPortalPoint(CombatantPresentation defender) =>
            TrapSkillVfx.PortalPosition(defender.transform);

        private IEnumerator PlayTrap(int casterId)
        {
            Actor(casterId).PlayTrapCast();
            yield return new WaitForSeconds(TrapSkillVfx.Duration);
        }

        private IEnumerator PlayDark(SliceResolution result, bool isDefeated,
            bool trapCounter = false, bool counterVictimDefeated = false)
        {
            var origin = Actor(result.CasterId);
            Vector3 target = result.TargetId == 0
                ? origin.transform.TransformPoint(new Vector3(0f, 1.24f, 12f))
                : trapCounter ? TrapPortalPoint(Actor(result.TargetId)) : Actor(result.TargetId).HeadAimPoint;
            origin.PlayDarkCast(target, result.TargetId != 0);
            yield return new WaitForSeconds(DarkSkillVfx.ReleaseDelay + .44f);
            if (trapCounter)
            {
                Actor(result.TargetId).TrapVfx?.ReflectDarkRay(origin.HeadAimPoint);
                yield return new WaitForSeconds(TrapSkillVfx.ReflectionDuration);
                origin.PlayHit(counterVictimDefeated);
                yield return new WaitForSeconds(Mathf.Max(0f, DarkSkillVfx.Duration -
                    DarkSkillVfx.ReleaseDelay - .44f - TrapSkillVfx.ReflectionDuration));
                yield break;
            }
            if (result.Outcome == SliceOutcome.Hit && result.TargetId != 0)
                Actor(result.TargetId).PlayHit(isDefeated);
            yield return new WaitForSeconds(DarkSkillVfx.Duration - DarkSkillVfx.ReleaseDelay - .44f);
        }

        private IEnumerator PlayLightning(SliceResolution result, bool isDefeated)
        {
            var origin = Actor(result.CasterId);
            Vector3 target = result.TargetId == 0
                ? origin.transform.TransformPoint(new Vector3(0f, 1.4f, 12f))
                : Actor(result.TargetId).HeadAimPoint;
            origin.PlayLightningCast(target, result.TargetId != 0);
            yield return new WaitForSeconds(LightningSkillVfx.ReleaseDelay + LightningSkillVfx.FlightDuration);
            if (result.Outcome == SliceOutcome.Hit && result.TargetId != 0)
            {
                PlayOptionalSkillAudio(result.SkillId, "impact");
                Actor(result.TargetId).PlayHit(isDefeated);
            }
            yield return new WaitForSeconds(LightningSkillVfx.Duration -
                LightningSkillVfx.ReleaseDelay - LightningSkillVfx.FlightDuration);
        }

        private IEnumerator PlayThunderbolt(SliceResolution result, bool isDefeated)
        {
            var origin = Actor(result.CasterId);
            Vector3 target = result.TargetId == 0
                ? origin.transform.TransformPoint(new Vector3(0f, 1.35f, 12f))
                : Actor(result.TargetId).HeadAimPoint;
            // Preserve the existing resolution audio event time for this skill.
            if (result.Outcome == SliceOutcome.Hit && result.TargetId != 0)
                PlayOptionalSkillAudio(result.SkillId, "impact");
            origin.PlayThunderboltCast(target, result.TargetId != 0, result.Outcome);
            yield return new WaitForSeconds(ThunderboltSkillVfx.ReleaseDelay + ThunderboltSkillVfx.TravelDuration);
            if (result.Outcome == SliceOutcome.Hit && result.TargetId != 0)
                Actor(result.TargetId).PlayHit(isDefeated);
            yield return new WaitForSeconds(ThunderboltSkillVfx.Duration -
                ThunderboltSkillVfx.ReleaseDelay - ThunderboltSkillVfx.TravelDuration);
        }

        private IEnumerator PlayIce(SliceResolution result, bool isDefeated)
        {
            var origin = Actor(result.CasterId);
            bool reflected = result.ResolutionType == ResolutionType.Reflected;
            bool blocked = result.ResolutionType == ResolutionType.Blocked;
            Vector3 target = result.TargetId == 0
                ? origin.transform.TransformPoint(new Vector3(0f, 1.2f, 1.5f))
                : Actor(result.TargetId).transform.TransformPoint(new Vector3(0f, 1.18f, 0f));
            if (blocked && result.TargetId != 0)
                target += (origin.transform.position - Actor(result.TargetId).transform.position).normalized * .7f;
            origin.PlayIceCast(target, result.TargetId != 0, reflected, blocked);
            yield return new WaitForSeconds(IceSkillVfx.ReleaseDelay + IceSkillVfx.FlightDuration);
            if (result.TargetId != 0 && !reflected)
            {
                if (result.Outcome == SliceOutcome.Hit)
                {
                    PlayOptionalSkillAudio(result.SkillId, "impact");
                    Actor(result.TargetId).PlayHit(isDefeated);
                }
                if (frozenActors != null && frozenActors[result.TargetId])
                    Actor(result.TargetId).SetFrozenFrost(true);
            }
            if (reflected)
            {
                yield return new WaitForSeconds(IceSkillVfx.ReturnDuration);
                if (frozenActors != null && frozenActors[result.CasterId])
                    origin.SetFrozenFrost(true);
            }
            yield return new WaitForSeconds(Mathf.Max(0f, IceSkillVfx.Duration -
                IceSkillVfx.ReleaseDelay - IceSkillVfx.FlightDuration -
                (reflected ? IceSkillVfx.ReturnDuration : 0f)));
        }

        private static bool[] CaptureFrozen(SliceBattle battle)
        {
            var frozen = new bool[battle.ParticipantCount + 1];
            for (int id = 1; id <= battle.ParticipantCount; id++) frozen[id] = battle.IsFrozen(id);
            return frozen;
        }

        private void ApplyFrozenSnapshot()
        {
            if (frozenActors == null) return;
            for (int id = 1; id < frozenActors.Length; id++)
                Actor(id)?.SetFrozenFrost(frozenActors[id]);
        }

        public void SyncFrozen(SliceBattle battle)
        {
            frozenActors = CaptureFrozen(battle);
            ApplyFrozenSnapshot();
        }

        private void PlayOptionalSkillAudio(SkillId skill, string eventName, string fallbackId = null)
        {
            var clip = generatedAudio.Resolve(skill.ToString(), eventName, fallbackId);
            if (clip == null && eventName == "release" && HasInheritedResolutionAudio(skill))
                clip = Resources.Load<AudioClip>($"YuanQi/Battle/Audio/Resolution/{skill}");
            if (clip != null) PlayResolutionAudio(clip, eventName);
        }

        private void PlayResolutionAudio(AudioClip clip, string eventName)
        {
            resolutionAudioEndsAt = Mathf.Max(resolutionAudioEndsAt, Time.time + clip.length);
            audioSource.PlayOneShot(clip);
            AudioPlayed?.Invoke(eventName, clip);
        }

        public void Cancel()
        {
            StopAllCoroutines();
            StopActions();
            gunSelection = resolution = null;
            IsPreparingGun = IsGunReady = false;
            if (selectionAudio != null) selectionAudio.Stop();
            IsPlaying = false;
            resolutionAudioEndsAt = 0f;
            if (audioSource != null) audioSource.Stop();
            if (actors != null)
            {
                foreach (var actor in actors)
                    if (actor != null)
                    {
                        var combatant = actor.GetComponent<CombatantPresentation>();
                        combatant?.CancelEffects();
                        combatant?.SetFrozenFrost(false);
                    }
            }
            else
            {
                if (player != null) { player.CancelEffects(); player.SetFrozenFrost(false); }
                if (enemy != null) { enemy.CancelEffects(); enemy.SetFrozenFrost(false); }
            }
            frozenActors = null;
        }

        private void OnDisable() => Cancel();

        private void StopActions()
        {
            foreach (var action in actionCoroutines)
                if (action != null) StopCoroutine(action);
            actionCoroutines.Clear();
            foreach (var projectile in projectiles)
                if (projectile != null) Destroy(projectile);
            projectiles.Clear();
        }
    }
}
