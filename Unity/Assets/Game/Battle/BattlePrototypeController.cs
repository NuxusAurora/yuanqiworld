using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using YuanQi.Battle.Core;
using YuanQi.Battle.Resolution;
using YuanQi.Battle.Skills;
using YuanQi3D.UI;
using YuanQi3D.World;

namespace YuanQi3D.Battle
{
    public sealed class BattlePrototypeController : MonoBehaviour
    {
        [SerializeField] private CombatantPresentation playerActor;
        [SerializeField] private CombatantPresentation enemyActor;
        [SerializeField] private BattleAudioLibrary audioLibrary;
        [SerializeField] private Material projectileMaterial;
        private SliceBattle battle;
        private BattleHud hud;
        private BattlePresentationPlayer presentation;
        private int selectedTarget;
        private bool returning;
        private bool revealingActions;
        private string status;
        private BattleOrbitView orbit;
        private HolographicBattleMenu menu;
        private string targetHint = "";
        private int activeSeat = 1;
        private bool newMoonChoice;
        private readonly Dictionary<int, int> gunAllocations = new Dictionary<int, int>();
        public HolographicBattleMenu Menu => menu;
        public BattleOrbitView View => orbit;
        public int SelectedTarget => selectedTarget;
        public SliceBattle CurrentBattle => battle;
        public bool IsPresenting => presentation != null && presentation.IsPlaying;
        public bool IsRevealingActions => revealingActions;

        public void Configure(CombatantPresentation player, CombatantPresentation enemy,
            BattleAudioLibrary audio, Material projectile)
        {
            playerActor = player;
            enemyActor = enemy;
            audioLibrary = audio;
            projectileMaterial = projectile;
        }

        private void Start()
        {
            if (!DuelModeSession.Active && WorldBattleSession.Shared.ActiveEventId == null)
                WorldBattleSession.Shared.Begin("prototype-direct", "WorldPrototype", Vector3.zero);
            battle = DuelModeSession.Active
                ? new SliceBattle(2, true, DuelModeSession.Seed)
                : new SliceBattle();
            presentation = gameObject.AddComponent<BattlePresentationPlayer>();
            presentation.Initialize(playerActor, enemyActor, audioLibrary, projectileMaterial);
            orbit = gameObject.AddComponent<BattleOrbitView>();
            orbit.Initialize(playerActor.transform, enemyActor.transform);
            presentation.SetActors(orbit.Actors);
            menu = new GameObject("Holographic battle menu").AddComponent<HolographicBattleMenu>();
            menu.Initialize(playerActor.transform, SelectCard, RequestRightClickConfirmation, CanShowSkill);
            orbit.Shortcut += menu.ChooseSlot;
            orbit.Back += BackMenu;
            orbit.ConfirmTarget += ConfirmPointedTarget;
            orbit.Toggle += menu.Toggle;
            orbit.EmptyTarget += () => SelectTarget(0);
            orbit.SelfTarget += () => SelectTarget(1);
            orbit.Click += ClickScene;
            if (!DuelModeSession.Active) orbit.ChangeCount += CycleParticipants;
            orbit.NewMoon += BeginNewMoonChoice;
            orbit.Exit += ReturnToWorld;
            orbit.PointerUpdated += UpdatePointer;
            hud = new BattleHud();
            Refresh("玩家1：选择分类展开招式。");
        }

