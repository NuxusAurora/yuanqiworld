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
        private SliceSkill selectedSkill;
        private int selectedTarget;
        private bool returning;
        private string status;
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
            hud = new BattleHud(SelectSkill, target => Select(selectedSkill, target),
                () => ConfirmPlayerAction(selectedSkill, selectedTarget), AdvanceResult, ReturnToWorld);
            Refresh("选择招式与目标，双方锁定后统一结算。敌方本切片使用元气。");
        }

        private void SelectSkill(SliceSkill skill)
        {
            if (!CanSelect) return;
            Select(skill, skill == SliceSkill.Energy ? 0 : 2);
            if (skill == SliceSkill.SingleGun) presentation.PlaySelection();
        }

        private bool CanSelect => !returning && !IsPresenting && battle != null && battle.Phase == SlicePhase.PlayerInput;

        private void Select(SliceSkill skill, int target)
        {
            if (!CanSelect) return;
            selectedSkill = skill;
            selectedTarget = target;
            Refresh($"已选：{(skill == SliceSkill.Energy ? "元气" : "单枪")} → {(target == 0 ? "对空" : "敌人")}");
        }

        public bool ConfirmPlayerAction(SliceSkill skill, int targetId)
        {
            if (!CanSelect) return false;
            var validation = battle.CanConfirm(1, skill, targetId);
            if (!validation.IsValid)
            {
                Refresh(validation.Reason);
                return false;
            }
            battle.Confirm(1, skill, targetId);
            battle.Confirm(2, SliceSkill.Energy, 0);
            presentation.Play(battle, () => Refresh(status));
            Refresh(DescribeResult());
            return true;
        }

        public void AdvanceResult()
        {
            if (returning || IsPresenting || battle == null || battle.Phase != SlicePhase.ShowingResult) return;
            battle.Advance();
            Refresh(battle.Phase == SlicePhase.BattleEnd
                ? (battle.WinnerId == 1 ? "胜利 · 点击返回世界" : "战败 · 点击返回世界")
                : "下一局：选择元气或单枪并确认。");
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
            if (battle != null) hud?.Render(battle, message, IsPresenting, returning);
        }

        private void OnDestroy() => hud?.Dispose();
    }
}
