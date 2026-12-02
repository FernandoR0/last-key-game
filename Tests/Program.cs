using System;
using System.Linq;
using LastKey.Core;

static class Program
{
    static int passed;
    static void Check(bool condition, string name) { if (!condition) throw new Exception(name); passed++; Console.WriteLine("PASS " + name); }
    static Competition Game(Rules r = null) { var g = new Competition(r); g.StartRound(); return g; }
    static void TypeCorrect(Competition game, int count)
    {
        var human = game.Players[game.HumanIndex];
        for (int i = 0; i < count; i++) game.Input(game.HumanIndex, human.Prompt[human.Cursor]);
    }

    static void TestDirectives()
    {
        foreach (var scenario in new[] { "idle", "short", "clean", "error", "eliminated" })
        {
            var game = Game(new Rules { precisionTarget = 6 });
            TypeCorrect(game, 6);
            game.BeginDirective(Directive.PrecisionProtocol);
            if (scenario != "idle") TypeCorrect(game, scenario == "short" ? 5 : 6);
            if (scenario == "error") game.Input(0, '#');
            if (scenario == "eliminated") game.Players[0].Danger = 100;
            game.Tick(game.Rules.directiveSeconds - .1f);
            Check(!game.Players[0].DirectiveAwarded, "precision waits for full window: " + scenario);
            game.Tick(.2f);
            Check(game.Players[0].DirectiveAwarded == (scenario == "clean") &&
                game.ActiveDirective == Directive.None, "precision validates input: " + scenario);
        }

        var clean = Game();
        clean.BeginDirective(Directive.CleanStreak);
        TypeCorrect(clean, clean.Rules.cleanTarget - 1);
        clean.Input(0, '#');
        TypeCorrect(clean, clean.Rules.cleanTarget - 1);
        Check(!clean.Players[0].DirectiveAwarded, "clean streak resets on error");
        TypeCorrect(clean, clean.Rules.cleanTarget + 1);
        Check(clean.Players[0].Bonus == clean.Rules.directiveBonus, "clean streak awards once");

        var speed = Game();
        speed.BeginDirective(Directive.SpeedCheck);
        TypeCorrect(speed, 29);
        speed.Tick(12.1f);
        Check(!speed.Players[0].DirectiveAwarded, "speed check rejects a pace below target");

        var automatic = Game();
        automatic.Tick(12.1f);
        Check(automatic.ActiveDirective == Directive.PrecisionProtocol &&
            automatic.DirectiveRemaining > automatic.Rules.directiveSeconds - .2f, "scheduled precision opens at 20 percent of round");
    }

    static int SimulateDanger(int attempts, int accuracy, bool suddenDeath, bool original)
    {
        float danger = 0;
        for (int i = 0; i < attempts; i++)
        {
            bool correct = ((i + 1) * accuracy / 100) > (i * accuracy / 100);
            bool precision = i >= attempts / 5 && i < attempts * 2 / 5;
            float multiplier = original
                ? (suddenDeath ? 4 : 1) * (precision ? 2 : 1)
                : Math.Max(suddenDeath ? 3 : 1, precision ? 2 : 1);
            danger = correct ? Math.Max(0, danger - (original ? .35f : .95f))
                : Math.Min(100, danger + (original ? 8 : 6) * multiplier);
            if (danger >= 100) return i + 1;
        }
        return 0;
    }

    static void TestDanger()
    {
        var game = Game();
        var player = game.Players[0];
        game.Input(0, '#');
        Check(player.Danger == 6, "normal error adds six Danger");
        TypeCorrect(game, 2);
        Check(Math.Abs(player.Danger - 4.1f) < .01f, "correct characters recover Danger");
        TypeCorrect(game, 100);
        Check(player.Danger == 0, "Danger recovery clamps at zero");
        player.Danger = 94;
        game.Input(0, '#');
        int score = player.RoundScore;
        Check(player.Danger == 100 && !game.Input(0, game.Text[player.Cursor]) &&
            player.RoundScore == score, "exactly 100 Danger eliminates and freezes scoring");
        game.EndRound();
        game.StartRound();
        Check(player.Danger == 0 && !player.Eliminated, "Danger resets next round");

        var sudden = new Competition();
        sudden.StartRound(RoundMode.SuddenDeath);
        sudden.BeginDirective(Directive.PrecisionProtocol);
        sudden.Input(0, '#');
        Check(sudden.Players[0].Danger == 18, "Sudden Death and Precision use the higher penalty");
        foreach (var skill in new[] { (120, 80), (175, 90), (225, 97) })
        {
            foreach (bool rapid in new[] { false, true })
            {
                int before = SimulateDanger(skill.Item1, skill.Item2, rapid, true);
                int after = SimulateDanger(skill.Item1, skill.Item2, rapid, false);
                Console.WriteLine($"DANGER {skill.Item2}% / {skill.Item1} attempts / {(rapid ? "Sudden Death" : "Classic")}: {before} -> {after} (0 = survives)");
                Check(before == 0 ? after == 0 : after == 0 || after > before, "simulated Danger preserves or extends survival");
            }
        }
    }