        private void SelectCard(BattleSkillCard card)
        {
            if (card == null)
            {
                gunAllocations.Clear(); selectedTarget = -1;
                orbit.SetTargetLocked(false);
                playerActor.SetGunAimPoint(null);
                presentation.CancelGunSelection();
                playerActor.StopLightPreview();
                playerActor.StopDarkPreview();
                playerActor.StopLightningPreview();
                playerActor.StopThunderboltPreview();
                playerActor.StopTrapPreview();
                playerActor.StopIcePreview();
                return;
            }
            if (!CanSelect) return;
            if ((battle.Phase == SlicePhase.SecondaryChoice || newMoonChoice) &&
                (!Enum.TryParse(card.id, out SkillId choice) || !SecondaryElementRules.IsAllowed(choice)))
            { menu.OpenCategory(BattleCardCategory.Element); Refresh("这里只能选择允许的初级或高级元素招式。"); return; }
            gunAllocations.Clear();
            selectedTarget = !card.others && card.empty ? 0 : -1;
            orbit.SetTargetLocked(false);
            playerActor.SetGunAimPoint(null);
            playerActor.StopLightPreview();
            playerActor.StopDarkPreview();
            playerActor.StopLightningPreview();
            playerActor.StopThunderboltPreview();
            playerActor.StopTrapPreview();
            playerActor.StopIcePreview();
            if (battle.GetSkill(card.id).IsGun && battle.Phase != SlicePhase.SecondaryChoice && !newMoonChoice)
                presentation.PrepareGunSelection();
            else presentation.CancelGunSelection();
            if (card.id == SkillId.Light.ToString()) playerActor.PreviewLight();
            if (card.id == SkillId.Dark.ToString()) playerActor.PreviewDark();
            if (card.id == SkillId.Lightning.ToString()) playerActor.PreviewLightning();
            if (card.id == SkillId.Thunderbolt.ToString()) playerActor.PreviewThunderbolt();
            if (card.id == SkillId.Trap.ToString()) playerActor.PreviewTrap();
            if (card.id == SkillId.Ice.ToString()) playerActor.PreviewIce();
            Refresh($"玩家{activeSeat} 已选 {card.title} · " + (selectedTarget == 0 ? "目标：对空" : "转头瞄准对手，点击锁定目标"));
        }
        private bool CanShowSkill(BattleSkillCard card)
        {
            if (!CanSelect || !Enum.TryParse(card.id, out SkillId skillId)) return false;
            if (battle.Phase == SlicePhase.SecondaryChoice || newMoonChoice)
            {
                if (!SecondaryElementRules.IsAllowed(skillId) ||
                    !battle.Classic.State.GetPlayer(activeSeat).AllowsSkill(skillId)) return false;
                if (battle.Phase == SlicePhase.SecondaryChoice) return true;
                var spec = battle.GetSkill(card.id);
                return Enumerable.Range(0, battle.ParticipantCount + 1).Any(target =>
                    battle.Classic.ValidateTarget(activeSeat, skillId,
                        !spec.RequiresTargetSelection || target == 0
                            ? TargetSelection.Empty : TargetSelection.ForPlayer(target)).IsValid);
            }
            return Enumerable.Range(0, battle.ParticipantCount + 1)
                .Any(target => battle.CanConfirm(activeSeat, card.id, target).IsValid);
        }
        public void SelectTarget(int target)
        {
            if (!CanSelect || menu.Selection == null) return;
            if (target < 0 || target > orbit.ParticipantCount || !menu.Selection.AllowsTarget(target, activeSeat) ||
                (target > 0 && (battle.Health(target) <= 0 || battle.IsFrozen(target))))
            { Refresh("这个招式不能选择该目标。"); return; }
            var skill = battle.GetSkill(menu.Selection.id);
            if (!newMoonChoice && skill.IsGun && skill.SalvoCount > 1 && target > 0)
            {
                int assigned = gunAllocations.Values.Sum();
                if (assigned >= skill.SalvoCount) { Refresh("枪数已分配完；按 Q 取消锁定后可重新选择。"); return; }
                gunAllocations[target] = gunAllocations.TryGetValue(target, out int shots) ? shots + 1 : 1;
                selectedTarget = target;
                orbit.SetTargetLocked(assigned + 1 == skill.SalvoCount,
                    assigned + 1 == skill.SalvoCount ? orbit.Actors[target - 1] : null, true);
                playerActor.SetGunAimPoint(orbit.LockedAimPoint);
                Refresh($"{menu.Selection.title} 已分配 {assigned + 1}/{skill.SalvoCount} 发 · " +
                    (orbit.TargetLocked ? "对准最后锁定的人物右键确认" : "继续转头并逐发点击目标"));
                return;
            }
            gunAllocations.Clear();
            selectedTarget = target;
            orbit.SetTargetLocked(target > 1, target > 1 ? orbit.Actors[target - 1] : null, skill.IsGun);
            playerActor.SetGunAimPoint(orbit.LockedAimPoint);
            Refresh($"{menu.Selection.title} → {TargetName(target)} · " +
                (target > 1 ? "对准锁定人物右键确认，Q 取消锁定" : "按右键确认"));
        }
        private void RequestRightClickConfirmation()
        {
            if (selectedTarget < 0) Refresh("请先瞄准并点击目标锁定。");
            else if (selectedTarget > 1) Refresh("请保持准星对准锁定人物，按右键确认行动。");
            else Refresh("当前目标无需瞄准人物，按右键确认行动。");
        }
        private void ConfirmPointedTarget() => ConfirmLockedTarget(orbit.TargetUnderRay(orbit.AimRay));
        public bool ConfirmLockedTarget(int pointedTarget)
        {
            if (!CanSelect || menu.Selection == null || selectedTarget < 0) return false;
            if (selectedTarget > 1 && pointedTarget != selectedTarget)
            {
                Refresh($"请将准星对准已锁定的{TargetName(selectedTarget)}再按右键确认。");
                return false;
            }
            var phase = battle.Phase;
            int actions = battle.Classic.State.Actions.Count;
            ConfirmSelection();
            return battle.Phase != phase || battle.Classic.State.Actions.Count != actions;
        }
        public void ConfirmSelection()
        {
            if (returning || IsPresenting || revealingActions) return;
            if (battle.Phase == SlicePhase.BattleEnd) { ReturnToWorld(); return; }
            if (battle.Phase == SlicePhase.ShowingResult) { AdvanceResult(); return; }
            var card = menu.Selection;
            if (card == null) { Refresh("先选择一张招式卡。"); return; }
            if (battle.Phase == SlicePhase.SecondaryChoice)
            {
                try { battle.ConfirmMysteryChoice(activeSeat, card.id); AfterAction(); }
                catch (InvalidOperationException exception) { Refresh(exception.Message); }
                return;
            }
            if (selectedTarget < 0) { Refresh("请瞄准对手点击锁定，或按 0 选择对空。"); return; }
            if (newMoonChoice)
            {
                try { battle.ConfirmNewMoonAction(activeSeat, card.id, selectedTarget); newMoonChoice = false; AfterAction(); }
                catch (InvalidOperationException exception) { Refresh(exception.Message); }
                return;
            }
            var skill = battle.GetSkill(card.id);
            if (skill.IsGun && skill.SalvoCount > 1 && selectedTarget != 0)
            {
                if (gunAllocations.Values.Sum() != skill.SalvoCount)
                { Refresh($"还需分配 {skill.SalvoCount - gunAllocations.Values.Sum()} 发。"); return; }
                try
                {
                    battle.ConfirmGun(activeSeat, card.id, gunAllocations.Select(pair => new GunTargetAllocation(pair.Key, pair.Value)).ToArray());
                    AfterAction();
                }
                catch (InvalidOperationException exception) { Refresh(exception.Message); }
                return;
            }
            ConfirmAction(card.id, selectedTarget);
        }
        public void CycleParticipants()
        {
            if (DuelModeSession.Active) return;
            if (!CanSelect || battle.Round != 1 || battle.Classic.State.Actions.Count > 0 || activeSeat != 1) return;
            playerActor.StopIcePreview();
            orbit.SetParticipantCount(orbit.ParticipantCount == 6 ? 2 : orbit.ParticipantCount + 1);
            battle.SetParticipantCount(orbit.ParticipantCount);
            selectedTarget = -1;
            orbit.SetTargetLocked(false);
            playerActor.SetGunAimPoint(null);
            menu.ShowCategories();
            Refresh($"单人练习：玩家对 {orbit.ParticipantCount - 1} 名电脑，行动统一结算。");
        }
        private string TargetName(int target) => target == 0 ? "对空" : target == activeSeat ? "自己" : "玩家" + target;
        private void ClickScene()
        {
            if (battle != null && (battle.Phase == SlicePhase.ShowingResult || battle.Phase == SlicePhase.BattleEnd))
            { ConfirmSelection(); return; }
            if (!CanSelect) return;
            if (menu.Click()) return;
            int target = orbit.TargetUnderRay(orbit.AimRay);
            if (target > 0) SelectTarget(target);
        }
        private void UpdatePointer()
        {
            if (menu == null || hud == null) return;
            orbit.SetGunAim(presentation.GunAimActive);
            if (presentation.GunAimActive)
                playerActor.SetGunAimPoint(orbit.TargetLocked ? orbit.LockedAimPoint : orbit.AimRay.GetPoint(20f));
            menu.InputEnabled = CanSelect;
            bool overCard = menu.Point(orbit.AimRay);
            int target = overCard ? -1 : orbit.TargetUnderRay(orbit.AimRay);
            orbit.HighlightTarget(menu.Selection != null ? selectedTarget : -1, target);
            targetHint = target > 0 && (menu.Selection == null || selectedTarget != target) ? TargetName(target) + " · 点击锁定" :
                selectedTarget > 1 && menu.Selection != null ? "已锁定：" + TargetName(selectedTarget) + " · 右键确认 / Q 取消" :
                selectedTarget >= 0 && menu.Selection != null ? "目标：" + TargetName(selectedTarget) + " · 右键确认" : "";
            hud.Render(battle, status, IsPresenting, orbit, targetHint);
        }

