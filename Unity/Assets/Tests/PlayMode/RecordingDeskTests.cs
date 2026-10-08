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
            Assert.That(desk.Script.camera[1].time,Is.EqualTo(15));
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
        private static T Find<T>() where T:UnityEngine.Object => UnityEngine.Object.FindFirstObjectByType<T>();
        private static IEnumerator Until(Func<bool> test,float seconds=10)
        {
            float end=Time.realtimeSinceStartup+seconds;
            while(!test() && Time.realtimeSinceStartup<end) yield return null;
            Assert.That(test(),Is.True,"Recording desk timed out");
        }
        [UnityTearDown] public IEnumerator Cleanup()
        {
            var desk=Find<RecordingDeskController>(); if(desk!=null) { desk.Exit(); yield return Until(()=>desk==null); }
            Time.timeScale=1; AudioListener.pause=false; yield return SceneManager.LoadSceneAsync("Bootstrap");
        }
    }
}
