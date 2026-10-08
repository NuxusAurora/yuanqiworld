using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using YuanQi.Battle.Skills;
using YuanQi3D.Battle;
using YuanQi3D.UI;

namespace YuanQi3D.Recording
{
    [Serializable] public sealed class RecordingAction
    {
        public string skill;
        public int target;
        public float at;
    }
    [Serializable] public sealed class RecordingStep
    {
        public string kind, label;
        public float duration;
        public bool cards;
        public RecordingAction left, right;
    }
    [Serializable] public sealed class RecordingKeyframe
    {
        public float time, fov = 48;
        public Vector3 position, rotation;
        public string ease = "smooth";
    }
    [Serializable] public sealed class RecordingScript
    {
        public const int MaxJsonBytes=1024*1024;
        public int version;
        public string title;
        public int chargeRounds;
        public RecordingStep[] steps;
        public RecordingKeyframe[] camera;
        public float Duration => TimeAt(steps.Length);
        public float TimeAt(int index)
        { float time=0; for(int i=0;i<index;i++) time+=steps[i].duration; return time; }

        public static RecordingScript Parse(string json)
        {
            if (string.IsNullOrWhiteSpace(json) || System.Text.Encoding.UTF8.GetByteCount(json) > MaxJsonBytes)
                throw new ArgumentException("JSON 为空或超过 1 MiB。");
            var script = JsonUtility.FromJson<RecordingScript>(json);
            if (script == null) throw new ArgumentException("未读到剧本对象。");
            script.Validate();
            return script;
        }
        public string ToJson()
        {
            string json=JsonUtility.ToJson(this,true);
            return System.Text.Encoding.UTF8.GetByteCount(json)<=MaxJsonBytes?json:JsonUtility.ToJson(this,false);
        }
        public RecordingScript Copy()
        { var copy=JsonUtility.FromJson<RecordingScript>(JsonUtility.ToJson(this,false)); copy.Validate(); return copy; }
        public SliceBattle CreateBattle()
        {
            var battle = new SliceBattle();
            for (int i = 0; i < chargeRounds; i++)
            { battle.Confirm(1, "Energy", 0); battle.Confirm(2, "Energy", 0); battle.Advance(); }
            return battle;
        }
        public void Validate()
        {
            if (version != 1) throw new ArgumentException("剧本 version 必须为 1。");
            if (string.IsNullOrWhiteSpace(title) || title.Length > 120) throw new ArgumentException("请输入 1–120 字的剧本标题。");
            if (chargeRounds < 0 || chargeRounds > 16) throw new ArgumentException("chargeRounds 必须在 0–16。");
            if (steps == null || steps.Length == 0 || steps.Length > 64) throw new ArgumentException("剧本需要 1–64 段。");
            float total = 0;
            foreach (var step in steps)
            {
                if (step == null || (step.kind != "round" && step.kind != "free" && step.kind != "hold"))
                    throw new ArgumentException("kind 仅支持 round/free/hold。");
                if (!Finite(step.duration) || step.duration < .1f || step.duration > 120)
                    throw new ArgumentException("每段 duration 必须在 0.1–120 秒。");
                total += step.duration;
                if (step.kind == "round") { ValidateAction(step.left, step.duration); ValidateAction(step.right, step.duration); }
            }
            if (total > 600) throw new ArgumentException("剧本总长不能超过 600 秒。");
            if (camera == null || camera.Length == 0 || camera.Length > 4096) throw new ArgumentException("需要 1–4096 个镜头关键帧。");
            float previous = -1;
            foreach (var key in camera)
            {
                if (key == null || !Finite(key.time) || key.time < 0 || key.time > total || key.time <= previous ||
                    !ValidVector(key.position) || !ValidVector(key.rotation) || !Finite(key.fov) || key.fov < 15 || key.fov > 100 ||
                    (key.ease != "linear" && key.ease != "smooth" && key.ease != "cut"))
                    throw new ArgumentException("镜头需按 time 严格递增，坐标有限，fov 为 15–100，ease 为 linear/smooth/cut。");
                previous = key.time;
            }
            if (camera[0].time != 0) throw new ArgumentException("第一个镜头 time 必须为 0。");
            if(System.Text.Encoding.UTF8.GetByteCount(JsonUtility.ToJson(this,false))>MaxJsonBytes)
                throw new ArgumentException("剧本 JSON 数据超过 1 MiB，请减少关键帧或文本。");
            var battle = CreateBattle();
            for (int i = 0; i < steps.Length; i++)
            {
                var step = steps[i];
                if (step.kind != "round") continue;
                foreach (var seat in new[] { 1, 2 })
                {
                    var action = seat == 1 ? step.left : step.right;
                    var validation = battle.CanConfirm(seat, action.skill, action.target);
                    if (!validation.IsValid) throw new ArgumentException($"第 {i + 1} 段，{(seat == 1 ? "左" : "右")}方 {action.skill}：{validation.Reason}");
                }
                battle.Confirm(1, step.left.skill, step.left.target);
                battle.Confirm(2, step.right.skill, step.right.target);
                if (battle.Phase != SlicePhase.ShowingResult) throw new ArgumentException("v1 不支持需二次选择的行动。");
                battle.Advance();
            }
        }
        private static void ValidateAction(RecordingAction action, float duration)
        {
            if (action == null || !Enum.TryParse(action.skill, out SkillId id) || !Enum.IsDefined(typeof(SkillId), id) ||
                !(id == SkillId.Energy || id == SkillId.SingleGun || id == SkillId.DoubleBlade || BattlePresentationPlayer.HasFeaturedElementPresentation(id)))
                throw new ArgumentException("出招必须是已有正式演出的普通双人招式；v1 不支持二次选择或多目标分配。");
            if (!Finite(action.at) || action.at < 0 || action.at >= duration || action.target < 0 || action.target > 2)
                throw new ArgumentException("at 必须在段内，target 必须为 0/1/2。");
        }
        public static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
        private static bool ValidVector(Vector3 v) => Finite(v.x) && Finite(v.y) && Finite(v.z) && v.sqrMagnitude < 1e10f;

        public static RecordingScript Example() => new RecordingScript
        {
            version = 1, title = "元气 · 三回合宣传片",
            steps = new[] {
                Round("双方蓄气", 4, "Energy", 0, .8f, "Energy", 0, 1.1f, true),
                Round("单枪与光明", 8, "SingleGun", 2, 1.5f, "Light", 0, 1f, true),
                new RecordingStep { kind="free", label="自由环绕 · Enter 可提前继续", duration=3 },
                Round("光暗对冲", 9, "Light", 0, .7f, "Dark", 1, .7f, false),
                new RecordingStep { kind="hold", label="收尾", duration=2 }
            },
            camera = new[] {
                new RecordingKeyframe { time=0, position=new Vector3(15,10,-1.5f), rotation=new Vector3(31,-84,0) },
                new RecordingKeyframe { time=12, position=new Vector3(14,5,4), rotation=new Vector3(15,-106,0) },
                new RecordingKeyframe { time=24, position=new Vector3(15,10,-1.5f), rotation=new Vector3(31,-84,0) }
            }
        };
        private static RecordingStep Round(string label, float duration, string left, int lt, float la, string right, int rt, float ra, bool cards) =>
            new RecordingStep { kind="round", label=label, duration=duration, cards=cards,
                left=new RecordingAction { skill=left,target=lt,at=la }, right=new RecordingAction { skill=right,target=rt,at=ra } };
        public static string AiPrompt() =>
            "为元气录制台生成纯 JSON，不加 Markdown。version=1；title；chargeRounds=0..16（开拍前双方合法蓄气）；" +
            "steps 顺序数组，每段 kind=round/free/hold，label，duration=0.1..120 秒，cards=布尔；" +
            "round 还需 left/right={skill:真实ID,target:0对空/1左方/2右方,at:段内出招开始秒数}。" +
            "camera 为全程绝对秒数关键帧数组，第一帧time=0，严格递增，position和rotation均{x,y,z}，fov=15..100，ease=linear/smooth/cut。" +
            "总长最多600秒。不要跳过元气/可用回合/目标规则；死亡后不要再安排出招。每段给真实演出留足时间（建议8–12秒）。" +
            "free允许用户现场移动并采样镜头；连续镜头用全程关键帧覆盖多个回合。坐标：双方在(0,0,-6)/(0,0,6)，初始镜头(15,10,-1.5)、欧拉(31,-84,0)、fov48。" +
            "不使用神秘/新月/多目标分配。当前卡牌数据：\n" + string.Join("\n", BattleSkillCatalog.All.Select(c =>
                $"{c.id} {c.title}: 消耗{c.cost},获得{c.gain},最早回合{c.firstRound},间隔{c.interval},目标{c.TargetLabel}")) +
            "\n按下面结构改写我的描述：\n" + Example().ToJson();
    }
}
