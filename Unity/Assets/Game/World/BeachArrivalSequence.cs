using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using YuanQi3D.Common;
using YuanQi3D.UI;

namespace YuanQi3D.World
{
    /// <summary>Scene-owned arrival. Holds existing locomotion, poses its rig, then restores it atomically.</summary>
    [DefaultExecutionOrder(100)]
    public sealed class BeachArrivalSequence : MonoBehaviour
    {
        public const float Duration = 22f;
        public const float SkipHoldSeconds = 1.2f;
        public WorldPrototypeController player;
        public Transform boat, leftOar, rightOar;
        public Camera view;
        public Terrain ground;
        public Vector3 landing;
        public bool Completed { get; private set; }
        public bool Skipped { get; private set; }
        public float Elapsed { get; private set; }
        public float SkipProgress => held / SkipHoldSeconds;
        private float held;
        private CharacterController body;
        private Animator animator;
        private Transform[] joints;
        private Quaternion[] rest;
        private Collider[] hullColliders;
        private bool[] colliderStates;
        private CharacterRig rig;
        private Vector3 mooring;
        private Quaternion mooringRotation;
        private GameObject ui;
        private GameObject skipUi;
        private Text caption;
        private Text skip;
        private Image progress;
        private Font cinematicFont;
        private bool ready;
        private bool resume;
        public void ResumeAtLanding() { resume = true; if (ready) Complete(true); }

        private void Awake()
        {
            if (player != null) player.SuspendControl(true);
        }
        private void Start()
        {
            if (player == null || boat == null || view == null || ground == null || leftOar == null || rightOar == null)
            { Debug.LogError("Beach arrival bindings are incomplete."); enabled = false; return; }
            mooring = boat.position; mooringRotation = boat.rotation;
            body = player.GetComponent<CharacterController>(); body.enabled = false;
            animator = player.GetComponentInChildren<Animator>();
            animator.Play("Idle", 0, 0); animator.Update(0); animator.enabled = false;
            joints = animator.GetComponentsInChildren<Transform>(true); rest = new Quaternion[joints.Length];
            for (int i = 0; i < joints.Length; i++) rest[i] = joints[i].localRotation;
            rig = CharacterRig.For(player.transform);
            hullColliders = boat.GetComponentsInChildren<Collider>(); colliderStates = new bool[hullColliders.Length];
            for (int i = 0; i < hullColliders.Length; i++) { colliderStates[i] = hullColliders[i].enabled; hullColliders[i].enabled = false; }
            var canvas = SliceUi.Canvas("Arrival cinematic"); ui = canvas.gameObject;
            var bottom = SliceUi.HudGroup(canvas, "Arrival caption", new Vector2(.5f, 0), new Vector2(.5f, 0),
                new Vector2(0, 56), new Vector2(840, 100));
            caption = SliceUi.HudLabel(bottom, "第一章 · 元初岛\n偷渡海滩", 25, Vector2.zero,
                new Vector2(840,100), TextAnchor.MiddleCenter);
            // Keep cinematic glyphs independent of hidden world UI rebuilding the shared font atlas.
            cinematicFont = Font.CreateDynamicFontFromOSFont(new[]{"Microsoft YaHei","Arial"},25);
            const string glyphs = "第一章 · 元初岛偷渡海滩海雾贴着漆黑的礁石缓慢移动，潮水一次次淹没小艇留下的痕迹。长按 Space 跳过继续按住…";
            cinematicFont.RequestCharactersInTexture(glyphs,25,FontStyle.Normal);
            cinematicFont.RequestCharactersInTexture(glyphs,21,FontStyle.Normal);
            caption.font = cinematicFont;
            var skipCanvas = SliceUi.Canvas("Arrival skip overlay"); skipUi=skipCanvas.gameObject;
            skipCanvas.GetComponent<Canvas>().sortingOrder=100;
            var controls=SliceUi.HudGroup(skipCanvas,"Skip controls",new Vector2(1,0),new Vector2(1,0),
                new Vector2(-36,32),new Vector2(270,50));
            skip=SliceUi.HudLabel(controls,"长按 Space 跳过",17,Vector2.zero,new Vector2(270,32),TextAnchor.MiddleRight);skip.font=cinematicFont;
            var track=SliceUi.HudRule(controls,"Skip track",new Vector2(90,-42),new Vector2(180,2),SliceUi.HudMuted).rectTransform;
            progress=SliceUi.Panel(track,"Hold progress",Vector2.zero,Vector2.one,new Color(.8f,.7f,.45f)).GetComponent<Image>();
            progress.gameObject.SetActive(false);
            ready = true;
            Pose(0);
            if (resume) Complete(true);
        }
        private void Update()
        {
            if (!ready || Completed) return;
            bool pressed = Keyboard.current != null && Keyboard.current.spaceKey.isPressed;
            held = pressed ? Mathf.Min(SkipHoldSeconds, held + Time.unscaledDeltaTime) : 0;
            skip.text=pressed ? "继续按住 Space…" : "长按 Space 跳过";
            progress.gameObject.SetActive(held>0);
            if(held>0)progress.rectTransform.anchorMax=new Vector2(SkipProgress,1);
            if (held >= SkipHoldSeconds) { Complete(true); return; }
            Elapsed += Time.deltaTime;
            if (Elapsed >= Duration) Complete(false);
        }
        private void LateUpdate() { if (ready && !Completed) Pose(Elapsed); }

