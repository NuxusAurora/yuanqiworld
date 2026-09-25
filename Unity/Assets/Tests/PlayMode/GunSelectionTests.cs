using YuanQi3D.UI;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using YuanQi3D.Battle;
using YuanQi3D.World;

namespace YuanQi3D.Tests
{
    public sealed class GunSelectionTests
    {
        private static Transform Find(Transform root, string name) => root.GetComponentsInChildren<Transform>(true).First(t => t.name == name);
        // Sight geometry is independent of the grip-to-muzzle diagonal used by the old solver.
        private static Vector3 PhysicalBarrel(Transform actor) => Find(actor, "FrontSight").position - Find(actor, "RearSight").position;
        private static void Select(BattlePrototypeController battle, string id)
        {
            var card = BattleSkillCatalog.All.First(c => c.id == id);
            int missingEnergy = card.cost - battle.CurrentBattle.Energy(1);
            if (missingEnergy > 0) battle.CurrentBattle.Classic.DebugAdjustEnergy(1, missingEnergy);
            var category = (BattleCardCategory)card.category;
            battle.Menu.OpenCategory(category);
            if (BattleSkillCatalog.InCollection(BattleCardCollection.Guns).Contains(card))
                battle.Menu.OpenCollection(BattleCardCollection.Guns);
            battle.Menu.Cards.Single(visible => visible.Key == id).Activate();
        }

        [UnityTest]
        public IEnumerator SupportHandStaysAtGripThroughAimAndRecoilThenReleases()
        {
            yield return SceneManager.LoadSceneAsync("BattlePrototype");
            yield return null;
            var battle = Object.FindFirstObjectByType<BattlePrototypeController>();
            var actor = GameObject.Find("PlayerCombatant").GetComponent<CombatantPresentation>();
            Select(battle, "SingleGun");
            yield return new WaitForSeconds(2.3f);
            for (int i = 0; i < 5; i++)
            {
                yield return null;
                AssertSupportContact(actor.transform);
            }
            actor.PlayFire(actor.transform.position + actor.transform.forward * 12f + Vector3.up);
            for (int i = 0; i < 6; i++)
            {
                yield return new WaitForSeconds(.05f);
                AssertSupportContact(actor.transform);
            }
            actor.PlayGunHolster();
            yield return new WaitForSeconds(.9f);
            Assert.That(actor.IsGunDrawn, Is.False);
            Assert.That(Vector3.Distance(Find(actor.transform, "Hand.L").position,
                Find(actor.transform, "Hand.R").position), Is.GreaterThan(.2f));
        }

        private static void AssertSupportContact(Transform actor)
        {
            Vector3 palm = Vector3.Lerp(Find(actor, "Hand.L").position,
                (Find(actor, "Index.01.L").position + Find(actor, "Ring.01.L").position) * .5f, .55f);
            Assert.That(Vector3.Distance(palm, Find(actor, "GripAnchor").position), Is.LessThan(.075f),
                "The support palm must contact the grip throughout aiming and recoil.");
        }

