using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using YuanQi.Battle.Skills;
using YuanQi3D.Battle;
using YuanQi3D.World;

namespace YuanQi3D.Tests
{
    public sealed class SliceFlowTests
    {
        [SetUp]
        public void StartWithFreshGame() => WorldBattleSession.StartNewGame();

        [UnityTest]
        public IEnumerator ResolutionRemainsLockedUntilDeathAudioFinishes()
        {
            yield return SceneManager.LoadSceneAsync("BattlePrototype");
            yield return null;
            var controller = Object.FindFirstObjectByType<BattlePrototypeController>();
            controller.ConfirmPlayerAction(SliceSkill.Energy, 0);
            yield return WaitForPresentation(controller);
            controller.AdvanceResult();
            controller.ConfirmPlayerAction(SliceSkill.SingleGun, 2);
            yield return new WaitForSeconds(1.2f);
            Assert.That(controller.IsPresenting, Is.True, "The inherited death cue is still playing; advancement must not cut it off.");
            yield return WaitForPresentation(controller);
        }

        [UnityTest]
        public IEnumerator AdvancingDuringPlaybackKeepsTheCurrentResult()
        {
            yield return SceneManager.LoadSceneAsync("BattlePrototype");
            yield return null;
            var controller = Object.FindFirstObjectByType<BattlePrototypeController>();
            Assert.That(controller.ConfirmPlayerAction(SliceSkill.Energy, 0), Is.True);
            controller.AdvanceResult();
            Assert.That(controller.CurrentBattle.Phase, Is.EqualTo(SlicePhase.ShowingResult));
            Assert.That(controller.CurrentBattle.Round, Is.EqualTo(1));
            Assert.That(controller.ConfirmPlayerAction(SliceSkill.Energy, 0), Is.False);
            yield return WaitForPresentation(controller);
            controller.AdvanceResult();
            Assert.That(controller.CurrentBattle.Phase, Is.EqualTo(SlicePhase.PlayerInput));
            Assert.That(controller.CurrentBattle.Round, Is.EqualTo(2));
        }

        [UnityTest]
        public IEnumerator StartingNewGameDoesNotInheritCompletedEvents()
        {
            const string id = "previous-game-event";
            Assert.That(WorldBattleSession.Shared.Begin(id, "WorldPrototype", Vector3.zero), Is.True);
            WorldBattleSession.Shared.Complete(id, BattleReturnResult.Victory);
            WorldBattleSession.Shared.TryTakeReturn(out _);
            var entry = new GameObject("New game entry").AddComponent<YuanQi3D.Bootstrap.BootstrapController>();
            entry.EnterWorld();
            yield return WaitForScene("WorldPrototype");
            Assert.That(WorldBattleSession.Shared.IsCompleted(id), Is.False);
        }

        [UnityTest]
        public IEnumerator EnteringGameShowsTheThreeDoorRoomWithoutClickTargets()
        {
            yield return SceneManager.LoadSceneAsync("Bootstrap");
            yield return null;
            Object.FindFirstObjectByType<YuanQi3D.Bootstrap.BootstrapController>().EnterGame();
            yield return WaitForScene("MainRoom");

            var character = GameObject.Find("MainRoomCharacter");
            Assert.That(character, Is.Not.Null);
            Assert.That(character.GetComponentsInChildren<SkinnedMeshRenderer>(true), Is.Not.Empty);
            foreach (string mode in new[] { "AI", "Online", "Adventure" })
            {
                var door = GameObject.Find($"MainRoomDoor_{mode}");
                Assert.That(door, Is.Not.Null, mode);
                Assert.That(door.transform.Find("Mode sign"), Is.Not.Null, mode);
                Assert.That(door.GetComponentsInChildren<Collider>(true).Length, Is.Zero, mode);
            }
            Assert.That(Object.FindFirstObjectByType<YuanQi3D.Bootstrap.MainRoomModeController>(), Is.Not.Null);
            Assert.That(Object.FindFirstObjectByType<WorldEventTrigger>(), Is.Null);
        }

        [UnityTest]
        public IEnumerator AiDoorStartsDuelAndComputerLocksItsOwnAction()
        {
            yield return SceneManager.LoadSceneAsync("MainRoom");
            yield return null;
            Object.FindFirstObjectByType<YuanQi3D.Bootstrap.MainRoomModeController>().EnterDuel();
            yield return WaitForScene("BattlePrototype");
            var controller = Object.FindFirstObjectByType<BattlePrototypeController>();
            Assert.That(DuelModeSession.Active, Is.True);
            Assert.That(controller.CurrentBattle.ParticipantCount, Is.EqualTo(2));
            Assert.That(controller.CurrentBattle.Classic.State.Actions.Count, Is.Zero);
            Assert.That(controller.ConfirmPlayerAction(SliceSkill.Energy, 0), Is.True);
            Assert.That(controller.CurrentBattle.Classic.State.Actions.ContainsKey(2), Is.True);
            controller.ReturnToWorld();
            yield return WaitForScene("MainRoom");
            Assert.That(DuelModeSession.Active, Is.False);
        }

        [UnityTest]
        public IEnumerator DuelMysteryRevealsBothPrimaryActionsBeforeElementChoice()
        {
            DuelModeSession.BeginNew();
            yield return SceneManager.LoadSceneAsync("BattlePrototype");
            yield return null;
            var controller = Object.FindFirstObjectByType<BattlePrototypeController>();
            for (int round = 1; round < 10; round++)
            {
                controller.CurrentBattle.Confirm(1, "Energy", 0);
                controller.CurrentBattle.Confirm(2, "Energy", 0);
                controller.CurrentBattle.Advance();
            }
            Assert.That(controller.ConfirmAction("Mystery", 2), Is.True);
            Assert.That(controller.IsRevealingActions, Is.True);
            Assert.That(controller.CurrentBattle.RevealedPrimarySkills[1], Is.EqualTo(SkillId.Mystery));
            Assert.That(controller.CurrentBattle.RevealedPrimarySkills.ContainsKey(2), Is.True);
            yield return null;
            string roster = GameObject.Find("Battle roster").GetComponentInChildren<UnityEngine.UI.Text>().text;
            Assert.That(roster, Does.Contain(controller.CurrentBattle.GetSkill(
                controller.CurrentBattle.RevealedPrimarySkills[2].ToString()).DisplayName));
            yield return new WaitUntil(() => !controller.IsRevealingActions);
            Assert.That(controller.CurrentBattle.Phase, Is.EqualTo(SlicePhase.SecondaryChoice));
            controller.Menu.ChooseSlot(1); // 初级元素
            controller.Menu.ChooseSlot(1);
            controller.ConfirmSelection();
            Assert.That(controller.CurrentBattle.Phase, Is.EqualTo(SlicePhase.ShowingResult));
        }

