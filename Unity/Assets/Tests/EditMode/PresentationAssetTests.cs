using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace YuanQi3D.Tests
{
    public sealed class PresentationAssetTests
    {
        [Test]
        public void BattleOpponentsShareTheAcceptedCharacterPrefabAndAnimator()
        {
            const string path = "Assets/Scenes/BattlePrototype.unity";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Characters/ZeroV04Visual.prefab");
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>("Assets/Art/Characters/ZeroV04Game.controller");
            Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            try
            {
                foreach (string name in new[] { "PlayerCombatant", "EnemyCombatant" })
                {
                    GameObject actor = scene.GetRootGameObjects().Single(root => root.name == name);
                    Transform visual = actor.transform.Find("ZeroV04Visual");
                    Assert.That(visual, Is.Not.Null, name);
                    Assert.That(PrefabUtility.GetCorrespondingObjectFromSource(visual.gameObject), Is.SameAs(prefab), name);
                    Assert.That(visual.localRotation, Is.EqualTo(Quaternion.identity), name);
                    Assert.That(visual.GetComponentInChildren<Animator>(true).runtimeAnimatorController, Is.SameAs(controller), name);
                    foreach (string bone in new[] { "Hand.L", "Hand.R", "WeaponSocket" })
                        Assert.That(visual.GetComponentsInChildren<Transform>(true).Any(child => child.name == bone), Is.True, $"{name}: {bone}");
                }
            }
            finally { EditorSceneManager.CloseScene(scene, true); }
        }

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
            Assert.That(model.GetComponentsInChildren<SkinnedMeshRenderer>(true).Length, Is.EqualTo(25));
            Assert.That(model.GetComponentsInChildren<Transform>(true).Any(t => t.name == "WeaponSocket"), Is.True);
            Assert.That(visual, Is.Not.Null);
            Assert.That(visual.GetComponentsInChildren<Renderer>(true).Any(r => r.name == "Zero07_head"), Is.True);
            Assert.That(visual.GetComponentsInChildren<Renderer>(true).All(r =>
                r.sharedMaterial != null && r.sharedMaterial.shader.name == "Universal Render Pipeline/Lit"), Is.True);
            string[] clips = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().Select(c => c.name).ToArray();
            foreach (string state in new[] { "Idle", "Walk", "Charge", "Fire", "Hit", "Defeat" })
                Assert.That(clips.Any(name => name.EndsWith(state)), Is.True, state);
            Assert.That(clips.Any(name => name.EndsWith("|DoubleBlade")), Is.False);
            foreach (var expected in new[] { (name: "Idle", frames: 76), (name: "Walk", frames: 41),
                (name: "Run", frames: 21), (name: "ArmedIdle", frames: 51),
                (name: "Fire", frames: 20), (name: "Defeat", frames: 73) })
            {
                var clip = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>()
                    .Single(c => c.name.EndsWith("|" + expected.name) && !c.name.StartsWith("__preview__"));
                Assert.That(clip.length, Is.EqualTo((expected.frames - 1) / 30f).Within(.04f), expected.name);
            }

            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>("Assets/Art/Characters/ZeroV04Game.controller");
            Assert.That(controller, Is.Not.Null);
            Assert.That(controller.parameters.Any(parameter => parameter.name == "MoveSpeed" &&
                parameter.type == AnimatorControllerParameterType.Float), Is.True);
            var states = controller.layers[0].stateMachine.states.Select(child => child.state).ToArray();
            Assert.That(states.Any(state => state.name == "DoubleBlade"), Is.False);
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
                float footTravelPerSecond = 1.114f / clip.length * walk.speed * multiplier;
                Assert.That(footTravelPerSecond, Is.EqualTo(.8f * movement).Within(.03f),
                    "Support foot travel must cancel world movement, including partial analog input.");
            }
        }

        [Test]
        public void ImportedWalkAlternatesFeetAndClosesTheLoop()
        {
            const string path = "Assets/Art/Characters/ZeroV04Game.fbx";
            var instance = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path));
            try
            {
                foreach (string state in new[] { "Walk", "ArmedWalk" })
                {
                    var clip = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>()
                        .Single(c => c.name.EndsWith("|" + state) && !c.name.StartsWith("__preview__"));
                    var bones = instance.GetComponentsInChildren<Transform>();
                    var left = bones.Single(t => t.name == "Toe.L");
                    var right = bones.Single(t => t.name == "Toe.R");
                    var leftPositions = new Vector3[41];
                    var rightPositions = new Vector3[41];
                    for (int frame = 0; frame < 41; frame++)
                    {
                        clip.SampleAnimation(instance, frame / 40f * clip.length);
                        leftPositions[frame] = left.position;
                        rightPositions[frame] = right.position;
                    }
                    foreach (var positions in new[] { leftPositions, rightPositions })
                    {
                        float forwardTravel = positions.Max(p => p.z) - positions.Min(p => p.z);
                        float lift = positions.Max(p => p.y) - positions.Min(p => p.y);
                        Assert.That(forwardTravel, Is.GreaterThan(.3f), state + " must step forward");
                        Assert.That(lift, Is.GreaterThan(.025f), state + " must lift a foot");
                        Assert.That(Vector3.Distance(positions[0], positions[40]), Is.LessThan(.02f), state + " loop seam");
                    }
                    var heightDifference = leftPositions.Zip(rightPositions, (l, r) => l.y - r.y).ToArray();
                    Assert.That(heightDifference.Max(), Is.GreaterThan(.02f), state + " left step");
                    Assert.That(heightDifference.Min(), Is.LessThan(-.02f), state + " right step");
                }
            }
            finally { Object.DestroyImmediate(instance); }
        }

        [Test]
        public void ArmedWalkKeepsAStableGuardDistinctFromUnarmedWalk()
        {
            const string path = "Assets/Art/Characters/ZeroV04Game.fbx";
            var instance = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path));
            try
            {
                var clip = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>()
                    .Single(c => c.name.EndsWith("|ArmedWalk") && !c.name.StartsWith("__preview__"));
                var bones = instance.GetComponentsInChildren<Transform>();
                var chest = bones.Single(b => b.name == "Chest");
                Assert.That(instance.GetComponentsInChildren<Renderer>().Any(r => r.name.Contains("Cape")), Is.False);
                var positions = new Vector3[2,24];
                var left = bones.Single(b => b.name == "Hand.L");
                var right = bones.Single(b => b.name == "Hand.R");
                for (int frame = 0; frame < 24; frame++)
                {
                    clip.SampleAnimation(instance, frame / 24f * clip.length);
                    positions[0,frame] = chest.InverseTransformPoint(left.position);
                    positions[1,frame] = chest.InverseTransformPoint(right.position);
                }
                for (int part = 0; part < 2; part++)
                {
                    float span = 0f;
                    for (int a = 0; a < 24; a++)
                        for (int b = a+1; b < 24; b++)
                            span = Mathf.Max(span, Vector3.Distance(positions[part,a], positions[part,b]));
                    Assert.That(span, Is.LessThan(.12f), "Armed guard hands should stay controlled. Part=" + part);
                }
                var unarmed = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>()
                    .Single(c => c.name.EndsWith("|Walk") && !c.name.StartsWith("__preview__"));
                clip.SampleAnimation(instance, .25f * clip.length);
                var armedHand = chest.InverseTransformPoint(right.position);
                unarmed.SampleAnimation(instance, .25f * unarmed.length);
                var freeHand = chest.InverseTransformPoint(right.position);
                Assert.That(Vector3.Distance(armedHand, freeHand), Is.GreaterThan(.08f));
            }
            finally { Object.DestroyImmediate(instance); }
        }

        [Test]
        public void IdleKeepsBothWristsOutsideTheTorsoWithoutWideArms()
        {
            const string path = "Assets/Art/Characters/ZeroV04Game.fbx";
            var instance = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path));
            try
            {
                var clip = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>()
                    .Single(c => c.name.EndsWith("|Idle") && !c.name.StartsWith("__preview__"));
                var bones = instance.GetComponentsInChildren<Transform>();
                for (int sample = 0; sample <= 12; sample++)
                {
                    clip.SampleAnimation(instance, sample / 12f * clip.length);
                    foreach (string side in new[] { "L", "R" })
                    {
                        Vector3 shoulder = instance.transform.InverseTransformPoint(bones.Single(b => b.name == "Arm." + side).position);
                        Vector3 wrist = instance.transform.InverseTransformPoint(bones.Single(b => b.name == "Hand." + side).position);
                        float clearance = Mathf.Sign(shoulder.x) * (wrist.x - shoulder.x);
                        Assert.That(clearance, Is.InRange(.035f, .10f),
                            $"Idle {side}, sample {sample}: wrist must clear the torso with a relaxed arm. Gap={clearance}");
                    }
                }
            }
            finally { Object.DestroyImmediate(instance); }
        }

        [Test]
        public void HighDetailSurfacesKeepTexturesAndHeadBindingInGamePrefab()
        {
            var visual = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Characters/ZeroV04Visual.prefab");
            var renderers = visual.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            Assert.That(renderers.All(r => r.updateWhenOffscreen), Is.True,
                "Runtime hand IK must not be culled by the source animation bounds.");
            foreach (string surface in new[] { "Zero07_head", "Zero07_torso", "Zero07_pants", "Zero07_forearm_R", "Zero07_boot_R" })
            {
                var renderer = renderers.Single(r => r.name == surface);
                var material = renderer.sharedMaterial;
                Assert.That(material.name, Does.StartWith("Zero07_"), "Old prefab material overrides hide the rebuilt surfaces.");
                Assert.That(material.GetTexture("_BaseMap"), Is.Not.Null, surface);
                Assert.That(AssetDatabase.GetAssetPath(material.GetTexture("_BaseMap")), Does.Contain("ZeroModular_v07"));
                Assert.That(renderer.sharedMesh.uv.Length, Is.EqualTo(renderer.sharedMesh.vertexCount));
            }
            foreach (string detail in new[] { "Zero07_head" })
            {
                var renderer = renderers.Single(r => r.name == detail);
                Assert.That(renderer.bones.Any(b => b != null && b.name == "Head"), Is.True, detail);
            }
            foreach (string side in new[] { "L", "R" })
            {
                var hand = renderers.Single(r => r.name == "Zero07_ContinuousHand_" + side);
                foreach (string finger in new[] { "Thumb", "Index", "Middle", "Ring", "Little" })
                    Assert.That(hand.bones.Any(b => b != null && b.name == finger + ".03." + side), Is.True);
            }
            Assert.That(renderers.Any(r => r.name.StartsWith("Zero07_BootHolster")), Is.False,
                "The existing runtime holster owns the functional boot sleeve.");
        }

        [Test]
        public void WorldWalkKeepsAnimatingAfterTheFirstStride()
        {
            const string path = "Assets/Art/Characters/ZeroV04Game.fbx";
            foreach (string state in new[] { "Walk", "ArmedWalk", "Run", "ArmedRun" })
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