        [UnityTest]
        public IEnumerator GunSelectionDrawsCocksHoldsAndBackHolstersWithZoomRestored()
        {
            yield return SceneManager.LoadSceneAsync("BattlePrototype");
            yield return null;
            var battle = Object.FindFirstObjectByType<BattlePrototypeController>();
            var playback = Object.FindFirstObjectByType<BattlePresentationPlayer>();
            var actor = GameObject.Find("PlayerCombatant");
            var handling = actor.GetComponent<CombatantPresentation>();
            var animator = actor.GetComponentInChildren<Animator>();
            var audio = playback.GetComponents<AudioSource>().Single(a => a.clip != null);
            var slide = Find(actor.transform,"Slide");
            Vector3 slideRest = slide.localPosition;
            float distance = battle.View.Distance;
            float fov = Camera.main.fieldOfView;
            Select(battle,"SingleGun");
            animator.Update(0);
            Assert.That(animator.GetCurrentAnimatorStateInfo(0).IsName("GunDraw"), Is.True);
            Assert.That(playback.IsPreparingGun, Is.True);
            Assert.That(battle.IsPresenting, Is.False, "Selection must not lock targeting or resolve gameplay.");
            Assert.That(audio.isPlaying, Is.False, "Cocking audio must wait until the gun is out.");
            yield return new WaitForSeconds(CombatantPresentation.GunDrawDuration+.31f);
            Assert.That(handling.IsGunDrawn, Is.True);
            Assert.That(handling.IsCocking, Is.True);
            Assert.That(audio.isPlaying, Is.True);
            yield return null;
            Assert.That(Vector3.Distance(slide.localPosition,slideRest), Is.GreaterThan(.008f), "The actual slide must retract with the cocking gesture.");
            yield return new WaitForSeconds(.65f);
            Assert.That(playback.IsGunReady, Is.True);
            Assert.That(handling.IsCocking, Is.False);
            Assert.That(Vector3.Distance(slide.localPosition,slideRest), Is.LessThan(.001f));
            yield return new WaitForSeconds(.8f);
            float magnification = Mathf.Tan(fov*Mathf.Deg2Rad*.5f)/Mathf.Tan(Camera.main.fieldOfView*Mathf.Deg2Rad*.5f);
            Assert.That(magnification, Is.EqualTo(1.5f).Within(.015f));
            Assert.That(battle.View.Distance, Is.EqualTo(distance).Within(.001f));
            Assert.That(handling.IsGunDrawn, Is.True, "Keep the gun aimed while waiting for target confirmation.");
            battle.Menu.Back();
            Assert.That(audio.isPlaying, Is.False);
            yield return new WaitForSeconds(.85f);
            Assert.That(handling.IsGunDrawn, Is.False);
            Assert.That(handling.IsHolstering, Is.False);
            Assert.That(animator.speed, Is.EqualTo(1f));
            Assert.That(Camera.main.fieldOfView, Is.EqualTo(fov).Within(.1f));
        }

        [UnityTest]
        public IEnumerator LockedGunTargetAlignsThePhysicalBarrelWithTheTargetsHead()
        {
            yield return SceneManager.LoadSceneAsync("BattlePrototype");
            yield return null;
            var battle = Object.FindFirstObjectByType<BattlePrototypeController>();
            battle.CycleParticipants();
            var actor = GameObject.Find("PlayerCombatant").GetComponent<CombatantPresentation>();
            Select(battle, "SingleGun");
            yield return new WaitForSeconds(2.3f);

            battle.SelectTarget(3);
            yield return null;

            Vector3 barrel = PhysicalBarrel(actor.transform);
            Vector3 target = HeadCenter(battle.View.Actors[2]) - actor.MuzzleWorldPosition;
            Assert.That(Vector3.Angle(barrel, target), Is.LessThan(4f),
                "Locking a character must point the rendered gun barrel at the visible head.");
            AssertSupportContact(actor.transform);
        }

        [UnityTest]
        public IEnumerator SideGunTargetTurnsBodyAndKeepsWaistWithinLimit()
        {
            yield return SceneManager.LoadSceneAsync("BattlePrototype");
            yield return null;
            var battle = Object.FindFirstObjectByType<BattlePrototypeController>();
            battle.CycleParticipants();
            battle.CycleParticipants();
            var actor = GameObject.Find("PlayerCombatant").GetComponent<CombatantPresentation>();
            Select(battle, "SingleGun");
            yield return new WaitForSeconds(2.3f);
            Quaternion waistBefore = Find(actor.transform, "Spine").localRotation;
            battle.SelectTarget(4);
            yield return new WaitForSeconds(.8f);

            Vector3 toward = Vector3.ProjectOnPlane(
                battle.View.Actors[3].position - actor.transform.position, Vector3.up);
            float remaining = Mathf.Abs(Vector3.SignedAngle(actor.transform.forward, toward, Vector3.up));
            Assert.That(remaining, Is.LessThanOrEqualTo(35.5f),
                "The body should turn before the arms have to aim sideways across the chest.");
            Assert.That(Mathf.Abs(actor.GunWaistYaw), Is.InRange(15f, 35.1f),
                "The waist should contribute to the aim, with a fixed rotation limit.");
            Assert.That(Quaternion.Angle(waistBefore, Find(actor.transform, "Spine").localRotation),
                Is.GreaterThan(5f), "The spine bones must rotate, not only the arm bones.");
            battle.Menu.Back();
            yield return new WaitForSeconds(.85f);
            Assert.That(actor.GunWaistYaw, Is.EqualTo(0f));
        }

