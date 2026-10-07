using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using YuanQi.Battle.Resolution;
using YuanQi3D.Battle;
using YuanQi3D.UI;
using YuanQi3D.World;
using Object = UnityEngine.Object;

namespace YuanQi3D.Tests
{
    public sealed class DuangTests
    {
        [UnityTest]
        public IEnumerator PreviewHoldsExactlyOneTileThenConfirmationContinuesSamePanelAndBackCleansIt()
        {
            yield return EnterBattle(1);
            var battle = Object.FindFirstObjectByType<BattlePrototypeController>();
            battle.Menu.OpenCategory(BattleCardCategory.Foundation);
            battle.Menu.Cards.Single(c => c.Key == "Duang").Activate();
            var shield = battle.View.Actors[0].GetComponentInChildren<DuangShield>();
            Assert.That(shield, Is.Not.Null); Assert.That(shield.IsCasting, Is.False);
            Assert.That(shield.WorldRoot, Is.Not.Null);
            var root = shield.WorldRoot; var material = shield.ShieldMaterial;
            yield return new WaitForSeconds(1.2f);
            Assert.That(material.GetFloat("_Layer"), Is.EqualTo(1f));
            Assert.That(material.GetFloat("_Fold"), Is.Zero);
            Assert.That(shield.LastAudioClip, Is.Null); Assert.That(shield.HumPlaying, Is.False);
            Assert.That(shield.BulletImpactCount + shield.ElectricImpactCount, Is.Zero);
            battle.CurrentBattle.Confirm(2, "Energy", 0);
            Assert.That(battle.ConfirmAction("Duang", 0), Is.True);
            Assert.That(shield.WorldRoot, Is.SameAs(root)); Assert.That(shield.ShieldMaterial, Is.SameAs(material));
            yield return new WaitForSeconds(.35f);
            Assert.That(material.GetFloat("_Layer"), Is.GreaterThan(1f));
            battle.GetComponent<BattlePresentationPlayer>().Cancel(); yield return null; yield return null;
            Assert.That(shield == null, Is.True);

            yield return EnterBattle(1);
            battle = Object.FindFirstObjectByType<BattlePrototypeController>();
            battle.Menu.OpenCategory(BattleCardCategory.Foundation);
            battle.Menu.Cards.Single(c => c.Key == "Duang").Activate();
            shield = battle.View.Actors[0].GetComponentInChildren<DuangShield>();
            battle.Menu.Back(); yield return null; yield return null;
            Assert.That(shield == null, Is.True);
            Assert.That(GameObject.Find("DuangShield_FX"), Is.Null);
        }
        [UnityTest]
        public IEnumerator DefenderAloneUnfoldsInFrontWithNoInventedAttacksThenFoldsAndExits()
        {
            yield return EnterBattle(1);
            var battle = Object.FindFirstObjectByType<BattlePrototypeController>();
            battle.CurrentBattle.Confirm(2, "Energy", 0);
            Assert.That(battle.ConfirmAction("Duang", 0), Is.True);
            var shield = battle.View.Actors[0].GetComponentInChildren<DuangShield>();
            Assert.That(Vector3.Dot(shield.WorldRoot.position - battle.View.Actors[0].position, battle.View.Actors[0].forward), Is.EqualTo(.6f).Within(.01f));
            yield return Until(() => shield.Elapsed > 1.1f);
            Assert.That(shield.ShieldMaterial.GetFloat("_Layer"), Is.EqualTo(5.4f).Within(.001f));
            Assert.That(shield.WorldRoot.GetComponentInChildren<MeshFilter>().sharedMesh.vertexCount, Is.EqualTo(81 * 4));
            yield return Until(() => shield.Elapsed > 3.7f);
            Assert.That(shield.BulletImpactCount + shield.ElectricImpactCount, Is.Zero);
            Assert.That(shield.LastAudioClip.name, Does.Not.StartWith("DuangSfx_ping"));
            Assert.That(shield.LastAudioClip.name, Is.Not.EqualTo("DuangSfx_drop"));
            Assert.That(shield.LastAudioClip.name, Is.Not.EqualTo("DuangSfx_zap"));
            Assert.That(shield.ShieldMaterial.GetVector("_Bolt").z, Is.LessThan(0));
            Assert.That(shield.WorldRoot.Find("Gun"), Is.Null); Assert.That(shield.WorldRoot.Find("StormOrb"), Is.Null);
            yield return Until(() => shield.Elapsed > 5.05f);
            Assert.That(shield.ShieldMaterial.GetFloat("_Fold"), Is.GreaterThan(0));
            yield return Until(() => !battle.IsPresenting, 9);
            Assert.That(shield == null, Is.True); Assert.That(GameObject.Find("DuangShield_FX"), Is.Null);
        }
        [UnityTest]
        public IEnumerator ActualSingleGunStopsOnPanelMakesDebrisAndLeavesDefenderAlive()
        {
            yield return EnterBattle(2);
            var battle = Object.FindFirstObjectByType<BattlePrototypeController>();
            battle.CurrentBattle.Confirm(2, "Duang", 0);
            Assert.That(battle.ConfirmAction("SingleGun", 2), Is.True);
            Assert.That(battle.CurrentBattle.LastResults.Single(r => r.CasterId == 1).ResolutionType, Is.EqualTo(ResolutionType.Blocked));
            var shield = battle.View.Actors[1].GetComponentInChildren<DuangShield>();
            yield return Until(() => GameObject.Find("SingleGun projectile") != null);
            Assert.That(shield.BulletImpactCount, Is.Zero);
            yield return Until(() => shield.BulletImpactCount == 1);
            Assert.That(Mathf.Abs(shield.Panel.InverseTransformPoint(shield.LastContact).z), Is.LessThan(.04f));
            Assert.That(GameObject.Find("DuangFlattenedBullet"), Is.Not.Null);
            Assert.That(shield.LastAudioClip.name, Does.StartWith("DuangSfx_ping"));
            Assert.That(battle.View.Actors[1].GetComponent<CombatantPresentation>().IsDefeated, Is.False);
            yield return Until(() => !battle.IsPresenting, 9);
            Assert.That(GameObject.Find("DuangFlattenedBullet"), Is.Null);
        }
        [UnityTest]
        public IEnumerator TwoShootersShareThirdSeatShieldAndEveryResolvedShotContactsIt()
        {
            yield return EnterBattle(4, 3);
            var battle = Object.FindFirstObjectByType<BattlePrototypeController>();
            battle.CurrentBattle.Confirm(2, "SingleGun", 3); battle.CurrentBattle.Confirm(3, "Duang", 0);
            Assert.That(battle.ConfirmAction("DoubleGun", 3), Is.True);
            int count = battle.CurrentBattle.LastResults.Where(r => r.TargetId == 3).Sum(r => r.ShotCount);
            string snapshot = string.Join("; ", battle.CurrentBattle.LastResults.Select(r => $"caster={r.CasterId} skill={r.SkillId} target={r.TargetId} shots={r.ShotCount} outcome={r.ResolutionType}"));
            TestContext.WriteLine(snapshot);
            var shield = battle.View.Actors[2].GetComponentInChildren<DuangShield>();
            float end = Time.realtimeSinceStartup + 5;
            while (shield.BulletImpactCount < count && Time.realtimeSinceStartup < end) yield return null;
            Assert.That(shield.BulletImpactCount, Is.EqualTo(count), snapshot);
            Assert.That(count, Is.EqualTo(3));
            Assert.That(Object.FindObjectsByType<DuangShield>(FindObjectsSortMode.None).Length, Is.EqualTo(1));
            Assert.That(battle.View.Actors[2].GetComponent<CombatantPresentation>().IsDefeated, Is.False);
            battle.GetComponent<BattlePresentationPlayer>().Cancel(); yield return null; yield return null;
            Assert.That(GameObject.Find("DuangShield_FX"), Is.Null);
        }
        [UnityTest]
        public IEnumerator ResolvedLightningBlockElectrifiesGridButStrongerThunderboltStillKills()
        {
            yield return EnterBattle(3);
            var battle = Object.FindFirstObjectByType<BattlePrototypeController>();
            battle.CurrentBattle.Confirm(2, "Duang", 0);
            Assert.That(battle.ConfirmAction("Lightning", 2), Is.True);
            Assert.That(battle.CurrentBattle.LastResults.Single(r => r.CasterId == 1).ResolutionType, Is.EqualTo(ResolutionType.Blocked));
            var shield = battle.View.Actors[1].GetComponentInChildren<DuangShield>();
            var lightning = battle.View.Actors[0].GetComponentInChildren<LightningSkillVfx>();
            Assert.That(Vector3.Distance(lightning.Target, shield.ContactPoint(battle.View.Actors[1].GetComponent<CombatantPresentation>().HeadAimPoint)), Is.LessThan(.01f));
            yield return Until(() => shield.ElectricImpactCount == 1);
            yield return null;
            Assert.That(shield.ShieldMaterial.GetVector("_Bolt").z, Is.GreaterThan(0));
            Assert.That(shield.WorldRoot.GetComponentsInChildren<MeshRenderer>().Single(r => r.name == "DuangArcCore").enabled, Is.True);
            Assert.That(battle.View.Actors[1].GetComponent<CombatantPresentation>().IsDefeated, Is.False);
            yield return EnterBattle(5);
            battle = Object.FindFirstObjectByType<BattlePrototypeController>();
            battle.CurrentBattle.Confirm(2, "Duang", 0);
            Assert.That(battle.ConfirmAction("Thunderbolt", 2), Is.True);
            Assert.That(battle.CurrentBattle.LastResults.Single(r => r.CasterId == 1).Outcome, Is.EqualTo(SliceOutcome.Hit));
            shield = battle.View.Actors[1].GetComponentInChildren<DuangShield>();
            yield return new WaitForSeconds(1.6f);
            Assert.That(shield.ElectricImpactCount, Is.Zero);
            Assert.That(battle.View.Actors[1].GetComponent<CombatantPresentation>().IsDefeated, Is.True);
        }
        [UnityTest]
        public IEnumerator CancellationReleasesPanelParticlesClipsAndTexturesAndInstancesStayIndependent()
        {
            yield return EnterBattle(1);
            var battle = Object.FindFirstObjectByType<BattlePrototypeController>();
            var owner = battle.View.Actors[0];
            var before = UnityEngine.Random.state; float expected = UnityEngine.Random.value; UnityEngine.Random.state = before;
            var first = DuangShield.Spawn(owner); first.BeginCast(owner.position, -owner.forward);
            var second = DuangShield.Spawn(owner); second.BeginCast(owner.position + Vector3.right * 4, Vector3.forward);
            Assert.That(UnityEngine.Random.value, Is.EqualTo(expected)); UnityEngine.Random.state = before;
            Assert.That(first.ShieldMaterial, Is.Not.SameAs(second.ShieldMaterial));
            Assert.That(first.LastAudioClip, Is.Not.SameAs(second.LastAudioClip));
            var mesh = first.WorldRoot.GetComponentInChildren<MeshFilter>().sharedMesh;
            var material = first.ShieldMaterial; var clip = first.LastAudioClip;
            var tex = first.WorldRoot.Find("DuangPanel/BackGrid").GetComponent<MeshRenderer>().sharedMaterial.GetTexture("_BaseMap");
            Vector3 anchor = first.WorldRoot.position;
            owner.position += Vector3.one; owner.rotation = Quaternion.Euler(60, 70, 20);
            yield return null;
            Assert.That(first.WorldRoot.position, Is.EqualTo(anchor));
            Assert.That(Vector3.Dot(first.WorldRoot.up, Vector3.up), Is.GreaterThan(.999f));
            first.Hit(first.ContactPoint(anchor + Vector3.up), false);
            Object.Destroy(first.gameObject); Object.Destroy(second.gameObject); yield return null; yield return null;
            Assert.That(mesh == null && material == null && clip == null && tex == null, Is.True);
            Assert.That(GameObject.Find("DuangShield_FX"), Is.Null); Assert.That(GameObject.Find("DuangFlattenedBullet"), Is.Null);
        }
        [UnityTest]
        public IEnumerator FrozenAdventureClockStillCompletesActualDuangAndGunPlayback()
        {
            yield return EnterBattle(2);
            var battle = Object.FindFirstObjectByType<BattlePrototypeController>();
            foreach(var actor in battle.View.Actors) actor.GetComponent<CombatantPresentation>().UseUnscaledTime = true;
            battle.GetComponent<BattlePresentationPlayer>().UseUnscaledTime = true;
            Time.timeScale = 0;
            battle.CurrentBattle.Confirm(2, "Duang", 0);
            Assert.That(battle.ConfirmAction("SingleGun", 2), Is.True);
            var shield = battle.View.Actors[1].GetComponentInChildren<DuangShield>();
            yield return Until(() => shield.BulletImpactCount == 1);
            Assert.That(shield.Elapsed, Is.GreaterThan(.2f));
            yield return Until(() => !battle.IsPresenting, 9);
            Assert.That(shield == null, Is.True);
            Time.timeScale = 1;
        }
        [UnityTest]
        public IEnumerator SuppliedSynthesisIsFiniteNonSilentCachedPerOwnerAndHumLoopsSmoothly()
        {
            var first = new DuangSfx(); var second = new DuangSfx();
            foreach (var name in new[] { "click0", "click1", "click2", "click3", "click4", "lock", "ping0", "ping1", "ping2", "ping3", "thunder", "zap", "fold", "hum", "drop" })
            {
                var clip = first.Get(name); var data = new float[clip.samples];
                Assert.That(clip.GetData(data, 0), Is.True);
                Assert.That(data.All(v => !float.IsNaN(v) && !float.IsInfinity(v) && Mathf.Abs(v) < 1f), Is.True, name);
                Assert.That(data.Max(v => Mathf.Abs(v)), Is.GreaterThan(.01f), name);
                Assert.That(first.Get(name), Is.SameAs(clip));
                if (name == "hum") Assert.That(Mathf.Abs(data[0] - data[data.Length - 1]), Is.LessThan(.01f));
            }
            var old = first.Get("lock"); Assert.That(second.Get("lock"), Is.Not.SameAs(old));
            first.Dispose(); second.Dispose(); yield return null; Assert.That(old == null, Is.True);
        }
        static IEnumerator EnterBattle(int round, int seats = 2)
        {
            WorldBattleSession.StartNewGame(); yield return SceneManager.LoadSceneAsync("BattlePrototype"); yield return null;
            var battle = Object.FindFirstObjectByType<BattlePrototypeController>();
            if (seats == 3) battle.CycleParticipants();
            for (int r = 1; r < round; r++)
            { for (int id = 1; id <= seats; id++) battle.CurrentBattle.Confirm(id, "Energy", 0); battle.CurrentBattle.Advance(); }
        }
        static IEnumerator Until(Func<bool> predicate, float seconds = 5)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (!predicate() && Time.realtimeSinceStartup < end) yield return null;
            Assert.That(predicate(), Is.True, "Duang boundary timed out.");
        }
        [UnityTearDown] public IEnumerator Cleanup()
        { Time.timeScale = 1; yield return SceneManager.LoadSceneAsync("Bootstrap"); WorldBattleSession.StartNewGame(); }
    }
}
