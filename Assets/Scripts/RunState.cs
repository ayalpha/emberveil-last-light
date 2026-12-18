using System;

namespace Emberveil
{
    public enum RunPhase { Ready, Combat, Intermission, Victory, Defeat }
    public enum WardImpact { Ignored, Blocked, Damaged, Defeated }

    // Rules have no Unity dependency, so the same run progression used by the
    // PICO scene can be exercised without an Editor or headset.
    public sealed class RunState
    {
        public const int TotalWaves = 3;
        public const int MaxHealth = 5;
        public const float MaxWard = 3f;

        public RunPhase Phase { get; private set; }
        public int Wave { get; private set; }
        public int Health { get; private set; }
        public int Score { get; private set; }
        public int Combo { get; private set; }
        public int Shots { get; private set; }
        public int Hits { get; private set; }
        public int Spawned { get; private set; }
        public int Defeated { get; private set; }
        public float Ward { get; private set; }
        public int EnemyBudget { get { return Wave == 0 ? 0 : 2 + Wave * 2; } }
        public bool CanSpawn { get { return Phase == RunPhase.Combat && Spawned < EnemyBudget; } }
        public bool BossIsNext { get { return Wave == TotalWaves && Spawned == EnemyBudget - 1; } }

        public RunState() { Reset(); }

        public void Reset()
        {
            Phase = RunPhase.Ready;
            Wave = Score = Combo = Shots = Hits = Spawned = Defeated = 0;
            Health = MaxHealth;
            Ward = MaxWard;
        }

        public bool BeginWave()
        {
            if ((Phase != RunPhase.Ready && Phase != RunPhase.Intermission) || Wave >= TotalWaves)
                return false;
            Wave++;
            Spawned = Defeated = 0;
            Phase = RunPhase.Combat;
            return true;
        }

        public bool RecordSpawn()
        {
            if (!CanSpawn) return false;
            Spawned++;
            return true;
        }

        public bool RecordShot()
        {
            if (Phase != RunPhase.Combat) return false;
            Shots++;
            return true;
        }

        public void RecordHit()
        {
            if (Phase == RunPhase.Combat && Hits < Shots) Hits++;
        }

        public bool RecordDefeat(bool boss)
        {
            if (Phase != RunPhase.Combat || Defeated >= Spawned) return false;
            Defeated++;
            Combo = Math.Min(Combo + 1, 10);
            Score += (boss ? 500 : 100) + Combo * 15;
            if (Defeated == EnemyBudget)
                Phase = Wave == TotalWaves ? RunPhase.Victory : RunPhase.Intermission;
            return true;
        }

        public void RecordMiss()
        {
            if (Phase == RunPhase.Combat) Combo = 0;
        }

        public void Tick(float seconds, bool wardRequested)
        {
            if (seconds <= 0f || float.IsNaN(seconds) || float.IsInfinity(seconds)) return;
            if (Phase == RunPhase.Intermission)
            {
                Ward = Math.Min(MaxWard, Ward + seconds);
                return;
            }
            if (Phase != RunPhase.Combat) return;
            // The ward recharges while lowered; holding it cannot replenish it.
            if (!wardRequested) Ward = Math.Min(MaxWard, Ward + seconds * 0.6f);
        }

        public WardImpact ReceiveImpact(bool wardRequested)
        {
            if (Phase != RunPhase.Combat) return WardImpact.Ignored;
            if (wardRequested && Ward >= 1f)
            {
                Ward -= 1f;
                return WardImpact.Blocked;
            }
            Health--;
            Combo = 0;
            if (Health <= 0)
            {
                Health = 0;
                Phase = RunPhase.Defeat;
                return WardImpact.Defeated;
            }
            return WardImpact.Damaged;
        }
    }
}
