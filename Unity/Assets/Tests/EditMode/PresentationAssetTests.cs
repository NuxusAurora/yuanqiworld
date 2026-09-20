using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace YuanQi3D.Tests
{
    public sealed class PresentationAssetTests
    {
        [Test]
        public void FighterFbxImportsSkinnedModelAndRequiredAnimationClips()
        {
            const string path = "Assets/Art/Characters/SingleGunFighter.fbx";
            GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(path);

            Assert.That(model, Is.Not.Null);
            Assert.That(model.GetComponentsInChildren<SkinnedMeshRenderer>(true), Is.Not.Empty);
            string[] clipNames = AssetDatabase.LoadAllAssetsAtPath(path)
                .OfType<AnimationClip>()
                .Where(clip => !clip.name.StartsWith("__preview__"))
                .Select(clip => clip.name)
                .ToArray();
            foreach (string required in new[] { "Idle", "Charge", "Fire", "Hit", "Defeat" })
                Assert.That(clipNames.Any(name => name.EndsWith(required)), Is.True, $"Missing clip {required}; imported: {string.Join(", ", clipNames)}");
        }

        [Test]
        public void AcceptedZeroV04ImportsAsAnimatedUrpCharacter()
        {
            const string path = "Assets/Art/Characters/ZeroV04Game.fbx";
            GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            GameObject visual = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Characters/ZeroV04Visual.prefab");
            Assert.That(model, Is.Not.Null);
            Assert.That(model.GetComponentsInChildren<SkinnedMeshRenderer>(true).Length, Is.GreaterThan(100));
            Assert.That(model.GetComponentsInChildren<Transform>(true).Any(t => t.name == "WeaponSocket"), Is.True);
            Assert.That(visual, Is.Not.Null);
            Assert.That(visual.GetComponentsInChildren<Renderer>(true).Any(r => r.name == "Z03_Head_Facial_Loops"), Is.True);
            Assert.That(visual.GetComponentsInChildren<Renderer>(true).All(r =>
                r.sharedMaterial != null && r.sharedMaterial.shader.name == "Universal Render Pipeline/Lit"), Is.True);
            string[] clips = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().Select(c => c.name).ToArray();
            foreach (string state in new[] { "Idle", "Walk", "Charge", "Fire", "Hit", "Defeat" })
                Assert.That(clips.Any(name => name.EndsWith(state)), Is.True, state);

            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>("Assets/Art/Characters/ZeroV04Game.controller");
            Assert.That(controller, Is.Not.Null);
            Assert.That(controller.parameters.Any(parameter => parameter.name == "MoveSpeed" &&
                parameter.type == AnimatorControllerParameterType.Float), Is.True);
            var states = controller.layers[0].stateMachine.states.Select(child => child.state).ToArray();
            var idle = states.Single(state => state.name == "Idle");
            var walk = states.Single(state => state.name == "Walk");
            Assert.That(walk.motion, Is.Not.Null);
            Assert.That(idle.transitions.Any(transition => transition.destinationState == walk), Is.True);
            Assert.That(walk.transitions.Any(transition => transition.destinationState == idle), Is.True);
        }

        [Test]
        public void WalkCadenceMatchesTravelAtFullAndPartialSpeed()
        {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>("Assets/Art/Characters/ZeroV04Game.controller");
            var walk = controller.layers[0].stateMachine.states.Single(s => s.state.name == "Walk").state;
            var clip = AssetDatabase.LoadAllAssetsAtPath("Assets/Art/Characters/ZeroV04Game.fbx")
                .OfType<AnimationClip>().Single(c => c.name.EndsWith("|Walk") && !c.name.StartsWith("__preview__"));
            foreach (float movement in new[] { .25f, .5f, 1f })
            {
                float multiplier = walk.speedParameterActive && walk.speedParameter == "MoveSpeed" ? movement : 1f;
                float footTravelPerSecond = 1.2f / clip.length * walk.speed * multiplier;
                Assert.That(footTravelPerSecond, Is.EqualTo(1.35f * movement).Within(.03f),
                    "Support foot travel must cancel world movement, including partial analog input.");
            }
        }

        [Test]
        public void ImportedWalkPlantsSupportFootAndClearsSwingFoot()
        {
            const string path = "Assets/Art/Characters/ZeroV04Game.fbx";
            var instance = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path));
            try
            {
                foreach (string state in new[] { "Walk", "ArmedWalk" })
                {
                    var clip = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>()
                        .Single(c => c.name.EndsWith("|" + state) && !c.name.StartsWith("__preview__"));
                    foreach (string side in new[] { "L", "R" })
                    {
                        var foot = instance.GetComponentsInChildren<Transform>().Single(t => t.name == "Foot." + side);
                        float offset = side == "L" ? 0f : .5f;
                        Vector3[] support = new Vector3[4];
                        for (int i = 0; i < support.Length; i++)
                        {
                            clip.SampleAnimation(instance, ((.12f + .1f * i + offset) % 1f) * clip.length);
                            support[i] = foot.position;
                        }
                        Assert.That(support.Max(p => p.y) - support.Min(p => p.y), Is.LessThan(.008f), state + side);
                        for (int i = 1; i < support.Length; i++)
                        {
                            Assert.That(Vector3.Distance(support[i], support[i-1]), Is.EqualTo(.12f).Within(.012f),
                                "Imported support foot must travel uniformly with the movement controller.");
                            Assert.That(Vector3.Distance(support[i]-support[i-1], support[1]-support[0]), Is.LessThan(.012f));
                        }
                        clip.SampleAnimation(instance, ((.8f + offset) % 1f) * clip.length);
                        Assert.That(foot.position.y - support.Max(p => p.y), Is.GreaterThan(.065f), state + side);
                    }
                }
            }
            finally { Object.DestroyImmediate(instance); }
        }

        [Test]
        public void ArmedWalkMovesBothHandsAndDeformsLongCloakHem()
        {
            const string path = "Assets/Art/Characters/ZeroV04Game.fbx";
            var instance = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path));
            var mesh = new Mesh();
            try
            {
                var clip = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>()
                    .Single(c => c.name.EndsWith("|ArmedWalk") && !c.name.StartsWith("__preview__"));
                var bones = instance.GetComponentsInChildren<Transform>();
                var chest = bones.Single(b => b.name == "Chest");
                var cape = instance.GetComponentsInChildren<SkinnedMeshRenderer>().Single(r => r.name == "Z03_Open_Front_Cape");
                clip.SampleAnimation(instance, 0f);
                cape.BakeMesh(mesh);
                var vertices = mesh.vertices;
                int hem = Enumerable.Range(0, vertices.Length).OrderBy(i => cape.transform.TransformPoint(vertices[i]).y).First();
                Assert.That(cape.transform.TransformPoint(vertices[hem]).y, Is.LessThan(.70f), "Cloak must extend below the hips.");
                var positions = new Vector3[3,24];
                var left = bones.Single(b => b.name == "Hand.L");
                var right = bones.Single(b => b.name == "Hand.R");
                for (int frame = 0; frame < 24; frame++)
                {
                    clip.SampleAnimation(instance, frame / 24f * clip.length);
                    positions[0,frame] = chest.InverseTransformPoint(left.position);
                    positions[1,frame] = chest.InverseTransformPoint(right.position);
                    cape.BakeMesh(mesh);
                    positions[2,frame] = chest.InverseTransformPoint(cape.transform.TransformPoint(mesh.vertices[hem]));
                }
                for (int part = 0; part < 3; part++)
                {
                    float span = 0f;
                    for (int a = 0; a < 24; a++)
                        for (int b = a+1; b < 24; b++)
                            span = Mathf.Max(span, Vector3.Distance(positions[part,a], positions[part,b]));
                    Assert.That(span, Is.GreaterThan(part == 2 ? .10f : .18f),
                        "Hands and cloth must move relative to the torso, not just follow its rotation. Part=" + part);
                }
            }
            finally { Object.DestroyImmediate(mesh); Object.DestroyImmediate(instance); }
        }

        [Test]
        public void HighDetailSurfacesKeepTexturesAndHeadBindingInGamePrefab()
        {
            var visual = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Characters/ZeroV04Visual.prefab");
            var renderers = visual.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            foreach (string surface in new[] { "Z03_Open_Front_Cape", "Z02_Tailored_Jacket" })
            {
                var renderer = renderers.Single(r => r.name == surface);
                var material = renderer.sharedMaterial;
                Assert.That(material.name, Does.StartWith("Z06_"), "Old prefab material overrides hide the rebuilt surfaces.");
                Assert.That(material.GetTexture("_BaseMap"), Is.Not.Null, surface);
                var normal = material.GetTexture("_BumpMap");
                Assert.That(normal, Is.Not.Null, surface);
                Assert.That(material.IsKeywordEnabled("_NORMALMAP"), Is.True, surface);
                var importer = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(normal));
                Assert.That(importer.textureType, Is.EqualTo(TextureImporterType.NormalMap));
                Assert.That(renderer.sharedMesh.uv.Length, Is.EqualTo(renderer.sharedMesh.vertexCount));
            }
            foreach (string detail in new[] { "Z06_Fringe_00", "Z06_Lid_L_True", "Z06_Ear_L" })
            {
                var renderer = renderers.Single(r => r.name == detail);
                Assert.That(renderer.bones.Any(b => b != null && b.name == "Head"), Is.True, detail);
            }
        }

        [Test]
        public void WorldWalkKeepsAnimatingAfterTheFirstStride()
        {
            const string path = "Assets/Art/Characters/ZeroV04Game.fbx";
            foreach (string state in new[] { "Walk", "ArmedWalk" })
            {
                AnimationClip walk = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>()
                    .Single(clip => clip.name.EndsWith("|" + state) && !clip.name.StartsWith("__preview__"));
                Assert.That(walk.isLooping, Is.True, "A non-looping Walk freezes while the controller keeps moving.");
            }
        }

        [Test]
        public void GunImportsAsSeparateModelWithGripAndMuzzle()
        {
            GameObject fighter = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Characters/SingleGunFighter.fbx");
            GameObject gun = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Weapons/SingleGun.fbx");
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Weapons/SingleGunWeapon.prefab");

            Assert.That(gun, Is.Not.Null);
            Assert.That(prefab, Is.Not.Null);
            Assert.That(fighter.GetComponentsInChildren<Transform>(true).Any(t => t.name == "WeaponSocket"), Is.True);
            Assert.That(fighter.GetComponentsInChildren<Renderer>(true).Any(r => r.name.StartsWith("Rifle")), Is.False);
            Assert.That(gun.GetComponentsInChildren<Transform>(true).Any(t => t.name == "GripAnchor"), Is.True);
            Assert.That(gun.GetComponentsInChildren<Transform>(true).Any(t => t.name == "MuzzleAnchor"), Is.True);
            Assert.That(prefab.GetComponentsInChildren<MeshRenderer>(true).Length, Is.GreaterThan(5));
            Assert.That(prefab.GetComponentsInChildren<MeshRenderer>(true).All(r =>
                r.sharedMaterial != null && r.sharedMaterial.shader.name == "Universal Render Pipeline/Lit"), Is.True);
            string[] dependencies = AssetDatabase.GetDependencies("Assets/Art/Weapons/SingleGunWeapon.prefab");
            Assert.That(dependencies.Any(path => path.Contains("SingleGun brushed steel") ||
                path.Contains("SingleGun yuanqi core") || path.Contains("SingleGun grip")), Is.False,
                "The 1911 prefab must not retain obsolete rifle material overrides.");
        }

    }
}
