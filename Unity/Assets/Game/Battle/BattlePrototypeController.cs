using System;
using UnityEngine;
using UnityEngine.SceneManagement;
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
        private string status;
        private BattleOrbitView orbit;
        private HolographicBattleMenu menu;
        private string targetHint = "";
        public HolographicBattleMenu Menu => menu;
        public BattleOrbitView View => orbit;
        public int SelectedTarget => selectedTarget;
        public SliceBattle CurrentBattle => battle;
        public bool IsPresenting => presentation != null && presentation.IsPlaying;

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
            if (WorldBattleSession.Shared.ActiveEventId == null)
                WorldBattleSession.Shared.Begin("prototype-direct", "WorldPrototype", Vector3.zero);
            battle = new SliceBattle();
            presentation = gameObject.AddComponent<BattlePresentationPlayer>();
            presentation.Initialize(playerActor, enemyActor, audioLibrary, projectileMaterial);
            orbit = gameObject.AddComponent<BattleOrbitView>();
            orbit.Initialize(playerActor.transform, enemyActor.transform);
            menu = new GameObject("Holographic battle menu").AddComponent<HolographicBattleMenu>();
            menu.Initialize(playerActor.transform, SelectCard, ConfirmSelection);
            orbit.Shortcut += menu.ChooseSlot;
            orbit.Back += menu.Back;
            orbit.Toggle += menu.Toggle;
            orbit.Confirm += ConfirmSelection;
            orbit.EmptyTarget += () => SelectTarget(0);
            orbit.SelfTarget += () => SelectTarget(1);
            orbit.Click += ClickScene;
            orbit.ChangeCount += CycleParticipants;
            orbit.Exit += ReturnToWorld;
            orbit.PointerUpdated += UpdatePointer;
            hud = new BattleHud();
            Refresh("选择分类展开招式 · 个人技能预留为空。");
        }

        private void SelectCard(BattleSkillCard card)
        {
            if (!CanSelect) return;
            selectedTarget = !card.others && card.empty ? 0 : -1;
            if (card.IsPlayable)
            {
                if (card.id == "SingleGun") presentation.PlaySelection();
            }
            Refresh($"已选 {card.title} · " + (selectedTarget == 0 ? "目标：对空" : "转头瞄准对手，点击锁定目标"));
        }
        public void SelectTarget(int target)
        {
            if (!CanSelect || menu.Selection == null) return;
            if (target < 0 || target > orbit.ParticipantCount || !menu.Selection.AllowsTarget(target))
            { Refresh("这个招式不能选择该目标。"); return; }
            selectedTarget = target;
            Refresh($"{menu.Selection.title} → {TargetName(target)} · Enter 确认");
        }
        public void ConfirmSelection()
        {
            if (returning || IsPresenting) return;
            if (battle.Phase == SlicePhase.BattleEnd) { ReturnToWorld(); return; }
            if (battle.Phase == SlicePhase.ShowingResult) { AdvanceResult(); return; }
            var card = menu.Selection;
            if (card == null) { Refresh("先选择一张招式卡。"); return; }
            if (selectedTarget < 0) { Refresh("请瞄准对手点击锁定，或按 0 选择对空。"); return; }
            if (!card.IsPlayable || orbit.ParticipantCount != 2)
            {
                Refresh($"占位预览：{card.title} → {TargetName(selectedTarget)} · 未执行结算");
                return;
            }
            ConfirmPlayerAction(card.SliceSkill, selectedTarget);
        }
        public void CycleParticipants()
        {
            if (!CanSelect) return;
            orbit.SetParticipantCount(orbit.ParticipantCount == 6 ? 2 : orbit.ParticipantCount + 1);
            selectedTarget = -1;
            Refresh(orbit.ParticipantCount == 2 ? "双人对战 · 可使用元气与单枪" : "多人站位预览 · 选择任意招式查看占位效果");
        }
        private static string TargetName(int target) => target == 0 ? "对空" : target == 1 ? "自己" : "对手 " + (target - 1);
        private void ClickScene()
        {
            if (!CanSelect) return;
            if (menu.Click()) return;
            int target = orbit.TargetUnderRay(orbit.AimRay);
            if (target > 0) SelectTarget(target);
        }
        private void UpdatePointer()
        {
            if (menu == null || hud == null) return;
            menu.InputEnabled = CanSelect;
            bool overCard = menu.Point(orbit.AimRay);
            int target = overCard ? -1 : orbit.TargetUnderRay(orbit.AimRay);
            orbit.HighlightTarget(menu.Selection != null ? selectedTarget : -1, target);
            targetHint = target > 0 && (menu.Selection == null || selectedTarget != target) ? TargetName(target) + " · 点击锁定" :
                selectedTarget >= 0 && menu.Selection != null ? "已锁定：" + TargetName(selectedTarget) : "";
            hud.Render(battle, status, IsPresenting, orbit, targetHint);
        }

        private bool CanSelect => !returning && !IsPresenting && battle != null && battle.Phase == SlicePhase.PlayerInput;

        public bool ConfirmPlayerAction(SliceSkill skill, int targetId)
        {
            if (!CanSelect) return false;
            if (orbit != null && orbit.ParticipantCount != 2) return false;
            var validation = battle.CanConfirm(1, skill, targetId);
            if (!validation.IsValid)
            {
                Refresh(validation.Reason);
                return false;
            }
            battle.Confirm(1, skill, targetId);
            battle.Confirm(2, SliceSkill.Energy, 0);
            menu?.Hide();
            if (menu != null) menu.InputEnabled = false;
            presentation.Play(battle, () => Refresh(status));
            Refresh(DescribeResult());
            return true;
        }

        public void AdvanceResult()
        {
            if (returning || IsPresenting || battle == null || battle.Phase != SlicePhase.ShowingResult) return;
            battle.Advance();
            if (menu != null && battle.Phase == SlicePhase.PlayerInput)
            {
                menu.InputEnabled = true;
                menu.ShowCategories();
            }
            Refresh(battle.Phase == SlicePhase.BattleEnd
                ? (battle.WinnerId == 1 ? "胜利 · Enter 返回世界" : "战败 · Enter 返回世界")
                : "下一局：选择分类、招式与目标。");
        }

        public void ReturnToWorld()
        {
            if (returning) return;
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
            var result = battle.LastResults[0];
            if (result.Outcome == SliceOutcome.Hit) return "单枪命中：敌人失去 1 点生命。";
            if (result.Outcome == SliceOutcome.Blocked) return "双方枪击抵消或被防御格挡。";
            return result.Skill == SliceSkill.Energy ? "元气结算：获得 1 点元气。" : "单枪对空：没有命中目标。";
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
    }
}
