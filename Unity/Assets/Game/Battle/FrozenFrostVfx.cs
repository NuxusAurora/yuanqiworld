using YuanQi3D.Common;
using System;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace YuanQi3D.Battle
{
    /// <summary>Readable frost veins on forearms and boots while the rule status is active.</summary>
    public sealed class FrozenFrostVfx : MonoBehaviour
    {
        private Transform actor;
        private Transform[] forearms, hands, shins, feet;
        private LineRenderer[] veins;
        private Material frostMaterial;

        public static FrozenFrostVfx Spawn(Transform target, Material sourceMaterial)
        {
            if (target == null || sourceMaterial == null)
                throw new ArgumentNullException(target == null ? nameof(target) : nameof(sourceMaterial));
            var root = new GameObject("Frozen status frost");
            root.transform.SetParent(target, false);
            var effect = root.AddComponent<FrozenFrostVfx>();
            effect.Build(target, sourceMaterial);
            return effect;
        }

        private void Build(Transform target, Material sourceMaterial)
        {
            actor = target;
            forearms = new[] { CharacterRig.For(actor).Get(RigPoint.LeftForearm), CharacterRig.For(actor).Get(RigPoint.RightForearm) };
            hands = new[] { CharacterRig.For(actor).Get(RigPoint.LeftHand), CharacterRig.For(actor).Get(RigPoint.RightHand) };
            shins = new[] { CharacterRig.For(actor).Get(RigPoint.LeftShin), CharacterRig.For(actor).Get(RigPoint.RightShin) };
            feet = new[] { CharacterRig.For(actor).Get(RigPoint.LeftFoot), CharacterRig.For(actor).Get(RigPoint.RightFoot) };
            if (forearms.Any(b => b == null) || hands.Any(b => b == null) ||
                shins.Any(b => b == null) || feet.Any(b => b == null))
                throw new InvalidOperationException("Frozen frost needs forearm and foot bones.");
            frostMaterial = new Material(sourceMaterial) { name = "Frozen status frost (runtime)" };
            frostMaterial.SetTexture("_BaseMap", Texture2D.whiteTexture);
            frostMaterial.SetFloat("_Blend", 0f);
            frostMaterial.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            frostMaterial.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            var pale = new Color(.75f, .95f, 1f, .82f);
            frostMaterial.SetColor("_BaseColor", pale);
            frostMaterial.SetColor("_Color", pale);
            veins = new LineRenderer[12];
            for (int i = 0; i < veins.Length; i++)
            {
                var child = new GameObject(i < 6 ? "Forearm frost vein " + i : "Boot frost vein " + (i - 6));
                child.transform.SetParent(transform, false);
                var line = child.AddComponent<LineRenderer>();
                line.sharedMaterial = frostMaterial;
                line.useWorldSpace = true;
                line.positionCount = i < 6 ? 4 : 5;
                line.widthMultiplier = i % 3 == 0 ? .028f : .015f;
                line.shadowCastingMode = ShadowCastingMode.Off;
                line.receiveShadows = false;
                var tint = i % 3 == 0 ? new Color(.64f, .97f, 1f, .84f) : new Color(.46f, .84f, 1f, .63f);
                line.startColor = line.endColor = tint;
                veins[i] = line;
            }
            ApplyPose();
        }

        public void ApplyPose()
        {
            if (veins == null) return;
            for (int side = 0; side < 2; side++)
            {
                Vector3 elbow = forearms[side].position;
                Vector3 wrist = hands[side].position;
                Vector3 outward = actor.right * (side == 0 ? -1f : 1f);
                Vector3 surface = actor.forward * .075f + outward * .045f;
                for (int branch = 0; branch < 3; branch++)
                {
                    var line = veins[side * 3 + branch];
                    for (int point = 0; point < 4; point++)
                    {
                        float fraction = (.13f + point * .23f);
                        float split = branch == 0 ? 0f : (branch == 1 ? 1f : -1f) * point * .018f;
                        line.SetPosition(point, Vector3.Lerp(elbow, wrist, fraction) + surface +
                            outward * split + actor.up * (point % 2 == 0 ? .012f : -.012f));
                    }
                }

                Vector3 ankle = feet[side].position;
                Vector3 shin = shins[side].position;
                Vector3 low = Vector3.Lerp(ankle, shin, .20f);
                for (int branch = 0; branch < 3; branch++)
                {
                    var line = veins[6 + side * 3 + branch];
                    for (int point = 0; point < 5; point++)
                    {
                        float around = (point - 2f) * .085f;
                        float height = branch == 0 ? .03f : branch == 1 ? .14f : .24f;
                        line.SetPosition(point, low + actor.up * height + actor.right * around +
                            actor.forward * (.12f + .025f * Mathf.Abs(point - 2f)));
                    }
                }
            }
        }

        private void OnDestroy()
        {
            if (frostMaterial != null) Destroy(frostMaterial);
        }
    }
}
