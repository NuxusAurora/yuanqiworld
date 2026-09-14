using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using YuanQi3D.UI;
using YuanQi3D.World;

namespace YuanQi3D.Battle
{
    public sealed class BattlePrototypeController : MonoBehaviour
    {
        private SliceBattle battle;
        private SliceSkill selectedSkill = SliceSkill.Energy;
        private int selectedTarget;
        private Text stats;
        private Text message;
        private Button confirmButton;
        private Button advanceButton;
        private Button returnButton;
        private Transform playerActor;
        private Transform enemyActor;
        private Renderer playerRenderer;
        private Renderer enemyRenderer;
        private AudioSource audioSource;
        private AudioClip shotClip;
        private AudioClip hitClip;
        private AudioClip chargeClip;
        private bool returning;

        public SliceBattle CurrentBattle => battle;

        private void Start()
        {
            if (WorldBattleSession.Shared.ActiveEventId == null)
                WorldBattleSession.Shared.Begin("prototype-direct", "WorldPrototype", new Vector3(0f, 1f, 0f));
            battle = new SliceBattle();
            playerActor = GameObject.Find("PlayerCombatant")?.transform;
            enemyActor = GameObject.Find("EnemyCombatant")?.transform;
            playerRenderer = playerActor != null ? playerActor.GetComponent<Renderer>() : null;
            enemyRenderer = enemyActor != null ? enemyActor.GetComponent<Renderer>() : null;
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 0f;
            shotClip = Tone(520f, 0.12f, 0.22f);
            hitClip = Tone(180f, 0.24f, 0.28f);
            chargeClip = Tone(720f, 0.20f, 0.12f);

            var canvas = SliceUi.Canvas("Battle UI");
            var header = SliceUi.Panel(canvas, "Battle header", new Vector2(0.02f, 0.82f), new Vector2(0.98f, 0.98f), new Color(0.03f, 0.10f, 0.14f, 0.86f));
            stats = SliceUi.Label(header, string.Empty, 27, new Vector2(25, -10), new Vector2(1450, 50));
            message = SliceUi.Label(header, string.Empty, 21, new Vector2(25, -68), new Vector2(1450, 55));

            var controls = SliceUi.Panel(canvas, "Battle controls", new Vector2(0.08f, 0.03f), new Vector2(0.92f, 0.28f), new Color(0.03f, 0.10f, 0.14f, 0.91f));
            SliceUi.Action(controls, "元气 +1", new Vector2(25, -23), new Vector2(205, 60), () => Select(SliceSkill.Energy, 0));
            SliceUi.Action(controls, "单枪 -1", new Vector2(245, -23), new Vector2(205, 60), () => Select(SliceSkill.SingleGun, 2));
            SliceUi.Action(controls, "目标：敌人", new Vector2(465, -23), new Vector2(205, 60), () => Select(selectedSkill, 2));
            SliceUi.Action(controls, "目标：对空", new Vector2(685, -23), new Vector2(205, 60), () => Select(selectedSkill, 0));
            confirmButton = SliceUi.Action(controls, "确认行动", new Vector2(25, -104), new Vector2(205, 60), () => ConfirmPlayerAction(selectedSkill, selectedTarget));
            advanceButton = SliceUi.Action(controls, "下一局", new Vector2(245, -104), new Vector2(205, 60), AdvanceResult);
            returnButton = SliceUi.Action(controls, "返回世界", new Vector2(465, -104), new Vector2(205, 60), ReturnToWorld);
            SliceUi.Action(controls, "放弃战斗", new Vector2(685, -104), new Vector2(205, 60), ReturnToWorld);
            Refresh("选择招式与目标，双方锁定后统一结算。敌方本切片使用元气。");
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-acceptanceCapture") >= 0)
            {
                Application.runInBackground = true;
                StartCoroutine(CaptureAcceptanceDemo());
            }
        }

        private void Select(SliceSkill skill, int target)
        {
            selectedSkill = skill;
            selectedTarget = target;
            Refresh($"已选：{SkillName(skill)} → {(target == 0 ? "对空" : "敌人")}");
        }

        public bool ConfirmPlayerAction(SliceSkill skill, int targetId)
        {
            if (returning || battle == null)
                return false;
            SliceValidation validation = battle.CanConfirm(1, skill, targetId);
            if (!validation.IsValid)
            {
                Refresh(validation.Reason);
                return false;
            }

            battle.Confirm(1, skill, targetId);
            // The enemy commits through the same core API; no damage is applied before this call.
            battle.Confirm(2, SliceSkill.Energy, 0);
            StartCoroutine(PlayResolution());
            Refresh(DescribeResult());
            return true;
        }

        public void AdvanceResult()
        {
            if (battle == null || battle.Phase != SlicePhase.ShowingResult)
                return;
            battle.Advance();
            if (battle.Phase == SlicePhase.BattleEnd)
                Refresh(battle.WinnerId == 1 ? "胜利 · 点击返回世界" : "战败 · 点击返回世界");
            else
                Refresh("下一局：选择元气或单枪并确认。");
        }