        [UnityTearDown]
        public IEnumerator CleanActiveSessionAfterEachTest()
        {
            DuelModeSession.End();
            yield return SceneManager.LoadSceneAsync("Bootstrap");
            WorldBattleSession.StartNewGame();
        }

        [UnityTest]
        public IEnumerator WorldPlayerUsesImportedAnimatedModel()
        {
            yield return SceneManager.LoadSceneAsync("WorldPrototype");
            GameObject player = GameObject.Find("WorldPlayer");

            Assert.That(player, Is.Not.Null);
            Assert.That(player.GetComponentsInChildren<SkinnedMeshRenderer>(true), Is.Not.Empty);
            Assert.That(player.GetComponentInChildren<Animator>(true), Is.Not.Null);
            Assert.That(FindChild(player.transform, "Z03_Head_Facial_Loops"), Is.Not.Null);
            Assert.That(FindChild(player.transform, "Body"), Is.Null);
        }

        [UnityTest]
        public IEnumerator EscapeReleasesWorldMouseUntilThePlayerClicksAgain()
        {
            yield return SceneManager.LoadSceneAsync("WorldPrototype");
            yield return null;
            var player = Object.FindFirstObjectByType<WorldPrototypeController>();
            Assert.That(player.MouseControlActive, Is.True);
            player.ReleaseMouseControl();
            Assert.That(player.MouseControlActive, Is.False);
            Assert.That(Cursor.lockState, Is.EqualTo(CursorLockMode.None));
            player.SendMessage("OnApplicationFocus", true);
            Assert.That(player.MouseControlActive, Is.False,
                "Returning focus must not undo an intentional Esc release.");
            player.CaptureMouseControl();
            Assert.That(player.MouseControlActive, Is.True);
        }

        [UnityTest]
        public IEnumerator WorldWalkStillMovesTheLegAfterMultipleCycles()
        {
            yield return SceneManager.LoadSceneAsync("WorldPrototype");
            var player = Object.FindFirstObjectByType<WorldPrototypeController>();
            player.enabled = false;
            var animator = player.GetComponentInChildren<Animator>();
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            Transform leg = FindChild(animator.transform, "Leg.L");
            Assert.That(leg, Is.Not.Null);

            animator.SetFloat("MoveSpeed", 1f);
            animator.Play("Walk", 0, 0f);
            animator.Update(0f);
            AnimatorStateInfo walk = animator.GetCurrentAnimatorStateInfo(0);
            Assert.That(walk.IsName("Walk"), Is.True);
            animator.Update(walk.length / walk.speed * 2.25f);
            Quaternion first = leg.localRotation;
            animator.Update(walk.length / walk.speed * .25f);
            Assert.That(Quaternion.Angle(first, leg.localRotation), Is.GreaterThan(2f),
                "The character must keep stepping after the first Walk clip ends.");
        }

        [UnityTest]
        public IEnumerator BattleCombatantsUseImportedAnimatedModels()
        {
            yield return SceneManager.LoadSceneAsync("BattlePrototype");

            foreach (string name in new[] { "PlayerCombatant", "EnemyCombatant" })
            {
                GameObject combatant = GameObject.Find(name);
                Assert.That(combatant, Is.Not.Null);
                Assert.That(combatant.GetComponentsInChildren<SkinnedMeshRenderer>(true), Is.Not.Empty, name);
                Assert.That(combatant.GetComponentInChildren<Animator>(true), Is.Not.Null, name);
                Assert.That(FindChild(combatant.transform, "Z03_Head_Facial_Loops"), Is.Not.Null, name);
            }
        }

        [UnityTest]
        public IEnumerator PistolKeepsItsGripAndRotationRelativeToTheAnimatedHand()
        {
            yield return SceneManager.LoadSceneAsync("BattlePrototype");
            yield return null;
            foreach (string name in new[] { "PlayerCombatant", "EnemyCombatant" })
            {
                var actor = GameObject.Find(name);
                actor.GetComponent<CombatantPresentation>().DrawGun();
                var animator = actor.GetComponentInChildren<Animator>();
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                Transform hand = FindChild(actor.transform, "Hand.R") ?? FindChild(actor.transform, "Arm.R");
                Transform gun = FindChild(actor.transform, "SingleGunWeapon");
                Transform grip = FindChild(gun, "GripAnchor");
                Quaternion relativeRotation = Quaternion.Inverse(hand.rotation) * gun.rotation;
                Vector3 relativeGrip = hand.InverseTransformPoint(grip.position);
                Quaternion initialHand = hand.rotation;
                float largestSwing = 0f;
                foreach (string state in new[] { "Idle", "Run", "Charge", "Fire", "Hit" })
                {
                    foreach (float phase in new[] { 0f, .25f, .5f, .75f })
                    {
                        animator.Play(state, 0, phase);
                        animator.Update(0f);
                        animator.enabled = false;
                        yield return null; // Include presentation LateUpdate, where the old override ran.
                        largestSwing = Mathf.Max(largestSwing, Quaternion.Angle(initialHand, hand.rotation));
                        Assert.That(Quaternion.Angle(relativeRotation, Quaternion.Inverse(hand.rotation) * gun.rotation),
                            Is.LessThan(.1f), $"{name}/{state}/{phase}: gun must rotate with the hand.");
                        Assert.That(Vector3.Distance(relativeGrip, hand.InverseTransformPoint(grip.position)),
                            Is.LessThan(.001f), $"{name}/{state}/{phase}: grip must not slide in the hand.");
                        animator.enabled = true;
                    }
                }
                Assert.That(largestSwing, Is.GreaterThan(5f), "The test must exercise a moving arm.");
            }
        }

