using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using YuanQi.Battle.Core;
using YuanQi.Battle.Rules;
using YuanQi.Battle.Skills;
using YuanQi3D.Adventure;
using YuanQi3D.Battle;
using YuanQi3D.Common;
using YuanQi3D.World;

namespace YuanQi3D.Flow
{
    public enum AdventureMode { Arrival, World, Scanning, Turn, Respawning }

    /// <summary>Scene composition only: connects world commands, rules, presentation and navigation.</summary>
    [DefaultExecutionOrder(100)]
    public sealed class AdventureCombatController : MonoBehaviour
    {
        public WorldPrototypeController world;
        public BeachAdventure beach;
        public Transform boat;
        public CombatantPresentation actor;
        public AdventureGuard[] guards;
        public BattleAudioLibrary audioLibrary;
        public Material projectileMaterial;
        [Range(.01f,.3f)] public float deadEyeScale = .08f;
        private Camera view;
        private AdventureSession session;
        private AdventureWeapons weapons;
        private AdventureHud hud;
        private AdventureTimeScope clock;
        private AdventureTarget human;
        private BattlePrototypeController round;
        private readonly List<AdventureGuard> participants = new List<AdventureGuard>();
        private Vector3 cameraPosition;
        private Quaternion cameraRotation;
        private float normalFov;
        private bool ready, disposed;
        private bool waitForVRelease;
        private AdventureSaveStore saveStore;
        private float nextSave;
        private string notice = "前往港口 · 小船可补给";
        private float noticeUntil;
        public AdventureMode Mode { get; private set; } = AdventureMode.Arrival;
        public AdventureResources ResourcesState => session?.Resources;
        public AdventureWeapons Weapons => weapons;
        public BattlePrototypeController Round => round;
        public bool NearBoat => boat != null && Vector3.Distance(world.transform.position, boat.position) < 6f;
        public IReadOnlyList<AdventureGuard> Participants => participants;