        private bool CanSelect => !returning && !IsPresenting && battle != null &&
            !revealingActions &&
            (battle.Phase == SlicePhase.PlayerInput || battle.Phase == SlicePhase.WaitingForActions || battle.Phase == SlicePhase.SecondaryChoice) &&
            battle.CurrentInputPlayerId == activeSeat;

        public bool ConfirmPlayerAction(SliceSkill skill, int targetId) => ConfirmAction(skill.ToString(), targetId);

        public bool ConfirmAction(string skillName, int targetId)
        {
            if (!CanSelect) return false;
            var validation = battle.CanConfirm(activeSeat, skillName, targetId);
            if (!validation.IsValid)
            {
                Refresh(validation.Reason);
                return false;
            }
            battle.Confirm(activeSeat, skillName, targetId);
            if (!battle.GetSkill(skillName).IsGun) presentation.CancelGunSelection();
            AfterAction();
            return true;
        }

        private void AfterAction()
        {
            gunAllocations.Clear();
            selectedTarget = -1;
            if (battle.Phase == SlicePhase.WaitingForActions)
                battle.SubmitComputerActions();
            if (battle.Phase == SlicePhase.ShowingResult)
            {
                menu.Hide();
                menu.InputEnabled = false;
                bool slicePresentation = battle.ParticipantCount == 2 && battle.LastResults.Count == 2 &&
                    (battle.LastResults.All(result => result.Skill != SliceSkill.Other || result.SkillId == SkillId.DoubleBlade) ||
                     battle.LastResults.Any(result => result.Skill == SliceSkill.SingleGun ||
                         (result.CasterId == activeSeat && result.Skill == SliceSkill.Energy) ||
                         BattlePresentationPlayer.HasFeaturedElementPresentation(result.SkillId)));
                bool inheritedAudio = battle.LastResults.Any(result =>
                    BattlePresentationPlayer.HasFeaturedElementPresentation(result.SkillId));
                if (slicePresentation) presentation.Play(battle, AdvanceResult);
                else if (inheritedAudio) presentation.PlayInheritedAudioOnly(battle, AdvanceResult);
                Refresh(DescribeResult());
                if (!slicePresentation && !inheritedAudio)
                {
                    presentation.CancelGunSelection();
                    StartCoroutine(AutoAdvanceResult(battle.Round));
                }
                return;
            }
            if (battle.Phase == SlicePhase.SecondaryChoice)
            {
                if (battle.MysteryRevealPending)
                {
                    StartCoroutine(RevealActionsThenChoose());
                    return;
                }
                menu.OpenCategory(BattleCardCategory.Element);
                Refresh($"玩家{activeSeat}：神秘变化，选择初级或高级元素。");
            }
            else Refresh("等待电脑行动结算。");
        }