    static void Main()
    {
        var g = Game();
        Check(g.Players.Length == 4 && g.Players.Count(p => p.Bot) == 3, "one human, three bots");
        g.Tick(1); g.Input(0, g.Text[0]);
        Check(g.Players[0].Correct == 1 && g.Players[0].RoundScore == 1 && Math.Abs(g.Players[0].Wpm - 12) < .01, "correct character and WPM");
        g.Input(0, '#'); Check(g.Players[0].Errors == 1 && g.Players[0].Accuracy == 50 && g.Players[0].Combo == 0, "error accuracy combo");
        var a = Game(); a.Input(0, '#'); var b = Game(); b.BeginDirective(Directive.PrecisionProtocol); b.Input(0, '#');
        Check(b.Players[0].Danger == a.Players[0].Danger * 2, "precision protocol doubles danger");
        while (!a.Players[0].Eliminated) a.Input(0, '#');
        int score = a.Players[0].RoundScore; a.Input(0, a.Text[0]); Check(a.Players[0].RoundScore == score, "eliminated player cannot score");
        a.EndRound(); a.StartRound(); Check(!a.Players[0].Eliminated && a.Round == 2, "elimination ends at next round");
        var c = Game(); c.BeginDirective(Directive.CleanStreak);
        for (int i = 0; i < c.Rules.cleanTarget; i++) c.Input(0, c.Text[c.Players[0].Cursor]);
        Check(c.Players[0].DirectiveAwarded && c.Players[0].RoundScore >= c.Rules.directiveBonus, "clean streak award");
        var d = Game(); d.Tick(34); Check(d.EchoOffered, "echo offered to all");
        Check(d.AcceptEcho(0), "echo optional accept");
        foreach (char ch in Competition.EchoText) d.Input(0, ch);
        Check(d.Players[0].EchoResolved && d.Players[0].RoundScore >= d.Rules.echoReward, "echo success reward");
        var e = Game(); e.Tick(34); e.AcceptEcho(0); e.Tick(13);
        Check(e.Players[0].EchoResolved && Math.Abs(e.Players[0].Danger - e.Rules.echoPenalty) < .01, "echo timeout penalty");
        var f = Game(new Rules { rounds = 2, roundSeconds = 10 }); f.Input(0, f.Text[0]); f.EndRound(); int total = f.Players[0].TotalScore;
        f.EndRound(); Check(f.Players[0].TotalScore == total, "results cannot double count score");
        f.StartRound(); Check(f.Players[0].TotalScore == total && f.Players[0].RoundScore == 0, "accumulated score survives rounds");
        f.Tick(10); Check(f.Phase == Phase.Finished && f.Winners().All(p => p.TotalScore == f.Players.Max(q => q.TotalScore)), "winner determined by accumulated score");
        Check(f.Players.Skip(1).All(p => p.Correct > 0), "bots type through same validation");
        var m = new Competition(); m.StartRound(RoundMode.Memory); m.Input(0, m.Text[0]); Check(m.Players[0].Correct == 0, "memory reveal prevents premature input");
        m.Tick(4.1f); m.Input(0, m.Text[0]); Check(m.Players[0].Correct == 1, "memory input after reveal");
        var sd = new Competition(); sd.StartRound(RoundMode.SuddenDeath); sd.Input(0, '#'); Check(sd.Players[0].Danger == sd.Rules.errorDanger * sd.Rules.suddenDeathDangerMultiplier, "sudden death penalty");
        var h1 = Game(); var h2 = Game(); h1.Tick(15); for (int i=0; i<150; i++) h2.Tick(.1f);
        Check(h1.Players.Skip(1).Select(p=>p.Correct).SequenceEqual(h2.Players.Skip(1).Select(p=>p.Correct)), "bot simulation stable across frame subdivisions");
        var s = Game(new Rules { roundSeconds = 200 }); s.BeginDirective(Directive.SpeedCheck);
        for(int i=0;i<35;i++)s.Input(0,s.Text[s.Players[0].Cursor]);s.Tick(s.Rules.directiveSeconds+.1f);
        Check(s.Players[0].DirectiveAwarded,"speed check uses directive window");
        var ignored = Game(); ignored.Tick(34); ignored.IgnoreEcho(0);float danger=ignored.Players[0].Danger; ignored.Tick(13);
        Check(ignored.Players[0].Danger==danger&&!ignored.AcceptEcho(0),"ignoring echo has no penalty");
        var combo = Game(); for(int i=0;i<22;i++)combo.Input(0,combo.Text[combo.Players[0].Cursor]);int previous=combo.Players[0].RoundScore;
        combo.Input(0,combo.Text[combo.Players[0].Cursor]);Check(combo.Players[0].RoundScore-previous>=2,"clean combo multiplies score");
        TestDirectives();
        TestDanger();
        Console.WriteLine("TOTAL " + passed + " PASS");
    }
}
