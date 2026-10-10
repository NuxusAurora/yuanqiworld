using System;
using System.Collections.Generic;
using YuanQi3D.Battle;

namespace YuanQi3D.Preview
{
    public sealed class VfxPreviewRecipe
    {
        public string Id { get; }
        public string Title { get; }
        public string Description { get; }
        public bool Interaction { get; }
        public string Skill { get; }
        public string OpponentSkill { get; }
        public int Target { get; }
        public int OpponentTarget { get; }
        public int ParticipantCount { get; }
        public string AdditionalSkill { get; }
        public VfxPreviewRecipe(string id, string title, string description, bool interaction,
            string skill, int target, string opponentSkill = "Energy", int opponentTarget = 0, int participants = 2, string additionalSkill = "Energy")
        { Id = id; Title = title; Description = description; Interaction = interaction;
            Skill = skill; Target = target; OpponentSkill = opponentSkill; OpponentTarget = opponentTarget;
            ParticipantCount = participants; AdditionalSkill = additionalSkill; }

        public SliceBattle PrepareBattle()
        {
            var battle = new SliceBattle(ParticipantCount);
            for (int round = 0; round < 16; round++)
            {
                if (battle.CanConfirm(1, Skill, Target).IsValid &&
                    battle.CanConfirm(2, OpponentSkill, OpponentTarget).IsValid)
                {
                    bool ready=true;
                    for(int id=3;id<=ParticipantCount;id++) ready &= battle.CanConfirm(id,AdditionalSkill,0).IsValid;
                    if(ready) return battle;
                }
                for (int id=1; id<=ParticipantCount; id++) battle.Confirm(id, "Energy", 0);
                battle.Advance();
            }
            throw new InvalidOperationException("预览组合无法按现有规则准备：" + Title);
        }
    }