        private IEnumerator RevealActionsThenChoose()
        {
            revealingActions = true;
            menu.Hide();
            menu.InputEnabled = false;
            Refresh("所有玩家主招式已公开 · 即将进入神秘变化阶段");
            yield return new WaitForSecondsRealtime(1.2f);
            if (returning || battle == null || battle.Phase != SlicePhase.SecondaryChoice)
            {
                revealingActions = false;
                yield break;
            }
            battle.OpenMysteryChoiceStage();
            revealingActions = false;
            if (battle.Phase == SlicePhase.ShowingResult)
            {
                AfterAction();
                yield break;
            }
            menu.InputEnabled = CanSelect;
            menu.OpenCategory(BattleCardCategory.Element);
            Refresh($"玩家{activeSeat}：神秘变化，选择初级或高级元素。");
        }

        private IEnumerator AutoAdvanceResult(int resultRound)
        {
            yield return new WaitForSeconds(.9f);
            if (battle != null && battle.Round == resultRound && battle.Phase == SlicePhase.ShowingResult)
                AdvanceResult();
        }

        public void BeginNewMoonChoice()
        {
            if (!CanSelect || battle.Phase == SlicePhase.SecondaryChoice) return;
            if (battle.Classic.State.GetPlayer(activeSeat).NewMoonSlots <= 0)
            { Refresh("当前没有可用的新月槽。"); return; }
            newMoonChoice = true;
            selectedTarget = -1;
            orbit.SetTargetLocked(false);
            playerActor.SetGunAimPoint(null);
            menu.OpenCategory(BattleCardCategory.Element);
            Refresh("新月槽：选择初级或高级元素招式。");
        }

