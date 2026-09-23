using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using YuanQi3D.World;
using YuanQi3D.Battle;
using YuanQi3D.UI;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using YuanQi.Battle.Skills;
using System.Reflection;

namespace YuanQi3D.Tests
{
    public sealed class HolographicBattleTests
    {
        [UnityTest]
        public IEnumerator CardsWithoutSelectionClipsPlayTheLegacyWoodClickButGunsKeepTheirCockSound()
        {
            yield return SceneManager.LoadSceneAsync("BattlePrototype");
            yield return null;
            var controller = Object.FindFirstObjectByType<BattlePrototypeController>();
            var menu = controller.Menu;
            var selectionAudio = menu.GetComponent<AudioSource>();
            Assert.That(selectionAudio.clip.name, Is.EqualTo("YuanQi_Select"));
            Assert.That(selectionAudio.clip.length, Is.EqualTo(.12f).Within(.001f));
            var samples = new float[selectionAudio.clip.samples];
            Assert.That(selectionAudio.clip.GetData(samples, 0), Is.True);
            Assert.That(samples.Any(sample => Mathf.Abs(sample) > .01f), Is.True);

            menu.ChooseSlot(1); // Foundation category
            Assert.That(selectionAudio.isPlaying, Is.True);
            yield return new WaitForSeconds(.2f);
            menu.Cards.Single(card => card.Key == "Duang").Activate();
            Assert.That(selectionAudio.isPlaying, Is.True, "A skill without its own selection clip needs the wood click.");

            yield return new WaitForSeconds(.2f);
            controller.CurrentBattle.Classic.DebugAdjustEnergy(1, 1);
            menu.ShowCategories();
            menu.Cards.Single(card => card.Key == "category-1").Activate();
            menu.Cards.Single(card => card.Key == "collection-Guns").Activate();
            Assert.That(selectionAudio.isPlaying, Is.True, "Collection cards also need selection feedback.");
            yield return new WaitForSeconds(.2f);
            menu.Cards.Single(card => card.Key == "SingleGun").Activate();
            Assert.That(selectionAudio.isPlaying, Is.False, "Gun cards keep the delayed cocking cue without a wood click.");
            Assert.That(Object.FindFirstObjectByType<BattlePresentationPlayer>().IsPreparingGun, Is.True);
        }

        [UnityTest]
        public IEnumerator BattleOpensOnlyAvailableWorldSpaceCategoriesInFrontOfPlayer()
        {
            WorldBattleSession.StartNewGame();
            yield return SceneManager.LoadSceneAsync("BattlePrototype");
            yield return new WaitForSeconds(.6f);
            var cards = Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None)
                .Where(c => c.name.StartsWith("Hologram Card ")).ToArray();
            Assert.That(cards.Length, Is.EqualTo(2), "Empty categories must be hidden in round one.");
            Transform player = GameObject.Find("PlayerCombatant").transform;
            foreach (var card in cards)
            {
                Assert.That(card.renderMode, Is.EqualTo(RenderMode.WorldSpace));
                Assert.That(Vector3.Dot(card.transform.position - player.position, player.forward), Is.GreaterThan(0));
                Assert.That(card.transform.IsChildOf(Camera.main.transform), Is.False);
            }
        }

        [UnityTest]
        public IEnumerator RoundOneHidesUnavailableSkillsAndCompactsCategorySlots()
        {
            yield return SceneManager.LoadSceneAsync("BattlePrototype");
            yield return new WaitForSeconds(.4f);
            var controller = Object.FindFirstObjectByType<BattlePrototypeController>();
            var menu = controller.Menu;
            Assert.That(menu.Cards.Select(card => card.Key), Is.EqualTo(new[] { "category-0", "category-3" }));
            Assert.That(menu.Cards.Select(card => card.Slot), Is.EqualTo(new[] { 1, 2 }));
            menu.ChooseSlot(1);
            Assert.That(menu.Cards.Select(card => card.Key), Is.EqualTo(new[] { "Energy", "Duang", "DragonShield" }));
            menu.Back();
            menu.ChooseSlot(2);
            Assert.That(menu.Cards.Select(card => card.Key), Is.EqualTo(new[] { "Qing", "LightningRod" }));
            menu.Back();
            controller.Menu.ChooseSlot(5);
            Assert.That(menu.Level, Is.EqualTo(BattleMenuLevel.Categories));
            menu.OpenCategory(BattleCardCategory.Physical);
            Assert.That(menu.Level, Is.EqualTo(BattleMenuLevel.Categories));
            controller.CurrentBattle.Classic.DebugAdjustEnergy(1, 1);
            menu.ShowCategories();
            Assert.That(menu.Cards.Select(card => card.Key), Is.EqualTo(new[] { "category-0", "category-1", "category-3" }));
            menu.ChooseSlot(2);
            Assert.That(menu.Cards.Select(card => card.Key), Is.EqualTo(new[] { "collection-Guns" }));
            menu.ChooseSlot(1);
            Assert.That(menu.Cards.Select(card => card.Key), Is.EqualTo(new[] { "SingleGun" }));
        }

