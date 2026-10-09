using UnityEngine;
using UnityEngine.Rendering;
using YuanQi.Battle.Skills;
using YuanQi.Battle.Resolution;

namespace YuanQi3D.Battle
{
    public readonly struct SkillContact
    {
        public readonly SliceResolution Result;
        public readonly SkillId? DefenderSkill;
        public readonly Vector3 Point;
        public readonly bool Authored;
        public readonly int TargetId;
        public SkillContact(SliceResolution result, SkillId? defenderSkill, Vector3 point, bool authored, int targetId = 0)
        { Result = result; DefenderSkill = defenderSkill; Point = point; Authored = authored;
          TargetId = targetId == 0 ? result.TargetId : targetId; }
    }

    // Result feedback only. The caller has already resolved the attack and reached its contact point.
    public sealed class SkillContactVfx : MonoBehaviour
    {
        public const float Lifetime = .65f;
        private Material material;
        private LineRenderer[] rings;
        private LineRenderer[] sparks;
        private Vector3 normal, tangent, bitangent;
        private Color attack, defense;
        private ResolutionType outcome;
        private float age;
        private bool unscaled;
        public float Age => age;

        public static SkillContactVfx Spawn(Transform owner, Material template, SkillContact contact,
            Vector3 incoming, bool useUnscaledTime)
        {
            if (template == null) return null;
            var root = new GameObject("Skill contact VFX");
            root.transform.SetParent(owner, true);
            root.transform.position = contact.Point;
            var fx = root.AddComponent<SkillContactVfx>();
            try
            {
                fx.material = new Material(template) { name = "Owned skill contact material" };
                // Particle spark textures cut thin lines into almost invisible segments. Use a solid ribbon.
                if (fx.material.HasProperty("_BaseMap")) fx.material.SetTexture("_BaseMap", Texture2D.whiteTexture);
                if (fx.material.HasProperty("_BaseColor")) fx.material.SetColor("_BaseColor", Color.white);
                fx.unscaled = useUnscaledTime;
                fx.outcome = contact.Result.ResolutionType;
                fx.attack = ColorFor(contact.Result.SkillId);
                fx.defense = contact.DefenderSkill.HasValue ? ColorFor(contact.DefenderSkill.Value) : Color.white;
                fx.normal = incoming.sqrMagnitude > .001f ? incoming.normalized : Vector3.forward;
                fx.tangent = Vector3.Cross(fx.normal, Vector3.up).normalized;
                if (fx.tangent.sqrMagnitude < .001f) fx.tangent = Vector3.right;
                fx.bitangent = Vector3.Cross(fx.normal, fx.tangent).normalized;
                fx.rings = new[] { fx.Line("Attack contact", 49), fx.Line("Defense ripple", 49) };
                fx.sparks = new LineRenderer[12];
                for (int i = 0; i < fx.sparks.Length; i++) fx.sparks[i] = fx.Line("Contact fragment", 2);
                fx.Draw();
                return fx;
            }
            catch { Destroy(root); throw; }
        }
        private LineRenderer Line(string name, int count)
        {
            var child = new GameObject(name); child.transform.SetParent(transform, false);
            var line = child.AddComponent<LineRenderer>();
            line.sharedMaterial = material; line.useWorldSpace = false; line.positionCount = count;
            line.shadowCastingMode = ShadowCastingMode.Off; line.receiveShadows = false;
            line.numCapVertices = 3; return line;
        }
        private void Update()
        {
            age += unscaled ? Time.unscaledDeltaTime : Time.deltaTime;
            if (age >= Lifetime) { gameObject.SetActive(false); Destroy(gameObject); return; }
            Draw();
        }
        private void Draw()
        {
            float t = Mathf.Clamp01(age / Lifetime), fade = (1f - t) * (1f - t);
            bool block = outcome == ResolutionType.Blocked;
            bool reflect = outcome == ResolutionType.Reflected || outcome == ResolutionType.CounterKill;
            for (int r = 0; r < rings.Length; r++)
            {
                float radius = (.14f + Mathf.Sqrt(t) * (block ? .75f : .55f)) * (r == 0 ? 1f : .7f);
                Color color = r == 0 ? attack : defense; color.a = fade;
                rings[r].startColor = rings[r].endColor = color;
                rings[r].startWidth = rings[r].endWidth = .075f * fade;
                for (int i = 0; i < 49; i++)
                {
                    float angle = i * Mathf.PI * 2f / 48f;
                    Vector3 horizontal = r == 0 ? tangent : (tangent + normal * .65f).normalized;
                    rings[r].SetPosition(i, (horizontal * Mathf.Cos(angle) + bitangent * Mathf.Sin(angle)) * radius
                        + normal * (reflect ? t * .55f : r * .025f));
                }
            }
            for (int i = 0; i < sparks.Length; i++)
            {
                float angle = i * Mathf.PI * 2f / sparks.Length;
                Vector3 direction = (tangent * Mathf.Cos(angle) + bitangent * Mathf.Sin(angle)
                    + normal * (reflect ? 1.7f : .25f)).normalized;
                float travel = .15f + t * (block ? 1.25f : .95f);
                sparks[i].SetPosition(0, direction * travel);
                sparks[i].SetPosition(1, direction * (travel + .18f * (1f - t)));
                Color color = i % 2 == 0 ? attack : defense; color.a = fade;
                sparks[i].startColor = sparks[i].endColor = color;
                sparks[i].startWidth = sparks[i].endWidth = .045f * fade;
            }
        }
        private static Color ColorFor(SkillId skill)
        {
            switch (skill)
            {
                case SkillId.Fire: return new Color(1f, .4f, .12f);
                case SkillId.Ice: return new Color(.55f, .95f, 1f);
                case SkillId.Light: case SkillId.Qing: return new Color(1f, .88f, .5f);
                case SkillId.Dark: case SkillId.Trap: return new Color(.7f, .4f, .95f);
                case SkillId.Lightning: case SkillId.Thunderbolt: case SkillId.LightningDragonClaw: return new Color(.6f, .7f, 1f);
                case SkillId.DragonClaw: case SkillId.DragonShield: case SkillId.AbsoluteDragonClaw: return new Color(.45f, 1f, .74f);
                case SkillId.SteelDragonClaw: return new Color(.8f, .9f, 1f);
                default: return new Color(.65f, 1f, .9f);
            }
        }
        private void OnDestroy() { if (material != null) Destroy(material); }
    }
}
