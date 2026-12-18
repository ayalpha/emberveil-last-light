using System;
using Emberveil;

public static class RulesCheck
{
    private static int checks;
    private static void Check(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
        checks++;
    }

    public static void Main()
    {
        RunState run = new RunState();
        Check(run.Phase == RunPhase.Ready && run.Wave == 0, "A new run must wait for the player.");
        Check(!run.RecordShot() && !run.RecordSpawn(), "The menu must not spawn or fire.");
        Check(run.ReceiveImpact(false) == WardImpact.Ignored, "The menu must not take damage.");
        Check(run.BeginWave() && run.EnemyBudget == 4, "The first wave must start with four enemies.");
        Check(!run.BeginWave(), "A second wave cannot start over an active wave.");
        Check(!run.RecordDefeat(false), "An unspawned enemy cannot score.");
        Check(run.RecordShot(), "Combat must allow shots.");
        run.RecordHit(); run.RecordHit();
        Check(run.Shots == 1 && run.Hits == 1, "Hits cannot exceed shots.");
        Check(run.ReceiveImpact(true) == WardImpact.Blocked && run.Health == 5, "A charged ward must block damage.");
        Check(run.Ward == 2f, "Blocking must spend one charge.");
        run.Tick(1f, true);
        Check(run.Ward == 2f, "A raised ward must not recharge.");
        run.Tick(float.NaN, false); run.Tick(float.PositiveInfinity, false); run.Tick(-2f, false);
        Check(run.Ward == 2f, "Invalid clock values must not poison ward energy.");
        run.Tick(100f, false);
        Check(run.Ward == RunState.MaxWard, "Recharge must cap at capacity.");
        run.ReceiveImpact(true); run.ReceiveImpact(true); run.ReceiveImpact(true);
        Check(run.ReceiveImpact(true) == WardImpact.Damaged && run.Health == 4, "An empty ward cannot block forever.");
        for (int wave = 1; wave <= RunState.TotalWaves; wave++)
        {
            Check(run.Wave == wave, "Wave order must be preserved.");
            int count = run.EnemyBudget;
            for (int enemy = 0; enemy < count; enemy++)
            {
                Check(run.BossIsNext == (wave == 3 && enemy == count - 1), "Only the final spawn is the boss.");
                Check(run.RecordSpawn(), "The planned enemy must be spawnable.");
            }
            Check(!run.RecordSpawn(), "Spawns must not exceed the wave budget.");
            if (wave == RunState.TotalWaves) run.ReceiveImpact(true);
            for (int enemy = 0; enemy < count; enemy++)
                Check(run.RecordDefeat(wave == 3 && enemy == count - 1), "A spawned enemy must score once.");
            Check(!run.RecordDefeat(false), "A finished wave cannot score extra kills.");
            if (wave < RunState.TotalWaves)
            {
                Check(run.Phase == RunPhase.Intermission, "Clearing a wave must enter intermission.");
                float beforeRecharge = run.Ward;
                run.Tick(float.NaN, false); run.Tick(float.PositiveInfinity, false); run.Tick(-1f, false);
                Check(run.Ward == beforeRecharge, "Invalid intermission time must not alter ward energy.");
                run.Tick(1f, true);
                Check(run.Ward == Math.Min(RunState.MaxWard, beforeRecharge + 1f), "Intermission must restore one charge per second even if the hand stays pinched.");
                run.Tick(10f, false);
                Check(run.Ward == RunState.MaxWard, "Intermission recharge must not exceed capacity.");
                Check(run.BeginWave(), "The next planned wave must start.");
            }
        }
        Check(run.Phase == RunPhase.Victory && run.Score > 0, "The boss clear must end in victory.");
        Check(!run.BeginWave() && !run.RecordShot(), "Victory must stop combat progression.");
        Check(run.ReceiveImpact(false) == WardImpact.Ignored, "Leftover bolts cannot damage a finished run.");
        float victoryWard = run.Ward;
        run.Tick(10f, false);
        Check(run.Ward == victoryWard, "Victory must freeze ward energy.");
        run.Reset();
        Check(run.Health == 5 && run.Score == 0 && run.Shots == 0 && run.Ward == 3f, "Replay must clear the old run.");
        run.BeginWave();
        run.ReceiveImpact(true); run.ReceiveImpact(true);
        for (int hit = 0; hit < 5; hit++) run.ReceiveImpact(false);
        Check(run.Phase == RunPhase.Defeat && run.Health == 0, "Five unblocked hits must end the run.");
        Check(!run.RecordSpawn() && !run.RecordDefeat(true), "Defeat must freeze spawns and scoring.");
        float defeatWard = run.Ward;
        run.Tick(10f, false);
        Check(run.Ward == defeatWard, "Defeat must freeze ward energy.");
        PinchGate gate = new PinchGate();
        Check(!gate.Poll(true, true), "Acquiring an already-pinched hand must not fire.");
        Check(!gate.Poll(true, false) && gate.Poll(true, true), "A fresh pinch must fire once.");
        Check(!gate.Poll(true, true), "A held pinch must not repeat.");
        gate.Poll(false, false);
        Check(!gate.Poll(true, true), "Tracking recovery cannot fire a held pinch.");
        gate.Poll(true, false);
        Check(gate.Poll(true, true), "Release after recovery must restore selection.");
        gate.Reset();
        Check(!gate.Poll(true, true), "Focus reset must require release.");
        Console.WriteLine("PASS: " + checks + " combat, waves, ward, score, replay, and tracking-recovery checks.");
    }
}