    public static class VfxPreviewCatalog
    {
        public static IReadOnlyList<VfxPreviewRecipe> All { get; } = Array.AsReadOnly(new[]
        {
            new VfxPreviewRecipe("gun-duang", "单枪 / Duang 格挡", "子弹撞盾 · 涟漪与火花 · 弹头掉落", true, "SingleGun", 2, "Duang"),
            new VfxPreviewRecipe("gun-trap", "单枪 / 陷阱反杀", "暗幕吞弹 · 旋涡鼓包 · 暗弹反击", true, "SingleGun", 2, "Trap"),
            new VfxPreviewRecipe("three-gun-trap", "三枪 / 陷阱击碎", "热裂纹扩散 · 暗玻璃破碎 · 黑尘消散", true, "ThreeGun", 2, "Trap"),
            new VfxPreviewRecipe("gun-qing", "单枪 / 嵚反杀", "金幕合拢 · 子弹涟漪 · 原路返弹", true, "SingleGun", 2, "Qing"),
            new VfxPreviewRecipe("dark-qing", "黑暗 / 嵚反杀", "黑暗到幕 · 黑球压扁 · 倒飞爆散", true, "Dark", 2, "Qing"),
            new VfxPreviewRecipe("dark-trap", "黑暗 / 陷阱反杀", "黑暗进入旋涡 · 暗弹反击 · 紫黑爆散", true, "Dark", 2, "Trap"),
            new VfxPreviewRecipe("claw-shield", "龙爪 / 龙盾格挡", "爪尖接触头部前上方的盾面，再回弹散尘", true, "DragonClaw", 2, "DragonShield"),
            new VfxPreviewRecipe("steel-claw-block", "钢铁龙爪 / 双爪格挡", "双拳对撞 · 对等钢爪交锋 · 收爪", true, "SteelDragonClaw", 2, "SteelDragonClaw", 1),
            new VfxPreviewRecipe("steel-claw-mirror", "钢铁龙爪 / 撕裂镜像", "十点物理攻击撕裂镜像 · X 字斩击", true, "SteelDragonClaw", 2, "Mirror", 1),
            new VfxPreviewRecipe("lightning-duang", "闪电 / Duang 格挡", "头顶握持与投掷 · 盾面电流", true, "Lightning", 2, "Duang"),
            new VfxPreviewRecipe("thunder-duang", "霹雳 / Duang 穿透", "强攻击穿透护盾，目标受击", true, "Thunderbolt", 2, "Duang"),
            new VfxPreviewRecipe("light-dark", "光明 / 黑暗净化", "光墙扩散 · 黑球碎裂净化 · 倒地", true, "Light", 0, "Dark", 1),
            new VfxPreviewRecipe("light-trap", "光明 / 陷阱净化", "光墙触及暗幕 · 裂纹与碎片 · 碎裂后倒地", true, "Light", 0, "Trap"),
            new VfxPreviewRecipe("fire-light", "烈焰 / 光明格挡", "火球实际到达 · 金红接触环 · 火花消散", true, "Fire", 2, "Light"),
            new VfxPreviewRecipe("ice-lightning", "寒冰 / 闪电格挡", "冰晶到达 · 冰电接触环 · 格挡散开", true, "Ice", 2, "Lightning", 1),
            new VfxPreviewRecipe("ice-clash", "寒冰 / 对撞", "双方冰锥相向飞行 · 中途撞碎 · 双方不冻结", true, "Ice", 2, "Ice", 1),
            new VfxPreviewRecipe("mirror", "镜像", "银线展开 · 液态银凝成镜面 · 侧翻碎散", false, "Mirror", 2),
            new VfxPreviewRecipe("gun-mirror", "单枪 / 镜像反弹", "真实镜面 · 弹向原攻击者不产生效果", true, "SingleGun", 2, "Mirror", 1),
            new VfxPreviewRecipe("fire-mirror", "烈焰 / 镜像反弹", "镜面压退 · 弹向原攻击者不产生效果", true, "Fire", 2, "Mirror", 1),
            new VfxPreviewRecipe("gun-mirror-target", "单枪 / 镜像转射目标", "镜像指定第三人 · 弹射到目标后结算", true, "SingleGun", 2, "Mirror", 3, participants: 3),
            new VfxPreviewRecipe("fire-mirror-target", "烈焰 / 镜像转射目标", "三人场景 · 镜面裂纹 · 火球弹向所选目标", true, "Fire", 2, "Mirror", 3, participants: 3),
            new VfxPreviewRecipe("gun-mirror-duang", "镜像转射 / Duang 格挡", "三人场景 · 单枪弹向第三人的护盾后格挡", true, "SingleGun", 2, "Mirror", 3, participants: 3, additionalSkill: "Duang"),
            new VfxPreviewRecipe("gun", "单枪", "拔枪、拉栓、瞄准与实弹命中", false, "SingleGun", 2),
            new VfxPreviewRecipe("duang", "Duang", "中央单格预览 · 五圈展开 · 向内收起", false, "Duang", 0),
            new VfxPreviewRecipe("qing", "嵚", "上下两条金线预览 · 确认合幕 · 收回光线", false, "Qing", 0),
            new VfxPreviewRecipe("trap", "陷阱", "上下暗线准备 · 双掌展开暗幕 · 收束", false, "Trap", 0),
            new VfxPreviewRecipe("dark", "黑暗", "双手聚球 · 黑暗射线 · 地面侵蚀", false, "Dark", 2),
            new VfxPreviewRecipe("light", "光明", "双手画圈 · 脚下法阵 · 光墙扩散", false, "Light", 0),
            new VfxPreviewRecipe("lightning", "闪电", "握持举过头顶 · 前挥投掷", false, "Lightning", 2),
            new VfxPreviewRecipe("thunder", "霹雳", "抬手蓄势 · 合十 · 目标雷击", false, "Thunderbolt", 2),
            new VfxPreviewRecipe("ice", "寒冰", "头顶冰晶 · 坠击 · 大冰块包裹", false, "Ice", 2),
            new VfxPreviewRecipe("fire", "烈焰", "掌心火球 · 推掌 · 爆裂", false, "Fire", 2),
            new VfxPreviewRecipe("claw", "龙爪", "张掌蓄势 · 目标旁挥爪 · 爪痕散尘", false, "DragonClaw", 2),
            new VfxPreviewRecipe("lightning-claw", "闪电龙爪", "天雷凝爪 · 电弧挥击 · 焦痕与残电", false, "LightningDragonClaw", 2),
            new VfxPreviewRecipe("steel-claw", "钢铁龙爪", "双拳对撞 · 六爪弹出 · X 字斩击 · 收爪", false, "SteelDragonClaw", 2),
            new VfxPreviewRecipe("shield", "龙盾", "头部前上方龙鳞护盾 · 扫描与消散", false, "DragonShield", 0)
        });
    }
}
