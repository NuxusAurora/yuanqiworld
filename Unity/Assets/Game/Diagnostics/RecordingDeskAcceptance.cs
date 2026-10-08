using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using YuanQi3D.Recording;
using YuanQi3D.Sessions;

namespace YuanQi3D.Diagnostics
{
    public sealed class RecordingDeskAcceptance : MonoBehaviour
    {
        private string directory;
        private bool finished;
        private bool editReview;
        private float deadline;
        private Mouse mouse;
        private Keyboard keyboard;
        private InputSettings.BackgroundBehavior previousInput;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Initialize()
        {
            var args=Environment.GetCommandLineArgs(); int index=Array.IndexOf(args,"-recordingDeskReview");
            bool editing=false;
            if(index<0) { index=Array.IndexOf(args,"-recordingDeskEditReview"); editing=index>=0; }
            if(index<0 || index+1>=args.Length) return;
            var driver=new GameObject("Recording desk acceptance").AddComponent<RecordingDeskAcceptance>();
            DontDestroyOnLoad(driver); driver.directory=Path.GetFullPath(args[index+1]); Directory.CreateDirectory(driver.directory);
            driver.editReview=editing;
            driver.deadline=Time.realtimeSinceStartup+180; Application.runInBackground=true;
            driver.previousInput=InputSystem.settings.backgroundBehavior; InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
            driver.mouse=InputSystem.AddDevice<Mouse>("recording review mouse"); driver.keyboard=InputSystem.AddDevice<Keyboard>("recording review keyboard");
            Application.logMessageReceived+=driver.Log; driver.StartCoroutine(driver.Run());
        }
        private void Log(string text,string stack,LogType type)
        { if(!finished && (type==LogType.Error || type==LogType.Exception)) Fail(text+"\n"+stack); }
        private void Update() { if(!finished && Time.realtimeSinceStartup>deadline) Fail("Recording acceptance timed out"); }
        private void Fail(string message)
        { if(finished) return; finished=true; File.WriteAllText(Path.Combine(directory,"result.txt"),"FAIL: "+message); Application.Quit(1); }
        private static void Require(bool value,string message) { if(!value) throw new InvalidOperationException(message); }
        private IEnumerator Run()
        {
            yield return new WaitForSecondsRealtime(.5f); yield return Shot("01-home");
            yield return Click("录制台"); var session=GameSession.Shared;
            var desk=UnityEngine.Object.FindFirstObjectByType<RecordingDeskController>(); Require(desk!=null,"Home entry failed");
            yield return Until(()=>desk.Ready); yield return Shot("02-desk");
            Require(session.Request==null,"Desk acquired a game battle request");
            if(editReview) yield return ReviewEditing(desk);
            yield return Click("JSON 导入 / 导出设置"); yield return Shot("03-json");
            var jsonField=UnityEngine.Object.FindObjectsByType<InputField>(FindObjectsSortMode.None).Single(f=>f.text.Contains("三回合宣传片") && f.text.Contains("version"));
            jsonField.text="{}"; yield return Click("导入文本"); Require(desk.Status.Contains("失败"),"Bad import was accepted");
            jsonField.text=RecordingScript.Example().ToJson(); yield return Click("导入文本"); yield return Until(()=>desk.Ready);
            yield return Click("关闭"); yield return Click("双方侧面"); yield return Click("全息卡片：开");
            Require(!desk.CardsVisible,"Card hide control failed"); yield return Shot("04-side-no-cards");
            yield return Click("全息卡片：关"); desk.OutputRoot=Path.Combine(directory,"Movies");
            yield return Click("录制 MP4"); yield return Until(()=>desk.Playing && desk.Exporter.Capturing);
            yield return Until(()=>desk.Elapsed>=1.4f); desk.SetPaused(true);
            yield return new WaitForSecondsRealtime(.1f); int frames=desk.Exporter.FrameCount; float elapsed=desk.Elapsed;
            yield return new WaitForSecondsRealtime(.25f); Require(desk.Exporter.FrameCount==frames && desk.Elapsed==elapsed,"Pause recorded frames or advanced script");
            yield return Shot("05-record-paused-clean"); desk.SetPaused(false);
            yield return Until(()=>desk.SelectedStep==2 && desk.Playing,40);
            Vector3 before=desk.StageCamera.transform.position;
            float end=Time.realtimeSinceStartup+.5f;
            while(Time.realtimeSinceStartup<end)
            {
                InputSystem.QueueStateEvent(mouse,new MouseState().WithButton(MouseButton.Right,true));
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.W,Key.E)); yield return null;
            }
            InputSystem.QueueStateEvent(mouse,new MouseState()); InputSystem.QueueStateEvent(keyboard,new KeyboardState()); yield return null;
            Require(Vector3.Distance(before,desk.StageCamera.transform.position)>.2f,"Free keyboard camera did not move");
            yield return Shot("06-free-segment");
            if(editReview)
            {
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.Enter)); yield return null;
                InputSystem.QueueStateEvent(keyboard,new KeyboardState()); yield return Until(()=>desk.SelectedStep==3 || !desk.Playing);
                Require(desk.Playing && desk.Script.steps[2].duration<1.5f,"Early free take was not shortened: "+desk.Status);
            }
            yield return Until(()=>!desk.Playing,40); yield return Until(()=>!desk.Exporter.Encoding,40);
            Require(desk.Exporter.Succeeded,"Movie export failed: "+desk.Exporter.Error);
            Require(desk.Script.camera.Length>(editReview?3:10),"Free path not written into script");
            Require(File.Exists(Path.Combine(desk.Exporter.Folder,"script-recorded.json")),"Replay JSON not saved");
            Require(desk.Battle.Health(2)==0,"Final Light/Dark result changed");
            File.WriteAllText(Path.Combine(directory,"movie-path.txt"),desk.Exporter.MoviePath);
            string replayPath=Path.Combine(desk.Exporter.Folder,"script-recorded.json");
            var replay=RecordingScript.Parse(File.ReadAllText(replayPath));
            Require(Mathf.Abs(replay.Duration-desk.Script.Duration)<.001f,"Recorded script duration changed");
            yield return Shot("07-export-complete");
            yield return Click("固化自由段"); Require(desk.Script.steps.All(s=>s.kind!="free"),"Baking failed");
            yield return Click("保存 JSON"); Require(Directory.GetFiles(desk.OutputRoot,"script-*.json").Length>0,"Save JSON failed");
            if(editReview)
            {
                Require(replay.steps.All(s=>s.kind!="free") && replay.Duration<25,"Early take was not reproducible");
                string originalMovie=desk.Exporter.MoviePath; desk.ImportJson(replay.ToJson()); yield return Until(()=>desk.Ready);
                yield return Click("录制 MP4"); yield return Until(()=>desk.Playing);
                yield return Until(()=>!desk.Playing,40); yield return Until(()=>!desk.Exporter.Encoding,40);
                Require(desk.Exporter.Succeeded && desk.Exporter.MoviePath!=originalMovie,"Retake failed or overwrote first movie");
                Require(desk.Script.ToJson()==replay.ToJson() && desk.Battle.Health(2)==0,"Retake changed the script or result");
                File.WriteAllText(Path.Combine(directory,"replay-movie-path.txt"),desk.Exporter.MoviePath);
                yield return Shot("09-retake-complete");
                yield return Click("JSON 导入 / 导出设置"); yield return Shot("10-output-tools"); yield return Click("关闭");
            }
            desk.Exit(); yield return Until(()=>desk==null);
            Require(SceneManager.GetActiveScene().name=="Bootstrap" && session==GameSession.Shared && !AudioListener.pause && Time.timeScale==1,"Exit state not restored");
            yield return Shot("08-return-home");
            string result=editReview?"RECORDING_DESK_EDIT_PASS":"RECORDING_DESK_PASS";
            finished=true; File.WriteAllText(Path.Combine(directory,"result.txt"),result+": UI/import/cards/views/rounds/free/pause/MP4/replay/save/exit/session"+(editReview?"; clip commands/undo/rule rejection/early finish/recorded retake":""));
            Debug.Log("YHRS_"+result); Application.Quit(0);
        }
        private IEnumerator ReviewEditing(RecordingDeskController desk)
        {
            string original=desk.Script.ToJson();
            yield return Click("片段编排"); yield return Shot("02a-clip-tools");
            yield return Click("复制片段"); Require(desk.Script.steps.Length==6,"Copy button failed");
            var name=UnityEngine.Object.FindObjectsByType<InputField>(FindObjectsSortMode.None).Single(f=>f.gameObject.activeInHierarchy && f.text=="双方蓄气");
            name.text="补拍蓄气"; yield return Click("修改名称"); Require(desk.Script.steps[1].label=="补拍蓄气","Rename failed");
            yield return Click("上移片段"); Require(desk.SelectedStep==0,"Move button did not follow selection"); yield return Shot("02b-clip-moved");
            yield return Click("撤销修改"); yield return Click("撤销修改"); yield return Click("撤销修改");
            Require(desk.Script.ToJson()==original,"Undo did not restore original document");
            yield return Click("插入停留段"); yield return Click("删除片段");
            Require(desk.Script.steps.Length==5,"Insert/delete buttons failed");
            yield return Click("撤销修改"); yield return Click("撤销修改");
            yield return Click("02  单枪与光明"); yield return Click("上移片段");
            Require(desk.Script.ToJson()==original && desk.Status.Contains("未修改"),"Illegal action order was accepted");
            yield return Shot("02c-rule-error"); yield return Click("关闭");
        }
        private IEnumerator Until(Func<bool> predicate,float seconds=10)
        {
            float end=Time.realtimeSinceStartup+seconds;
            while(!predicate() && Time.realtimeSinceStartup<end) yield return null;
            Require(predicate(),"Recording desk timed out");
        }
        private IEnumerator Click(string label)
        {
            var button=UnityEngine.Object.FindObjectsByType<Button>(FindObjectsSortMode.None).Single(b=>b.gameObject.activeInHierarchy && b.GetComponentInChildren<Text>().text==label);
            Require(button.interactable,"Disabled button: "+label);
            var rect=(RectTransform)button.transform; Vector2 position=RectTransformUtility.WorldToScreenPoint(null,rect.TransformPoint(rect.rect.center));
            InputSystem.QueueStateEvent(mouse,new MouseState {position=position}); yield return null;
            InputSystem.QueueStateEvent(mouse,new MouseState {position=position,buttons=1}); yield return null;
            InputSystem.QueueStateEvent(mouse,new MouseState {position=position}); yield return new WaitForSecondsRealtime(.1f);
        }
        private IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame(); var texture=ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(directory,name+".png"),texture.EncodeToPNG()); Destroy(texture);
        }
        private void OnDestroy()
        {
            Application.logMessageReceived-=Log; InputSystem.settings.backgroundBehavior=previousInput;
            if(mouse!=null) InputSystem.RemoveDevice(mouse); if(keyboard!=null) InputSystem.RemoveDevice(keyboard);
        }
    }
}