        [UnityTest]
        public IEnumerator NewRoundRevealsUsableElementsButKeepsEmptyCollectionHidden()
        {
            yield return SceneManager.LoadSceneAsync("BattlePrototype");
            yield return null;
            var controller = Object.FindFirstObjectByType<BattlePrototypeController>();
            controller.CurrentBattle.Confirm(1, "Energy", 0);
            controller.CurrentBattle.Confirm(2, "Energy", 0);
            controller.CurrentBattle.Advance();
            var menu = controller.Menu;
            menu.ShowCategories();
            Assert.That(menu.Cards.Select(card => card.Key), Is.EqualTo(new[] {
                "category-0", "category-1", "category-2", "category-3" }));
            menu.OpenCategory(BattleCardCategory.Element);
            Assert.That(menu.Cards.Select(card => card.Key), Is.EqualTo(new[] { "collection-BasicElement" }));
            menu.OpenCollection(BattleCardCollection.AdvancedElement);
            Assert.That(menu.Level, Is.EqualTo(BattleMenuLevel.Skills));
            Assert.That(menu.Cards.Select(card => card.Key), Is.EqualTo(new[] { "collection-BasicElement" }));
            menu.ChooseSlot(1);
            Assert.That(menu.Cards.Select(card => card.Key), Is.EqualTo(new[] { "Light", "Dark", "Trap" }));
        }

        [UnityTest]
        public IEnumerator UnselectedSkillCardsShowOnlyNameAndColoredEnergyChanges()
        {
            yield return SceneManager.LoadSceneAsync("BattlePrototype");
            yield return null;
            var controller = Object.FindFirstObjectByType<BattlePrototypeController>();
            controller.CurrentBattle.Classic.DebugAdjustEnergy(1, 5);
            var menu = controller.Menu;
            menu.OpenCategory(BattleCardCategory.Foundation);
            var fountain = menu.Cards.Single(card => card.Key == "MagicFountain");
            var labels = fountain.GetComponentsInChildren<Text>();
            Assert.That(labels.Select(label => label.text), Is.EquivalentTo(new[] { "魔法之泉", "-5 元气", "+8 元气" }));
            Assert.That(labels.Single(label => label.text == "-5 元气").color.r,
                Is.GreaterThan(labels.Single(label => label.text == "-5 元气").color.g));
            Assert.That(labels.Single(label => label.text == "+8 元气").color.g,
                Is.GreaterThan(labels.Single(label => label.text == "+8 元气").color.r));
            fountain.Activate();
            var detail = menu.Cards.Single();
            var detailText = string.Join(" ", detail.GetComponentsInChildren<Text>().Select(label => label.text));
            Assert.That(detailText, Does.Contain("目标"));
            Assert.That(detailText, Does.Contain("攻"));
            Assert.That(detailText, Does.Contain("防"));
        }