        private void BackMenu()
        {
            if (orbit.TargetLocked && menu.Selection != null)
            {
                gunAllocations.Clear();
                selectedTarget = -1;
                orbit.SetTargetLocked(false);
                playerActor.SetGunAimPoint(null);
                Refresh($"{menu.Selection.title}：锁定已取消，可继续转头选择目标。");
                return;
            }
            if (newMoonChoice)
            {
                newMoonChoice = false;
                selectedTarget = -1;
                menu.ShowCategories();
                Refresh("已取消新月槽选择。");
            }
            else if (battle != null && battle.Phase == SlicePhase.SecondaryChoice)
            {
                if (menu.Level == BattleMenuLevel.Skills) menu.OpenCategory(BattleCardCategory.Element);
                else menu.Back();
            }
            else menu.Back();
        }

        public void AdvanceResult()
        {
            if (returning || IsPresenting || battle == null || battle.Phase != SlicePhase.ShowingResult) return;
            battle.Advance();
            presentation?.SyncFrozen(battle);
            newMoonChoice = false;
            orbit.SetTargetLocked(false);
            playerActor.SetGunAimPoint(null);
            if (battle.Phase == SlicePhase.SecondaryChoice)
            {
                AfterAction();
                return;
            }
            if (menu != null && battle.Phase == SlicePhase.PlayerInput)
            {
                menu.InputEnabled = true;
                menu.ShowCategories();
            }
            if (DuelModeSession.Active && battle.Phase == SlicePhase.BattleEnd)
            {
                string outcome = battle.WinnerId == 1 ? "胜利" :
                    battle.WinnerId == 2 ? "战败" : "平局";
                Refresh($"{outcome} · 按 R 再战，点击画面返回房间");
                return;
            }
            Refresh(battle.Phase == SlicePhase.BattleEnd
                ? (battle.WinnerId == 1 ? "胜利 · 点击画面返回世界" : "战败 · 点击画面返回世界")
                : battle.Phase == SlicePhase.ShowingResult ? DescribeResult() : $"第 {battle.Round} 局 · 选择分类、招式与目标。");
            if (battle.Phase == SlicePhase.ShowingResult)
                StartCoroutine(AutoAdvanceResult(battle.Round));
        }