        [UnityTest]
        public IEnumerator UnarmedLocomotionArmsStayBelowTheirShouldersWithoutExtremeSplay()
        {
            yield return SceneManager.LoadSceneAsync("WorldPrototype");
            yield return null;
            var actor = GameObject.Find("WorldPlayer");
            var animator = actor.GetComponentInChildren<Animator>();
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            Transform chest = FindChild(actor.transform, "Chest");
            foreach (string state in new[] { "Idle", "Walk", "Run" })
            foreach (float phase in new[] { 0f, .25f, .5f, .75f })
            {
                animator.SetFloat("WeaponEquipped", 0f);
                animator.Play(state, 0, phase);
                animator.Update(0f);
                foreach (string side in new[] { "L", "R" })
                {
                    Vector3 shoulder = chest.InverseTransformPoint(FindChild(actor.transform, "Arm."+side).position);
                    Vector3 elbow = chest.InverseTransformPoint(FindChild(actor.transform, "Forearm."+side).position);
                    Vector3 wrist = chest.InverseTransformPoint(FindChild(actor.transform, "Hand."+side).position);
                    // Downloaded Sprint_Loop raises the forward wrist to within
                    // 4.4 cm of the shoulder; preserve that pose, not the old
                    // procedural 5 cm margin. It must still remain below it.
                    float minimumDrop = state == "Run" ? 0f : .2f;
                    Assert.That(shoulder.y - wrist.y, Is.GreaterThan(minimumDrop), $"{state}/{side}: hand rises above the shoulder.");
                    Assert.That(Mathf.Abs(elbow.x-shoulder.x), Is.LessThan(.18f), $"{state}/{side}: upper arm splays outward.");
                    Assert.That(Mathf.Abs(wrist.x-shoulder.x), Is.LessThan(.25f), $"{state}/{side}: forearm splays outward.");
                }
            }
        }

        [UnityTest]
        public IEnumerator RunningSourcePistolGripKeepsWeaponUpright()
        {
            yield return SceneManager.LoadSceneAsync("BattlePrototype");
            yield return null;
            var actor = GameObject.Find("PlayerCombatant");
            actor.GetComponent<CombatantPresentation>().DrawGun();
            var animator = actor.GetComponentInChildren<Animator>();
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            animator.SetFloat("MoveSpeed", 3f);
            animator.SetBool("Running", true);
            Transform gun = FindChild(actor.transform, "SingleGunWeapon");
            foreach (float phase in new[] { 0f, .25f, .5f, .75f })
            {
                animator.Play("Run", 0, phase);
                animator.Update(0f);
                foreach (string side in new[] { "L", "R" })
                {
                    Vector3 hand = FindChild(actor.transform, "Hand." + side).position;
                    Vector3 index = FindChild(actor.transform, "Index.01." + side).position;
                    Vector3 little = FindChild(actor.transform, "Little.01." + side).position;
                    Vector3 thumbEdge = (index - little).normalized;
                    Vector3 palmNormal = Vector3.Cross((index + little) * .5f - hand, thumbEdge).normalized;
                    // Quaternius Pistol_Idle_Loop uses a diagonal supporting
                    // left palm (~0.70 vertical normal), not two vertical palms.
                    float vertical = Mathf.Abs(Vector3.Dot(palmNormal, Vector3.up));
                    if (side == "L")
                        Assert.That(vertical, Is.InRange(.55f, .85f), $"Run/{side}/{phase}: source support palm lost.");
                    else
                        Assert.That(vertical, Is.LessThan(.4f), $"Run/{side}/{phase}: gun hand must stay upright.");
                    Assert.That(thumbEdge.y, Is.GreaterThan(side == "L" ? .6f : .7f),
                        $"Run/{side}/{phase}: thumb side must be above the little finger.");
                }
                Assert.That(Vector3.Dot(gun.right, actor.transform.right), Is.GreaterThan(.7f),
                    $"Run/{phase}: pistol is rolled sideways with the palm correction. right={gun.right}");
                Vector3 barrel = FindChild(gun, "MuzzleAnchor").position - FindChild(gun, "GripAnchor").position;
                Assert.That(Vector3.Dot(barrel.normalized, actor.transform.forward), Is.GreaterThan(.3f),
                    $"Run/{phase}: pistol muzzle must remain forward. barrel={barrel}");
            }
        }

        [UnityTest]
        public IEnumerator WorldArmsHangDownAndBattleUsesWeaponSpecificHands()
        {
            yield return SceneManager.LoadSceneAsync("WorldPrototype");
            yield return null;
            var world = Object.FindFirstObjectByType<WorldPrototypeController>();
            var animator = world.GetComponentInChildren<Animator>();
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            Transform wrist = FindChild(world.transform, "Hand.R");
            Assert.That(wrist, Is.Not.Null, "Character needs an independently animated wrist.");
            Transform shoulder = FindChild(world.transform, "Arm.R");
            foreach (float phase in new[] { 0f, .25f, .5f, .75f, 2.25f })
            {
                animator.Play("Walk", 0, phase);
                animator.Update(0f);
                Assert.That(shoulder.position.y - wrist.position.y, Is.GreaterThan(.30f),
                    "Walking arms must remain beside the body, below the shoulder.");
            }
            // The current world prefab also mounts a pistol. Sample the unarmed
            // branch explicitly before comparing the battle's equipped branch.
            animator.SetFloat("WeaponEquipped", 0f);
            animator.Play("Idle", 0, 0f);
            animator.Update(0f);
            Transform finger = FindChild(world.transform, "Middle.02.R");
            Quaternion relaxedFinger = finger.localRotation;
            yield return SceneManager.LoadSceneAsync("BattlePrototype");
            yield return null;
            var actor = GameObject.Find("PlayerCombatant");
            animator = actor.GetComponentInChildren<Animator>();
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            animator.Play("Idle", 0, 0f);
            animator.Update(0f);
            Assert.That(animator.GetFloat("WeaponEquipped"), Is.EqualTo(0f));
            actor.GetComponent<CombatantPresentation>().DrawGun();
            animator.Update(0f);
            Assert.That(animator.GetFloat("WeaponEquipped"), Is.EqualTo(1f));
            finger = FindChild(actor.transform, "Middle.02.R");
            Assert.That(Quaternion.Angle(relaxedFinger, finger.localRotation), Is.GreaterThan(30f),
                $"Mounted weapon must select a closed grip instead of the open walking hand: relaxed={relaxedFinger.eulerAngles}, armed={finger.localEulerAngles}.");
        }

