using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using YuanQi3D.Adventure;
using YuanQi3D.Battle;

namespace YuanQi3D.Tests
{
    public sealed class AdventureWeaponHandlingTests
    {
        private AdventureWeapons weapons;
        private CombatantPresentation actor;
        private AdventureResources inventory;
        private Animator animator;
        private float captureDelta;
        private Vector3 aim;
        private Transform Find(string name) => actor.GetComponentsInChildren<Transform>(true).First(t => t.name == name);
        [UnitySetUp] public IEnumerator Setup()
        {
            captureDelta = Time.captureDeltaTime; Time.captureDeltaTime = 0; Time.timeScale = 1;
            yield return SceneManager.LoadSceneAsync("BattlePrototype"); yield return null;
            Object.FindFirstObjectByType<BattlePrototypeController>().enabled = false;
            actor = GameObject.Find("PlayerCombatant").GetComponent<CombatantPresentation>();
            animator = actor.GetComponentInChildren<Animator>();
            inventory = new AdventureResources();
            var target = actor.gameObject.AddComponent<AdventureTarget>(); target.Bind(false, () => 1, _ => { });
            weapons = actor.gameObject.AddComponent<AdventureWeapons>();
            weapons.Initialize(inventory, target, actor, new AdventureGuard[0], Resources.Load<Material>("BattleSeatRing"), null);
            aim = actor.transform.position + actor.transform.forward * 100 + Vector3.up;
        }
        [UnityTearDown] public IEnumerator Cleanup()
        {
            if (weapons != null) weapons.Suspend();
            Time.timeScale = 1; Time.captureDeltaTime = captureDelta;
            yield return SceneManager.LoadSceneAsync("Bootstrap");
        }
        [UnityTest] public IEnumerator HeldAimDrawsOnlyOnceWithoutReturningToTheBoot()
        {
            var sample = actor.gameObject.AddComponent<RenderedGunHeight>();
            sample.Grip = Find("GripAnchor");
            weapons.SetAim(true, aim);
            float deadline = Time.realtimeSinceStartup + 3f;
            bool raised = false;
            int draws = 0;
            bool wasDrawing = false;
            float previousPhase = 0;
            while (Time.realtimeSinceStartup < deadline)
            {
                weapons.SetAim(true, aim);
                yield return null;
                var state = animator.GetCurrentAnimatorStateInfo(0);
                bool drawing = state.IsName("GunDraw");
                if (drawing && (!wasDrawing || state.normalizedTime < previousPhase)) draws++;
                previousPhase = state.normalizedTime; wasDrawing = drawing;
                float height = sample.Height;
                if (actor.IsGunDrawn && height > 1.35f) raised = true;
                if (raised) Assert.That(height, Is.GreaterThan(1.3f), "Cocking must hand off to the raised aim pose without lowering and raising the gun again.");
            }
            Assert.That(draws, Is.EqualTo(1));
            Assert.That(weapons.GunReady, Is.True);
        }