        [UnityTest]
        public IEnumerator DrawnGunTracksTheReticleBeforeAndAfterTargetLock()
        {
            yield return SceneManager.LoadSceneAsync("BattlePrototype");
            yield return null;
            var battle = Object.FindFirstObjectByType<BattlePrototypeController>();
            battle.CycleParticipants();
            var actor = GameObject.Find("PlayerCombatant").GetComponent<CombatantPresentation>();
            Select(battle, "SingleGun");
            yield return new WaitForSeconds(2.3f);

            battle.View.ApplyLookInput(new Vector2(180f, 0f));
            yield return new WaitForSeconds(.35f);
            Vector3 freeBarrel = PhysicalBarrel(actor.transform).normalized;
            Assert.That(Vector3.Angle(freeBarrel, battle.View.AimRay.direction), Is.LessThan(5f),
                "Before lock, moving the view horizontally must move the rendered muzzle with the reticle.");
            foreach (string side in new[] { "L", "R" })
            {
                float wristY = Camera.main.WorldToViewportPoint(Find(actor.transform, "Hand." + side).position).y;
                float shoulderY = Camera.main.WorldToViewportPoint(Find(actor.transform, "Arm." + side).position).y;
                Assert.That(wristY - shoulderY, Is.GreaterThan(.04f),
                    "The aiming hands must clear the shoulder silhouette instead of disappearing behind the torso.");
            }

            battle.SelectTarget(3);
            yield return new WaitForSeconds(.8f);
            Vector3 lockedBarrel = PhysicalBarrel(actor.transform);
            Vector3 target = HeadCenter(battle.View.Actors[2]) - actor.MuzzleWorldPosition;
            Assert.That(Vector3.Angle(lockedBarrel, target), Is.LessThan(4f),
                "After the overhead camera settles, the rendered muzzle must stay on the locked target's head.");
        }

        [UnityTest]
        public IEnumerator LockedGunCameraMovesAboveAndBehindWhileKeepingTargetOnReticle()
        {
            yield return SceneManager.LoadSceneAsync("BattlePrototype");
            yield return null;
            var battle = Object.FindFirstObjectByType<BattlePrototypeController>();
            var player = battle.View.Actors[0];
            Select(battle, "SingleGun");
            yield return new WaitForSeconds(2.3f);

            battle.SelectTarget(2);
            yield return new WaitForSeconds(.8f);

            Vector3 target = HeadCenter(battle.View.Actors[1]);
            Vector3 targetViewport = Camera.main.WorldToViewportPoint(target);
            Vector3 muzzleViewport = Camera.main.WorldToViewportPoint(actorMuzzle(player));
            Vector3 barrel = PhysicalBarrel(player);
            Assert.That(Camera.main.transform.position.y - player.position.y, Is.GreaterThan(1.85f),
                "The locked view must look down from clearly above the player.");
            Assert.That(Vector2.Distance(targetViewport, battle.View.ActiveReticle), Is.LessThan(.025f),
                "Reframing must keep the locked character's head under the confirmation reticle.");
            Assert.That(battle.View.TargetUnderRay(battle.View.AimRay), Is.EqualTo(2),
                "The reticle on the head must still identify the locked target for right-click confirmation.");
            Assert.That(Vector3.Angle(barrel, target - actorMuzzle(player)), Is.LessThan(4f),
                "The settled overhead view must leave the physical muzzle aimed at the locked character's head.");
            Assert.That(muzzleViewport.z, Is.GreaterThan(0f));
            Assert.That(muzzleViewport.x, Is.InRange(.08f, .92f));
            Assert.That(muzzleViewport.y, Is.InRange(.08f, .92f),
                "The physical muzzle must remain inside the locked composition.");
        }

        private static Vector3 actorMuzzle(Transform actor) => Find(actor, "MuzzleAnchor").position;
        private static Vector3 HeadCenter(Transform actor) => actor.GetComponentsInChildren<Renderer>(true)
            .Single(renderer => renderer.name == "Z03_Head_Facial_Loops").bounds.center;