        [UnityTest]
        public IEnumerator MountedPistolFitsAHandgunScale()
        {
            yield return SceneManager.LoadSceneAsync("BattlePrototype");
            yield return null;
            foreach (string name in new[] { "PlayerCombatant", "EnemyCombatant" })
            {
                Transform gun = FindChild(GameObject.Find(name).transform, "SingleGunWeapon");
                var bounds = new Bounds(Vector3.zero, Vector3.zero);
                foreach (var filter in gun.GetComponentsInChildren<MeshFilter>())
                {
                    Bounds meshBounds = filter.sharedMesh.bounds;
                    for (int corner = 0; corner < 8; corner++)
                    {
                        Vector3 vertex = meshBounds.center + Vector3.Scale(meshBounds.extents,
                            new Vector3((corner & 1) == 0 ? -1 : 1, (corner & 2) == 0 ? -1 : 1,
                                (corner & 4) == 0 ? -1 : 1));
                        bounds.Encapsulate(Quaternion.Inverse(gun.rotation) *
                            (filter.transform.TransformPoint(vertex) - gun.position));
                    }
                }
                Assert.That(Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z), Is.InRange(.20f, .30f),
                    $"{name}: a pistol should be roughly palm-to-forearm length, not half a metre. Bounds={bounds.size}");
            }
        }

        [UnityTest]
        public IEnumerator PlayerPistolGripSitsInsideThePalm()
        {
            yield return SceneManager.LoadSceneAsync("BattlePrototype");
            yield return null;
            var actor = GameObject.Find("PlayerCombatant");
            actor.GetComponent<CombatantPresentation>().DrawGun();
            Transform grip = FindChild(actor.transform, "GripAnchor");
            var glove = FindChild(actor.transform, "Z02_Glove_R").GetComponent<SkinnedMeshRenderer>();
            var mesh = new Mesh();
            glove.BakeMesh(mesh);
            Vector3 palm = glove.transform.TransformPoint(mesh.bounds.center);
            Object.Destroy(mesh);
            Assert.That(Vector3.Distance(grip.position, palm), Is.LessThan(.025f),
                $"Grip must sit in the palm: grip={grip.position}, palm={palm}.");
        }

        [UnityTest]
        public IEnumerator EachCombatantMountsAnIndependentSharedGunAndUsesItsMuzzle()
        {
            yield return SceneManager.LoadSceneAsync("BattlePrototype");
            yield return null;

            Mesh sharedMesh = null;
            Transform previousGun = null;
            foreach (string name in new[] { "PlayerCombatant", "EnemyCombatant" })
            {
                GameObject combatant = GameObject.Find(name);
                Transform socket = FindChild(combatant.transform, "WeaponSocket");
                Assert.That(socket, Is.Not.Null, name);
                Transform gun = FindChild(combatant.transform, "SingleGunWeapon");
                Assert.That(gun, Is.Not.Null, name);
                Assert.That(gun, Is.Not.SameAs(previousGun));
                Assert.That(gun.parent.name, Is.EqualTo("RightBootQuickDrawHolster"));
                combatant.GetComponent<CombatantPresentation>().DrawGun();
                Assert.That(gun.parent, Is.EqualTo(socket));
                Transform muzzle = FindChild(gun, "MuzzleAnchor");
                Assert.That(muzzle, Is.Not.Null, name);
                Assert.That(muzzle.position.y, Is.GreaterThan(0.5f),
                    $"The lowered pistol must remain above the knees; socket={socket.position}, muzzle={muzzle.position}.");
                Transform grip = FindChild(gun, "GripAnchor");
                Assert.That(grip, Is.Not.Null, name);
                Assert.That(Vector3.Distance(combatant.GetComponent<CombatantPresentation>().MuzzleWorldPosition,
                    muzzle.position), Is.LessThan(0.001f), name);
                GameObject target = GameObject.Find(name == "PlayerCombatant" ? "EnemyCombatant" : "PlayerCombatant");
                Vector3 barrel = muzzle.position - grip.position;
                Vector3 towardTarget = target.transform.position - combatant.transform.position;
                barrel.y = towardTarget.y = 0f;
                Assert.That(Vector3.Dot(barrel.normalized, towardTarget.normalized), Is.GreaterThan(0.7f),
                    $"{name} gun points away from its opponent; barrel={barrel.normalized}, barrelLocal={gun.InverseTransformDirection(muzzle.position - grip.position)}, target={towardTarget.normalized}, actorForward={combatant.transform.forward}, socketForward={socket.forward}, gunForward={gun.forward}");
                Mesh mesh = gun.GetComponentInChildren<MeshFilter>().sharedMesh;
                if (sharedMesh != null) Assert.That(mesh, Is.SameAs(sharedMesh));
                sharedMesh = mesh;
                previousGun = gun;
            }
        }

        [UnityTest]
        public IEnumerator BattleCombatantsFaceOneAnother()
        {
            yield return SceneManager.LoadSceneAsync("BattlePrototype");
            yield return null;
            GameObject player = GameObject.Find("PlayerCombatant");
            GameObject enemy = GameObject.Find("EnemyCombatant");
            foreach (var pair in new[] { (actor: player, target: enemy), (actor: enemy, target: player) })
            {
                Renderer head = System.Array.Find(pair.actor.GetComponentsInChildren<Renderer>(true), r =>
                    r.name == "Z03_Head_Facial_Loops");
                Renderer visor = System.Array.Find(pair.actor.GetComponentsInChildren<Renderer>(true), r =>
                    r.name == "Z03_Nose");
                Assert.That(head, Is.Not.Null);
                Assert.That(visor, Is.Not.Null);
                Vector3 face = visor.bounds.center - head.bounds.center;
                face.y = 0f;
                Vector3 targetDirection = pair.target.transform.position - pair.actor.transform.position;
                targetDirection.y = 0f;
                Assert.That(Vector3.Dot(face.normalized, targetDirection.normalized), Is.GreaterThan(0.8f),
                    $"{pair.actor.name}: head={head.bounds.center}, facePoint={visor.bounds.center}, face={face}, target={targetDirection}, actorForward={pair.actor.transform.forward}, visualForward={pair.actor.GetComponentInChildren<Animator>().transform.forward}, headForward={head.transform.forward}");
            }
        }

