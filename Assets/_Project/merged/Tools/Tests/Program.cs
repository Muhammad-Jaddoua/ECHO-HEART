#if !UNITY_5_3_OR_NEWER
using System;
using Echoheart.Core;
using Echoheart.World;

internal static class Program
{
    private static int _checks;
    private static void Check(bool condition, string message)
    { _checks++; if (!condition) throw new Exception(message); }
    private static void Main()
    {
        int orders = 0;
        for (int a=0;a<4;a++) for (int b=0;b<4;b++) for (int c=0;c<4;c++) for(int d=0;d<4;d++)
        {
            if(a==b||a==c||a==d||b==c||b==d||c==d) continue;
            orders++;
            var progress = new Merged2Progress();
            var flow = new SessionPolicyV13();
            Check(flow.StartNewGame(), "New game must start.");
            Check(!progress.TryClaim(-1)&&!progress.TryClaim(4), "Invalid boss indices must be rejected.");
            int count = 0, bonus = 0, unlocks = 0;
            foreach(int boss in new[]{a,b,c,d})
            {
                Check(!progress.Complete&&!flow.HeartUnlocked, "Completion unlocked before all four guardians.");
                Check(progress.TryClaim(boss), "Any undefeated guardian must be claimable independently.");
                bonus++; count++;
                if(progress.Complete) unlocks++;
                Check(progress.Count==count, "Incorrect piece count.");
                Check(!progress.TryClaim(boss)&&progress.Count==count, "Duplicate event paid twice.");
                Check(flow.Die()&&flow.Retry(), "Death/retry transaction failed.");
                Check(progress.Count==count&&progress.Claimed(boss), "Main-area retry lost boss progress.");
                Check(flow.RetryScope!=RetryScope.BossArena, "Independent encounter trapped the flow in the legacy arena.");
            }
            Check(progress.Complete&&bonus==4&&unlocks==1, "Final reward/unlock must happen once.");
            Check(flow.Complete(progress.Complete), "All-four completion must be accepted even after retry.");
            Check(!flow.Complete(progress.Complete), "Completion must be one-shot.");
            Check(flow.StartNewGame(), "Another run must start.");
            progress.Reset();
            Check(progress.Count==0&&!progress.Complete, "New game must clear pieces.");
            for(int i=0;i<4;i++) Check(!progress.Claimed(i), "New game left a guardian claimed.");
        }
        Check(orders==24, "Not all boss orders were checked.");
        var legacy = new SessionPolicyV13();
        Check(legacy.StartNewGame()&&!legacy.Complete(), "Legacy completion accepted an undefeated Guardian.");
        Check(legacy.EnterArena()&&legacy.DefeatBoss()&&legacy.Complete(), "Legacy Guardian completion changed.");
        Merged3Tests.Run();
        Console.WriteLine("PASS: "+_checks+" assertions across all "+orders+" guardian orders, duplicate events, retry and new-game completion.");
    }
}
#endif