        [UnityTest]
        public IEnumerator LockedAimKeepsHandsAboveTheBottomHud()
        {
            yield return SceneManager.LoadSceneAsync("BattlePrototype");
            yield return null;
            var battle = Object.FindFirstObjectByType<BattlePrototypeController>();
            Select(battle, "SingleGun");
            yield return new WaitForSeconds(2.3f);
            battle.SelectTarget(2);
            yield return new WaitForSeconds(1f);
            foreach (string side in new[] { "L", "R" })
            {
                Vector3 shoulder = Find(battle.View.Actors[0], "Arm." + side).position;
                Vector3 elbow = Find(battle.View.Actors[0], "Forearm." + side).position;
                Vector3 wrist = Find(battle.View.Actors[0], "Hand." + side).position;
                float length = Vector3.Distance(shoulder, elbow) + Vector3.Distance(elbow, wrist);
                Assert.That(Vector3.Distance(shoulder, wrist) / length, Is.GreaterThan(.96f),
                    "The reference aim extends both arms forward instead of folding the support arm against the chest.");
            }
            foreach (string joint in new[] { "Hand.R", "Hand.L", "Forearm.R", "Forearm.L" })
            {
                Vector3 viewport = Camera.main.WorldToViewportPoint(Find(battle.View.Actors[0], joint).position);
                Assert.That(viewport.z, Is.GreaterThan(Camera.main.nearClipPlane), joint);
                Assert.That(viewport.y, Is.InRange(.25f, .9f), joint + " must be visible above the battle HUD.");
                Assert.That(viewport.x, Is.InRange(.04f, .96f), joint);
            }
        }

        [UnityTest]
        public IEnumerator EveryGunCardPreparesAndEarlyBackCancelsDelayedSound()
        {
            yield return SceneManager.LoadSceneAsync("BattlePrototype");
            yield return null;
            var battle = Object.FindFirstObjectByType<BattlePrototypeController>();
            var playback = Object.FindFirstObjectByType<BattlePresentationPlayer>();
            var actor = GameObject.Find("PlayerCombatant").GetComponent<CombatantPresentation>();
            var audio = playback.GetComponents<AudioSource>().Single(a => a.clip != null);
            var guns = BattleSkillCatalog.All.Where(c => BattleSkillCatalog.In((BattleCardCategory)c.category).Contains(c) && battle.CurrentBattle.GetSkill(c.id).IsGun).ToArray();
            Assert.That(guns.Length, Is.GreaterThanOrEqualTo(6));
            foreach (var gun in guns)
            {
                Select(battle,gun.id);
                Assert.That(playback.IsPreparingGun, Is.True, gun.id);
                battle.Menu.Back();
                Assert.That(playback.IsPreparingGun, Is.False, gun.id);
            }
            yield return new WaitForSeconds(2f);
            Assert.That(audio.isPlaying, Is.False);
            Assert.That(actor.IsGunDrawn, Is.False);
            Assert.That(playback.IsGunReady, Is.False);
            Assert.That(Camera.main.fieldOfView, Is.EqualTo(60f).Within(.1f));
        }

        [UnityTest]
        public IEnumerator ReadySelectionFiresWithoutDrawingAgain()
        {
            yield return SceneManager.LoadSceneAsync("BattlePrototype");
            yield return null;
            var battle = Object.FindFirstObjectByType<BattlePrototypeController>();
            battle.CurrentBattle.Confirm(1,"Energy",0);
            battle.CurrentBattle.Confirm(2,"Energy",0);
            battle.CurrentBattle.Advance();
            Select(battle,"SingleGun");
            yield return new WaitForSeconds(2.2f);
            battle.SelectTarget(2);
            battle.ConfirmSelection();
            Assert.That(battle.IsPresenting, Is.True);
            var projectile = GameObject.Find("SingleGun projectile");
            Assert.That(projectile, Is.Not.Null, "Prepared gun should fire without another draw delay.");
            var shooter = GameObject.Find("PlayerCombatant").GetComponent<CombatantPresentation>();
            Assert.That(Vector3.Angle(projectile.transform.forward,
                HeadCenter(battle.View.Actors[1]) - shooter.MuzzleWorldPosition), Is.LessThan(4f),
                "The visible shot must travel from the muzzle toward the locked target's head.");
            var animator = GameObject.Find("PlayerCombatant").GetComponentInChildren<Animator>();
            Assert.That(animator.GetCurrentAnimatorStateInfo(0).IsName("Fire"), Is.True);
        }

        [UnityTest]
        public IEnumerator GunStillFiresWhenOpponentUsesAnUnanimatedSkill()
        {
            yield return SceneManager.LoadSceneAsync("BattlePrototype");
            yield return null;
            var battle = Object.FindFirstObjectByType<BattlePrototypeController>();
            battle.CurrentBattle.Confirm(1, "Energy", 0);
            battle.CurrentBattle.Confirm(2, "Energy", 0);
            battle.CurrentBattle.Advance();
            battle.CurrentBattle.Confirm(2, "Duang", 0);
            Select(battle, "SingleGun");
            yield return new WaitForSeconds(2.2f);
            battle.SelectTarget(2);
            battle.ConfirmSelection();

            Assert.That(battle.CurrentBattle.LastResults.Any(result => result.Skill == SliceSkill.Other), Is.True);
            Assert.That(battle.IsPresenting, Is.True, "An opponent skill without animation must not suppress the player's shot.");
            Assert.That(GameObject.Find("SingleGun projectile"), Is.Not.Null);
        }