        public void ReturnToWorld()
        {
            if (returning) return;
            if (DuelModeSession.Active)
            {
                if (!Application.CanStreamedLevelBeLoaded("MainRoom")) return;
                returning = true;
                if (orbit != null) orbit.enabled = false;
                presentation?.Cancel();
                DuelModeSession.End();
                SceneManager.LoadSceneAsync("MainRoom");
                return;
            }
            var session = WorldBattleSession.Shared;
            string scene = session.ReturnSceneName ?? "WorldPrototype";
            if (!Application.CanStreamedLevelBeLoaded(scene))
            {
                Refresh($"无法返回场景：{scene}，请检查构建场景配置。");
                return;
            }
            try
            {
                var operation = SceneManager.LoadSceneAsync(scene);
                if (operation == null) return;
                returning = true;
                if (orbit != null) orbit.enabled = false;
                presentation?.Cancel();
                if (session.ActiveEventId != null)
                {
                    if (battle != null && battle.Phase == SlicePhase.BattleEnd)
                        session.Complete(session.ActiveEventId, battle.WinnerId == 1 ? BattleReturnResult.Victory : BattleReturnResult.Defeat);
                    else session.Abort(session.ActiveEventId);
                }
                Refresh("正在返回世界…");
            }
            catch (Exception exception) { Refresh($"返回失败：{exception.Message}"); }
        }

        private string DescribeResult()
        {
            if (battle.LastClassicResults.Count == 0) return "本局没有产生行动结果。";
            var own = battle.LastClassicResults.FirstOrDefault(result => result.CasterId == 1);
            string action = own == null ? "无行动" : battle.GetSkill(own.SkillId.ToString()).DisplayName;
            string outcome = own == null ? "无效果" : ResultLabel(own.Type);
            int[] defeated = battle.Classic.State.Players.Where(player => !player.Alive).Select(player => player.PlayerId).ToArray();
            return $"本局：{action} · {outcome}" +
                (defeated.Length > 0 ? "；出局：" + string.Join("、", defeated.Select(id => "玩家" + id)) : "；各席行动见右侧");
        }

        private static string ResultLabel(ResolutionType type)
        {
            switch (type)
            {
                case ResolutionType.Kill: return "击杀";
                case ResolutionType.CounterKill: return "反杀";
                case ResolutionType.Blocked: return "格挡";
                case ResolutionType.Reflected: return "反弹";
                case ResolutionType.StatusApplied: return "施加状态";
                case ResolutionType.EmptyTarget: return "对空";
                case ResolutionType.FriendlyHit: return "队友命中";
                case ResolutionType.Unresolved: return "规则未定";
                case ResolutionType.Invalid: return "行动无效";
                default: return "无伤害";
            }
        }

        private void Refresh(string message)
        {
            status = message;
            if (battle != null && orbit != null) hud?.Render(battle, message, IsPresenting, orbit, targetHint);
        }

        private void OnDestroy()
        {
            hud?.Dispose();
            if (menu != null) Destroy(menu.gameObject);
        }

        private void Update()
        {
            if (DuelModeSession.Active && !returning && battle != null &&
                battle.Phase == SlicePhase.BattleEnd && Keyboard.current?.rKey.wasPressedThisFrame == true)
                Rematch();
        }

        public void Rematch()
        {
            if (!DuelModeSession.Active || returning || battle == null ||
                battle.Phase != SlicePhase.BattleEnd) return;
            returning = true;
            presentation?.Cancel();
            DuelModeSession.BeginNew();
            SceneManager.LoadSceneAsync("BattlePrototype");
        }
    }
}