        [UnityTest]
        public IEnumerator WorldEventVolumeIsNotAnOpaqueReturnObstacle()
        {
            yield return SceneManager.LoadSceneAsync("WorldPrototype");
            GameObject volume = GameObject.Find("SingleGunWorldEvent");
            Assert.That(volume, Is.Not.Null);
            Assert.That(volume.GetComponent<Collider>().isTrigger, Is.True);
            Assert.That(volume.GetComponent<MeshRenderer>().enabled, Is.False);
            Transform marker = GameObject.Find("Event marker").transform;
            Assert.That(Vector3.Distance(marker.position, volume.transform.position), Is.GreaterThan(1f));
        }

        [UnityTest]
        public IEnumerator BootPistolAndWaistKnivesCrossDrawForTheirActions()
        {
            yield return SceneManager.LoadSceneAsync("BattlePrototype");
            yield return null;
            var actor = GameObject.Find("PlayerCombatant");
            var presentation = actor.GetComponent<CombatantPresentation>();
            Transform gun = FindChild(actor.transform, "SingleGunWeapon");
            Transform leftBlade = FindChild(actor.transform, "LeftBlade");
            Transform rightBlade = FindChild(actor.transform, "RightBlade");
            Transform originalKnife = FindChild(actor.transform, "Z02_Knife_Scabbard");
            Transform secondKnife = FindChild(actor.transform, "Z02_Second_Knife_Scabbard");
            Assert.That(gun, Is.Not.Null);
            Assert.That(leftBlade, Is.Not.Null);
            Assert.That(rightBlade, Is.Not.Null);
            Assert.That(originalKnife, Is.Not.Null);
            Assert.That(secondKnife, Is.Not.Null);
            Assert.That(BakedCenterX(originalKnife, actor.transform), Is.LessThan(0f));
            Assert.That(BakedCenterX(secondKnife, actor.transform), Is.GreaterThan(0f));
            Assert.That(leftBlade.gameObject.activeSelf, Is.False, "The sculpted waist knife should be visible while stowed.");
            Assert.That(Vector3.Distance(gun.position, FindChild(actor.transform, "Shin.R").position),
                Is.LessThan(Vector3.Distance(gun.position, FindChild(actor.transform, "Shin.L").position)),
                "Use anatomical right after FBX conversion, not the sign of actor-space X.");
            Assert.That(actor.transform.InverseTransformPoint(gun.position).y, Is.LessThan(.45f));
            Assert.That(gun.parent.name, Is.EqualTo("RightBootQuickDrawHolster"));
            Vector3 barrelAtBoot = FindChild(gun, "MuzzleAnchor").position - FindChild(gun, "GripAnchor").position;
            Assert.That(Vector3.Dot(barrelAtBoot.normalized, Vector3.down), Is.GreaterThan(.8f),
                "Boot holster pistol must point down along the ankle.");
            Assert.That(actor.transform.InverseTransformPoint(leftBlade.position).x, Is.LessThan(-.1f));
            Assert.That(actor.transform.InverseTransformPoint(rightBlade.position).x, Is.GreaterThan(.1f));
            presentation.PlayFire(actor.transform.position + actor.transform.forward * 5f);
            Assert.That(gun.parent.name, Is.EqualTo("WeaponSocket"));
            presentation.PlayDoubleBlade();
            Assert.That(gun.parent.name, Is.EqualTo("RightBootQuickDrawHolster"));
            Assert.That(leftBlade.parent.name, Is.EqualTo("Hand.R"));
            Assert.That(rightBlade.parent.name, Is.EqualTo("Hand.L"));
            Assert.That(leftBlade.gameObject.activeSelf, Is.True);
            Assert.That(FindChild(actor.transform, "Z02_Knife_Grip").GetComponent<Renderer>().enabled, Is.False);
        }

        [UnityTest]
        public IEnumerator BootQuickDrawHolsterFollowsTheRightShinWhileRunning()
        {
            yield return SceneManager.LoadSceneAsync("WorldPrototype");
            yield return null;
            var actor = GameObject.Find("WorldPlayer");
            var animator = actor.GetComponentInChildren<Animator>();
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            Transform shin = FindChild(actor.transform, "Shin.R");
            Transform holster = FindChild(actor.transform, "RightBootQuickDrawHolster");
            Assert.That(shin, Is.Not.Null);
            Assert.That(holster, Is.Not.Null);
            Transform ankle = FindChild(actor.transform, "Foot.R");
            Transform otherShin = FindChild(actor.transform, "Shin.L");
            Vector3 attachment = Vector3.Lerp(shin.position, ankle.position, .5f);
            Assert.That(Vector3.Distance(holster.position, attachment), Is.LessThan(.14f),
                "The sleeve must sit beside the actual right boot, not a fixed actor-space point.");
            Assert.That(Vector3.Distance(holster.position, shin.position),
                Is.LessThan(Vector3.Distance(holster.position, otherShin.position)));
            Assert.That(Vector3.Dot(holster.right, (shin.position-otherShin.position).normalized),
                Is.GreaterThan(.9f), "Straps must extend inward from the sleeve toward the boot.");
            animator.Play("Run", 0, 0f);
            animator.Update(0f);
            Vector3 local = shin.InverseTransformPoint(holster.position);
            Vector3 initial = holster.position;
            animator.Play("Run", 0, .5f);
            animator.Update(0f);
            Assert.That(Vector3.Distance(holster.position, initial), Is.GreaterThan(.05f),
                "The test must exercise actual lower-leg motion.");
            Assert.That(Vector3.Distance(shin.InverseTransformPoint(holster.position), local), Is.LessThan(.001f),
                "A shoe holster must travel with the right lower leg.");
            var equipment = actor.GetComponent<CombatantPresentation>();
            equipment.StowWeapons();
            Transform gun = FindChild(holster, "SingleGunWeapon");
            Vector3 barrel = FindChild(gun, "MuzzleAnchor").position-FindChild(gun, "GripAnchor").position;
            Assert.That(Vector3.Dot(barrel.normalized, -holster.up), Is.GreaterThan(.99f),
                "Re-stowing on a bent leg must align with the sleeve, not world gravity.");
        }