        [UnityTest]
        public IEnumerator CollectionsHideEnergyUntilSpecificSkillsAreOpened()
        {
            yield return SceneManager.LoadSceneAsync("BattlePrototype");
            yield return null;
            var controller = Object.FindFirstObjectByType<BattlePrototypeController>();
            for (int round = 1; round < 10; round++)
            {
                controller.CurrentBattle.Confirm(1, "Energy", 0);
                controller.CurrentBattle.Confirm(2, "Energy", 0);
                controller.CurrentBattle.Advance();
            }
            controller.CurrentBattle.Classic.DebugAdjustEnergy(1, 50);
            var menu = controller.Menu;
            menu.OpenCategory(BattleCardCategory.Physical);
            Assert.That(menu.Cards.Select(card => card.Key), Is.EqualTo(new[] {
                "collection-Guns", "collection-DragonPower", "DoubleBlade" }));
            foreach (var card in menu.Cards.Where(c => c.Key.StartsWith("collection-")))
                Assert.That(card.GetComponentsInChildren<Text>().Select(label => label.text).Any(label => label.Contains("元气")), Is.False);
            menu.ChooseSlot(1);
            Assert.That(menu.Level, Is.EqualTo(BattleMenuLevel.Collection));
            Assert.That(menu.Cards.Select(card => card.Key), Is.EqualTo(new[] {
                "SingleGun", "DoubleGun", "ThreeGun", "FourGun", "FiveGun", "SixGun" }));
            menu.Back();
            Assert.That(menu.Cards.Count, Is.EqualTo(3));
            menu.ChooseSlot(2);
            Assert.That(menu.Cards.Count, Is.EqualTo(5));
            menu.Back();
            menu.Back();
            menu.OpenCategory(BattleCardCategory.Element);
            Assert.That(menu.Cards.Select(card => card.Key), Is.EqualTo(new[] {
                "collection-BasicElement", "collection-AdvancedElement", "Lightning" }));
            menu.ChooseSlot(1);
            Assert.That(menu.Cards.Select(card => card.Key), Is.EqualTo(new[] { "Light", "Dark", "Trap" }));
            menu.ChooseSlot(1);
            Assert.That(menu.Selection.id, Is.EqualTo("Light"));
            menu.Back();
            Assert.That(menu.Level, Is.EqualTo(BattleMenuLevel.Collection));
            menu.Back();
            Assert.That(menu.Level, Is.EqualTo(BattleMenuLevel.Skills));
            menu.ChooseSlot(2);
            Assert.That(menu.Cards.Select(card => card.Key), Is.EqualTo(new[] {
                "Thunderbolt", "Ice", "Fire", "Mirror", "Mystery" }));
            menu.OpenCategory(BattleCardCategory.Special);
            Assert.That(menu.Cards.Any(card => card.Key == "BloodSword"), Is.True);
        }

        [UnityTest]
        public IEnumerator DuangConfirmsAndAdvancesTheRealBattle()
        {
            yield return SceneManager.LoadSceneAsync("BattlePrototype");
            yield return null;
            var controller = Object.FindFirstObjectByType<BattlePrototypeController>();
            controller.Menu.OpenCategory(BattleCardCategory.Foundation);
            controller.Menu.Cards.Single(card => card.Key == "Duang").Activate();
            controller.ConfirmSelection();
            Assert.That(controller.CurrentBattle.Phase, Is.EqualTo(SlicePhase.ShowingResult),
                "A confirmed classic defensive skill must resolve instead of staying in preview.");
        }

        [UnityTest]
        public IEnumerator ClickingTheResultContinuesToTheNextRound()
        {
            yield return SceneManager.LoadSceneAsync("BattlePrototype");
            yield return null;
            var controller = Object.FindFirstObjectByType<BattlePrototypeController>();
            controller.CycleParticipants();
            controller.Menu.OpenCategory(BattleCardCategory.Foundation);
            controller.Menu.Cards.Single(card => card.Key == "Duang").Activate();
            controller.ConfirmSelection();
            Assert.That(controller.CurrentBattle.Phase, Is.EqualTo(SlicePhase.ShowingResult));

            typeof(BattlePrototypeController).GetMethod("ClickScene", BindingFlags.NonPublic | BindingFlags.Instance)
                .Invoke(controller, null);

            Assert.That(controller.CurrentBattle.Round, Is.EqualTo(2));
            Assert.That(controller.CurrentBattle.Phase, Is.EqualTo(SlicePhase.PlayerInput));
        }

        [UnityTest]
        public IEnumerator ResultWithoutPresentationAutomaticallyStartsNextRound()
        {
            yield return SceneManager.LoadSceneAsync("BattlePrototype");
            yield return null;
            var controller = Object.FindFirstObjectByType<BattlePrototypeController>();
            controller.CycleParticipants();
            Assert.That(controller.ConfirmPlayerAction(SliceSkill.Energy, 0), Is.True);
            Assert.That(controller.CurrentBattle.Phase, Is.EqualTo(SlicePhase.ShowingResult));

            yield return new WaitForSeconds(1.2f);

            Assert.That(controller.CurrentBattle.Round, Is.EqualTo(2));
            Assert.That(controller.CurrentBattle.Phase, Is.EqualTo(SlicePhase.PlayerInput));
        }

