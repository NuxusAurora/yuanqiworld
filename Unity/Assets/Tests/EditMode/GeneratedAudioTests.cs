using NUnit.Framework;
using UnityEngine;
using YuanQi3D.Audio;
using UnityEditor;

namespace YuanQi3D.Tests
{
    public sealed class GeneratedAudioTests
    {
        [Test]
        public void ImportedCandidatesHaveProvenanceAndVerifiedHashes()
        {
            YuanQi3D.Editor.GeneratedAudioImporter.ValidateImportedCues();
            var catalog = GeneratedAudioCatalog.Load();
            Assert.That(catalog.cues.Length, Is.GreaterThan(0));
            foreach (var cue in catalog.cues)
            {
                var clip = Resources.Load<AudioClip>(cue.resource);
                Assert.That(clip.frequency, Is.EqualTo(44100));
                var importer = (AudioImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(clip));
                Assert.That(importer.defaultSampleSettings.loadType,
                    Is.EqualTo(cue.id.StartsWith("music.") || cue.id.StartsWith("world.")
                        ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad));
            }
        }

        [Test]
        public void DisabledCandidateDoesNotReplaceExistingEventAndFallbackIsExplicit()
        {
            var source = new GeneratedAudioCue { resource = "YuanQi/Battle/Audio/Resolution/YuanQi_GunFire" };
            Assert.That(source, Is.Not.Null);
            var catalog = new GeneratedAudioCatalog { cues = new[] {
                new GeneratedAudioCue { id = "battle.shot", skill = "SingleGun", eventName = "fire", resource = source.resource }
            }};
            Assert.That(catalog.Resolve("SingleGun", "fire", "battle.shot"), Is.Null);
            catalog.cues[0].enabled = true;
            var clip = Resources.Load<AudioClip>(source.resource);
            Assert.That(catalog.Resolve("SingleGun", "fire"), Is.SameAs(clip));
            Assert.That(catalog.Resolve("DoubleGun", "fire", "battle.shot"), Is.SameAs(clip));
            Assert.That(catalog.Resolve("SingleGun", "impact"), Is.Null);
            Assert.That(catalog.Resolve("Other", "fire"), Is.Null);
        }

        [Test]
        public void MissingOptionalResourceFallsBackWithoutBreakingTheBattle()
        {
            var catalog = new GeneratedAudioCatalog { cues = new[] {
                new GeneratedAudioCue { id="missing", skill="SingleGun", eventName="fire", resource="missing", enabled=true }
            }};
            Assert.That(catalog.Resolve("SingleGun", "fire"), Is.Null);
            Assert.That(Resources.Load<YuanQi3D.Battle.BattleAudioLibrary>("BattleAudio").Shot, Is.Not.Null);
        }
    }
}
