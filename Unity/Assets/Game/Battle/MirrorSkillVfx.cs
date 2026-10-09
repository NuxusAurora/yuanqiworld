using System;
using UnityEngine;
using YuanQi3D.Common;

namespace YuanQi3D.Battle
{
    // Actor pose/ownership adapter. The mirror owns geometry, reflection and instance audio.
    public sealed class MirrorSkillVfx : MonoBehaviour, ISkillVfx
    {
        private Transform actor, arm, forearm, hand;
        public MirrorDeflect Strike { get; private set; }
        public bool IsCasting => Strike != null && Strike.IsCasting;

        public static MirrorSkillVfx Spawn(Transform caster, bool unscaledTime = false)
        {
            var root = new GameObject("Mirror skill VFX");
            root.transform.SetParent(caster,false);
            var effect = root.AddComponent<MirrorSkillVfx>();
            try { effect.Build(caster,unscaledTime); }
            catch { Destroy(root); throw; }
            return effect;
        }
        private void Build(Transform caster, bool unscaledTime)
        {
            actor = caster;
            var rig = CharacterRig.For(caster);
            arm = rig.Get(RigPoint.RightArm); forearm = rig.Get(RigPoint.RightForearm); hand = rig.Get(RigPoint.RightHand);
            var geometry = new GameObject("MirrorDeflect geometry");
            geometry.SetActive(false);
            geometry.transform.SetParent(transform,false);
            Vector3 forward = Vector3.ProjectOnPlane(caster.forward,Vector3.up).normalized;
            geometry.transform.SetPositionAndRotation(caster.position+forward*.9f,Quaternion.FromToRotation(Vector3.right,forward));
            Strike = geometry.AddComponent<MirrorDeflect>();
            Strike.externalPlayback = true; Strike.UseUnscaledTime = unscaledTime;
            Strike.playOnStart = Strike.autoLoop = Strike.keyboardTrigger = Strike.clickGroundToCast = false;
            Strike.placeCamera = Strike.cameraPan = Strike.cameraShake = Strike.applySceneLook = false;
            Strike.showAttacker = Strike.showDefender = Strike.showBackdrop = false;
            Strike.autoFormAngle = false; Strike.effectScale = .82f; Strike.reflectionResolution = 512; Strike.reflectionMsaa = 1;
            Strike.glassShader = ShaderAsset("MirrorDeflectGlass");
            Strike.fxShader = ShaderAsset("MirrorDeflectFx");
            Strike.orbShader = ShaderAsset("MirrorDeflectOrb");
            Strike.litShader = ShaderAsset("Frame");
            var camera = Camera.main;
            if (camera != null)
            {
                var view = geometry.transform.InverseTransformDirection(camera.transform.position-geometry.transform.position).normalized;
                Strike.formPsi = Mathf.Atan2(-view.z,1f+view.x)*Mathf.Rad2Deg;
                Strike.targetCamera = camera;
            }
            geometry.SetActive(true);
            Strike.BeginPreview();
        }
        private static Shader ShaderAsset(string name)
        {
            var asset = Resources.Load<Material>("YuanQi/Battle/VFX/MirrorDeflect/"+name);
            if (asset == null) throw new InvalidOperationException("Missing mirror shader material: "+name);
            return asset.shader;
        }
        public void BeginCast() => Strike.BeginCast();
        private void Update() { if (IsCasting && !Strike.IsPlaying) Destroy(gameObject); }
        public void ApplyPose()
        {
            if (Strike == null || arm == null || hand == null || Strike.IsBroken) return;
            float time = Strike.CurrentTime;
            float weight = Mathf.SmoothStep(0,1,Mathf.Clamp01(time/.22f)) *
                (1f-Mathf.SmoothStep(0,1,Mathf.Clamp01((time-Strike.timing.flipStart)/.6f)));
            Vector3 desired = Vector3.Lerp(hand.position,actor.TransformPoint(new Vector3(.18f,1.2f,.6f)),weight);
            if (forearm != null) TwoBonePose.Solve(arm,forearm,hand,desired,actor.right+actor.forward*.3f,Quaternion.LookRotation(actor.forward,actor.up));
        }
        private void OnDisable() { if (Strike != null) Strike.gameObject.SetActive(false); }
    }
}
