using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using YuanQi.Battle.Skills;
using YuanQi3D.Battle;
using YuanQi3D.UI;

namespace YuanQi3D.Recording
{
    [DefaultExecutionOrder(9000)]
    public sealed class RecordingDeskController : MonoBehaviour
    {
        private RecordingDeskUi ui;
        private RecordingCamera lens;
        private HolographicBattleMenu menu;
        private AsyncOperation loading;
        private Coroutine playback;
        private bool leaving, freeOverride, finishFree, controlsVisible=true;
        private float previousScale, stepStart, sampleAt;
        private bool previousAudioPause, previousBackground;
        private int previousFps, previousVsync;
        private CursorLockMode previousCursor;
        private bool previousCursorVisible;
        private readonly List<RecordingKeyframe> freeSamples=new List<RecordingKeyframe>();
        private RecordingKeyframe join;
        public RecordingScript Script { get; private set; }
        public SliceBattle Battle { get; private set; }
        public BattlePresentationPlayer Presentation { get; private set; }
        public IReadOnlyList<Transform> Actors { get; private set; }
        public Camera StageCamera { get; private set; }
        public MovieExporter Exporter { get; private set; }
        public bool Ready { get; private set; }
        public bool Playing { get; private set; }
        public bool Paused { get; private set; }
        public bool CardsVisible { get; private set; }=true;
        public bool FreeView => freeOverride || (Playing && Script.steps[SelectedStep].kind=="free");
        public bool Busy => loading!=null || Exporter.Capturing || Exporter.Encoding || leaving;
        public int SelectedStep { get; private set; }
        public float Elapsed { get; private set; }
        public string Status { get; private set; }="准备录制舞台…";
        public string OutputRoot { get; set; }
        public string FfmpegPath { get; set; }="";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void CommandLine()
        { if(Array.IndexOf(Environment.GetCommandLineArgs(),"-recordingDesk")>=0) Open(); }
        public static RecordingDeskController Open()
        {
            var existing=FindFirstObjectByType<RecordingDeskController>();
            if(existing!=null) return existing;
            if(FindFirstObjectByType<YuanQi3D.Preview.VfxPreviewController>()!=null) throw new InvalidOperationException("先退出特效预览再进入录制台。");
            return new GameObject("Recording desk").AddComponent<RecordingDeskController>();
        }
        private void Awake()
        {
            DontDestroyOnLoad(gameObject);
            previousScale=Time.timeScale; previousAudioPause=AudioListener.pause;
            previousCursor=Cursor.lockState; previousCursorVisible=Cursor.visible;
            previousFps=Application.targetFrameRate; previousVsync=QualitySettings.vSyncCount; previousBackground=Application.runInBackground;
            Time.timeScale=1; AudioListener.pause=false; Cursor.lockState=CursorLockMode.None; Cursor.visible=true;
            OutputRoot=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyVideos),"YuanQi");
            Script=RecordingScript.Example(); Exporter=gameObject.AddComponent<MovieExporter>();
            ui=new RecordingDeskUi(transform,this);
            SceneManager.sceneLoaded+=SceneLoaded;
            try { Script.Validate(); StartCoroutine(Reload(false,false)); }
            catch(Exception ex) { Report(ex.Message); }
        }
        private void SceneLoaded(Scene scene,LoadSceneMode mode)
        {
            if(scene.name!="BattlePrototype") return;
            foreach(var root in scene.GetRootGameObjects())
                foreach(var source in root.GetComponentsInChildren<BattlePrototypeController>(true)) source.enabled=false;
        }
        private IEnumerator Reload(bool play,bool record)
        {
            Ready=false; StopPlayback(); Status="准备录制舞台…";
            loading=SceneManager.LoadSceneAsync("BattlePrototype"); ui.Refresh(); yield return loading; loading=null;
            if(leaving) yield break;
            try
            {
                var source=FindFirstObjectByType<BattlePrototypeController>();
                if(source==null) throw new InvalidOperationException("未找到 BattlePrototype 舞台配置。");
                source.enabled=false; Actors=source.SceneActors;
                Presentation=source.gameObject.AddComponent<BattlePresentationPlayer>(); source.InitializePresentation(Presentation);
                var roster=source.gameObject.AddComponent<BattleRoster>(); roster.Initialize(Actors[0],Actors[1],0);
                Battle=Script.CreateBattle(); StageCamera=Camera.main;
                if(StageCamera==null) throw new InvalidOperationException("舞台缺少主相机。");
                lens=new RecordingCamera(StageCamera); lens.Apply(Script.camera[0]);
                menu=new GameObject("Recording holograms").AddComponent<HolographicBattleMenu>();
                menu.transform.SetParent(source.transform,false);
                menu.Initialize(Actors[0],_=>{},()=>{},c=>Battle.CanConfirm(1,c.id,0).IsValid || Battle.CanConfirm(1,c.id,2).IsValid);
                menu.InputEnabled=false; Ready=true; SelectedStep=0; Elapsed=0; join=null;
                Status="舞台就绪 · 导入 JSON 或播放示例";
            }
            catch(Exception ex) { Report(ex.Message); yield break; }
            yield return null;
            if(leaving) yield break;
            if(play)
            {
                if(record)
                {
                    try
                    {
                        QualitySettings.vSyncCount=0; Application.targetFrameRate=30; Application.runInBackground=true;
                        Exporter.Begin(StageCamera,OutputRoot,FfmpegPath);
                        File.WriteAllText(Path.Combine(Exporter.Folder,"script-original.json"),Script.ToJson());
                        controlsVisible=false; ui.SetVisible(false); Cursor.visible=false;
                    }
                    catch(Exception ex) { Exporter.Abort(); Report(ex.Message); RestoreCaptureSettings(); yield break; }
                }
                playback=StartCoroutine(Run());
            }
            ui.Refresh();
        }
        public bool ImportJson(string json)
        {
            if(Busy || Playing) { Report("请先停止播放或等待导出完成。"); return false; }
            try { var candidate=RecordingScript.Parse(json); Script=candidate; SelectedStep=0; Elapsed=0; ui.Rebuild(); StartCoroutine(Reload(false,false)); return true; }
            catch(Exception ex) { Report("导入失败："+ex.Message); return false; }
        }
        public void ImportFile(string path)
        {
            try
            {
                var file=new FileInfo(Path.GetFullPath(path.Trim().Trim('"')));
                if(file.Length>1024*1024) throw new ArgumentException("JSON 文件超过 1 MiB。");
                ImportJson(File.ReadAllText(file.FullName));
            }
            catch(Exception ex) { Report("读取失败："+ex.Message); }
        }
        public void Play(bool record=false)
        {
            if(!Ready || Busy) return;
            try { Script.Validate(); if(record) MovieExporter.FindFfmpeg(FfmpegPath); }
            catch(Exception ex) { Report(ex.Message); return; }
            StartCoroutine(Reload(true,record));
        }
        private IEnumerator Run()
        {
            Playing=true; freeOverride=false; SetPaused(false); Elapsed=0;
            for(int i=0;i<Script.steps.Length && !leaving;i++)
            {
                SelectedStep=i; var step=Script.steps[i]; stepStart=Elapsed; sampleAt=Elapsed; finishFree=false; freeSamples.Clear();
                SetCards(step.cards); Status=$"第 {i+1}/{Script.steps.Length} 段 · {step.label}"; ui.Refresh();
                try
                {
                    if(step.kind=="round") BeginRound(step);
                    else if(step.kind=="free") freeSamples.Add(lens.Snapshot(Elapsed));
                }
                catch(Exception ex) { FailPlayback(ex.Message); yield break; }
                while(Elapsed-stepStart<step.duration && !finishFree && !leaving)
                {
                    yield return null;
                    if(!Paused) Elapsed=Mathf.Min(stepStart+step.duration,Elapsed+Time.deltaTime);
                }
                if(leaving) yield break;
                if(step.kind=="round")
                {
                    if(Presentation.IsPlaying) { FailPlayback($"第 {i+1} 段时长不足，真实演出尚未结束；请增大 duration。"); yield break; }
                    Battle.Advance(); Presentation.SyncFrozen(Battle);
                }
                if(step.kind=="free")
                {
                    freeSamples.Add(lens.Snapshot(stepStart+step.duration));
                    SaveFreePath(stepStart,stepStart+step.duration);
                    join=lens.Snapshot(stepStart+step.duration);
                }
                Elapsed=stepStart+step.duration;
            }
            Playing=false; playback=null; SetPaused(false);
            if(Exporter.Capturing)
            {
                var replay=Script.Copy(); foreach(var step in replay.steps) if(step.kind=="free") step.kind="hold";
                File.WriteAllText(Path.Combine(Exporter.Folder,"script-recorded.json"),replay.ToJson()); Exporter.Finish();
                Status="正在编码 MP4…";
            }
            else Status="剧本播放完成 · 自由镜头已保存到剧本";
            RestoreCaptureSettings(); Cursor.lockState=CursorLockMode.None; Cursor.visible=true;
            controlsVisible=true; ui.SetVisible(true); ui.Rebuild();
        }
        private void BeginRound(RecordingStep step)
        {
            menu.InputEnabled=true; menu.ShowCategories();
            var card=BattleSkillCatalog.All.Single(c=>c.id==step.left.skill);
            menu.OpenCategory((BattleCardCategory)card.category);
            foreach(BattleCardCollection group in Enum.GetValues(typeof(BattleCardCollection)))
                if(BattleSkillCatalog.InCollection(group).Any(c=>c.id==card.id)) { menu.OpenCollection(group); break; }
            menu.Cards.FirstOrDefault(c=>c.Key==card.id)?.Activate(); menu.InputEnabled=false; ApplyCards();
            for(int id=1;id<=2;id++)
            {
                var action=id==1?step.left:step.right;
                Actors[id-1].GetComponent<CombatantPresentation>().Skills.Preview((SkillId)Enum.Parse(typeof(SkillId),action.skill));
            }
            if(Battle.GetSkill(step.left.skill).IsGun) Presentation.PrepareGunSelection();
            Battle.Confirm(1,step.left.skill,step.left.target); Battle.Confirm(2,step.right.skill,step.right.target);
            Presentation.Play(Battle,()=>{},new Dictionary<int,float> { [1]=step.left.at,[2]=step.right.at });
        }
        private void SaveFreePath(float start,float end)
        {
            var keys=Script.camera.Where(k=>k.time<start || k.time>end).Concat(freeSamples).OrderBy(k=>k.time)
                .GroupBy(k=>k.time).Select(g=>g.Last()).ToArray();
            if(keys.Length<=4096) Script.camera=keys;
        }
        private void LateUpdate()
        {
            if(!Ready || leaving) return;
            if(FreeView || Paused)
            {
                if(!ui.IsEditing) lens.FreeMove(Time.unscaledDeltaTime);
                if(Playing && !Paused && Script.steps[SelectedStep].kind=="free" && Elapsed>=sampleAt)
                { freeSamples.Add(lens.Snapshot(Elapsed)); sampleAt=Elapsed+.1f; }
            }
            else if(Playing)
            {
                Cursor.lockState=CursorLockMode.None; Cursor.visible=!Exporter.Capturing;
                var keys=Script.camera;
                if(join!=null)
                {
                    var next=keys.FirstOrDefault(k=>k.time>join.time);
                    if(next!=null && Elapsed<=next.time) lens.Apply(RecordingCamera.Evaluate(new[] {join,next},Elapsed));
                    else { join=null; lens.Apply(RecordingCamera.Evaluate(keys,Elapsed)); }
                }
                else lens.Apply(RecordingCamera.Evaluate(keys,Elapsed));
            }
            ApplyCards(); ui.Tick();
        }
        private void Update()
        {
            if(Exporter.Error!=null && Playing) { FailPlayback(Exporter.Error); }
            if(!Playing && !Exporter.Encoding && Exporter.Succeeded && Status=="正在编码 MP4…") Report("已导出："+Exporter.MoviePath);
            if(!Playing && !Exporter.Encoding && Exporter.Error!=null && Status=="正在编码 MP4…") Report(Exporter.Error);
            var k=Keyboard.current;
            if(k==null || ui.IsEditing) return;
            if(k.spaceKey.wasPressedThisFrame && Playing) SetPaused(!Paused);
            if(k.hKey.wasPressedThisFrame) SetCards(!CardsVisible);
            if(k.f2Key.wasPressedThisFrame) ToggleFree();
            if(k.enterKey.wasPressedThisFrame) ContinueFree();
            if(k.f1Key.wasPressedThisFrame && !Exporter.Capturing) { controlsVisible=!controlsVisible; ui.SetVisible(controlsVisible); }
            if(k.escapeKey.wasPressedThisFrame) Stop();
        }
        public void SetPaused(bool value)
        {
            Paused=value; Time.timeScale=value?0:1; AudioListener.pause=value; Exporter.SetPaused(value); ui.Refresh();
        }
        public void ToggleFree() { if(!Ready) return; freeOverride=!freeOverride; ui.Refresh(); }
        public void ContinueFree() { if(Playing && Script.steps[SelectedStep].kind=="free" && !Paused) finishFree=true; }
        public void SetCards(bool value) { CardsVisible=value; ApplyCards(); ui.Refresh(); }
        private void ApplyCards()
        { if(menu!=null) foreach(var card in menu.Cards) card.GetComponent<Canvas>().enabled=CardsVisible; }
        public void SelectStep(int index)
        {
            if(Playing || Busy || index<0 || index>=Script.steps.Length) return;
            SelectedStep=index; Elapsed=StartOf(index); freeOverride=true; lens?.Apply(RecordingCamera.Evaluate(Script.camera,Elapsed)); ui.RefreshEditor();
        }
        public float StartOf(int index) => Script.steps.Take(index).Sum(s=>s.duration);
        public void ReplaceSelected(RecordingStep replacement)
        {
            if(Playing || Busy) return;
            try
            {
                var candidate=Script.Copy(); float change=replacement.duration-candidate.steps[SelectedStep].duration;
                float end=StartOf(SelectedStep+1); candidate.steps[SelectedStep]=replacement;
                foreach(var key in candidate.camera) if(key.time>=end) key.time+=change;
                candidate.Validate(); Script=candidate; Status="片段已更新"; ui.Rebuild();
            }
            catch(Exception ex) { Report(ex.Message); }
        }
        public void ToggleSelectedCards()
        {
            if(Playing || Busy) return;
            Script.steps[SelectedStep].cards=!Script.steps[SelectedStep].cards; ui.RefreshEditor();
        }
        public void InsertFree()
        {
            if(Playing || Busy) return;
            var candidate=Script.Copy(); int at=SelectedStep+1; float start=StartOf(at);
            var steps=candidate.steps.ToList(); steps.Insert(at,new RecordingStep {kind="free",label="自由拍摄",duration=3}); candidate.steps=steps.ToArray();
            foreach(var key in candidate.camera) if(key.time>=start) key.time+=3;
            try { candidate.Validate(); Script=candidate; SelectedStep=at; Status="已插入 3 秒自由拍摄段"; ui.Rebuild(); }
            catch(Exception ex) { Report(ex.Message); }
        }
        public void AddKeyframe()
        {
            if(!Ready || Playing || Busy) return;
            var key=lens.Snapshot(Elapsed);
            Script.camera=Script.camera.Where(k=>Mathf.Abs(k.time-key.time)>.001f).Append(key).OrderBy(k=>k.time).ToArray();
            Status=$"已保存 {Elapsed:0.0} 秒镜头 · 共 {Script.camera.Length} 帧"; ui.Refresh();
        }
        public void SetPreviewTime(float time)
        {
            if(!Ready || Playing || Busy || !RecordingScript.Finite(time) || time<0 || time>Script.Duration) return;
            Elapsed=time; lens.Apply(RecordingCamera.Evaluate(Script.camera,time)); freeOverride=true; ui.Refresh();
        }
        public void SetView(int mode)
        {
            if(!Ready) return;
            Vector3 center=(Actors[0].position+Actors[1].position)*.5f+Vector3.up;
            Vector3 position=center+(mode==0?new Vector3(15,9,-1.5f):new Vector3(14,3.5f,4));
            if(mode>=2) { var actor=Actors[mode==2?0:1]; center=actor.position+Vector3.up*1.3f; position=center+actor.forward*3.6f+actor.right*3.8f+Vector3.up*.9f; }
            lens.Apply(new RecordingKeyframe {position=position,rotation=Quaternion.LookRotation(center-position).eulerAngles,fov=48});
            freeOverride=true; ui.Refresh();
        }
        public void BakeFreeSegments()
        {
            if(Playing || Busy) return;
            foreach(var step in Script.steps) if(step.kind=="free") step.kind="hold";
            Status="自由段已固化为镜头轨道，可重复拍摄"; ui.Rebuild();
        }
        public void SaveJson()
        {
            try
            {
                Script.Validate(); Directory.CreateDirectory(OutputRoot);
                string path=Path.Combine(OutputRoot,"script-"+DateTime.Now.ToString("yyyyMMdd-HHmmss")+"-"+Guid.NewGuid().ToString("N").Substring(0,6)+".json");
                File.WriteAllText(path,Script.ToJson()); Report("剧本已保存："+path);
            }
            catch(Exception ex) { Report(ex.Message); }
        }
        public void CopyAiPrompt() { GUIUtility.systemCopyBuffer=RecordingScript.AiPrompt(); Report("已复制 AI 剧本契约与示例，在 Codex 中粘贴并描述镜头。"); }
        public void Stop()
        {
            StopPlayback();
            if(Exporter.Capturing) { Exporter.Finish(); Status="正在编码 MP4…"; }
            else if(!Exporter.Encoding) Status="已停止 · 可以修改、重播或自由调整镜头";
            RestoreCaptureSettings(); controlsVisible=true; ui.SetVisible(true); ui.Refresh();
        }
        private void StopPlayback()
        {
            if(playback!=null) StopCoroutine(playback); playback=null; Playing=false; Paused=false;
            if(Presentation!=null) Presentation.Cancel(); Time.timeScale=1; AudioListener.pause=false; Cursor.lockState=CursorLockMode.None; Cursor.visible=true;
        }
        private void FailPlayback(string message) { Stop(); Report("播放停止："+message); }
        public void Report(string message) { Status=message; ui?.Refresh(); }
        private void RestoreCaptureSettings()
        { Application.targetFrameRate=previousFps; QualitySettings.vSyncCount=previousVsync; Application.runInBackground=previousBackground; }
        public void Exit()
        {
            if(leaving) return;
            if(Exporter.Capturing || Exporter.Encoding) { Stop(); Report("先等待当前 MP4 编码完成，再返回首页。"); return; }
            leaving=true; StopPlayback(); StartCoroutine(Leave());
        }
        private IEnumerator Leave()
        {
            while(loading!=null && !loading.isDone) yield return null;
            SceneManager.sceneLoaded-=SceneLoaded; Restore();
            yield return SceneManager.LoadSceneAsync("Bootstrap"); Destroy(gameObject);
        }
        private void Restore()
        {
            RestoreCaptureSettings(); Time.timeScale=previousScale; AudioListener.pause=previousAudioPause;
            Cursor.lockState=previousCursor; Cursor.visible=previousCursorVisible;
        }
        private void OnDestroy()
        { SceneManager.sceneLoaded-=SceneLoaded; if(Presentation!=null) Presentation.Cancel(); if(Exporter!=null) Exporter.Abort(); Restore(); }
    }
}