        [UnityTest] public IEnumerator DrawThenDeadEyeCockThenFireAndAnimatedHolster()
        {
            Vector3 slide = Find("Slide").localPosition;
            weapons.SetAim(true, aim); animator.Update(0);
            Assert.That(animator.GetCurrentAnimatorStateInfo(0).IsName("GunDraw"), Is.True);
            Assert.That(weapons.Aiming, Is.False); Assert.That(weapons.Attack(), Is.False);
            Assert.That(inventory.Bullets, Is.EqualTo(6));
            yield return new WaitForSecondsRealtime(.2f);
            Assert.That(actor.IsGunDrawn, Is.False);
            yield return new WaitForSecondsRealtime(.85f);
            Assert.That(weapons.Aiming && actor.IsCocking && actor.IsGunDrawn, Is.True);
            Time.timeScale = .08f;
            yield return new WaitForSecondsRealtime(.25f);
            Assert.That(Vector3.Distance(slide, Find("Slide").localPosition), Is.GreaterThan(.008f));
            Assert.That(weapons.Attack(), Is.False);
            yield return new WaitForSecondsRealtime(.65f);
            Assert.That(weapons.GunReady, Is.True); Assert.That(actor.IsCocking, Is.False);
            Assert.That(actor.UseUnscaledTime, Is.False); Assert.That(animator.updateMode, Is.EqualTo(AnimatorUpdateMode.Normal));
            Assert.That(weapons.Attack(), Is.True); Assert.That(inventory.Bullets, Is.EqualTo(5));
            Time.timeScale = 1;
            yield return new WaitForSecondsRealtime(.7f);
            Assert.That(actor.IsGunDrawn, Is.True, "A completed shot must not silently stow the aimed gun.");
            weapons.SetAim(false, aim);
            Assert.That(weapons.Aiming, Is.False); Assert.That(actor.IsHolstering, Is.True);
            yield return new WaitForSecondsRealtime(.85f);
            Assert.That(actor.IsGunDrawn || actor.IsHolstering || weapons.IsPreparing, Is.False);
            Assert.That(animator.speed, Is.EqualTo(1));
        }
        [UnityTest] public IEnumerator BladesReachSheathsAndStayDrawnAfterSlashThenReverse()
        {
            var hand = Find("Hand.R"); Vector3 rest = hand.position;
            weapons.ToggleBlade(); Assert.That(weapons.Attack(), Is.False);
            // At sheath contact the relaxed wrist is already near the waist.
            // Check the extraction apex, where the blade must clear its sheath.
            yield return new WaitForSecondsRealtime(.56f);
            Assert.That(Vector3.Distance(rest, hand.position), Is.GreaterThan(.15f));
            Assert.That(actor.AreBladesDrawn, Is.True);
            yield return new WaitForSecondsRealtime(.6f);
            Assert.That(weapons.BladeDrawn && !weapons.IsPreparing, Is.True);
            Assert.That(weapons.Attack(), Is.True);
            yield return new WaitForSecondsRealtime(.85f);
            Assert.That(actor.AreBladesDrawn, Is.True);
            weapons.ToggleBlade(); Assert.That(actor.IsHandlingBlades, Is.True);
            yield return new WaitForSecondsRealtime(.95f);
            Assert.That(actor.AreBladesDrawn || actor.IsHandlingBlades || weapons.BladeDrawn, Is.False);
            Assert.That(animator.speed, Is.EqualTo(1));
        }
        [UnityTest] public IEnumerator ReleaseDuringDrawAndSuspendDuringCockCannotFireOrLeaveClockOverrides()
        {
            weapons.SetAim(true, aim); yield return new WaitForSecondsRealtime(.12f);
            weapons.SetAim(false, aim);
            yield return new WaitForSecondsRealtime(1.9f);
            Assert.That(weapons.Aiming || actor.IsGunDrawn || actor.IsCocking, Is.False);
            weapons.SetAim(true, aim); yield return new WaitForSecondsRealtime(1.1f);
            Assert.That(actor.IsCocking, Is.True);
            weapons.Suspend();
            yield return new WaitForSecondsRealtime(1f);
            Assert.That(weapons.Aiming || weapons.GunReady || actor.IsGunDrawn || actor.IsCocking, Is.False);
            Assert.That(animator.speed, Is.EqualTo(1)); Assert.That(actor.UseUnscaledTime, Is.False);
            Assert.That(inventory.Bullets, Is.EqualTo(6));
            // Round presentation takes ownership after suspension.
            actor.DrawGun(); yield return new WaitForSecondsRealtime(.9f);
            Assert.That(actor.IsGunDrawn, Is.True, "Suspended adventure input must not holster the round's weapon.");
            Assert.That(weapons.Attack(), Is.False);
        }
        [UnityTest] public IEnumerator BladeToGunStowsFirstAndRapidBladeToggleEndsStowed()
        {
            weapons.ToggleBlade(); yield return new WaitForSecondsRealtime(.95f);
            weapons.SetAim(true, aim);
            Assert.That(actor.IsHandlingBlades, Is.True); Assert.That(weapons.Aiming, Is.False);
            yield return new WaitForSecondsRealtime(.95f);
            Assert.That(actor.AreBladesDrawn, Is.False);
            yield return new WaitForSecondsRealtime(1.9f);
            Assert.That(weapons.GunReady && !actor.AreBladesDrawn, Is.True);
            weapons.Suspend(); weapons.ToggleBlade();
            yield return new WaitForSecondsRealtime(.1f); weapons.ToggleBlade();
            yield return new WaitForSecondsRealtime(1.8f);
            Assert.That(weapons.BladeDrawn || actor.AreBladesDrawn || actor.IsHandlingBlades, Is.False);
        }
    }

    // Sample after all pose solvers, not coroutine-time intermediate skeletons.
    [DefaultExecutionOrder(10000)]
    public sealed class RenderedGunHeight : MonoBehaviour
    {
        public Transform Grip;
        public float Height { get; private set; }
        private void LateUpdate() => Height = Grip.position.y - transform.position.y;
    }
}