        [UnityTest]
        public IEnumerator FastConfirmationWaitsForTheSelectedGunToFinishCocking()
        {
            yield return SceneManager.LoadSceneAsync("BattlePrototype");
            yield return null;
            var battle = Object.FindFirstObjectByType<BattlePrototypeController>();
            battle.CurrentBattle.Confirm(1,"Energy",0);
            battle.CurrentBattle.Confirm(2,"Energy",0);
            battle.CurrentBattle.Advance();
            Select(battle,"SingleGun"); battle.SelectTarget(2); battle.ConfirmSelection();
            yield return new WaitForSeconds(.5f);
            Assert.That(GameObject.Find("SingleGun projectile"), Is.Null);
            Assert.That(Object.FindFirstObjectByType<BattlePresentationPlayer>().IsPreparingGun, Is.True);
            float deadline = Time.time+3f;
            yield return new WaitUntil(() => GameObject.Find("SingleGun projectile") != null || Time.time>deadline);
            Assert.That(GameObject.Find("SingleGun projectile"), Is.Not.Null);
        }

        [UnityTest]
        public IEnumerator FirstDoubleGunTargetClickKeepsDrawingWithoutFiring()
        {
            yield return SceneManager.LoadSceneAsync("BattlePrototype");
            yield return null;
            var battle = Object.FindFirstObjectByType<BattlePrototypeController>();
            for (int round = 0; round < 2; round++)
            {
                battle.CurrentBattle.Confirm(1, "Energy", 0);
                battle.CurrentBattle.Confirm(2, "Energy", 0);
                battle.CurrentBattle.Advance();
            }
            Select(battle, "DoubleGun");
            var animator = GameObject.Find("PlayerCombatant").GetComponentInChildren<Animator>();
            yield return new WaitForSeconds(.42f);
            battle.SelectTarget(2);
            yield return new WaitForSeconds(.18f);

            Assert.That(battle.CurrentBattle.Phase, Is.EqualTo(SlicePhase.PlayerInput));
            Assert.That(battle.CurrentBattle.Classic.State.Actions.Count, Is.Zero);
            Assert.That(battle.IsPresenting, Is.False);
            Assert.That(animator.GetCurrentAnimatorStateInfo(0).IsName("GunDraw"), Is.True,
                "The first target allocation must not interrupt the draw animation.");
            Assert.That(GameObject.Find("SingleGun projectile"), Is.Null);
            Assert.That(GameObject.Find("SingleGun muzzle flash"), Is.Null);

            var handling = GameObject.Find("PlayerCombatant").GetComponent<CombatantPresentation>();
            Vector3 previousMuzzle = handling.MuzzleWorldPosition;
            float largestStep = 0f;
            float until = Time.time + .55f;
            while (Time.time < until)
            {
                yield return null;
                Vector3 muzzle = handling.MuzzleWorldPosition;
                largestStep = Mathf.Max(largestStep, Vector3.Distance(previousMuzzle, muzzle));
                previousMuzzle = muzzle;
            }
            Assert.That(largestStep, Is.LessThan(.30f),
                "Drawing into cocking must move the gun continuously, without a one-frame pose jump.");
            Assert.That(handling.IsCocking, Is.True);
            Assert.That(animator.GetCurrentAnimatorStateInfo(0).IsName("Idle"), Is.True,
                "Cocking before confirmation must use the armed idle pose, not the firing pose.");
            Assert.That(GameObject.Find("SingleGun projectile"), Is.Null);
            Assert.That(GameObject.Find("SingleGun muzzle flash"), Is.Null);

            yield return new WaitForSeconds(.45f);
            Assert.That(handling.IsCocking, Is.True);
            Assert.That(handling.MuzzleWorldPosition.y - handling.transform.position.y, Is.GreaterThan(1.2f),
                "The gun must stay raised through the end of cocking instead of dropping to the waist.");
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            yield return SceneManager.LoadSceneAsync("Bootstrap");
            WorldBattleSession.StartNewGame();
        }
    }
}