        [UnityTest]
        public IEnumerator CompletedPresentationAutomaticallyStartsNextRound()
        {
            yield return SceneManager.LoadSceneAsync("BattlePrototype");
            yield return null;
            var controller = Object.FindFirstObjectByType<BattlePrototypeController>();
            Assert.That(controller.ConfirmPlayerAction(SliceSkill.Energy, 0), Is.True);
            Assert.That(controller.IsPresenting, Is.True);
            Assert.That(controller.CurrentBattle.Phase, Is.EqualTo(SlicePhase.ShowingResult));

            yield return new WaitUntil(() => !controller.IsPresenting);

            Assert.That(controller.CurrentBattle.Round, Is.EqualTo(2));
            Assert.That(controller.CurrentBattle.Phase, Is.EqualTo(SlicePhase.PlayerInput));
        }

        [UnityTest]
        public IEnumerator FinalPresentationStopsAtBattleEnd()
        {
            yield return SceneManager.LoadSceneAsync("BattlePrototype");
            yield return null;
            var controller = Object.FindFirstObjectByType<BattlePrototypeController>();
            Assert.That(controller.ConfirmPlayerAction(SliceSkill.Energy, 0), Is.True);
            yield return new WaitUntil(() => !controller.IsPresenting);
            Assert.That(controller.CurrentBattle.Round, Is.EqualTo(2));

            Assert.That(controller.ConfirmPlayerAction(SliceSkill.SingleGun, 2), Is.True);
            yield return new WaitUntil(() => !controller.IsPresenting);
            yield return new WaitForSeconds(.2f);

            Assert.That(controller.CurrentBattle.Phase, Is.EqualTo(SlicePhase.BattleEnd));
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("BattlePrototype"));
        }

        [UnityTest]
        public IEnumerator FrozenPlayerRoundAlsoAutomaticallyAdvancesAfterItsResult()
        {
            yield return SceneManager.LoadSceneAsync("BattlePrototype");
            yield return null;
            var controller = Object.FindFirstObjectByType<BattlePrototypeController>();
            Assert.That(controller.ConfirmPlayerAction(SliceSkill.Energy, 0), Is.True);
            controller.CurrentBattle.Classic.DebugFreezePlayer(1);
            yield return new WaitUntil(() => !controller.IsPresenting);
            Assert.That(controller.CurrentBattle.Round, Is.EqualTo(2));
            Assert.That(controller.CurrentBattle.Phase, Is.EqualTo(SlicePhase.ShowingResult));

            yield return new WaitForSeconds(1.2f);

            Assert.That(controller.CurrentBattle.Round, Is.EqualTo(3));
            Assert.That(controller.CurrentBattle.Phase, Is.EqualTo(SlicePhase.PlayerInput));
        }

        [UnityTest]
        public IEnumerator ThreeSeatPracticeResolvesAfterTheHumanAction()
        {
            yield return SceneManager.LoadSceneAsync("BattlePrototype");
            yield return null;
            var controller = Object.FindFirstObjectByType<BattlePrototypeController>();
            controller.CycleParticipants();
            Assert.That(controller.View.ParticipantCount, Is.EqualTo(3));
            Assert.That(controller.ConfirmPlayerAction(SliceSkill.Energy, 0), Is.True);
            Assert.That(controller.CurrentBattle.Phase, Is.EqualTo(SlicePhase.ShowingResult));
            Assert.That(controller.CurrentBattle.Energy(1), Is.EqualTo(1));
            Assert.That(controller.CurrentBattle.HasLockedAction(2), Is.True);
            Assert.That(controller.CurrentBattle.HasLockedAction(3), Is.True);
        }

        [UnityTest]
        public IEnumerator DoubleGunCardAllocatesTwoShotsBeforeConfirmation()
        {
            yield return SceneManager.LoadSceneAsync("BattlePrototype");
            yield return null;
            var controller = Object.FindFirstObjectByType<BattlePrototypeController>();
            for (int round = 0; round < 2; round++)
            {
                controller.CurrentBattle.Confirm(1, "Energy", 0);
                controller.CurrentBattle.Confirm(2, "Energy", 0);
                controller.CurrentBattle.Advance();
            }
            controller.Menu.OpenCategory(BattleCardCategory.Physical);
            controller.Menu.OpenCollection(BattleCardCollection.Guns);
            controller.Menu.ChooseSlot(2);
            controller.SelectTarget(2);
            controller.ConfirmSelection();
            Assert.That(controller.CurrentBattle.Phase, Is.EqualTo(SlicePhase.PlayerInput), "One of two shots is still unassigned.");
            controller.SelectTarget(2);
            controller.ConfirmSelection();
            Assert.That(controller.CurrentBattle.Phase, Is.EqualTo(SlicePhase.ShowingResult));
            Assert.That(controller.CurrentBattle.Energy(1), Is.Zero);
            Assert.That(controller.CurrentBattle.Health(2), Is.Zero);
        }

        [UnityTest]
        public IEnumerator MysteryCardEntersSecondaryChoiceAndResolvesChosenElement()
        {
            yield return SceneManager.LoadSceneAsync("BattlePrototype");
            yield return null;
            var controller = Object.FindFirstObjectByType<BattlePrototypeController>();
            for (int round = 1; round < 10; round++)
            {
                controller.CurrentBattle.Confirm(1, "Energy", 0);
                controller.CurrentBattle.Confirm(2, "Energy", 0);
                controller.CurrentBattle.Advance();
            }
            controller.Menu.OpenCategory(BattleCardCategory.Element);
            controller.Menu.OpenCollection(BattleCardCollection.AdvancedElement);
            controller.Menu.ChooseSlot(5);
            controller.SelectTarget(2);
            controller.ConfirmSelection();
            Assert.That(controller.CurrentBattle.Phase, Is.EqualTo(SlicePhase.SecondaryChoice));
            Assert.That(controller.IsRevealingActions, Is.True);
            Assert.That(controller.CurrentBattle.RevealedPrimarySkills[1], Is.EqualTo(SkillId.Mystery));
            Assert.That(controller.CurrentBattle.RevealedPrimarySkills[2], Is.EqualTo(SkillId.Energy));
            yield return new WaitUntil(() => !controller.IsRevealingActions);
            Assert.That(controller.Menu.Category, Is.EqualTo(BattleCardCategory.Element));
            Assert.That(controller.Menu.Cards.Select(card => card.Key), Is.EqualTo(new[] {
                "collection-BasicElement", "collection-AdvancedElement" }));
            controller.Menu.ChooseSlot(1); // 初级元素
            controller.Menu.ChooseSlot(1); // Light
            controller.ConfirmSelection();
            Assert.That(controller.CurrentBattle.Phase, Is.EqualTo(SlicePhase.ShowingResult));
        }

        [UnityTest]
        public IEnumerator NewMoonSlotCanBeUsedThroughTheElementCards()
        {
            yield return SceneManager.LoadSceneAsync("BattlePrototype");
            yield return null;
            var controller = Object.FindFirstObjectByType<BattlePrototypeController>();
            for (int round = 0; round < 4; round++)
            {
                controller.CurrentBattle.Confirm(1, "Energy", 0);
                controller.CurrentBattle.Confirm(2, "Energy", 0);
                controller.CurrentBattle.Advance();
            }
            Assert.That(controller.ConfirmAction("NewMoon", 0), Is.True);
            Assert.That(controller.CurrentBattle.Phase, Is.EqualTo(SlicePhase.ShowingResult));
            controller.AdvanceResult();
            Assert.That(controller.CurrentBattle.Classic.State.GetPlayer(1).NewMoonSlots, Is.EqualTo(1));
            controller.BeginNewMoonChoice();
            Assert.That(controller.Menu.Category, Is.EqualTo(BattleCardCategory.Element));
            Assert.That(controller.Menu.Cards.Select(card => card.Key), Is.EqualTo(new[] {
                "collection-BasicElement", "collection-AdvancedElement" }));
            controller.Menu.ChooseSlot(1); // 初级元素
            controller.Menu.ChooseSlot(1); // Light
            controller.ConfirmSelection();
            Assert.That(controller.CurrentBattle.Phase, Is.EqualTo(SlicePhase.ShowingResult));
            Assert.That(controller.CurrentBattle.Classic.State.GetPlayer(1).NewMoonSlots, Is.Zero);
        }

        [UnityTest]
        public IEnumerator WorldSpaceRayClickAndBackNavigateWithoutChangingCamera()
        {
            yield return SceneManager.LoadSceneAsync("BattlePrototype");
            yield return new WaitForSeconds(.5f);
            var controller = Object.FindFirstObjectByType<BattlePrototypeController>();
            Vector3 originalPosition = controller.Menu.Cards[0].transform.position;
            Camera.main.transform.Rotate(0, 30, 0);
            Assert.That(controller.Menu.Cards[0].transform.position, Is.EqualTo(originalPosition));
            var card = controller.Menu.Cards[0];
            var ray = new Ray(card.transform.position - card.transform.forward * 3, card.transform.forward);
            Assert.That(controller.Menu.Point(ray), Is.True);
            Assert.That(controller.Menu.Click(), Is.True);
            Assert.That(controller.Menu.Category, Is.EqualTo(BattleCardCategory.Foundation));
            Assert.That(controller.Menu.Cards.Count, Is.EqualTo(3));
            controller.Menu.Back();
            Assert.That(controller.Menu.Cards.Count, Is.EqualTo(2));
            controller.Menu.InputEnabled = false;
            controller.Menu.ChooseSlot(1);
            Assert.That(controller.Menu.Level, Is.EqualTo(BattleMenuLevel.Categories));
        }

        [UnityTest]
        public IEnumerator TabToggleRestoresTheCurrentlySelectedSkill()
        {
            yield return SceneManager.LoadSceneAsync("BattlePrototype");
            yield return null;
            var controller = Object.FindFirstObjectByType<BattlePrototypeController>();
            controller.Menu.OpenCategory(BattleCardCategory.Foundation);
            controller.Menu.ChooseSlot(1);
            string selectedSkill = controller.Menu.Selection.id;

            controller.Menu.Toggle();
            Assert.That(controller.Menu.Level, Is.EqualTo(BattleMenuLevel.Hidden));
            controller.Menu.Toggle();

            Assert.That(controller.Menu.Level, Is.EqualTo(BattleMenuLevel.Selected));
            Assert.That(controller.Menu.Selection, Is.Not.Null);
            Assert.That(controller.Menu.Selection.id, Is.EqualTo(selectedSkill));
            Assert.That(controller.Menu.Cards.Single().Key, Is.EqualTo(selectedSkill));
        }

        [UnityTest]
        public IEnumerator LockedTargetFreezesLookUntilCancelledAndThenFollowsAgain()
        {
            yield return SceneManager.LoadSceneAsync("BattlePrototype");
            yield return null;
            var controller = Object.FindFirstObjectByType<BattlePrototypeController>();
            controller.CurrentBattle.Classic.DebugAdjustEnergy(1, 1);
            controller.Menu.OpenCategory(BattleCardCategory.Physical);
            controller.Menu.ChooseSlot(1); // 枪械
            controller.Menu.ChooseSlot(1); // SingleGun
            controller.View.ApplyLookInput(new Vector2(120f, 0f));
            float beforeLock = controller.View.Angles.x;

            controller.SelectTarget(2);
            Assert.That(controller.View.TargetLocked, Is.True);
            controller.View.ApplyLookInput(new Vector2(120f, 0f));
            Assert.That(controller.View.Angles.x, Is.EqualTo(beforeLock).Within(.001f));

            typeof(BattlePrototypeController).GetMethod("BackMenu", BindingFlags.NonPublic | BindingFlags.Instance)
                .Invoke(controller, null);
            Assert.That(controller.View.TargetLocked, Is.False);
            Assert.That(controller.Menu.Level, Is.EqualTo(BattleMenuLevel.Selected));
            Assert.That(controller.Menu.Selection.id, Is.EqualTo("SingleGun"));
            Assert.That(controller.SelectedTarget, Is.EqualTo(-1));
            controller.View.ApplyLookInput(new Vector2(120f, 0f));
            Assert.That(controller.View.Angles.x, Is.Not.EqualTo(beforeLock).Within(.001f));
        }

        [UnityTest]
        public IEnumerator LockedCharacterRequiresRightClickAimAndCardNoLongerConfirms()
        {
            yield return SceneManager.LoadSceneAsync("BattlePrototype");
            yield return null;
            var controller = Object.FindFirstObjectByType<BattlePrototypeController>();
            for (int round = 0; round < 2; round++)
            {
                controller.CurrentBattle.Confirm(1, "Energy", 0);
                controller.CurrentBattle.Confirm(2, "Energy", 0);
                controller.CurrentBattle.Advance();
            }
            controller.Menu.OpenCategory(BattleCardCategory.Physical);
            controller.Menu.ChooseSlot(1); // 枪械
            controller.Menu.ChooseSlot(1); // SingleGun
            controller.SelectTarget(2);

            controller.Menu.Cards.Single().Activate();
            Assert.That(controller.CurrentBattle.Phase, Is.EqualTo(SlicePhase.PlayerInput),
                "Clicking the detail card must not confirm a locked character.");
            Assert.That(controller.ConfirmLockedTarget(-1), Is.False,
                "Right-click confirmation must still be aimed at the locked character.");
            Assert.That(controller.CurrentBattle.Phase, Is.EqualTo(SlicePhase.PlayerInput));

            Assert.That(controller.ConfirmLockedTarget(2), Is.True);
            Assert.That(controller.CurrentBattle.Phase, Is.EqualTo(SlicePhase.ShowingResult));
            Assert.That(controller.View.TargetLocked, Is.True,
                "Confirming must keep the view fixed while the action is playing.");
            yield return new WaitUntil(() => !controller.IsPresenting);
            Assert.That(controller.View.TargetLocked, Is.False,
                "Action completion must restore mouse look for the next selection.");
        }

        [UnityTest]
        public IEnumerator ThreeParticipantsFaceCenterAndTargetingRejectsSelfForSingleGun()
        {
            yield return SceneManager.LoadSceneAsync("BattlePrototype");
            yield return new WaitForSeconds(.5f);
            var controller = Object.FindFirstObjectByType<BattlePrototypeController>();
            controller.CycleParticipants();
            controller.CurrentBattle.Classic.DebugAdjustEnergy(1, 1);
            Assert.That(controller.View.ParticipantCount, Is.EqualTo(3));
            foreach (var actor in controller.View.Actors)
                Assert.That(Vector3.Dot(actor.forward, -actor.position.normalized), Is.GreaterThan(.99f));
            controller.Menu.OpenCategory(BattleCardCategory.Physical);
            controller.Menu.ChooseSlot(1); // 枪械
            controller.Menu.ChooseSlot(1);
            controller.SelectTarget(1);
            Assert.That(controller.SelectedTarget, Is.EqualTo(-1));
            Transform third = controller.View.Actors[2];
            var ray = new Ray(third.position + Vector3.up * 1.15f - third.forward * 3, third.forward);
            Assert.That(controller.View.TargetUnderRay(ray), Is.EqualTo(3));
            controller.SelectTarget(3);
            Assert.That(controller.SelectedTarget, Is.EqualTo(3));
            controller.ConfirmSelection();
            Assert.That(controller.CurrentBattle.Phase, Is.EqualTo(SlicePhase.ShowingResult));
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            yield return SceneManager.LoadSceneAsync("Bootstrap");
            WorldBattleSession.StartNewGame();
        }

        [UnityTest]
        public IEnumerator BattleShortcutsResolveToRealKeyboardControls()
        {
            yield return SceneManager.LoadSceneAsync("BattlePrototype");
            yield return null;
            var keyboard = InputSystem.AddDevice<Keyboard>();
            var mouse = InputSystem.AddDevice<Mouse>();
            try
            {
                var view = Object.FindFirstObjectByType<BattleOrbitView>();
                var map = (InputActionMap)typeof(BattleOrbitView).GetField("inputs", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(view);
                foreach (var action in map.actions)
                    Assert.That(action.controls.Count, Is.GreaterThan(0), $"Unresolved binding for {action.name}: {action.bindings[0].path}");
                Assert.That(map.FindAction("Back").bindings.Single().effectivePath, Is.EqualTo("<Keyboard>/q"));
                Assert.That(map.FindAction("Confirm target").bindings.Single().effectivePath, Is.EqualTo("<Mouse>/rightButton"));
            }
            finally { InputSystem.RemoveDevice(keyboard); InputSystem.RemoveDevice(mouse); }
        }
    }
}
