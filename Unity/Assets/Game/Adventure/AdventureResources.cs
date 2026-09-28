using System;

namespace YuanQi3D.Adventure
{
    public enum ShotResource { Bullets, Energy }

    public readonly struct AdventureResourceSnapshot
    {
        public AdventureResourceSnapshot(int capacity, int energy, int reserve, int health, int bullets, int bladeUses, ShotResource mode)
        { Capacity = capacity; Energy = energy; Reserve = reserve; Health = health; Bullets = bullets; BladeUses = bladeUses; ShotMode = mode; }
        public int Capacity { get; }
        public int Energy { get; }
        public int Reserve { get; }
        public int Health { get; }
        public int Bullets { get; }
        public int BladeUses { get; }
        public ShotResource ShotMode { get; }
    }

    /// <summary>The single owner of an adventure's player resources. All times are game seconds.</summary>
    public sealed class AdventureResources
    {
        public int Capacity { get; private set; } = 5;
        public int Energy { get; private set; } = 5;
        public int Reserve { get; private set; } = 5;
        public int Health { get; private set; } = 1;
        public int Bullets { get; private set; } = 6;
        public int BladeUses { get; private set; } = 1;
        public ShotResource ShotMode { get; private set; }
        public float RecoveryProgress { get; private set; }
        public bool Alive => Health > 0;
        public AdventureResourceSnapshot Snapshot => new AdventureResourceSnapshot(Capacity, Energy, Reserve, Health, Bullets, BladeUses, ShotMode);

        public void Restore(AdventureResourceSnapshot value, float recovery)
        {
            if (value.Capacity != 5 || value.Health != 1 || value.Energy < 0 || value.Energy > 5 ||
                value.Reserve < 0 || value.Reserve > 5 || value.Bullets < 0 || value.Bullets > 6 ||
                value.BladeUses < 0 || value.BladeUses > 1 || !Enum.IsDefined(typeof(ShotResource), value.ShotMode) ||
                float.IsNaN(recovery) || float.IsInfinity(recovery) || recovery < 0 || recovery >= 10)
                throw new ArgumentException("Invalid adventure resources.");
            Capacity = value.Capacity; Health = value.Health; Energy = value.Energy; Reserve = value.Reserve;
            Bullets = value.Bullets; BladeUses = value.BladeUses; ShotMode = value.ShotMode; RecoveryProgress = recovery;
        }

        public void ToggleShotMode() => ShotMode = ShotMode == ShotResource.Bullets ? ShotResource.Energy : ShotResource.Bullets;
        public bool TryShoot()
        {
            if (!Alive) return false;
            if (ShotMode == ShotResource.Bullets) { if (Bullets == 0) return false; Bullets--; }
            else { if (Energy == 0) return false; Energy--; }
            return true;
        }
        public bool TrySlash()
        {
            if (!Alive || Energy < 5 || BladeUses == 0) return false;
            Energy -= 5; BladeUses--; return true;
        }
        public void TickWorld(float gameSeconds)
        {
            if (gameSeconds < 0 || float.IsNaN(gameSeconds) || float.IsInfinity(gameSeconds))
                throw new ArgumentOutOfRangeException(nameof(gameSeconds));
            if (!Alive || Reserve == 0 || Energy == Capacity) { RecoveryProgress = 0; return; }
            RecoveryProgress += gameSeconds;
            while (RecoveryProgress >= 10 && Reserve > 0 && Energy < Capacity)
            { RecoveryProgress -= 10; Reserve--; Energy++; }
            if (Reserve == 0 || Energy == Capacity) RecoveryProgress = 0;
        }
        public void ApplyBattle(int health, int energy)
        {
            Health = Math.Max(0, Math.Min(1, health));
            Energy = Math.Max(0, Math.Min(Capacity, energy));
            if (Energy == Capacity) RecoveryProgress = 0;
        }
        public void Damage(int damage) => Health = Math.Max(0, Health - Math.Max(0, damage));
        public void Refill()
        { Energy = Capacity; Reserve = 5; Bullets = 6; BladeUses = 1; RecoveryProgress = 0; }
        public void Respawn() { Health = 1; Refill(); }
    }

    /// <summary>Three 3-round bursts, then a five-second reload. No ammunition pool is depleted.</summary>
    public sealed class GuardFireCycle
    {
        public int MagazineShots { get; private set; }
        public float Remaining { get; private set; }
        public bool Reloading => MagazineShots == 9;
        public bool Tick(float seconds, bool canFire)
        {
            if (seconds <= 0) return false;
            Remaining = Math.Max(0, Remaining - seconds);
            if (Remaining > 0) return false;
            if (MagazineShots == 9) MagazineShots = 0;
            if (!canFire) return false;
            MagazineShots++;
            Remaining = MagazineShots == 9 ? 5f : MagazineShots % 3 == 0 ? 2f : .12f;
            return true;
        }
        public void Reset() { MagazineShots = 0; Remaining = 0; }
        public void Restore(int shots, float remaining)
        { MagazineShots = Math.Max(0, Math.Min(9, shots)); Remaining = Math.Max(0, remaining); }
    }
}
