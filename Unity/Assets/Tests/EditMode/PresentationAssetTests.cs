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