        public void ReturnToWorld()
        {
            if (returning)
                return;
            returning = true;
            string eventId = WorldBattleSession.Shared.ActiveEventId;
            if (eventId != null)
            {
                if (battle != null && battle.Phase == SlicePhase.BattleEnd)
                    WorldBattleSession.Shared.Complete(eventId, battle.WinnerId == 1 ? BattleReturnResult.Victory : BattleReturnResult.Defeat);
                else
                    WorldBattleSession.Shared.Abort(eventId);
            }
            SceneManager.LoadSceneAsync("WorldPrototype");
        }

        private string DescribeResult()
        {
            SliceResolution result = battle.LastResults[0];
            if (result.Outcome == SliceOutcome.Hit)
                return "单枪命中：敌人失去 1 点生命。";
            if (result.Outcome == SliceOutcome.Blocked)
                return "双方枪击抵消或被防御格挡。";
            return result.Skill == SliceSkill.Energy ? "元气结算：获得 1 点元气。" : "单枪对空：没有命中目标。";
        }

        private void Refresh(string status)
        {
            if (battle == null || stats == null)
                return;
            stats.text = $"第 {battle.Round} 局    玩家  生命 {battle.Health(1)} · 元气 {battle.Energy(1)}       敌人  生命 {battle.Health(2)} · 元气 {battle.Energy(2)}";
            message.text = status;
            confirmButton.interactable = battle.Phase == SlicePhase.PlayerInput;
            advanceButton.interactable = battle.Phase == SlicePhase.ShowingResult;
            returnButton.interactable = battle.Phase == SlicePhase.BattleEnd;
        }

        private IEnumerator PlayResolution()
        {
            foreach (SliceResolution result in battle.LastResults)
            {
                if (result.Skill == SliceSkill.Energy)
                {
                    audioSource.PlayOneShot(chargeClip);
                    continue;
                }
                audioSource.PlayOneShot(shotClip);
                Transform origin = result.CasterId == 1 ? playerActor : enemyActor;
                Transform target = result.TargetId == 1 ? playerActor : enemyActor;
                if (origin == null || target == null || result.TargetId == 0)
                    continue;
                var projectile = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                projectile.name = "SingleGun projectile";
                projectile.transform.localScale = Vector3.one * 0.22f;
                projectile.GetComponent<Renderer>().material.color = new Color(1f, 0.72f, 0.22f);
                Destroy(projectile.GetComponent<Collider>());
                Vector3 from = origin.position + Vector3.up * 0.6f;
                Vector3 to = target.position + Vector3.up * 0.6f;
                for (float time = 0f; time < 0.24f; time += Time.deltaTime)
                {
                    projectile.transform.position = Vector3.Lerp(from, to, time / 0.24f);
                    yield return null;
                }
                projectile.transform.position = to;
                Destroy(projectile);
                if (result.Outcome == SliceOutcome.Hit)
                {
                    audioSource.PlayOneShot(hitClip);
                    Renderer renderer = result.TargetId == 1 ? playerRenderer : enemyRenderer;
                    Color original = renderer != null ? renderer.material.color : Color.white;
                    if (renderer != null)
                    {
                        renderer.material.color = Color.white;
                        yield return new WaitForSeconds(0.12f);
                        if (renderer != null)
                            renderer.material.color = original;
                    }
                    if (battle.Health(result.TargetId) == 0)
                    {
                        Quaternion upright = target.rotation;
                        Quaternion fallen = upright * Quaternion.Euler(0f, 0f, 70f);
                        for (float time = 0f; time < 0.28f; time += Time.deltaTime)
                        {
                            float progress = Mathf.Clamp01(time / 0.28f);
                            target.rotation = Quaternion.Slerp(upright, fallen, progress);
                            if (renderer != null)
                                renderer.material.color = Color.Lerp(original, new Color(0.38f, 0.43f, 0.44f), progress);
                            yield return null;
                        }
                        target.rotation = fallen;
                        if (renderer != null)
                            renderer.material.color = new Color(0.38f, 0.43f, 0.44f);
                    }
                }
            }
        }

        private static string SkillName(SliceSkill skill) => skill == SliceSkill.Energy ? "元气" : "单枪";

        private IEnumerator CaptureAcceptanceDemo()
        {
            string directory = Path.GetFullPath(Path.Combine(Application.dataPath, "../../../Generated/Acceptance"));
            Directory.CreateDirectory(directory);
            yield return new WaitForSecondsRealtime(0.7f);
            ScreenCapture.CaptureScreenshot(Path.Combine(directory, "battle-initial.png"));
            yield return null;
            ConfirmPlayerAction(SliceSkill.Energy, 0);
            yield return new WaitForSecondsRealtime(0.5f);
            AdvanceResult();
            ConfirmPlayerAction(SliceSkill.SingleGun, 2);
            yield return new WaitForSecondsRealtime(0.12f);
            ScreenCapture.CaptureScreenshot(Path.Combine(directory, "battle-shot.png"));
            yield return new WaitForSecondsRealtime(0.7f);
            ScreenCapture.CaptureScreenshot(Path.Combine(directory, "battle-result.png"));
        }

        private static AudioClip Tone(float frequency, float length, float volume)
        {
            const int sampleRate = 44100;
            int count = Mathf.CeilToInt(sampleRate * length);
            var samples = new float[count];
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)sampleRate;
                float envelope = Mathf.Sin(Mathf.PI * i / count);
                samples[i] = Mathf.Sin(2f * Mathf.PI * frequency * t) * envelope * volume;
            }
            AudioClip clip = AudioClip.Create("Prototype tone", count, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
