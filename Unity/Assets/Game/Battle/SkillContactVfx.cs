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
        private bool energyClawBlock;
        private LineRenderer[] canopyRings, canopyArcs, energyJets;
        private Mesh canopyMesh;
        private MeshRenderer canopyRenderer;
        private Light energyGlow;
        public float Age => age;
        public bool IsEnergyClawBlock => energyClawBlock;
        public const float EnergyBlockLifetime = 1.35f;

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
                fx.energyClawBlock = contact.Result.SkillId == SkillId.AbsoluteDragonClaw &&
                    contact.DefenderSkill == SkillId.Energy && fx.outcome == ResolutionType.Blocked;
                fx.attack = ColorFor(contact.Result.SkillId);
                fx.defense = contact.DefenderSkill.HasValue ? ColorFor(contact.DefenderSkill.Value) : Color.white;
                fx.normal = incoming.sqrMagnitude > .001f ? incoming.normalized : Vector3.forward;
                fx.tangent = Vector3.Cross(fx.normal, Vector3.up).normalized;
                if (fx.tangent.sqrMagnitude < .001f) fx.tangent = Vector3.right;
                fx.bitangent = Vector3.Cross(fx.normal, fx.tangent).normalized;
                fx.rings = new[] { fx.Line("Attack contact", 49), fx.Line("Defense ripple", 49) };
                fx.sparks = new LineRenderer[12];
                for (int i = 0; i < fx.sparks.Length; i++) fx.sparks[i] = fx.Line("Contact fragment", 2);
                if (fx.energyClawBlock) fx.BuildEnergyBarrier();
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
            if (age >= (energyClawBlock ? EnergyBlockLifetime : Lifetime)) { gameObject.SetActive(false); Destroy(gameObject); return; }
            Draw();
        }
        private void Draw()
        {
            if (energyClawBlock) { DrawEnergyBarrier(); return; }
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
        private void BuildEnergyBarrier()
        {
            foreach (var line in rings) line.gameObject.SetActive(false);
            foreach (var line in sparks) line.gameObject.SetActive(false);
            if (material.HasProperty("_Cull")) material.SetFloat("_Cull", 0);
            canopyRings = new LineRenderer[4]; canopyArcs = new LineRenderer[10]; energyJets = new LineRenderer[24];
            for (int i = 0; i < canopyRings.Length; i++) canopyRings[i] = Line("Blue block shockwave", 65);
            for (int i = 0; i < canopyArcs.Length; i++) canopyArcs[i] = Line("Blue protective canopy", 25);
            for (int i = 0; i < energyJets.Length; i++) energyJets[i] = Line("Erupting blue energy", 16);
            // A shallow, translucent blue canopy catches the broad five-finger strike above the actor.
            var vertices = new Vector3[9 * 49]; var indices = new int[8 * 48 * 6];
            for (int row = 0; row < 9; row++) for (int col = 0; col < 49; col++)
            {
                float r = row / 8f, a = col * Mathf.PI * 2f / 48f;
                vertices[row * 49 + col] = new Vector3(Mathf.Cos(a) * r * 3f, -.75f * r * r, Mathf.Sin(a) * r * 3f);
            }
            int at = 0;
            for (int row = 0; row < 8; row++) for (int col = 0; col < 48; col++)
            {
                int k = row * 49 + col;
                indices[at++] = k; indices[at++] = k + 49; indices[at++] = k + 1;
                indices[at++] = k + 1; indices[at++] = k + 49; indices[at++] = k + 50;
            }
            canopyMesh = new Mesh { name = "Owned blue energy canopy" };
            canopyMesh.vertices = vertices; canopyMesh.triangles = indices; canopyMesh.RecalculateBounds();
            var surface = new GameObject("Blue energy barrier surface"); surface.transform.SetParent(transform, false);
            surface.AddComponent<MeshFilter>().sharedMesh = canopyMesh;
            canopyRenderer = surface.AddComponent<MeshRenderer>(); canopyRenderer.sharedMaterial = material;
            canopyRenderer.shadowCastingMode = ShadowCastingMode.Off; canopyRenderer.receiveShadows = false;
            var glowObject = new GameObject("Blue defense glow"); glowObject.transform.SetParent(transform, false);
            glowObject.transform.localPosition = Vector3.down;
            energyGlow = glowObject.AddComponent<Light>(); energyGlow.type = LightType.Point;
            energyGlow.color = new Color(.12f, .48f, 1f); energyGlow.range = 7f; energyGlow.shadows = LightShadows.None;
        }
        private void DrawEnergyBarrier()
        {
            float t = Mathf.Clamp01(age / EnergyBlockLifetime);
            float fade = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - .3f) / .7f));
            Color blue = new Color(.12f, .48f, 1f, fade), cyan = new Color(.48f, .9f, 1f, fade);
            for (int i = 0; i < canopyRings.Length; i++)
            {
                float r = .75f + i * .62f + Mathf.Sqrt(t) * (1.1f + i * .15f);
                var line = canopyRings[i]; line.startColor = line.endColor = i % 2 == 0 ? cyan : blue;
                line.startWidth = line.endWidth = (.10f - i * .014f) * fade;
                for (int j = 0; j < 65; j++)
                {
                    float angle = j * Mathf.PI * 2f / 64f;
                    line.SetPosition(j, new Vector3(Mathf.Cos(angle) * r, -.08f - i * .10f + t * .45f, Mathf.Sin(angle) * r));
                }
            }
            for (int i = 0; i < canopyArcs.Length; i++)
            {
                var line = canopyArcs[i]; line.startColor = line.endColor = blue;
                line.startWidth = line.endWidth = .055f * fade;
                float angle = i * Mathf.PI * 2f / canopyArcs.Length;
                for (int j = 0; j < 25; j++)
                {
                    float r = j / 24f;
                    line.SetPosition(j, new Vector3(Mathf.Cos(angle) * r * 3f, -.75f * r * r, Mathf.Sin(angle) * r * 3f));
                }
            }
            for (int i = 0; i < energyJets.Length; i++)
            {
                var line = energyJets[i]; line.startColor = blue; line.endColor = cyan;
                line.startWidth = .08f * fade; line.endWidth = .012f * fade;
                float angle = i * Mathf.PI * 2f / energyJets.Length;
                for (int j = 0; j < 16; j++)
                {
                    float k = j / 15f, r = .45f + (i % 3) * .14f + k * (.8f + t * 1.3f);
                    float a = angle + k * .6f + t * .9f;
                    line.SetPosition(j, new Vector3(Mathf.Cos(a) * r, -2.4f + k * (2.8f + t * 1.8f), Mathf.Sin(a) * r));
                }
            }
            var colors = new Color[canopyMesh.vertexCount];
            for (int i = 0; i < colors.Length; i++) colors[i] = new Color(.12f, .5f, 1f, fade * .14f);
            canopyMesh.colors = colors;
            energyGlow.intensity = (7f + 10f * Mathf.Exp(-age * 7f)) * fade;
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
        private void OnDestroy()
        {
            if (material != null) Destroy(material);
            if (canopyMesh != null) Destroy(canopyMesh);
        }
    }
}