        private void Pose(float t)
        {
            float approach = Mathf.SmoothStep(0, 1, Mathf.Clamp01(t / 12f));
            Vector3 start = mooring + new Vector3(-17, 0, -29);
            boat.position = Vector3.Lerp(start, mooring, approach) + Vector3.up * ((Mathf.Sin(t * 1.8f) * .035f - .20f) * (1-approach));
            boat.rotation = mooringRotation * Quaternion.Euler(Mathf.Sin(t*1.4f)*.5f*(1-approach), -8*(1-approach), Mathf.Sin(t*1.7f)*1.1f*(1-approach));
            float stroke = t * Mathf.PI * 2 / 2.6f;
            float rowing = 1 - Mathf.SmoothStep(0,1,(t-10.5f)/2f);
            leftOar.localRotation = Quaternion.Euler(0, Mathf.Sin(stroke)*24*rowing, 25+Mathf.Cos(stroke)*12*rowing);
            rightOar.localRotation = Quaternion.Euler(0, -Mathf.Sin(stroke)*24*rowing, -25-Mathf.Cos(stroke)*12*rowing);
            float rise = Mathf.SmoothStep(0,1,(t-12)/2f);
            if (t < 14)
            {
                RestorePose();
                player.transform.SetPositionAndRotation(boat.TransformPoint(new Vector3(0, Mathf.Lerp(-.13f,.34f,rise), .25f)), boat.rotation * Quaternion.Euler(0,180,0));
                SitLeg("Leg.L", "Shin.L", "Foot.L", 1-rise);
                SitLeg("Leg.R", "Shin.R", "Foot.R", 1-rise);
                var spine = rig.Get(RigPoint.Spine);
                if (spine != null) spine.rotation = Quaternion.AngleAxis(Mathf.Sin(stroke)*7*rowing*(1-rise),player.transform.right)*spine.rotation;
                // The rower faces aft, so their left hand belongs to the starboard oar.
                BendArm(RigPoint.LeftArm,RigPoint.LeftForearm,RigPoint.LeftHand,rightOar.TransformPoint(new Vector3(-.43f,0,0)),1-rise);
                BendArm(RigPoint.RightArm,RigPoint.RightForearm,RigPoint.RightHand,leftOar.TransformPoint(new Vector3(.43f,0,0)),1-rise);
            }
            else
            {
                if (!animator.enabled) { RestorePose(); animator.enabled = true; }
                leftOar.gameObject.SetActive(false); rightOar.gameObject.SetActive(false);
                float u = Mathf.SmoothStep(0,1,(t-14)/8f);
                Vector3 from = mooring + mooringRotation * new Vector3(0,.34f,.25f);
                Vector3 position = Vector3.Lerp(from,landing,u);
                float step = Mathf.Clamp01((t-14)/2f);
                float shoreHeight = ground.SampleHeight(position) + ground.transform.position.y + .03f;
                position.y = Mathf.Lerp(from.y,shoreHeight,Mathf.SmoothStep(0,1,step)) + Mathf.Sin(step*Mathf.PI)*.20f;
                player.transform.position = position;
                player.transform.rotation = Quaternion.Slerp(mooringRotation*Quaternion.Euler(0,180,0), Quaternion.LookRotation(landing-from), Mathf.Clamp01((t-14)/.8f));
                animator.SetFloat("MoveSpeed", t < 21.6f ? 1f : 0f); animator.SetBool("Running",false);
            }
            caption.text = t < 5 ? "第一章 · 元初岛\n偷渡海滩" : t < 12 ? "海雾贴着漆黑的礁石缓慢移动，潮水一次次淹没小艇留下的痕迹。" : "";
            // Continuous dolly from the sea-side establishing angle to a close landing view.
            float dolly = Mathf.SmoothStep(0,1,t/14f);
            Vector3 target = player.transform.position + Vector3.up*1.1f;
            Vector3 offset = Vector3.Lerp(new Vector3(7,3.4f,-9),new Vector3(-4,2.4f,-5),dolly);
            view.transform.SetPositionAndRotation(target+offset,Quaternion.LookRotation(-offset));
        }
        private void SitLeg(string thighName, string shinName, string footName, float weight)
        {
            Transform Find(string name) => Array.Find(joints,j=>j.name==name);
            var thigh=Find(thighName); var shin=Find(shinName); var foot=Find(footName);
            if (thigh==null || shin==null || foot==null) return;
            Vector3 desired = player.transform.forward*.45f-player.transform.up*.08f;
            thigh.rotation=Quaternion.Slerp(thigh.rotation,Quaternion.FromToRotation(shin.position-thigh.position,desired)*thigh.rotation,weight);
            shin.rotation=Quaternion.Slerp(shin.rotation,Quaternion.FromToRotation(foot.position-shin.position,-player.transform.up)*shin.rotation,weight);
        }
        private void BendArm(RigPoint a,RigPoint b,RigPoint c,Vector3 grip,float weight)
        {
            var upper=rig.Get(a); var lower=rig.Get(b); var hand=rig.Get(c);
            if (upper==null || lower==null || hand==null) return;
            TwoBonePose.Solve(upper,lower,hand,Vector3.Lerp(hand.position,grip,weight),-player.transform.up,hand.rotation);
        }
        private void RestorePose()
        { if(joints!=null) for(int i=0;i<joints.Length;i++) if(joints[i]!=null) joints[i].localRotation=rest[i]; }
        private void Complete(bool skipped)
        {
            if (Completed || !ready) return;
            Completed=true; Skipped=skipped;
            RestorePose(); boat.SetPositionAndRotation(mooring,mooringRotation);
            leftOar.gameObject.SetActive(false); rightOar.gameObject.SetActive(false);
            for(int i=0;i<hullColliders.Length;i++) hullColliders[i].enabled=colliderStates[i];
            player.transform.SetPositionAndRotation(landing,Quaternion.Euler(0,45,0));
            animator.enabled=true; animator.SetFloat("MoveSpeed",0); animator.SetBool("Running",false); animator.Play("Idle",0,0);
            body.enabled=true; player.SuspendControl(false);
            if(ui!=null) Destroy(ui);
            if(skipUi!=null) Destroy(skipUi);
        }
        private void OnDisable()
        {
            if(ready && !Completed) Complete(false);
            else if(!ready && player!=null) player.SuspendControl(false);
        }
        private void OnDestroy() { if(ui!=null) Destroy(ui); if(skipUi!=null) Destroy(skipUi); if(cinematicFont!=null) Destroy(cinematicFont); }
    }
}
