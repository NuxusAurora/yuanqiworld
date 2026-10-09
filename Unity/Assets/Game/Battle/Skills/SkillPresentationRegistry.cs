using System;
using System.Collections.Generic;
using YuanQi.Battle.Skills;
namespace YuanQi3D.Battle
{
    // The only composition list for featured skill presentation. Each actor owns its own handlers.
    public static class SkillPresentationRegistry
    {
        private sealed class Definition
        {
            public readonly Func<CombatantPresentation, SkillPresentation> Create;
            public readonly bool InheritedAudio;
            public Definition(Func<CombatantPresentation, SkillPresentation> create, bool inheritedAudio = false)
            { Create = create; InheritedAudio = inheritedAudio; }
        }
        private static readonly IReadOnlyDictionary<SkillId, Definition> Factories =
            new Dictionary<SkillId, Definition>
            {
                {SkillId.Light, new Definition(actor => new LightPresentation(actor), true)},
                {SkillId.Dark, new Definition(actor => new DarkPresentation(actor), true)},
                {SkillId.Lightning, new Definition(actor => new LightningPresentation(actor))},
                {SkillId.Thunderbolt, new Definition(actor => new ThunderboltPresentation(actor))},
                {SkillId.Trap, new Definition(actor => new TrapPresentation(actor))},
                {SkillId.Ice, new Definition(actor => new IcePresentation(actor))},
                {SkillId.Fire, new Definition(actor => new FirePresentation(actor))},
                {SkillId.DragonClaw, new Definition(actor => new DragonClawPresentation(actor))},
                {SkillId.LightningDragonClaw, new Definition(actor => new LightningDragonClawPresentation(actor))},
                {SkillId.SteelDragonClaw, new Definition(actor => new SteelDragonClawPresentation(actor))},
                {SkillId.DragonShield, new Definition(actor => new DragonShieldPresentation(actor))},
                {SkillId.Duang, new Definition(actor => new DuangPresentation(actor))},
                {SkillId.Mirror, new Definition(actor => new MirrorPresentation(actor))},
                {SkillId.Qing, new Definition(actor => new QingPresentation(actor))}
            };
        public static bool Supports(SkillId skill) => Factories.ContainsKey(skill);
        public static bool UsesInheritedAudio(SkillId skill) =>
            Factories.TryGetValue(skill, out var definition) && definition.InheritedAudio;
        public static SkillPresentation Create(SkillId skill, CombatantPresentation owner) =>
            Factories.TryGetValue(skill, out var definition) ? definition.Create(owner) : null;
    }
    public sealed class ActorSkillPresentations
    {
        private readonly CombatantPresentation owner;
        private readonly Dictionary<SkillId, SkillPresentation> handlers = new Dictionary<SkillId, SkillPresentation>();
        public ActorSkillPresentations(CombatantPresentation owner) { this.owner = owner; }
        public SkillPresentation Get(SkillId skill)
        {
            if (!handlers.TryGetValue(skill, out var handler))
            {
                handler = SkillPresentationRegistry.Create(skill, owner);
                if (handler != null) handlers.Add(skill, handler);
            }
            return handler;
        }
        public void Preview(SkillId skill) => Get(skill)?.Preview();
        public void CancelPreviews() { foreach (var handler in handlers.Values) handler.CancelPreview(); }
        public void ApplyPose() { foreach (var handler in handlers.Values) handler.ApplyPose(); }
        public void Cancel() { foreach (var handler in handlers.Values) handler.Cancel(); }
    }
}
