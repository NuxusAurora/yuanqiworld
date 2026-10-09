using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using YuanQi.Battle.Skills;
using YuanQi3D.Battle;

namespace YuanQi3D.Preview
{
    // Opt-in composition layer. Owns a disposable local battle; it never changes GameSession.
    public sealed class VfxPreviewController : MonoBehaviour
    {
        private VfxPreviewUi ui;
        private BattlePresentationPlayer presentation;
        private IReadOnlyList<Transform> actors;
        private Camera stageCamera;
        private int revision;
        private bool leaving;
        private float previousTimeScale;
        private bool previousAudioPause;
        private float completedAt;
        private AsyncOperation sceneLoad;
        public int SelectedIndex { get; private set; }
        public float Speed { get; private set; } = 1f;
        public bool Paused { get; private set; }
        public bool Loop { get; private set; }
        public int CameraMode { get; private set; }
        public int PlaybackCount { get; private set; }
        public bool Ready { get; private set; }
        public string Status { get; private set; } = "准备舞台…";
        public SliceBattle CurrentBattle { get; private set; }
        public BattlePresentationPlayer Presentation => presentation;
        public IReadOnlyList<Transform> Actors => actors;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void CommandLineEntry()
        {
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-vfxPreview") >= 0) Open();
        }

        public static VfxPreviewController Open()
        {
            var existing = FindFirstObjectByType<VfxPreviewController>();
            if (existing != null) return existing;
            if (!Application.CanStreamedLevelBeLoaded("BattlePrototype"))
                throw new InvalidOperationException("特效预览需要 BattlePrototype 场景。");
            return new GameObject("VFX preview").AddComponent<VfxPreviewController>();
        }

        private void Awake()
        {
            DontDestroyOnLoad(gameObject);
            previousTimeScale = Time.timeScale; previousAudioPause = AudioListener.pause;
            Time.timeScale = Speed; AudioListener.pause = false;
            SceneManager.sceneLoaded += SceneLoaded;
            ui = new VfxPreviewUi(transform, this);
            StartCoroutine(Playback());
        }

