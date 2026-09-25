using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using YuanQi.Battle.Core;
using YuanQi.Battle.Rules;
using YuanQi.Battle.Skills;
using YuanQi3D.Battle;
using YuanQi3D.Common;
using YuanQi3D.Sessions;
using YuanQi3D.UI;
using YuanQi3D.World;

namespace YuanQi3D.Tests
{
    public sealed class DecouplingTests
    {
        [Test]
        public void FeatureAssembliesCannotReferenceOtherFeatureControllers()
        {
            AssertNoReferences(typeof(OrbitCameraSettings), "YuanQi3D.Slice", "YuanQi3D.World", "YuanQi3D.Battle", "YuanQi3D.UI");
            AssertNoReferences(typeof(BattleOrbitView), "YuanQi3D.Slice", "YuanQi3D.World", "YuanQi3D.UI", "YuanQi3D.Sessions");
            AssertNoReferences(typeof(BattleHud), "YuanQi3D.Slice", "YuanQi3D.World", "YuanQi3D.Battle");
            AssertNoReferences(typeof(WorldPrototypeController), "YuanQi3D.Slice", "YuanQi3D.Battle", "YuanQi3D.UI");
            Assert.That(typeof(BattlePrototypeController).Assembly, Is.Not.EqualTo(typeof(BattleOrbitView).Assembly));
        }

        private static void AssertNoReferences(Type type, params string[] forbidden)
        {
            var references = type.Assembly.GetReferencedAssemblies().Select(reference => reference.Name).ToArray();
            Assert.That(references.Intersect(forbidden), Is.Empty, type.FullName);
        }

        [Test]
        public void HudConsumesValuesAndBattleDoesNotExposeMutableEngine()
        {
            Assert.That(typeof(SliceBattle).GetProperty("Classic", BindingFlags.Public | BindingFlags.Instance), Is.Null);
            var method = typeof(BattleHud).GetMethod("Render");
            Assert.That(method.GetParameters().Select(parameter => parameter.ParameterType), Is.EqualTo(new[] { typeof(BattleHudSnapshot) }));
        }

        [Test]
        public void CameraModesHaveIndependentConfiguration()
        {
            var world = new OrbitCameraSettings();
            var battle = new OrbitCameraSettings();
            var room = new OrbitCameraSettings();
            world.sensitivity = 1f;
            world.zoomStep = 2f;
            Assert.That(world.Orbit(Vector2.zero, Vector2.right * 10).x, Is.EqualTo(10f));
            Assert.That(battle.Orbit(Vector2.zero, Vector2.right * 10).x, Is.EqualTo(1.5f));
            Assert.That(room.Zoom(6f, 1f), Is.EqualTo(5.7f).Within(.001f));
        }

        [Test]
        public void ExplicitRigBindingsSurviveDifferentBoneNames()
        {
            var actor = new GameObject("Custom actor");
            try
            {
                var hand = new GameObject("Rig_joint_42").transform;
                hand.SetParent(actor.transform);
                var rig = CharacterRig.For(actor.transform);
                rig.Configure(new CharacterRig.Binding { point = RigPoint.LeftHand, bone = hand });
                Assert.That(rig.Get(RigPoint.LeftHand), Is.SameAs(hand));
                hand.name = "Renamed by artist";
                Assert.That(rig.Get(RigPoint.LeftHand), Is.SameAs(hand));
            }
            finally { UnityEngine.Object.DestroyImmediate(actor); }
        }