        [UnityTest]
        public IEnumerator GunDrawPalmContactsHolsterAndTransfersBeforeFiring()
        {
            yield return SceneManager.LoadSceneAsync("BattlePrototype");
            yield return null;
            var actor = GameObject.Find("PlayerCombatant");
            var animator = actor.GetComponentInChildren<Animator>();
            var equipment = actor.GetComponent<CombatantPresentation>();
            Transform socket = FindChild(actor.transform, "WeaponSocket");
            Transform holster = FindChild(actor.transform, "RightBootQuickDrawHolster");
            Transform gun = FindChild(actor.transform, "SingleGunWeapon");
            animator.Play("GunDraw", 0, 8f / 23f);
            animator.Update(0f);
            Transform shin = FindChild(actor.transform, "Shin.R");
            Transform ankle = FindChild(actor.transform, "Foot.R");
            Transform other = FindChild(actor.transform, "Shin.L");
            Vector3 up = (shin.position-ankle.position).normalized;
            Vector3 outward = Vector3.ProjectOnPlane(shin.position-other.position, up).normalized;
            Vector3 dynamicPoint = (shin.position+ankle.position)*.5f + outward*.085f;
            Assert.That(Vector3.Distance(socket.position, holster.position), Is.LessThan(.015f),
                $"The imported palm must meet the actual boot grip at frame 9. socket={socket.position:F4} rigid={holster.position:F4} dynamic={dynamicPoint:F4} dynamicGap={Vector3.Distance(socket.position,dynamicPoint)}");
            equipment.PlayGunDraw();
            Assert.That(gun.parent, Is.EqualTo(holster));
            yield return new WaitForSeconds(.42f);
            Assert.That(gun.parent, Is.EqualTo(socket));
            Assert.That(Vector3.Distance(FindChild(gun, "GripAnchor").position, socket.position), Is.LessThan(.005f));
            Assert.That(GameObject.Find("SingleGun muzzle flash"), Is.Null);
            yield return new WaitForSeconds(.55f);
            equipment.PlayFire(actor.transform.position + actor.transform.forward * 5f + Vector3.up);
            Vector3 barrel = (FindChild(gun, "MuzzleAnchor").position-FindChild(gun, "GripAnchor").position).normalized;
            Assert.That(Vector3.Dot(barrel, actor.transform.forward), Is.GreaterThan(.7f),
                $"Draw-to-fire must retain an aimed barrel, not recalibrate in the crouched pose: {barrel}");
            equipment.PlayGunDraw();
            yield return new WaitForSeconds(.12f);
            equipment.CancelEffects();
            yield return new WaitForSeconds(.4f);
            Assert.That(gun.parent, Is.EqualTo(holster), "Cancelled draw must not reattach the weapon later.");
        }

        [UnityTest]
        public IEnumerator WorldAndBattleUseRightShoulderFraming()
        {
            WorldBattleSession.StartNewGame();
            yield return SceneManager.LoadSceneAsync("WorldPrototype");
            yield return null;
            var player = Object.FindFirstObjectByType<WorldPrototypeController>();
            player.ReleaseMouseControl();
            Assert.That(Vector3.Distance(Camera.main.transform.position,
                WorldPrototypeController.CameraTarget(player.transform.position, WorldPrototypeController.InitialCameraAngles)),
                Is.EqualTo(WorldPrototypeController.InitialCameraDistance).Within(.1f));
            AssertShoulderFraming(player.transform);
            WorldBattleSession.Shared.RememberView(new Vector2(90f, 10f), 3f);
            yield return SceneManager.LoadSceneAsync("BattlePrototype");
            yield return null;
            var battle = Object.FindFirstObjectByType<BattlePrototypeController>();
            battle.View.ReleaseMouseControl();
            AssertShoulderFraming(battle.View.Actors[0]);
            battle.View.SetGunAim(true);
            yield return new WaitForSeconds(.7f);
            AssertShoulderFraming(battle.View.Actors[0]);
        }

        private static void AssertShoulderFraming(Transform actor)
        {
            Vector3 torso = Camera.main.WorldToViewportPoint(actor.position + Vector3.up * 1.5f);
            Assert.That(torso.z, Is.GreaterThan(0f));
            Assert.That(torso.x, Is.InRange(.1f, .43f), "The character must stay left of the aiming area.");
            Assert.That(torso.y, Is.InRange(.25f, .75f));
        }

        [UnityTest]
        public IEnumerator ImpactEmitsOnVisibleTorsoSurfaceAndCancelsCleanly()
        {
            yield return SceneManager.LoadSceneAsync("BattlePrototype");
            yield return null;
            var actor = GameObject.Find("PlayerCombatant");
            var equipment = actor.GetComponent<CombatantPresentation>();
            Vector3 centre = actor.transform.position + Vector3.up * 1.15f;
            equipment.PlayImpact(centre, actor.transform.forward);
            var effect = GameObject.Find("SingleGun impact sparks");
            Assert.That(Vector3.Dot(effect.transform.position-centre, actor.transform.forward), Is.GreaterThan(.15f));
            Assert.That(effect.GetComponent<ParticleSystemRenderer>().sharedMaterial.GetTexture("_BaseMap"), Is.Not.Null);
            equipment.CancelEffects();
            yield return null;
            Assert.That(GameObject.Find("SingleGun impact sparks"), Is.Null);
        }

        [UnityTest]
        public IEnumerator DoubleBladeActionDrawsBothWaistKnives()
        {
            yield return SceneManager.LoadSceneAsync("BattlePrototype");
            yield return null;
            var battle = Object.FindFirstObjectByType<BattlePrototypeController>();
            for (int round = 0; round < 5; round++)
            {
                Assert.That(battle.ConfirmPlayerAction(SliceSkill.Energy, 0), Is.True);
                yield return WaitForPresentation(battle);
                battle.AdvanceResult();
            }
            Assert.That(battle.ConfirmAction("DoubleBlade", 2), Is.True);
            var actor = GameObject.Find("PlayerCombatant");
            Assert.That(FindChild(actor.transform, "LeftBlade").parent.name, Is.EqualTo("Hand.R"));
            Assert.That(FindChild(actor.transform, "RightBlade").parent.name, Is.EqualTo("Hand.L"));
            Assert.That(FindChild(actor.transform, "Z02_Knife_Grip").GetComponent<Renderer>().enabled, Is.False);
            yield return WaitForPresentation(battle);
        }

