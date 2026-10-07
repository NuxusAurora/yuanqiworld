using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using K = YuanQi3D.Battle.DragonShieldKit;

namespace YuanQi3D.Battle
{
    // Adapted from the supplied shield; the defender owns one panel, including concurrent impacts.
    public sealed class DragonShield : MonoBehaviour, ISkillVfx
    {
        public const float Lifetime = 5f;
        const float DeployTime = .45f, OffTime = 3.2f;
        public float effectScale = .75f;
        public bool IsCasting { get; private set; }
        public float Elapsed { get; private set; }
        public int ImpactCount { get; private set; }
        public K.Panel Shape { get; private set; }
        public Transform WorldRoot { get; private set; }
        public Material ShieldMaterial { get; private set; }
        public AudioClip LastAudioClip => audioFx?.LastClip;
        public bool HumPlaying => audioFx != null && audioFx.HumPlaying;
        readonly List<Object> owned = new List<Object>();
        readonly System.Random rng = new System.Random();
        readonly Color mainColor = new Color32(0x2f,0xe0,0xc8,255), hotColor = new Color32(0xd8,0xff,0xf6,255);
        FxBillboards parts;
        FxAudio audioFx;
        Renderer baseGlow;
        float moteAcc, hitTime = -1f, evaluated;
        bool hum, pulse, off;
        T Own<T>(T value) where T : Object { owned.Add(value); return value; }

