using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using YuanQi3D.Battle;
using YuanQi3D.Recording;
using YuanQi3D.Sessions;

namespace YuanQi3D.Tests
{
    public sealed class RecordingDeskTests
    {
        [Test] public void ExampleRoundTripsAndPreflightsAllThreeRounds()
        {
            var script=RecordingScript.Parse(RecordingScript.Example().ToJson());
            Assert.That(script.steps.Count(s=>s.kind=="round"),Is.EqualTo(3));
            Assert.That(script.steps.Any(s=>s.kind=="free"),Is.True);
            Assert.That(script.Duration,Is.EqualTo(26));
        }
        [Test] public void InvalidInputsFailBeforePlayback()
        {
            var s=RecordingScript.Example(); s.version=2;
            Assert.Throws<ArgumentException>(()=>s.Validate());
            s=RecordingScript.Example(); s.steps[0].left.skill="SingleGun"; s.steps[0].left.target=2;
            Assert.Throws<ArgumentException>(()=>s.Validate(),"Insufficient energy must not be silently granted");
            s=RecordingScript.Example(); s.steps[0].left.at=float.NaN;
            Assert.Throws<ArgumentException>(()=>s.Validate());
            s=RecordingScript.Example(); s.camera[1].time=0;
            Assert.Throws<ArgumentException>(()=>s.Validate());
            s=RecordingScript.Example(); s.steps[0].left.skill="Mystery";
            Assert.Throws<ArgumentException>(()=>s.Validate());
            Assert.Throws<ArgumentException>(()=>RecordingScript.Parse("{}"));
        }
        [Test] public void CameraInterpolatesAcrossRoundBoundariesAndCutsAtDestination()
        {
            var a=new RecordingKeyframe {time=0,position=Vector3.zero,fov=40};
            var b=new RecordingKeyframe {time=20,position=Vector3.right*20,fov=60,ease="linear"};
            var keys=new[] {a,b};
            Assert.That(RecordingCamera.Evaluate(keys,8).position.x,Is.EqualTo(8).Within(.001));
            Assert.That(RecordingCamera.Evaluate(keys,12).position.x,Is.EqualTo(12).Within(.001));
            Assert.That(RecordingCamera.Evaluate(keys,10).fov,Is.EqualTo(50));
            b.ease="cut";
            Assert.That(RecordingCamera.Evaluate(keys,19.9f).position,Is.EqualTo(Vector3.zero));
            Assert.That(RecordingCamera.Evaluate(keys,20).position,Is.EqualTo(Vector3.right*20));
        }
        [UnityTest] public IEnumerator DelayedActionsKeepUnifiedRulesAndCancellationStopsFutureAction()
        {
            yield return SceneManager.LoadSceneAsync("Bootstrap");
            var session=GameSession.Shared; var desk=RecordingDeskController.Open();
            yield return Until(()=>desk.Ready);
            var script=RecordingScript.Example(); script.steps=new[] {script.steps[0]}; script.steps[0].duration=4;
            script.camera=new[] {script.camera[0]}; script.steps[0].left.at=.15f; script.steps[0].right.at=1.5f;
            Assert.That(desk.ImportJson(script.ToJson()),Is.True); yield return Until(()=>desk.Ready);
            desk.Play(); yield return Until(()=>desk.Playing);
            var starts=new List<int>(); desk.Presentation.ActionStarted+=starts.Add;
            Assert.That(desk.Battle.Energy(1),Is.EqualTo(1)); Assert.That(desk.Battle.Energy(2),Is.EqualTo(1));
            yield return Until(()=>starts.Contains(1)); Assert.That(starts,Has.No.Member(2));
            desk.SetPaused(true); float frozen=desk.Elapsed;
            yield return new WaitForSecondsRealtime(.2f); Assert.That(desk.Elapsed,Is.EqualTo(frozen));
            Assert.That(AudioListener.pause,Is.True);
            desk.SetPaused(false); desk.Stop(); yield return new WaitForSecondsRealtime(1.6f);
            Assert.That(starts,Has.No.Member(2),"Cancelled delayed action fired");
            Assert.That(GameSession.Shared,Is.SameAs(session)); Assert.That(session.Request,Is.Null);
        }
        [UnityTest] public IEnumerator InvalidImportPreservesScriptAndFreeSegmentCanBeInsertedAndBaked()
        {
            yield return SceneManager.LoadSceneAsync("Bootstrap"); Time.timeScale=.8f;
            var desk=RecordingDeskController.Open(); yield return Until(()=>desk.Ready);
            var original=desk.Script;
            Assert.That(desk.ImportJson("{}"),Is.False); Assert.That(desk.Script,Is.SameAs(original));
            desk.SelectStep(0); desk.InsertFree(); Assert.That(desk.Script.steps[1].kind,Is.EqualTo("free"));
            Assert.That(desk.Script.camera.Any(k=>k.time==15),Is.True);
            desk.BakeFreeSegments(); Assert.That(desk.Script.steps.Any(s=>s.kind=="free"),Is.False); desk.Script.Validate();
            desk.SetPreviewTime(2); desk.SetView(1); desk.AddKeyframe();
            Assert.That(desk.Script.camera.Any(k=>k.time==2),Is.True);
            desk.Exit(); yield return Until(()=>desk==null);
            Assert.That(Time.timeScale,Is.EqualTo(.8f)); Assert.That(AudioListener.pause,Is.False);
            Assert.That(SceneManager.GetActiveScene().name,Is.EqualTo("Bootstrap"));
        }
        [UnityTest] public IEnumerator FreePathIsSavedAndTooShortPresentationStopsWithError()
        {
            yield return SceneManager.LoadSceneAsync("Bootstrap");
            var desk=RecordingDeskController.Open(); yield return Until(()=>desk.Ready);
            var script=RecordingScript.Example(); script.steps=new[] {new RecordingStep {kind="free",duration=.4f,label="free"}};
            script.camera=new[] {script.camera[0]}; desk.ImportJson(script.ToJson()); yield return Until(()=>desk.Ready);
            desk.Play(); yield return Until(()=>desk.Playing); yield return Until(()=>!desk.Playing);
            Assert.That(desk.Script.camera.Length,Is.GreaterThan(2)); desk.Script.Validate();
            script=RecordingScript.Example(); script.steps=new[] {script.steps[0]}; script.steps[0].duration=.2f;
            script.steps[0].left.at=script.steps[0].right.at=.1f; script.camera=new[] {script.camera[0]};
            desk.ImportJson(script.ToJson()); yield return Until(()=>desk.Ready); desk.Play();
            yield return Until(()=>desk.Playing); yield return Until(()=>!desk.Playing);
            Assert.That(desk.Status,Does.Contain("时长不足")); Assert.That(desk.Presentation.IsPlaying,Is.False);
        }
        [UnityTest] public IEnumerator ExitDuringSceneLoadReturnsHomeWithoutAcquiringSession()
        {
            yield return SceneManager.LoadSceneAsync("Bootstrap"); var session=GameSession.Shared;
            var desk=RecordingDeskController.Open(); desk.Exit(); yield return Until(()=>desk==null);
            Assert.That(SceneManager.GetActiveScene().name,Is.EqualTo("Bootstrap"));
            Assert.That(session.Request,Is.Null); Assert.That(Find<RecordingDeskController>(),Is.Null);
        }
        [UnityTest] public IEnumerator ShorterStepRetimesItsInteriorCameraAndKeepsLaterPath()
        {
            yield return SceneManager.LoadSceneAsync("Bootstrap");
            var desk=RecordingDeskController.Open(); yield return Until(()=>desk.Ready);
            var script=RecordingScript.Example();
            script.steps=new[] {new RecordingStep {kind="hold",duration=4},new RecordingStep {kind="hold",duration=4}};
            script.camera=Enumerable.Range(0,4).Select(i=>new RecordingKeyframe {time=new[] {0,2,4,8}[i],position=Vector3.right*i}).ToArray();
            desk.ImportJson(script.ToJson()); yield return Until(()=>desk.Ready);
            desk.ReplaceSelected(new RecordingStep {kind="hold",duration=1});
            Assert.That(desk.Script.Duration,Is.EqualTo(5),desk.Status);
            Assert.That(desk.Script.camera.Select(k=>k.time),Is.EqualTo(new[] {0f,.5f,1f,5f}));
            Assert.That(desk.Script.camera[1].position,Is.EqualTo(Vector3.right)); desk.Script.Validate();
        }
        [UnityTest] public IEnumerator EarlyFreeFinishStoresRealDurationAndMovesFollowingCamera()
        {
            yield return SceneManager.LoadSceneAsync("Bootstrap");
            var desk=RecordingDeskController.Open(); yield return Until(()=>desk.Ready);
            var script=RecordingScript.Example();
            script.steps=new[] {new RecordingStep {kind="free",duration=3},new RecordingStep {kind="hold",duration=1}};
            script.camera=new[] {script.camera[0],new RecordingKeyframe {time=3,position=Vector3.one},new RecordingKeyframe {time=4,position=Vector3.one*2}};
            desk.ImportJson(script.ToJson()); yield return Until(()=>desk.Ready); desk.Play();
            yield return Until(()=>desk.Playing && desk.Elapsed>=.2f,10,()=>desk.Status);
            desk.SetPaused(true); desk.ContinueFree(); yield return new WaitForSecondsRealtime(.15f);
            Assert.That(desk.SelectedStep,Is.EqualTo(0),"Paused Enter must not finish the free segment");
            desk.SetPaused(false); desk.ContinueFree(); yield return Until(()=>desk.SelectedStep==1 || !desk.Playing,10,()=>desk.Status);
            Assert.That(desk.SelectedStep,Is.EqualTo(1),desk.Status);
            Assert.That(desk.Script.steps[0].duration,Is.InRange(.1f,.5f));
            Assert.That(desk.Script.Duration,Is.InRange(1.1f,1.5f));
            Assert.That(desk.Script.camera.Last().time,Is.EqualTo(desk.Script.Duration).Within(.001));
            yield return Until(()=>!desk.Playing,10,()=>desk.Status); desk.BakeFreeSegments(); desk.Script.Validate();
            Assert.That(desk.Script.steps[0].kind,Is.EqualTo("hold"));
        }
        [Test] public void InsertDeletePreserveExistingCameraAndDeletingTailKeepsItsEntryView()
        {
            var script=RecordingScript.Example();
            script.steps=new[] {new RecordingStep {kind="hold",duration=4},new RecordingStep {kind="hold",duration=4}};
            script.camera=new[] {new RecordingKeyframe {time=0,position=Vector3.zero},
                new RecordingKeyframe {time=4,position=Vector3.right*4},new RecordingKeyframe {time=8,position=Vector3.right*8}};
            var inserted=RecordingScriptEditor.Insert(script,1,new RecordingStep {kind="hold",duration=3});
            Assert.That(inserted.Duration,Is.EqualTo(11));
            Assert.That(RecordingCamera.Evaluate(inserted.camera,5).position.x,Is.EqualTo(4));
            var restored=RecordingScriptEditor.Delete(inserted,1);
            Assert.That(restored.Duration,Is.EqualTo(8));
            Assert.That(RecordingCamera.Evaluate(restored.camera,2).position.x,Is.EqualTo(2).Within(.001));
            var tail=RecordingScriptEditor.Delete(script,1);
            Assert.That(tail.camera.Last().position.x,Is.EqualTo(4));
            Assert.That(RecordingCamera.Evaluate(tail.camera,2).position.x,Is.EqualTo(2).Within(.001));
            var head=RecordingScriptEditor.Delete(script,0);
            Assert.That(head.camera[0].time,Is.Zero); Assert.That(head.camera[0].position.x,Is.EqualTo(4));
            Assert.That(script.steps.Length,Is.EqualTo(2)); Assert.That(script.Duration,Is.EqualTo(8));
        }
        [Test] public void ReorderingKeepsGlobalLensButRejectsIllegalRoundOrderAndAliasedCopies()
        {
            var script=RecordingScript.Example();
            Assert.Throws<ArgumentException>(()=>RecordingScriptEditor.Move(script,1,0),"Gun/Light before energy must remain invalid");
            var moved=RecordingScriptEditor.Move(script,2,1);
            Assert.That(moved.steps[1].kind,Is.EqualTo("free"));
            Assert.That(moved.camera.Select(k=>k.time),Is.EqualTo(script.camera.Select(k=>k.time)));
            var copy=RecordingScriptEditor.Insert(script,1,script.steps[0]); copy.steps[1].left.at=2;
            Assert.That(copy.steps[0].left.at,Is.EqualTo(.8f)); Assert.That(script.steps[0].left.at,Is.EqualTo(.8f));
        }
        [Test] public void DenseFreeTakeFitsBothLimitsAndRetainsEndpoints()
        {
            var script=RecordingScript.Example(); script.steps=new[] {new RecordingStep {kind="free",duration=120}}; script.camera=new[] {script.camera[0]};
            var samples=Enumerable.Range(0,5000).Select(i=>new RecordingKeyframe {time=i*120f/4999,
                position=new Vector3(i*.1234567f,.234567f,.345678f),rotation=new Vector3(i*.1234567f,i*.234567f,i*.345678f)}).ToArray();
            var result=RecordingScriptEditor.RecordFree(script,0,120,samples);
            Assert.That(result.camera.Length,Is.InRange(2,4096));
            Assert.That(result.camera.First().position,Is.EqualTo(samples.First().position));
            Assert.That(result.camera.Last().position,Is.EqualTo(samples.Last().position));
            Assert.That(RecordingScript.Parse(result.ToJson()).camera.Length,Is.EqualTo(result.camera.Length));
        }
        [UnityTest] public IEnumerator ClipCommandsUndoAndFailedRuleEditKeepTheLastValidDocument()
        {
            yield return SceneManager.LoadSceneAsync("Bootstrap");
            var desk=RecordingDeskController.Open(); yield return Until(()=>desk.Ready);
            var tool=UnityEngine.Object.FindObjectsByType<UnityEngine.UI.Button>(FindObjectsSortMode.None)
                .Single(b=>b.gameObject.activeInHierarchy && b.GetComponentInChildren<UnityEngine.UI.Text>().text=="片段编排");
            Assert.That(tool.interactable,Is.True,"Ready must include enabled editing controls");
            string original=desk.Script.ToJson(); desk.SelectStep(1); desk.MoveSelected(-1);
            Assert.That(desk.Script.ToJson(),Is.EqualTo(original)); Assert.That(desk.CanUndo,Is.False);
            desk.SelectStep(0); desk.DuplicateSelected(); Assert.That(desk.Script.steps.Length,Is.EqualTo(6));
            desk.RenameSelected("补充蓄气"); Assert.That(desk.Script.steps[1].label,Is.EqualTo("补充蓄气"));
            desk.Undo(); Assert.That(desk.Script.steps[1].label,Is.EqualTo("双方蓄气"));
            desk.Undo(); Assert.That(desk.Script.ToJson(),Is.EqualTo(original));
            desk.InsertHold(); Assert.That(desk.Script.steps[1].kind,Is.EqualTo("hold"));
            desk.DeleteSelected(); Assert.That(desk.Script.steps.Length,Is.EqualTo(5));
            desk.SelectStep(0); desk.DeleteSelected(); Assert.That(desk.Script.steps.Length,Is.EqualTo(5),"Deleting energy would invalidate later rounds");
            desk.SetPreviewTime(2); desk.SetView(1); desk.AddKeyframe();
            Assert.That(desk.Script.camera.Any(k=>k.time==2),Is.True);
            desk.DeleteKeyframe(); Assert.That(desk.Script.camera.Any(k=>k.time==2),Is.False);
            desk.Undo(); Assert.That(desk.Script.camera.Any(k=>k.time==2),Is.True); Assert.That(desk.Elapsed,Is.EqualTo(2)); desk.Script.Validate();
        }
        [UnityTest] public IEnumerator ExportPreferencesSurviveReopeningAndInvalidToolDoesNotReplaceThem()
        {
            const string outputKey="YuanQi.Recording.Output",ffmpegKey="YuanQi.Recording.Ffmpeg";
            bool hadOutput=PlayerPrefs.HasKey(outputKey),hadTool=PlayerPrefs.HasKey(ffmpegKey);
            string oldOutput=PlayerPrefs.GetString(outputKey),oldTool=PlayerPrefs.GetString(ffmpegKey);
            try
            {
                yield return SceneManager.LoadSceneAsync("Bootstrap"); var desk=RecordingDeskController.Open(); yield return Until(()=>desk.Ready);
                string folder=System.IO.Path.Combine(Application.temporaryCachePath,"recording-preference-"+Guid.NewGuid().ToString("N"));
                desk.SetExportPreferences(folder,""); desk.SetExportPreferences(folder,System.IO.Path.Combine(folder,"missing-ffmpeg.exe"));
                Assert.That(desk.FfmpegPath,Is.Empty); Assert.That(desk.Status,Does.Contain("未保存"));
                desk.Exit(); yield return Until(()=>desk==null); desk=RecordingDeskController.Open(); yield return Until(()=>desk.Ready);
                Assert.That(desk.OutputRoot,Is.EqualTo(System.IO.Path.GetFullPath(folder))); Assert.That(desk.FfmpegPath,Is.Empty);
            }
            finally
            {
                if(hadOutput) PlayerPrefs.SetString(outputKey,oldOutput); else PlayerPrefs.DeleteKey(outputKey);
                if(hadTool) PlayerPrefs.SetString(ffmpegKey,oldTool); else PlayerPrefs.DeleteKey(ffmpegKey);
                PlayerPrefs.Save();
            }
        }
        [UnityTest] public IEnumerator FractionalClipEndsAtClampedGlobalTime()
        {
            yield return SceneManager.LoadSceneAsync("Bootstrap"); var desk=RecordingDeskController.Open(); yield return Until(()=>desk.Ready);
            var script=RecordingScript.Example(); script.steps=new[] {new RecordingStep {kind="free",duration=.3f},new RecordingStep {kind="hold",duration=1}};
            script.camera=new[] {script.camera[0]}; desk.ImportJson(script.ToJson()); yield return Until(()=>desk.Ready); desk.Play();
            yield return Until(()=>desk.Playing); yield return Until(()=>!desk.Playing,3,()=>desk.Status+" time="+desk.Elapsed+" total="+desk.Script.Duration);
            Assert.That(desk.Elapsed,Is.EqualTo(desk.Script.Duration));
        }
        private static T Find<T>() where T:UnityEngine.Object => UnityEngine.Object.FindFirstObjectByType<T>();
        private static IEnumerator Until(Func<bool> test,float seconds=10,Func<string> details=null)
        {
            float end=Time.realtimeSinceStartup+seconds;
            while(!test() && Time.realtimeSinceStartup<end) yield return null;
            Assert.That(test(),Is.True,"Recording desk timed out: "+details?.Invoke());
        }
        [UnityTearDown] public IEnumerator Cleanup()
        {
            var desk=Find<RecordingDeskController>(); if(desk!=null) { desk.Exit(); yield return Until(()=>desk==null); }
            Time.timeScale=1; AudioListener.pause=false; yield return SceneManager.LoadSceneAsync("Bootstrap");
        }
    }
}