        [UnityTest]
        public IEnumerator DoubleGunCreatesTwoSeparateProjectiles()
        {
            yield return SceneManager.LoadSceneAsync("BattlePrototype");
            yield return null;
            var battle = Object.FindFirstObjectByType<BattlePrototypeController>();
            for (int round = 0; round < 2; round++)
            {
                Assert.That(battle.ConfirmPlayerAction(SliceSkill.Energy, 0), Is.True);
                yield return WaitForPresentation(battle);
                battle.AdvanceResult();
            }
            Assert.That(battle.ConfirmAction("DoubleGun", 2), Is.True);
            var projectiles = new System.Collections.Generic.HashSet<GameObject>();
            float deadline = Time.realtimeSinceStartup + 5f;
            while (battle.IsPresenting && Time.realtimeSinceStartup < deadline)
            {
                var projectile = GameObject.Find("SingleGun projectile");
                if (projectile != null) projectiles.Add(projectile);
                yield return null;
            }
            Assert.That(battle.IsPresenting, Is.False);
            Assert.That(projectiles.Count, Is.EqualTo(2), "DoubleGun must show two distinct shots.");
        }

        [UnityTest]
        public IEnumerator SixGunCreatesSixSeparateProjectiles()
        {
            yield return SceneManager.LoadSceneAsync("BattlePrototype");
            yield return null;
            var battle = Object.FindFirstObjectByType<BattlePrototypeController>();
            for (int round = 0; round < 6; round++)
            {
                Assert.That(battle.ConfirmPlayerAction(SliceSkill.Energy, 0), Is.True);
                yield return WaitForPresentation(battle);
                battle.AdvanceResult();
            }
            Assert.That(battle.ConfirmAction("SixGun", 2), Is.True);
            var projectiles = new System.Collections.Generic.HashSet<GameObject>();
            float deadline = Time.realtimeSinceStartup + 7f;
            while (battle.IsPresenting && Time.realtimeSinceStartup < deadline)
            {
                var projectile = GameObject.Find("SingleGun projectile");
                if (projectile != null) projectiles.Add(projectile);
                yield return null;
            }
            Assert.That(battle.IsPresenting, Is.False);
            Assert.That(projectiles.Count, Is.EqualTo(6), "SixGun must show six distinct shots.");
        }

        [UnityTest]
        public IEnumerator SingleGunResolutionSpawnsMuzzleParticle()
        {
            yield return SceneManager.LoadSceneAsync("BattlePrototype");
            yield return null;
            var battle = Object.FindFirstObjectByType<BattlePrototypeController>();

            Assert.That(battle.ConfirmPlayerAction(SliceSkill.Energy, 0), Is.True);
            yield return WaitForPresentation(battle);
            battle.AdvanceResult();
            Assert.That(battle.ConfirmPlayerAction(SliceSkill.SingleGun, 2), Is.True);
            var firingActor = GameObject.Find("PlayerCombatant");
            Assert.That(FindChild(firingActor.transform, "SingleGunWeapon").parent.name,
                Is.EqualTo("RightBootQuickDrawHolster"), "The hand must reach for the boot before the shot.");
            Assert.That(GameObject.Find("SingleGun projectile"), Is.Null);
            yield return new WaitForSeconds(CombatantPresentation.GunDrawDuration + .10f);
            var initialFlash = GameObject.Find("SingleGun muzzle flash");
            var initialProjectile = GameObject.Find("SingleGun projectile");
            Assert.That(initialFlash, Is.Not.Null);
            Assert.That(initialProjectile, Is.Not.Null);
            Vector3 firingMuzzle = firingActor.GetComponent<CombatantPresentation>().MuzzleWorldPosition;
            Assert.That(Vector3.Distance(initialFlash.transform.position, firingMuzzle), Is.LessThan(.08f),
                "Flash must remain close to the firing pose as the hand animates.");
            Assert.That(initialProjectile.transform.position.y, Is.GreaterThan(.8f),
                "The projectile must leave from the raised gun, not the boot holster.");
            yield return new WaitForSeconds(0.05f);

            GameObject muzzle = GameObject.Find("SingleGun muzzle flash");
            Assert.That(muzzle, Is.Not.Null);
            var actor = GameObject.Find("PlayerCombatant");
            Transform weaponMuzzle = FindChild(FindChild(actor.transform, "SingleGunWeapon"), "MuzzleAnchor");
            Assert.That(muzzle.transform.position.y, Is.GreaterThan(0.8f),
                $"The flash should appear above the floor; flash={muzzle.transform.position}, gun={weaponMuzzle.position}.");
            Assert.That(Vector3.Dot(muzzle.transform.position - actor.transform.position, actor.transform.forward), Is.GreaterThan(-0.2f),
                $"Flash is behind the shooter; flash={muzzle.transform.position}, gun={weaponMuzzle.position}.");
            Assert.That(muzzle.GetComponent<ParticleSystem>(), Is.Not.Null);
            Assert.That(muzzle.GetComponent<Light>(), Is.Not.Null);
            Assert.That(muzzle.GetComponent<ParticleSystemRenderer>().renderMode, Is.EqualTo(ParticleSystemRenderMode.Stretch));
            Assert.That(muzzle.GetComponent<ParticleSystemRenderer>().sharedMaterial.shader.name,
                Is.EqualTo("Universal Render Pipeline/Particles/Unlit"));
        }