        public static DragonShield Spawn(Transform owner)
        {
            var go = new GameObject("Dragon shield skill VFX"); go.transform.SetParent(owner, false);
            return go.AddComponent<DragonShield>();
        }
        void Awake()
        {
            parts = new FxBillboards(K.Template("Particles")); audioFx = new FxAudio(gameObject, 0f);
        }
        public void BeginCast(Vector3 panelCenter, Vector3 incomingDirection)
        {
            if (IsCasting) return;
            IsCasting = true;
            incomingDirection.y = 0;
            if (incomingDirection.sqrMagnitude < .001f) incomingDirection = Vector3.forward;
            WorldRoot = new GameObject("DragonShield_FX").transform;
            WorldRoot.SetPositionAndRotation(panelCenter,
                Quaternion.LookRotation(Vector3.Cross(incomingDirection.normalized, Vector3.up), Vector3.up));
            WorldRoot.localScale = Vector3.one * effectScale;
            // Keep the supplied contact shape; its center is placed above the defender's head.
            Shape = new K.Panel(new Vector3(.7f,0,0),1.75f,new Vector3(-.6f,.8f,0),.95f,.92f,.8f);
            var mesh = Own(K.BuildPanelMesh(Shape));
            // The curved upper corners extend behind the source's ground origin.
            // Put the entire panel, including its ripple bounds, ahead of the defender.
            float forwardOffset = mesh.bounds.max.x * effectScale + .3f;
            WorldRoot.position = panelCenter - Vector3.up * (mesh.bounds.center.y * effectScale)
                - incomingDirection.normalized * forwardOffset;
            var panel = new GameObject("ShieldPanel",typeof(MeshFilter),typeof(MeshRenderer));
            panel.transform.SetParent(WorldRoot,false); panel.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = panel.GetComponent<MeshRenderer>(); renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            ShieldMaterial = Own(K.NewShieldMaterial(K.Template("Holo"),Shape,mainColor,hotColor));
            renderer.sharedMaterial = ShieldMaterial;
            var glowMat = Own(K.ParticleMat(K.Template("Particles"),Own(K.SoftTex()),true));
            var quad = Own(K.Quad(new Vector3(-.5f,0,-.5f),Vector3.right,Vector3.forward));
            baseGlow = K.MakeBaseGlow(Shape,WorldRoot,glowMat,quad); Own(baseGlow.sharedMaterial);
            audioFx.Play("deploy"); ApplyPose();
        }
        public void Hit(Vector3 worldContact)
        {
            if (!IsCasting || WorldRoot == null) return;
            hitTime = Elapsed; ImpactCount++;
            ShieldMaterial.SetVector(K.ID_HitPos,WorldRoot.InverseTransformPoint(worldContact));
            audioFx.Play("impact");
        }
        void Update()
        {
            if (!IsCasting) return;
            Elapsed += Time.deltaTime;
            if (Elapsed >= Lifetime) Destroy(gameObject);
        }
        public void ApplyPose()
        {
            if (!IsCasting || WorldRoot == null) return;
            float dt = Mathf.Max(0,Elapsed-evaluated); evaluated = Elapsed;
            float t = Elapsed;
            ShieldMaterial.SetFloat(K.ID_TimeS,t);
            ShieldMaterial.SetFloat(K.ID_Reveal,K.EaseOut(K.Seg(t,0,DeployTime)));
            ShieldMaterial.SetFloat(K.ID_Fade,K.Seg(t,OffTime,OffTime+.6f)*1.05f);
            ShieldMaterial.SetFloat(K.ID_Pulse,t>1.3f && t<2f ? K.Seg(t,1.3f,2f) : 0);
            ShieldMaterial.SetFloat(K.ID_HitT,hitTime < 0 ? -1 : t-hitTime);
            float boost = hitTime < 0 ? 0 : Mathf.Exp(-(t-hitTime)*7);
            float alpha = (.6f+.4f*K.Seg(t,0,.2f))*(1-K.Seg(t,OffTime+.5f,OffTime+.7f))*(1+boost*1.2f);
            ShieldMaterial.SetFloat(K.ID_Alpha,alpha);
            var glow = mainColor; glow.a = K.Seg(t,0,.15f)*.55f*(1-K.Seg(t,OffTime,OffTime+.5f))*(.85f+.15f*Mathf.Sin(t*13))*(1+boost);
            baseGlow.sharedMaterial.SetColor(K.ID_BaseColor,glow);
            if (t>.3f && !hum) { hum=true; audioFx.HumStart(); }
            if (t>1.3f && !pulse) { pulse=true; audioFx.Play("pulse"); }
            if (t>.5f && t<OffTime && Rnd(0,1)<dt*2.5f) audioFx.Play("crackle");
            if (t>.3f && t<OffTime)
            {
                moteAcc += dt*14;
                while (moteAcc>1) { moteAcc--; Mote(Shape.RandPoint(rng),new Vector3(Rnd(-.05f,.05f),Rnd(.15f,.45f),Rnd(-.05f,.05f)),Rnd(.8f,1.4f),.05f,.02f,0x7ff5e0,.8f,0,.5f); }
            }
            if (t<DeployTime && dt>0)
                for(int i=0;i<3;i++) Mote(Shape.RandPoint(rng),Vector3.up*Rnd(.1f,.4f),Rnd(.3f,.6f),.07f,.02f,0xd8fff6,.7f*(1-t/DeployTime),0,1);
            if (t>OffTime && !off) { off=true; audioFx.HumStop(); audioFx.Play("shatter"); }
            if (t>OffTime && t<OffTime+.6f && dt>0)
                for(int i=0;i<6;i++)
                {
                    var pt=Shape.RandPoint(rng); var n=(pt-Shape.C).normalized;
                    Mote(pt,new Vector3(n.x*Rnd(.1f,.5f),Rnd(-.2f,.4f),n.z*Rnd(.1f,.5f)),Rnd(.5f,1),.08f,.02f,0x9ffbe8,.9f,.4f,1.2f);
                }
            parts.scale=effectScale; parts.Update(dt); audioFx.Update(dt);
        }
        void Mote(Vector3 position,Vector3 velocity,float life,float s0,float s1,int hex,float alpha,float grav,float drag)
            => parts.Spawn(WorldRoot.TransformPoint(position),WorldRoot.TransformVector(velocity),life,s0,s1,K.Hex(hex),alpha,grav,drag,true);
        float Rnd(float a,float b) => a+(float)rng.NextDouble()*(b-a);
        void OnDestroy()
        {
            if (WorldRoot) Destroy(WorldRoot.gameObject);
            parts?.Dispose(); audioFx?.Dispose();
            foreach(var asset in owned) if(asset) Destroy(asset);
            owned.Clear();
        }
    }
}
