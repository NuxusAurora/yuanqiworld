using System.Linq;
using NUnit.Framework;
using UnityEditor;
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

    }
}
