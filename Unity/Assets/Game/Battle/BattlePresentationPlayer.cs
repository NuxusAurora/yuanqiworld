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
        public bool UseUnscaledTime { get; set; }
        private float FrameDelta => UseUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
        private float PlaybackTime => UseUnscaledTime ? Time.unscaledTime : Time.time;
        private object Wait(float seconds) => UseUnscaledTime
            ? (object)new WaitForSecondsRealtime(seconds) : new WaitForSeconds(seconds);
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
        private readonly List<CombatantPresentation> deathAudioActors = new List<CombatantPresentation>();
        private bool[] frozenActors;
        private readonly Dictionary<int, SkillId> resolvedSkills = new Dictionary<int, SkillId>();
        private readonly Dictionary<int, IReadOnlyList<SkillPurificationTarget>> lightPurifications =
            new Dictionary<int, IReadOnlyList<SkillPurificationTarget>>();
        private readonly List<SkillContactVfx> contacts = new List<SkillContactVfx>();
        public bool IsPreparingGun { get; private set; }
        public bool IsGunReady { get; private set; }
        public bool GunAimActive => IsGunReady && player != null && player.IsGunDrawn && !player.IsCocking && !player.IsHolstering;
        private float resolutionAudioEndsAt;
        public bool IsPlaying { get; private set; }
        public event Action<string, AudioClip> AudioPlayed;
        public event Action<int> ActionStarted;
        public event Action<SkillContact> ContactPresented;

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
            ObserveDeathAudio(player);
            ObserveDeathAudio(enemy);
        }

        public void SetActors(IReadOnlyList<Transform> combatants)
        {
            ClearDeathAudioObservers();
            actors = combatants;
            if (actors != null)
                foreach (var actor in actors) ObserveDeathAudio(actor.GetComponent<CombatantPresentation>());
            else { ObserveDeathAudio(player); ObserveDeathAudio(enemy); }
        }

        private void ObserveDeathAudio(CombatantPresentation actor)
        {
            if (actor == null || deathAudioActors.Contains(actor)) return;
            deathAudioActors.Add(actor);
            actor.DeathAudioPlayed += OnDeathAudioPlayed;
        }

        private void OnDeathAudioPlayed(AudioClip clip)
        {
            resolutionAudioEndsAt = Mathf.Max(resolutionAudioEndsAt, PlaybackTime + clip.length);
            AudioPlayed?.Invoke("death", clip);
        }

        private void ClearDeathAudioObservers()
        {
            foreach (var actor in deathAudioActors)
                if (actor != null) actor.DeathAudioPlayed -= OnDeathAudioPlayed;
            deathAudioActors.Clear();
        }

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
            yield return Wait(CombatantPresentation.GunDrawDuration);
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
            => Play(battle, completed, null);

        // Optional presentation timing. Copy input; rules have already settled this round.
        public void Play(SliceBattle battle, Action completed, IReadOnlyDictionary<int, float> startDelays)
        {
            var delays = new Dictionary<int, float>();
            if (startDelays != null)
                foreach (var pair in startDelays)
                {
                    if (pair.Key < 1 || pair.Key > battle.ParticipantCount || float.IsNaN(pair.Value) ||
                        float.IsInfinity(pair.Value) || pair.Value < 0 || pair.Value > 120)
                        throw new ArgumentException("Presentation delay must be finite, 0–120 seconds, and belong to a participant.");
                    delays.Add(pair.Key, pair.Value);
                }
            // The roster's list can grow or shrink after SetActors (practice mode).
            SetActors(actors);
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
            CaptureResolvedSkills(battle);
            CaptureLightPurifications(battle);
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
            resolution = StartCoroutine(PlaySnapshot(results, defeated, defeatedActors, completed, delays));
        }

        public void PlayInheritedAudioOnly(SliceBattle battle, Action completed)
        {
            SetActors(actors);
            if (resolution != null) StopCoroutine(resolution);
            StopActions();
            CancelGunSelection();
            audioSource.Stop();
            resolutionAudioEndsAt = 0f;
            IsPlaying = true;
            var results = new SliceResolution[battle.LastResults.Count];
            var defeatedActors = new bool[battle.ParticipantCount + 1];
            frozenActors = CaptureFrozen(battle);
            CaptureResolvedSkills(battle);
            CaptureLightPurifications(battle);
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
            ApplyDefeatedSnapshot(defeatedActors);
            yield return Wait(.75f);
            while (PlaybackTime < resolutionAudioEndsAt)
                yield return null;
            IsPlaying = false;
            resolution = null;
            completed?.Invoke();
        }

        public static bool HasInheritedResolutionAudio(SkillId skill) =>
            SkillPresentationRegistry.UsesInheritedAudio(skill);

        public static bool HasFeaturedElementPresentation(SkillId skill) =>
            SkillPresentationRegistry.Supports(skill);

        private IEnumerator PlaySnapshot(SliceResolution[] results, bool[] defeated,
            bool[] defeatedActors, Action completed, IReadOnlyDictionary<int, float> delays)
        {
            int remaining = results.Length;
            for (int i = 0; i < results.Length; i++)
            {
                int index = i;
                bool trapCounter = IsTrapCounter(results[index], results);
                float delay = delays.TryGetValue(results[index].CasterId, out float ownDelay) ? ownDelay : 0f;
                if (results[index].IsIceClash && delays.TryGetValue(results[index].TargetId, out float otherDelay))
                    delay = Mathf.Max(delay, otherDelay);
                actionCoroutines.Add(StartCoroutine(PlayActionAndComplete(
                    PlayTimedAction(results[index], defeated[index], trapCounter,
                        defeatedActors[results[index].CasterId], delay), () => remaining--)));
            }
            yield return new WaitUntil(() => remaining == 0);
            actionCoroutines.Clear();
            ApplyFrozenSnapshot();
            // Area and unanimated skills can kill without an explicit impact target.
            // Reuse the established Hit -> Defeat animation for those actors too.
            ApplyDefeatedSnapshot(defeatedActors);
            yield return Wait(.75f);
            // In batch mode AudioSource.isPlaying can remain true after the clip's expected end.
            // The one-shot audio continues on its own; it need not hold the result screen open.
            while (PlaybackTime < resolutionAudioEndsAt)
                yield return null;
            IsPlaying = false;
            IsGunReady = false;
            resolution = null;
            completed?.Invoke();
        }

        private IEnumerator PlayTimedAction(SliceResolution result, bool defeated, bool trapCounter, bool counterDefeated, float delay)
        {
            for (float elapsed = 0; elapsed < delay; elapsed += FrameDelta) yield return null;
            ActionStarted?.Invoke(result.CasterId);
            if (HasInheritedResolutionAudio(result.SkillId)) PlayOptionalSkillAudio(result.SkillId, "release");
            if (result.Skill == SliceSkill.Energy)
            {
                PlayResolutionAudio(generatedAudio.Resolve(result.SkillId.ToString(), "charge", "battle.charge") ?? clips.Charge, "charge");
                Actor(result.CasterId).PlayCharge();
            }
            yield return PlayAction(result, defeated, trapCounter, counterDefeated);
        }

        private static IEnumerator PlayActionAndComplete(IEnumerator action, Action completed)
        {
            yield return action;
            completed();
        }

        private void ApplyDefeatedSnapshot(bool[] defeatedActors)
        {
            for (int id = 1; id < defeatedActors.Length; id++)
                if (defeatedActors[id]) Actor(id)?.PlayHit(true);
        }

        private static bool IsTrapCounter(SliceResolution result, SliceResolution[] results) =>
            result.ResolutionType == ResolutionType.CounterKill && result.TargetId != 0 &&
            Array.Exists(results, other => other.CasterId == result.TargetId && other.SkillId == SkillId.Trap);

        private IEnumerator PlayInheritedAction(SliceResolution result, bool trapCounter,
            bool counterVictimDefeated, bool targetDefeated)
        {
            var handler = Actor(result.CasterId).Skills.Get(result.SkillId);
            if (handler != null)
                yield return handler.Play(Context(result, targetDefeated, trapCounter, counterVictimDefeated, true));
            else if (((result.Skill == SliceSkill.SingleGun || result.SkillId == SkillId.DoubleBlade) && trapCounter) ||
                (result.Skill == SliceSkill.SingleGun && resolvedSkills.TryGetValue(result.TargetId, out var targetSkill) &&
                    (targetSkill == SkillId.Duang || targetSkill == SkillId.Qing || targetSkill == SkillId.Trap || targetSkill == SkillId.Mirror)))
                yield return PlayAction(result, targetDefeated, trapCounter, counterVictimDefeated);
        }

        private SkillPlaybackContext Context(SliceResolution result, bool targetDefeated,
            bool trapCounter, bool counterDefeated, bool inherited) => new SkillPlaybackContext(
                result, targetDefeated, counterDefeated, trapCounter, inherited, Actor,
                id => frozenActors != null && id > 0 && id < frozenActors.Length && frozenActors[id], PlayOptionalSkillAudio,
                lightPurifications.TryGetValue(result.CasterId, out var victims) && result.SkillId == SkillId.Light ? victims : null,
                resolvedSkills.TryGetValue(result.TargetId, out var targetSkill) ? targetSkill : (SkillId?)null, PresentContact);

        private void PresentContact(SkillContact contact)
        {
            if (contact.TargetId == 0) return;
            var target = Actor(contact.TargetId);
            if (target == null) return;
            if (contact.DefenderSkill == SkillId.Mirror)
            {
                var mirror = (target.Skills.Get(SkillId.Mirror) as MirrorPresentation)?.EnsureCasting();
                var origin = Actor(contact.Result.CasterId);
                bool reflected = contact.Result.ResolutionType == ResolutionType.Reflected;
                mirror?.Strike.Hit(contact.Point,contact.Point-origin.HeadAimPoint,
                    contact.Result.SkillId != SkillId.SingleGun,
                    !reflected && contact.Result.Outcome == SliceOutcome.Hit);
            }
            if (!contact.Authored)
            {
                var origin = Actor(contact.Result.CasterId);
                var effect = SkillContactVfx.Spawn(transform, origin.EffectMaterial, contact,
                    origin.HeadAimPoint - contact.Point, UseUnscaledTime);
                if (effect != null) { contacts.RemoveAll(item => item == null); contacts.Add(effect); }
            }
            // A successful hit must also react on the defending visual, even when the attack has its own impact.
            if (contact.Result.Outcome == SliceOutcome.Hit && contact.Result.TargetId != 0 &&
                contact.Result.ResolutionType != ResolutionType.CounterKill && contact.Result.ResolutionType != ResolutionType.Reflected)
            {
                if (contact.DefenderSkill == SkillId.Trap)
                {
                    var trap = (target.Skills.Get(SkillId.Trap) as TrapPresentation)?.EnsureCasting();
                    trap?.Wall.Shatter(contact.Point);
                }
                else if (contact.DefenderSkill == SkillId.Duang || contact.DefenderSkill == SkillId.Qing ||
                    contact.DefenderSkill == SkillId.DragonShield)
                {
                    // The outcome is already a penetration. Remove the active defense and leave a visible breach.
                    target.Skills.Get(contact.DefenderSkill.Value)?.Cancel();
                    if (contact.Authored)
                    {
                        var origin = Actor(contact.Result.CasterId);
                        var effect = SkillContactVfx.Spawn(transform, origin.EffectMaterial, contact,
                            origin.HeadAimPoint - contact.Point, UseUnscaledTime);
                        if (effect != null) contacts.Add(effect);
                    }
                }
            }
            ContactPresented?.Invoke(contact);
        }

        private void CaptureResolvedSkills(SliceBattle battle)
        {
            resolvedSkills.Clear();
            foreach (var result in battle.LastResults) resolvedSkills[result.CasterId] = result.SkillId;
        }

        // The domain already records why Dark died. Assign each recorded victim to
        // one visual owner, even when multiple Light actions happen simultaneously.
        private void CaptureLightPurifications(SliceBattle battle)
        {
            lightPurifications.Clear();
            int visualOwner = 0;
            foreach (var result in battle.LastClassicResults)
                if (result.SkillId == SkillId.Light && result.Type == ResolutionType.Kill)
                { visualOwner = result.CasterId; break; }
            if (visualOwner == 0) return;
            var victims = new List<SkillPurificationTarget>();
            foreach (var result in battle.LastClassicResults)
                if ((result.SkillId == SkillId.Dark || result.SkillId == SkillId.Trap) && battle.Health(result.CasterId) == 0)
                    foreach (var step in result.Steps)
                        if (step.Code == "light-field-kills-dark" || step.Code == "light-field-kills-trap")
                        { victims.Add(new SkillPurificationTarget(result.CasterId, result.SkillId, Actor(result.CasterId))); break; }
            lightPurifications[visualOwner] = victims.AsReadOnly();
        }

        private IEnumerator PlayAction(SliceResolution result, bool isDefeated,
            bool trapCounter, bool counterVictimDefeated)
        {
            if (result.Skill == SliceSkill.Energy) yield break;
            var handler = Actor(result.CasterId).Skills.Get(result.SkillId);
            if (handler != null)
            {
                yield return handler.Play(Context(result, isDefeated, trapCounter, counterVictimDefeated, false));
                yield break;
            }
            if (result.SkillId == SkillId.DoubleBlade)
            {
                PlayOptionalSkillAudio(result.SkillId, "release", "battle.blade");
                var trapBlade = TrapPresentation.ForTarget(Context(result, isDefeated, trapCounter, counterVictimDefeated, false));
                if (trapBlade != null)
                {
                    trapBlade.KeepAliveFor(3f);
                    yield return new WaitUntil(() => trapBlade == null || trapBlade.Wall.Elapsed >= DarkTrapWall.GrowEnd);
                    if (trapBlade == null) yield break;
                }
                Actor(result.CasterId).PlayDoubleBlade();
                yield return Wait(.55f);
                Context(result, isDefeated, trapCounter, counterVictimDefeated, false)
                    .NotifyContact(result.TargetId == 0 ? Vector3.zero : Actor(result.TargetId).HeadAimPoint, trapCounter);
                if (trapCounter && trapBlade != null)
                {
                    var flight = trapBlade.Counter(trapBlade.PortalCenter, Actor(result.CasterId).HeadAimPoint, false);
                    if (flight == null) yield break;
                    yield return new WaitUntil(() => trapBlade == null || flight.Returned);
                    if (trapBlade != null && flight.Returned) Actor(result.CasterId).PlayHit(counterVictimDefeated);
                    yield break;
                }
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
                    yield return Wait(CombatantPresentation.GunDrawDuration);
                }
                var duang = DuangPresentation.ForBlockedTarget(
                    Context(result, isDefeated, trapCounter, counterVictimDefeated, false), origin.transform.position);
                if (duang != null) duang.HoldOpenUntil(duang.Elapsed + result.ShotCount * .3f);
                var qing = QingPresentation.ForCounterTarget(
                    Context(result, isDefeated, trapCounter, counterVictimDefeated, false), origin.transform.position);
                var trap = TrapPresentation.ForTarget(Context(result, isDefeated, trapCounter, counterVictimDefeated, false));
                if (trap != null)
                {
                    trap.KeepAliveFor(result.ShotCount * 1.6f + 2f);
                    yield return new WaitUntil(() => trap == null || trap.Wall.Elapsed >= DarkTrapWall.GrowEnd);
                    if (trap == null) yield break;
                }
                var mirror = MirrorPresentation.ForDefendingTarget(Context(result,isDefeated,trapCounter,counterVictimDefeated,false));
                if (mirror != null)
                {
                    mirror.Strike.HoldOpenFor(result.ShotCount*.7f+2f);
                    yield return new WaitUntil(() => mirror == null || mirror.Strike.CurrentTime >= 1.1f);
                    if (mirror == null) yield break;
                }
                bool qingCounter = qing != null;
                if (qingCounter)
                {
                    qing.HoldOpenUntil(qing.Elapsed + result.ShotCount * .6f + 1.2f);
                    yield return new WaitUntil(() => qing == null || qing.Elapsed >= QingReflectWall.GrowEnd);
                    if (qing == null) yield break;
                }
                for (int shot = 0; shot < result.ShotCount; shot++)
                {
                    PlayResolutionAudio(generatedAudio.Resolve(result.SkillId.ToString(), "fire", "battle.shot") ?? clips.Shot, "fire");
                    Vector3 from = origin.MuzzleWorldPosition;
                    Vector3 to = result.TargetId == 0 ? from + origin.transform.forward * 5f :
                        trapCounter ? TrapPortalPoint(Actor(result.TargetId)) : Actor(result.TargetId).HeadAimPoint;
                    if (mirror != null) to = mirror.Strike.ContactPoint(to);
                    if (duang != null) to = duang.ContactPoint(to);
                    if (qing != null) to = qing.ContactPoint(to);
                    if (trap != null) to = trap.Wall.ContactPoint(to);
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
                    for (float t = 0; t < .24f; t += FrameDelta)
                    {
                        projectile.transform.position = Vector3.Lerp(from, to, t / .24f);
                        yield return null;
                    }
                    projectile.transform.position = to;
                    PresentContact(new SkillContact(result,
                        resolvedSkills.TryGetValue(result.TargetId, out var defendedBy) ? defendedBy : (SkillId?)null,
                        to, duang != null || qing != null || trap != null || mirror != null || result.Outcome == SliceOutcome.Hit));
                    if (duang != null) duang.Hit(to, false);
                    if (qing != null) qing.HitBullet(to);
                    Destroy(projectile);
                    projectiles.Remove(projectile);
                    if (trapCounter && trap != null)
                    {
                        var flight = trap.Counter(to, origin.HeadAimPoint, true);
                        if (flight == null) yield break;
                        yield return new WaitUntil(() => trap == null || flight.Returned);
                        if (trap == null || !flight.Returned) yield break;
                        origin.PlayImpact(origin.HeadAimPoint, (to - origin.HeadAimPoint).normalized);
                        origin.PlayHit(counterVictimDefeated);
                        continue;
                    }
                    if (trap != null && result.Outcome == SliceOutcome.Hit && shot == 0)
                    {
                        trap.Wall.Shatter(to);
                        yield return new WaitUntil(() => trap == null || trap.Wall.HasShattered);
                        if (trap == null) yield break;
                    }
                    if (qingCounter || (mirror != null && result.ResolutionType == ResolutionType.Reflected))
                    {
                        int returnId = mirror != null ? result.ReflectionTargetId ?? 0 : result.CasterId;
                        if (returnId == 0) continue;
                        Vector3 returnTarget = mirror != null ? MirrorPresentation.ReflectionAim(Context(result,isDefeated,trapCounter,counterVictimDefeated,false)) : from;
                        var reflected = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                        projectiles.Add(reflected);
                        reflected.name = mirror != null ? "Mirror reflected bullet" : "Qing reflected bullet";
                        reflected.transform.SetParent(transform, true);
                        reflected.transform.localScale = new Vector3(.055f, .055f, .27f);
                        reflected.transform.rotation = Quaternion.LookRotation((returnTarget - to).normalized);
                        reflected.transform.position = to;
                        var returnMaterial = qing != null ? qing.ReturnBulletMaterial : projectileMaterial;
                        reflected.GetComponent<Renderer>().sharedMaterial = returnMaterial;
                        Destroy(reflected.GetComponent<Collider>());
                        var returnTrail = reflected.AddComponent<TrailRenderer>();
                        returnTrail.sharedMaterial = returnMaterial;
                        returnTrail.time = .12f;
                        returnTrail.startWidth = .075f;
                        returnTrail.endWidth = 0f;
                        returnTrail.startColor = new Color(1f, .85f, .56f, .95f);
                        returnTrail.endColor = new Color(1f, .53f, .22f, 0f);
                        for (float t = 0; t < .3f; t += FrameDelta)
                        {
                            reflected.transform.position = Vector3.Lerp(to, returnTarget, t / .3f);
                            yield return null;
                        }
                        Destroy(reflected);
                        projectiles.Remove(reflected);
                        if (qing != null) qing.BulletReturned(origin.MuzzleWorldPosition);
                        if (mirror == null || result.ReflectionOutcome == ResolutionType.Kill || result.ReflectionOutcome == ResolutionType.FriendlyHit)
                        {
                            Actor(returnId).PlayImpact(returnTarget, (to - returnTarget).normalized);
                            if (mirror==null) Actor(returnId).PlayHit(counterVictimDefeated);
                        }
                        if (mirror!=null) yield return MirrorPresentation.ResolveArrival(
                            Context(result,isDefeated,trapCounter,counterVictimDefeated,false));
                        continue;
                    }
                    if (result.Outcome == SliceOutcome.Hit && result.TargetId != 0)
                    {
                        PlayOptionalSkillAudio(result.SkillId, "impact", "battle.impact");
                        Actor(result.TargetId).PlayImpact(to, (from-to).normalized);
                    }
                }
                if (result.Outcome == SliceOutcome.Hit && !trapCounter && !qingCounter && mirror == null)
                {
                    Actor(result.TargetId).PlayHit(isDefeated);
                }
        }

        private CombatantPresentation Actor(int id) => actors != null && id > 0 && id <= actors.Count
            ? actors[id - 1].GetComponent<CombatantPresentation>() : id == 1 ? player : enemy;

        private static Vector3 TrapPortalPoint(CombatantPresentation defender) =>
            TrapPresentation.PortalPoint(defender);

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
            resolutionAudioEndsAt = Mathf.Max(resolutionAudioEndsAt, PlaybackTime + clip.length);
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
            lightPurifications.Clear();
            resolvedSkills.Clear();
        }

        private void OnDisable() => Cancel();
        private void OnDestroy() => ClearDeathAudioObservers();

        private void StopActions()
        {
            foreach (var contact in contacts)
                if (contact != null) { contact.gameObject.SetActive(false); Destroy(contact.gameObject); }
            contacts.Clear();
            foreach (var action in actionCoroutines)
                if (action != null) StopCoroutine(action);
            actionCoroutines.Clear();
            foreach (var projectile in projectiles)
                if (projectile != null) Destroy(projectile);
            projectiles.Clear();
        }
    }
}