        [Test]
        public void SessionCanResolveWithOnlyAnInMemorySkillAndInjectedComputer()
        {
            var energy = new SkillSpec(SkillId.Energy, "Energy", CombatValue.Exact(0), CombatValue.Exact(0),
                0, 1, 0, 1, false, 0, false, true, true, "test");
            var computer = new EnergyComputer();
            var battle = new SliceBattle(new SkillCatalog(new[] { energy }),
                new PropertyRuleSet(Array.Empty<PropertyInteractionRule>()), computer);
            battle.Confirm(1, "Energy", 0);
            Assert.That(battle.Energy(1), Is.Zero, "Locking one action must not resolve the round.");
            battle.SubmitComputerActions();
            Assert.That(battle.Energy(1), Is.EqualTo(1));
            Assert.That(battle.Energy(2), Is.EqualTo(1));
            Assert.That(battle.LastResults.Count, Is.EqualTo(2));
            battle.Advance();
            Assert.That(computer.PreparedRounds, Is.EqualTo(2));
        }

        private sealed class EnergyComputer : IBattleComputer
        {
            public int PreparedRounds;
            public void Begin(BattleController battle) => PrepareRound(battle);
            public void PrepareRound(BattleController battle) => PreparedRounds++;
            public void Submit(BattleController battle) => battle.ConfirmAction(2, SkillId.Energy, TargetSelection.Empty);
            public void SubmitMysteryChoices(BattleController battle) { }
        }

        private sealed class SceneStub : ISceneTransition
        {
            public bool Succeeds = true;
            public bool Throws;
            public string LastScene;
            public bool CanLoad(string scene) => true;
            public bool TryLoad(string scene)
            {
                LastScene = scene;
                if (Throws) throw new InvalidOperationException("simulated load failure");
                return Succeeds;
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void FailedSceneEntryRestoresAnIdleSession(bool throws)
        {
            var session = new GameSession();
            var scenes = new SceneStub { Succeeds = false, Throws = throws };
            var navigation = new BattleNavigation(session, scenes);
            Assert.That(navigation.EnterWorldBattle("island", "World", Vector3.one, Vector2.one, 5, "Battle"), Is.False);
            Assert.That(session.Request, Is.Null);
            Assert.That(session.World.ActiveEventId, Is.Null);
            Assert.That(session.World.IsCompleted("island"), Is.False);
            scenes.Succeeds = true; scenes.Throws = false;
            Assert.That(navigation.EnterWorldBattle("island", "World", Vector3.one, Vector2.one, 5, "Battle"), Is.True);
        }

        [Test]
        public void SessionsAreIndependentAndReturnIsConsumedOnlyOnce()
        {
            var first = new GameSession(); var second = new GameSession();
            var navigation = new BattleNavigation(first, new SceneStub());
            Assert.That(navigation.EnterWorldBattle("event", "World", Vector3.one, Vector2.one, 4, "Battle"), Is.True);
            var request = first.Request;
            second.BeginDuel();
            Assert.That(first.Request.IsDuelMode, Is.False);
            Assert.That(navigation.Return(request, BattleReturnResult.Victory), Is.True);
            Assert.That(navigation.Return(request, BattleReturnResult.Victory), Is.False);
            Assert.That(first.World.TryTakeReturn(out var point), Is.True);
            Assert.That(point.Position, Is.EqualTo(Vector3.one));
            Assert.That(first.World.TryTakeReturn(out _), Is.False);
            Assert.That(second.Request.IsDuelMode, Is.True);
        }

        [Test]
        public void FailedReturnAndRematchPreserveTheActiveRequest()
        {
            var session = new GameSession(); var scenes = new SceneStub();
            var navigation = new BattleNavigation(session, scenes);
            Assert.That(navigation.EnterDuel(), Is.True);
            var request = session.Request;
            scenes.Succeeds = false;
            Assert.That(navigation.Return(request, BattleReturnResult.Aborted), Is.False);
            Assert.That(navigation.Rematch(request), Is.False);
            Assert.That(session.Request, Is.SameAs(request));
            scenes.Succeeds = true;
            Assert.That(navigation.Rematch(request), Is.True);
            Assert.That(session.Request, Is.Not.SameAs(request));
            Assert.That(navigation.Return(session.Request, BattleReturnResult.Aborted), Is.True);
            Assert.That(scenes.LastScene, Is.EqualTo("MainRoom"));
        }
    }
}