        // sceneLoaded fires before Start: the ordinary controller must not acquire or mutate a session.
        private void SceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name != "BattlePrototype") return;
            foreach (var root in scene.GetRootGameObjects())
                foreach (var source in root.GetComponentsInChildren<BattlePrototypeController>(true))
                    source.enabled = false;
        }

        public void Select(int index)
        {
            if (leaving || index < 0 || index >= VfxPreviewCatalog.All.Count) return;
            SelectedIndex = index; revision++; Ready = false; CurrentBattle = null; completedAt = 0f;
            SetPaused(false);
            presentation?.Cancel();
            Status = "准备舞台…";
            ui.Refresh();
        }
        public void Replay() => Select(SelectedIndex);
        public void SetLoop(bool enabled) { Loop = enabled; ui.Refresh(); }
        public void SetSpeed(float value)
        {
            if (value != .25f && value != .5f && value != 1f) return;
            Speed = value; Time.timeScale = Paused ? 0f : Speed; ui.Refresh();
        }
        public void SetPaused(bool paused)
        {
            Paused = paused; Time.timeScale = paused ? 0f : Speed; AudioListener.pause = paused;
            ui.Refresh();
        }
        public void SetCamera(int mode)
        { if (mode < 0 || mode > 3) return; CameraMode = mode; ApplyCamera(); ui.Refresh(); }

        private IEnumerator Playback()
        {
            while (!leaving)
            {
                int request = revision;
                Ready = false; actors = null; stageCamera = null; presentation = null;
                sceneLoad = SceneManager.LoadSceneAsync("BattlePrototype");
                yield return sceneLoad;
                sceneLoad = null;
                if (leaving) yield break;
                if (request != revision) continue;
                var source = FindFirstObjectByType<BattlePrototypeController>();
                if (source == null) { Fail("未找到预览舞台配置。"); yield break; }
                source.enabled = false;
                actors = source.SceneActors;
                presentation = source.gameObject.AddComponent<BattlePresentationPlayer>();
                source.InitializePresentation(presentation);
                var roster = source.gameObject.AddComponent<BattleRoster>();
                roster.Initialize(actors[0], actors[1], 0f);
                var recipe = VfxPreviewCatalog.All[SelectedIndex];
                roster.SetParticipantCount(recipe.ParticipantCount);
                actors = roster.Actors;
                presentation.SetActors(actors);
                stageCamera = Camera.main;
                ApplyCamera();
                Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
                yield return null; // Actor Awake/Start and the first animator evaluation.
                if (request != revision) continue;
                try { CurrentBattle = recipe.PrepareBattle(); }
                catch (Exception exception) { Fail(exception.Message); yield break; }
                Ready = true; Status = "准备动作"; ui.Refresh();
                var actor = actors[0].GetComponent<CombatantPresentation>();
                var skill = CurrentBattle.GetSkill(recipe.Skill);
                if (skill.IsGun) presentation.PrepareGunSelection();
                else actor.Skills.Preview((SkillId)Enum.Parse(typeof(SkillId), recipe.Skill));
                for (float elapsed = 0f; elapsed < 1.5f && request == revision && !leaving; elapsed += Time.deltaTime)
                    yield return null;
                if (request != revision || leaving) continue;
                try
                {
                    for (int id=3; id<=recipe.ParticipantCount; id++) CurrentBattle.Confirm(id, recipe.AdditionalSkill, 0);
                    CurrentBattle.Confirm(2, recipe.OpponentSkill, recipe.OpponentTarget);
                    CurrentBattle.Confirm(1, recipe.Skill, recipe.Target);
                    presentation.Play(CurrentBattle, () => { });
                }
                catch (Exception exception) { Fail(exception.Message); yield break; }
                PlaybackCount++; Status = "播放中"; ui.Refresh();
                while (presentation != null && presentation.IsPlaying && request == revision && !leaving)
                    yield return null;
                if (request != revision || leaving) continue;
                Status = "播放完成 · 可重播或选择其他特效"; ui.Refresh(); completedAt = 0f;
                while (request == revision && !leaving)
                {
                    if (!Paused) completedAt += Time.unscaledDeltaTime;
                    if (Loop && completedAt >= 1.2f) { Replay(); break; }
                    yield return null;
                }
            }
        }

        private void Fail(string message)
        { Status = "预览失败：" + message; Ready = false; Debug.LogError(Status); ui.Refresh(); }

        private void ApplyCamera()
        {
            if (stageCamera == null || actors == null) return;
            stageCamera.rect = new Rect(.24f, .1f, .76f, .9f);
            stageCamera.fieldOfView = 48f;
            Vector3 center = Vector3.zero;
            foreach (var actor in actors) center += actor.position;
            center = center/actors.Count + Vector3.up;
            if (CameraMode < 2)
                stageCamera.transform.position = center + (CameraMode == 0
                    ? new Vector3(15f, 9f, -1.5f) : new Vector3(14f, 3.5f, 4f));
            else
            {
                Transform focus = actors[CameraMode == 2 ? 0 : 1];
                center = focus.position + Vector3.up * 1.25f + focus.forward * .35f;
                stageCamera.transform.position = center + focus.forward * 3.6f + focus.right * 3.8f + Vector3.up * .9f;
            }
            stageCamera.transform.LookAt(center);
        }

        public void Exit()
        {
            if (leaving) return;
            leaving = true; revision++;
            presentation?.Cancel();
            StartCoroutine(Leave());
        }

        private IEnumerator Leave()
        {
            while (sceneLoad != null && !sceneLoad.isDone) yield return null;
            SceneManager.sceneLoaded -= SceneLoaded;
            RestoreClock();
            yield return SceneManager.LoadSceneAsync("Bootstrap");
            Destroy(gameObject);
        }

        private void RestoreClock()
        { Time.timeScale = previousTimeScale; AudioListener.pause = previousAudioPause; Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= SceneLoaded;
            if (presentation != null) presentation.Cancel();
            RestoreClock();
        }
    }
}
