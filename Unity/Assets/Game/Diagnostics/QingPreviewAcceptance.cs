using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;
using YuanQi3D.Battle;
using YuanQi3D.Preview;

namespace YuanQi3D.Diagnostics
{
    internal static class QingPreviewAcceptance
    {
        public static IEnumerator Run(string directory)
        {
            var mouse=InputSystem.AddDevice<Mouse>("Qing preview pointer");
            yield return Click(mouse,"特效预览");
            var preview=UnityEngine.Object.FindFirstObjectByType<VfxPreviewController>();
            Require(preview!=null,"Home entry did not open preview");
            yield return Until(()=>preview.Ready);
            yield return Click(mouse,"0.25×"); yield return Click(mouse,"招式特效"); yield return Click(mouse,"嵚");
            yield return Until(()=>preview.Ready);
            yield return Click(mouse,"施法者近景");
            var wall=preview.Actors[0].GetComponentInChildren<QingReflectWall>();
            Require(wall!=null&&!wall.IsCasting&&!wall.Panel.gameObject.activeSelf,"Preview selection must show lines alone");
            yield return new WaitForSeconds(.45f); yield return Capture(directory,"01-preview-qing-two-lines");
            var world=wall.WorldRoot;
            yield return Until(()=>wall.IsCasting,10);
            Require(wall.WorldRoot==world,"Preview confirmation replaced lines");
            yield return Until(()=>wall.Elapsed>.62f); yield return Capture(directory,"02-preview-qing-confirm-growing");
            yield return Until(()=>wall.Elapsed>1.1f); yield return Capture(directory,"03-preview-qing-closed-wall");
            yield return Click(mouse,"暂停"); Require(preview.Paused,"Pause failed");
            yield return Capture(directory,"04-preview-qing-paused");
            yield return Click(mouse,"继续"); yield return Click(mouse,"交互组合");
            yield return Click(mouse,"目标近景"); yield return Click(mouse,"单枪 / 嵚反杀");
            yield return Until(()=>preview.Ready);
            yield return Until(()=>preview.Actors[1].GetComponentInChildren<QingReflectWall>()?.BulletImpactCount==1,15);
            Require(preview.CurrentBattle.Health(1)==0&&preview.CurrentBattle.Health(2)>0,"Gun counter changed rules");
            yield return Capture(directory,"05-preview-gun-qing-return");
            yield return Click(mouse,"黑暗 / 嵚反杀"); yield return Until(()=>preview.Ready);
            yield return Click(mouse,"0.5×"); yield return Click(mouse,"双方侧面");
            yield return Until(()=>preview.Actors[1].GetComponentInChildren<QingReflectWall>()?.DarkImpactCount==1,15);
            yield return Capture(directory,"06-preview-dark-qing-return");
            yield return Until(()=>preview.Actors[0].GetComponent<CombatantPresentation>().IsDefeated);
            Require(preview.CurrentBattle.Health(1)==0&&preview.CurrentBattle.Health(2)>0,"Dark counter changed rules");
            yield return Capture(directory,"07-preview-dark-qing-defeated");
            yield return Click(mouse,"返回首页"); yield return Until(()=>preview==null);
            Require(UnityEngine.Object.FindFirstObjectByType<QingReflectWall>()==null&&GameObject.Find("Qing reflected dark orb")==null,"Exit leaked Qing");
            yield return Capture(directory,"08-preview-return-home"); InputSystem.RemoveDevice(mouse);
            File.WriteAllText(Path.Combine(directory,"result.txt"),"QING_PREVIEW_PASS: actual pointer opened home viewer, selected Qing two-line preview/confirmation, pause, gun and dark counter recipes, camera/speed, exit cleanup.");
            Debug.Log("YHRS_QING_PREVIEW_PASS");
        }
        static IEnumerator Click(Mouse mouse,string label)
        {
            var button=UnityEngine.Object.FindObjectsByType<Button>(FindObjectsSortMode.None).Single(b=>b.GetComponentInChildren<Text>()?.text.TrimStart('✓',' ')==label&&b.gameObject.activeInHierarchy);
            var rect=(RectTransform)button.transform;
            Vector2 point=RectTransformUtility.WorldToScreenPoint(null,rect.TransformPoint(rect.rect.center));
            InputSystem.QueueStateEvent(mouse,new MouseState { position=point }); yield return null;
            InputSystem.QueueStateEvent(mouse,new MouseState { position=point,buttons=1 }); yield return null;
            InputSystem.QueueStateEvent(mouse,new MouseState { position=point }); yield return new WaitForSecondsRealtime(.08f);
        }
        static IEnumerator Until(Func<bool> p,float seconds=10)
        { float end=Time.realtimeSinceStartup+seconds; while(!p()&&Time.realtimeSinceStartup<end) yield return null; Require(p(),"Qing preview boundary timed out"); }
        static IEnumerator Capture(string directory,string name)
        { yield return new WaitForEndOfFrame(); var image=ScreenCapture.CaptureScreenshotAsTexture(); File.WriteAllBytes(Path.Combine(directory,name+".png"),image.EncodeToPNG()); UnityEngine.Object.Destroy(image); }
        static void Require(bool p,string message) { if(!p) throw new InvalidOperationException(message); }
    }
}