        [UnityTest]
        public IEnumerator WorldTriggerStartsBattleWhenCharacterMovesIntoVolume()
        {
            yield return SceneManager.LoadSceneAsync("WorldPrototype");
            var world = Object.FindFirstObjectByType<WorldPrototypeController>();
            var character = world.GetComponent<CharacterController>();
            Assert.That(Object.FindFirstObjectByType<WorldEventTrigger>(), Is.Not.Null);
            character.Move(new Vector3(0f, 0f, 6f));
            float deadline = Time.realtimeSinceStartup + 3f;
            yield return new WaitUntil(() => SceneManager.GetActiveScene().name == "BattlePrototype" || Time.realtimeSinceStartup > deadline);
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("BattlePrototype"));
            WorldBattleSession.Shared.Abort(WorldPrototypeController.EventId);
            WorldBattleSession.Shared.TryTakeReturn(out _);
        }

        [UnityTest]
        public IEnumerator WorldBattleVictoryReturnsToEventPosition()
        {
            yield return SceneManager.LoadSceneAsync("WorldPrototype");
            var world = Object.FindFirstObjectByType<WorldPrototypeController>();
            Assert.That(world, Is.Not.Null);
            Vector3 savedPosition = world.PlayerPosition;
            Assert.That(world.TryStartBattle(), Is.True);
            yield return WaitForScene("BattlePrototype");

            var battle = Object.FindFirstObjectByType<BattlePrototypeController>();
            Assert.That(battle, Is.Not.Null);
            Assert.That(battle.ConfirmPlayerAction(SliceSkill.Energy, 0), Is.True);
            Assert.That(battle.CurrentBattle.Phase, Is.EqualTo(SlicePhase.ShowingResult));
            yield return WaitForPresentation(battle);
            battle.AdvanceResult();
            Assert.That(battle.ConfirmPlayerAction(SliceSkill.SingleGun, 2), Is.True);
            Assert.That(battle.CurrentBattle.WinnerId, Is.EqualTo(1));
            yield return WaitForPresentation(battle);
            Assert.That(Vector3.Angle(GameObject.Find("EnemyCombatant").transform.up, Vector3.up), Is.GreaterThan(35f));
            battle.AdvanceResult();
            battle.ReturnToWorld();
            yield return WaitForScene("WorldPrototype");

            world = Object.FindFirstObjectByType<WorldPrototypeController>();
            Assert.That(Vector3.Distance(world.PlayerPosition, savedPosition), Is.LessThan(0.05f));
            Assert.That(WorldBattleSession.Shared.IsCompleted(WorldPrototypeController.EventId), Is.True);
            Assert.That(world.TryStartBattle(), Is.False);
        }

        [UnityTest]
        public IEnumerator LeavingDuringShotCancelsTransientEffectsAndAllowsRetry()
        {
            yield return SceneManager.LoadSceneAsync("BattlePrototype");
            yield return null;
            var controller = Object.FindFirstObjectByType<BattlePrototypeController>();
            controller.ConfirmPlayerAction(SliceSkill.Energy, 0);
            yield return WaitForPresentation(controller);
            controller.AdvanceResult();
            controller.ConfirmPlayerAction(SliceSkill.SingleGun, 2);
            Assert.That(controller.IsPresenting, Is.True);
            controller.ReturnToWorld();
            yield return WaitForScene("WorldPrototype");
            Assert.That(GameObject.Find("SingleGun projectile"), Is.Null);
            Assert.That(GameObject.Find("SingleGun muzzle flash"), Is.Null);
            Assert.That(WorldBattleSession.Shared.ActiveEventId, Is.Null);
            Assert.That(WorldBattleSession.Shared.IsCompleted("prototype-direct"), Is.False);
        }

        [UnityTest]
        public IEnumerator ReturnUsesTheRecordedSourceScene()
        {
            WorldBattleSession.Shared.Begin("different-source", "Bootstrap", Vector3.zero);
            yield return SceneManager.LoadSceneAsync("BattlePrototype");
            yield return null;
            Object.FindFirstObjectByType<BattlePrototypeController>().ReturnToWorld();
            yield return WaitForScene("Bootstrap");
            Assert.That(WorldBattleSession.Shared.TryTakeReturn(out var point), Is.True);
            Assert.That(point.SceneName, Is.EqualTo("Bootstrap"));
        }

        [UnityTest]
        public IEnumerator AbortedEventWaitsForPlayerToLeaveBeforeRetriggering()
        {
            WorldBattleSession.Shared.Begin(WorldPrototypeController.EventId, "WorldPrototype", new Vector3(0, 0, 6));
            WorldBattleSession.Shared.Abort(WorldPrototypeController.EventId);
            yield return SceneManager.LoadSceneAsync("WorldPrototype");
            yield return new WaitForSeconds(.2f);
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("WorldPrototype"));
            var player = Object.FindFirstObjectByType<WorldPrototypeController>();
            Assert.That(player.SuppressedReturnEvent, Is.EqualTo(WorldPrototypeController.EventId));
            var controller = player.GetComponent<CharacterController>();
            controller.Move(new Vector3(0, 0, -4));
            float deadline = Time.realtimeSinceStartup + 3f;
            while (player.SuppressedReturnEvent != null && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(player.SuppressedReturnEvent, Is.Null, $"Return suppression did not clear at {player.PlayerPosition}.");
            player.GetComponent<CharacterController>().Move(new Vector3(0, 0, 4));
            yield return WaitForScene("BattlePrototype");
        }

        [UnityTest]
        public IEnumerator SceneExitReleasesOwnedCharacterMaterials()
        {
            yield return SceneManager.LoadSceneAsync("BattlePrototype");
            yield return null;
            var actor = GameObject.Find("PlayerCombatant");
            var materials = actor.GetComponentInChildren<Renderer>().sharedMaterials;
            Assert.That(materials.Length, Is.GreaterThan(0));
            Assert.That(materials[0] != null, Is.True);
            yield return SceneManager.LoadSceneAsync("Bootstrap");
            yield return null;
            foreach (var material in materials)
                Assert.That(material == null, Is.True, "Owned material outlived the character.");
        }

        [UnityTest]
        public IEnumerator WorldCharacterStandsAtModelFeet()
        {
            yield return SceneManager.LoadSceneAsync("WorldPrototype");
            yield return new WaitForSeconds(.5f);
            var player = Object.FindFirstObjectByType<WorldPrototypeController>();
            Assert.That(player.PlayerPosition.y, Is.LessThan(.2f), "Feet should rest on the ground, not float one metre above it.");
        }

        private static IEnumerator WaitForPresentation(BattlePrototypeController controller)
        {
            float deadline = Time.realtimeSinceStartup + 5f;
            while (controller.IsPresenting && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(controller.IsPresenting, Is.False, "Battle playback did not complete within five seconds.");
        }

        private static IEnumerator WaitForScene(string name)
        {
            float deadline = Time.realtimeSinceStartup + 5f;
            while (SceneManager.GetActiveScene().name != name && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo(name), "Scene loading timed out.");
            yield return null;
        }

        private static float BakedCenterX(Transform meshObject, Transform actor)
        {
            var mesh = new Mesh();
            meshObject.GetComponent<SkinnedMeshRenderer>().BakeMesh(mesh);
            float x = actor.InverseTransformPoint(meshObject.TransformPoint(mesh.bounds.center)).x;
            Object.Destroy(mesh);
            return x;
        }

        private static Transform FindChild(Transform root, string name)
        {
            foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
                if (child.name == name) return child;
            return null;
        }
    }
}