        private void Start()
        {
            view = Camera.main; normalFov = view.fieldOfView;
            session = AdventureSession.Current; clock = new AdventureTimeScope();
            saveStore = new AdventureSaveStore(AdventureSaveStore.DefaultDirectory);
            if (session.Slot > 0 && session.HasPosition && beach.arrival != null) beach.arrival.ResumeAtLanding();
            human = world.GetComponent<AdventureTarget>() ?? world.gameObject.AddComponent<AdventureTarget>();
            human.Bind(false, () => session.Resources.Health, TakeDamage);
            foreach (var guard in guards)
            {
                session.Guards.TryGetValue(guard.ProgressId, out var snapshot);
                guard.Initialize(human, projectileMaterial, audioLibrary.Shot, snapshot);
                guard.Suspended = true;
            }
            weapons = world.gameObject.AddComponent<AdventureWeapons>();
            weapons.Initialize(session.Resources, human, actor, guards, projectileMaterial, audioLibrary.Shot,
                YuanQi3D.Audio.GeneratedAudioCatalog.Load().Resolve("SingleGun", "prepare", "battle.selection") ?? audioLibrary.Selection);
            weapons.Feedback += Notify; hud = new AdventureHud();
            world.AdditionalHelp = "F   拔刀 / 收刀     左键   攻击\n按住右键   瞄准 / 死神之眼\nR   切换射击资源     V   环视\nE   补给 / 继续故事     B   返回主房间";
            world.HudObjective = "沿海岸前往港口";
            beach.Returning += SaveProgress;
        }
        private void Update()
        {
            if (session == null) return;
            if (!ready)
            {
                if (beach.arrival != null && !beach.arrival.Completed) return;
                ready = true;
                if (session.HasPosition)
                { PlacePlayer(session.Position, session.Rotation); world.RestoreView(session.ViewAngles, session.ViewDistance, true); }
                EnterWorld();
                SaveProgress();
            }
            if (Mode == AdventureMode.World)
            {
                session.Resources.TickWorld(Time.deltaTime);
                beach.NearbyInteraction = NearBoat;
                bool input = world.MouseControlActive && Cursor.lockState == CursorLockMode.Locked && Application.isFocused;
                var mouse = Mouse.current; var keyboard = Keyboard.current;
                if (keyboard == null || !keyboard.vKey.isPressed) waitForVRelease = false;
                bool aiming = input && mouse != null && mouse.rightButton.isPressed;
                var ray = view.ViewportPointToRay(new Vector3(.5f,.5f));
                Vector3 aim = ray.GetPoint(150);
                foreach (var hit in Physics.RaycastAll(ray, 150, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore).OrderBy(h=>h.distance))
                    if (!hit.transform.IsChildOf(world.transform) && hit.transform != world.transform) { aim = hit.point; break; }
                weapons.SetAim(aiming, aim);
                clock.SetScale(weapons.Aiming ? deadEyeScale : 1f);
                world.ResponsiveCamera = weapons.Aiming;
                view.fieldOfView = Mathf.Lerp(view.fieldOfView, weapons.Aiming ? 42f : normalFov, 1f - Mathf.Exp(-10 * Time.unscaledDeltaTime));
                if (aiming)
                {
                    Vector3 forward = Vector3.ProjectOnPlane(ray.direction, Vector3.up);
                    if (forward.sqrMagnitude > .01f) world.transform.rotation = Quaternion.LookRotation(forward);
                }
                if (input && keyboard != null)
                {
                    if (keyboard.rKey.wasPressedThisFrame) session.Resources.ToggleShotMode();
                    if (keyboard.fKey.wasPressedThisFrame) weapons.ToggleBlade();
                    if (keyboard.eKey.wasPressedThisFrame && NearBoat) Refill();
                    if (!waitForVRelease && keyboard.vKey.wasPressedThisFrame) BeginScan();
                }
                if (Mode == AdventureMode.World && input && mouse != null && mouse.leftButton.wasPressedThisFrame) weapons.Attack();
                if (Time.unscaledTime >= nextSave) SaveProgress();
            }
            hud.Render(session.Resources.Snapshot, Mode == AdventureMode.World ? "探索" : Mode == AdventureMode.Scanning ? "环视中 · 世界已冻结" : "倒下了 · 正在返回小船",
                weapons.Aiming, NearBoat, Time.unscaledTime < noticeUntil ? notice : Mode == AdventureMode.Scanning ? "寻找环视中可见的敌人…" : "",
                Mode != AdventureMode.Turn && Mode != AdventureMode.Arrival, beach.ReadingStory);
        }
        public void Notify(string text) { notice = text; noticeUntil = Time.unscaledTime + 3f; }
        public bool Refill()
        {
            if (Mode != AdventureMode.World || !NearBoat) return false;
            session.Resources.Refill(); Notify("小船补给完成 · 元气、储备、子弹和刀已补满"); SaveProgress(); return true;
        }
        public bool BeginScan()
        {
            if (Mode != AdventureMode.World || !session.Resources.Alive) return false;
            Mode = AdventureMode.Scanning; weapons.Suspend(); FreezeWorld();
            cameraPosition = view.transform.position; cameraRotation = view.transform.rotation;
            view.fieldOfView = normalFov;
            participants.Clear(); StartCoroutine(Scan()); return true;
        }
        private void FreezeWorld()
        {
            clock.SetScale(0); world.SuspendControl(true, true); beach.ActivityLocked = true;
            foreach (var guard in guards) guard.Suspended = true;
        }
        private IEnumerator Scan()
        {
            Vector2 angles = world.ViewAngles; var settings = new OrbitCameraSettings();
            for (float t = 0; t < 2f; t += Time.unscaledDeltaTime)
            {
                Vector2 current = new Vector2(angles.x + t * 180f, angles.y);
                Vector3 pivot = settings.Target(world.transform.position, current);
                Vector3 desired = pivot + settings.Offset(current, world.ViewDistance);
                Vector3 delta = desired - pivot; float distance = delta.magnitude;
                foreach (var hit in Physics.SphereCastAll(pivot,.18f,delta.normalized,distance,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                    if (!hit.transform.IsChildOf(world.transform) && hit.transform != world.transform) distance = Mathf.Min(distance, Mathf.Max(.25f,hit.distance-.1f));
                view.transform.position = pivot + delta.normalized * distance; view.transform.LookAt(pivot);
                foreach (var guard in guards)
                    if (!participants.Contains(guard) && AdventureSight.Visible(view, guard.Target, world.transform)) participants.Add(guard);
                yield return null;
            }
            view.transform.SetPositionAndRotation(cameraPosition,cameraRotation);
            if (participants.Count == 0) { EnterWorld(); Notify("环视范围内没有可见敌人"); yield break; }
            try { EnterRound(); }
            catch (Exception error)
            {
                Debug.LogException(error);
                if (round != null) Destroy(round.gameObject);
                round = null; EnterWorld(); Notify("战斗启动失败，已恢复探索");
            }
        }
        private void EnterRound()
        {
            var actors = new List<Transform> { world.transform };
            actors.AddRange(participants.Select(g => g.transform));
            var setups = new List<BattleParticipantSetup> {
                new BattleParticipantSetup("零",1,session.Resources.Health,session.Resources.Energy,
                    allowedSkills:AdventureLoadout.Player,energyCapacity:session.Resources.Capacity) };
            setups.AddRange(participants.Select(g => new BattleParticipantSetup("港口守卫",2,g.Health,g.Energy,allowedSkills:AdventureLoadout.Guard)));
            var skills = UnityEngine.Resources.Load<SkillDatabase>("Classic/SkillDatabase");
            var rules = UnityEngine.Resources.Load<PropertyRuleDatabase>("Classic/ClassicPropertyRules").ToRuleSet();
            var battle = new SliceBattle(skills,rules,new AdventureBattleComputer(skills,ValidateSpace),setups,ValidateSpace);
            clock.AnimateRound(actors);
            round = new GameObject("In-place adventure round").AddComponent<BattlePrototypeController>();
            round.ConfigureInPlace(battle,actors,audioLibrary,projectileMaterial,world.ViewAngles,world.ViewDistance,SyncRound,LeaveRound);
            Mode = AdventureMode.Turn;
        }
        private SliceValidation ValidateSpace(int caster, SkillId skill, int target)
        {
            if (target == 0) return new SliceValidation(true,null);
            Transform origin = caster == 1 ? world.transform : participants[caster-2].transform;
            Transform destination = target == 1 ? world.transform : participants[target-2].transform;
            if (skill == SkillId.DoubleBlade && Vector3.Distance(origin.position,destination.position) > 3f)
                return new SliceValidation(false,"双刀需要靠近目标（3 米内）");
            if (!AdventureSight.Clear(origin.position+Vector3.up*1.3f,destination.position+Vector3.up*1.3f,origin,destination))
                return new SliceValidation(false,"目标被障碍物遮挡");
            return new SliceValidation(true,null);
        }
        private void SyncRound(SliceBattle battle)
        {
            session.Resources.ApplyBattle(battle.Health(1),battle.Energy(1));
            for (int i=0;i<participants.Count;i++) participants[i].ApplyBattle(battle.Health(i+2),battle.Energy(i+2));
        }
        private void LeaveRound(SliceBattle battle)
        {
            SyncRound(battle);
            if (round != null)
            {
                if (round.View != null) world.RestoreView(round.View.Angles,round.View.Distance);
                round.gameObject.SetActive(false); Destroy(round.gameObject); round = null;
            }
            clock.RestoreActors();
            if (!session.Resources.Alive) { StartCoroutine(Respawn()); return; }
            EnterWorld();
            SaveProgress();
        }
        private void EnterWorld()
        {
            clock.RestoreActors(); clock.SetScale(1);
            Mode = AdventureMode.World; beach.ActivityLocked = false;
            // Battle input callbacks run before Update. Do not consume the same V press twice.
            waitForVRelease = Keyboard.current != null && Keyboard.current.vKey.isPressed;
            world.SuspendControl(false, true); world.CaptureMouseControl(); world.ResponsiveCamera = false;
            view.fieldOfView = normalFov;
            foreach (var guard in guards) guard.Suspended = false;
        }
        private void TakeDamage(int damage)
        {
            if (Mode != AdventureMode.World || !session.Resources.Alive) return;
            session.Resources.Damage(damage); actor.PlayHit(!session.Resources.Alive);
            if (!session.Resources.Alive) StartCoroutine(Respawn());
        }
        private IEnumerator Respawn()
        {
            Mode = AdventureMode.Respawning; weapons.Suspend();
            actor.PlayHit(true);
            world.SuspendControl(true); beach.ActivityLocked = true; clock.SetScale(1);
            foreach (var guard in guards) guard.Suspended = true;
            foreach (var bullet in FindObjectsByType<AdventureProjectile>(FindObjectsSortMode.None)) Destroy(bullet.gameObject);
            Notify("生命耗尽 · 返回小船重新开始");
            yield return new WaitForSecondsRealtime(1.5f);
            while (actor.DeathAudioRemaining > 0f) yield return null;
            session.Resources.Respawn(); session.Guards.Clear();
            actor.ResetForWorld(); PlacePlayer(beach.landing,Quaternion.Euler(0,45,0));
            world.RestoreView(new Vector2(45,10),3f,true);
            foreach (var guard in guards) guard.ResetGuard();
            EnterWorld(); Notify("已在小船旁重生 · 资源已补满");
            SaveProgress();
        }
        private void PlacePlayer(Vector3 position,Quaternion rotation)
        {
            var body = world.GetComponent<CharacterController>(); bool enabled = body.enabled;
            body.enabled = false; world.transform.SetPositionAndRotation(position,rotation); body.enabled = enabled;
        }
        private void OnDestroy()
        {
            if (disposed) return; disposed = true;
            SaveProgress();
            if (beach != null) beach.Returning -= SaveProgress;
            if (weapons != null) weapons.Feedback -= Notify;
            if (round != null) Destroy(round.gameObject);
            clock?.Dispose(); hud?.Dispose();
            if (view != null) view.fieldOfView = normalFov;
        }
        private void OnApplicationQuit() => SaveProgress();
        private void OnApplicationPause(bool paused) { if (paused) SaveProgress(); }
        private void OnApplicationFocus(bool focused) { if (!focused) SaveProgress(); }
        public bool SaveProgress()
        {
            nextSave = Time.unscaledTime + 10f;
            if (ready && Mode == AdventureMode.World && session != null && session.Resources.Alive && world != null)
            {
                session.SavePlayer(world.transform.position,world.transform.rotation,world.ViewAngles,world.ViewDistance);
                foreach (var guard in guards) if (guard != null) session.Guards[guard.ProgressId] = guard.Capture();
                if (session.Slot != 0)
                {
                    try { saveStore.Save(session); }
                    catch (Exception e) { Notify("存档失败 · " + e.Message); Debug.LogWarning("Adventure save failed: " + e.Message); return false; }
                }
                return true;
            }
            return false;
        }
    }
}
