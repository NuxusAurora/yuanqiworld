using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace YuanQi3D.Tests
{
    public sealed class LegacySingleGunAudioTests
    {
        [TestCase("YuanQi/Battle/Audio/Selection/YuanQi_GunCock", "YuanQi_GunCock")]
        [TestCase("YuanQi/Battle/Audio/Resolution/YuanQi_GunFire", "YuanQi_GunFire")]
        [TestCase("YuanQi/Battle/Audio/Resolution/Energy", "Energy")]
        [TestCase("YuanQi/Battle/Audio/Resolution/PlayerDeath", "PlayerDeath")]
        [TestCase("YuanQi/Battle/Audio/Resolution/Light", "Light")]
        [TestCase("YuanQi/Battle/Audio/Resolution/Dark", "Dark")]
        public void LegacyAudioResourceIsImportedWithOriginalClipName(string resourcePath, string expectedName)
        {
            AudioClip clip = Resources.Load<AudioClip>(resourcePath);

            Assert.That(clip, Is.Not.Null, $"Missing inherited legacy audio resource: {resourcePath}");
            Assert.That(clip.name, Is.EqualTo(expectedName));
            Assert.That(clip.length, Is.GreaterThan(0.1f));
        }

        [Test]
        public void AudioConfigurationMapsEachEventToItsInheritedClip()
        {
            var library = Resources.Load<YuanQi3D.Battle.BattleAudioLibrary>("BattleAudio");
            Assert.That(library, Is.Not.Null);
            library.Validate();
            Assert.That(library.Selection, Is.SameAs(Resources.Load<AudioClip>("YuanQi/Battle/Audio/Selection/YuanQi_GunCock")));
            Assert.That(library.Shot, Is.SameAs(Resources.Load<AudioClip>("YuanQi/Battle/Audio/Resolution/YuanQi_GunFire")));
            Assert.That(library.Charge, Is.SameAs(Resources.Load<AudioClip>("YuanQi/Battle/Audio/Resolution/Energy")));
            Assert.That(library.Death, Is.SameAs(Resources.Load<AudioClip>("YuanQi/Battle/Audio/Resolution/PlayerDeath")));
        }
    }
}
