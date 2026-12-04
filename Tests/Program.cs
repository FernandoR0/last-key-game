using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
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

    static void TestEcho()
    {
        var memory = new Competition(new Rules { memoryRevealSeconds = 35 });
        memory.StartRound(RoundMode.Memory);
        memory.Tick(34);
        var human = memory.Players[0];
        Check(memory.Elapsed < human.MemoryRevealUntil && memory.AcceptEcho(0), "accept ECHO during Memory reveal");
        human.Danger = 45;
        memory.Tick(2);
        foreach (char ch in Competition.EchoText) memory.Input(0, ch);
        float expected = 45 - Competition.EchoText.Length * memory.Rules.recoveryPerCharacter - memory.Rules.echoRecovery;
        Check(human.EchoResolved && human.Bonus == memory.Rules.echoReward &&
            Math.Abs(human.Danger - expected) < .01f, "ECHO is writable during Memory and rewards once");
        Check(human.Cursor == 0 && !memory.Input(0, memory.Text[0]) && !memory.AcceptEcho(0),
            "ECHO restores the unused reveal and cannot be accepted twice");
        memory.Tick(1.2f);
        Check(memory.Input(0, memory.Text[0]), "Memory resumes after restored reveal");
        Check(!memory.Players[1].EchoAccepted && memory.Players.Skip(2).All(p => p.EchoAccepted && p.EchoCursor > 0),
            "bots can type ECHO during their Memory reveal");

        var pending = Game();
        pending.Tick(34);
        pending.AcceptEcho(0);
        pending.Input(0, '#');
        Check(!pending.Players[0].EchoResolved && pending.Players[0].EchoCursor == 0, "ECHO typo can be retried");
        pending.EndRound();
        pending.EndRound();
        Check(pending.Players[0].EchoResolved && !pending.EchoOffered &&
            pending.Players[0].Danger == pending.Rules.errorDanger + pending.Rules.echoPenalty,
            "round end resolves an accepted ECHO once");

        var eliminated = Game();
        eliminated.Tick(34);
        eliminated.AcceptEcho(0);
        eliminated.Players[0].Danger = 99;
        eliminated.Input(0, '#');
        Check(eliminated.Players[0].Eliminated && eliminated.Players[0].EchoResolved &&
            eliminated.Players[0].Bonus == 0, "elimination ends ECHO without awarding points");

        var shortRound = Game(new Rules { roundSeconds = 20 });
        shortRound.Tick(12);
        Check(!shortRound.EchoOffered, "ECHO is skipped when the full challenge no longer fits");
    }

    static T LoadResource<T>(string name) =>
        JsonSerializer.Deserialize<T>(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, name)),
            new JsonSerializerOptions { IncludeFields = true });

    static void TestContent()
    {
        var content = LoadResource<ContentBank>("last_key_content.json");
        const string supported = "ABCDEFGHIJKLMNOPQRSTUVWXYZÑÁÉÍÓÚÜ0123456789.,;:?!¿¡´¨@#^~`%&$€¬[]{}\\|+-*/=_()<> ";
        var banks = new[] { content.classic, content.code, content.numbers, content.memory, content.classic, content.classic };
        foreach (RoundMode mode in Enum.GetValues<RoundMode>())
        {
            var bank = banks[(int)mode];
            Check(bank.All(s => !string.IsNullOrWhiteSpace(s) && s.All(c => supported.Contains(char.ToUpperInvariant(c)))) &&
                bank.Distinct().Count() == bank.Length, "valid unique keyboard content: " + mode);
            var game = new Competition(content: content);
            game.StartRound(mode);
            if (mode == RoundMode.Memory) game.Tick(game.Rules.memoryRevealSeconds + .1f);
            Check(bank.Contains(game.Text), "round selects its content bank: " + mode);

            var manager = new PromptManager(32);
            manager.BeginRound(bank, mode);
            Check(Enumerable.Range(0, bank.Length).Select(_ => manager.Next()).ToHashSet().SetEquals(bank),
                "round consumes complete bank without repeats: " + mode);
            string fallback = manager.Next();
            bool matches = mode switch
            {
                RoundMode.Code => fallback.StartsWith("buffer[") && fallback.EndsWith(";"),
                RoundMode.Numbers => fallback.All(c => char.IsAsciiDigit(c) || c == '-'),
                RoundMode.Memory => fallback.StartsWith("Memoriza"),
                RoundMode.SuddenDeath => fallback.StartsWith("Señal"),
                RoundMode.Chaos => fallback.StartsWith("Caos"),
                _ => fallback.StartsWith("Registro")
            };
            Check(matches && fallback != manager.Next() &&
                fallback.All(c => supported.Contains(char.ToUpperInvariant(c))), "valid mode-specific fallback: " + mode);
        }

        Check(content.numbers.All(s => s.All(c => char.IsAsciiDigit(c) || c == ' ' || c == '-')),
            "Numbers uses only digits and separators");
    }

    static void TestCompetitiveBalance()
    {
        var rules = LoadResource<Rules>("last_key_rules.json");
        var content = LoadResource<ContentBank>("last_key_content.json");
        foreach (RoundMode mode in Enum.GetValues<RoundMode>())
        {
            var game = new Competition(rules, content);
            var openings = new int[rules.rounds];
            var runningTotals = new int[game.Players.Length];
            float previousWpm = 0;
            float previousAccuracy = 0;
            for (int round = 0; round < rules.rounds; round++)
            {
                game.StartRound(mode);
                openings[round] = game.Text.Length;
                Check(game.Players.All(p => p.Prompt == game.Text && p.RoundScore == 0 && p.Danger == 0 &&
                    !p.EchoAccepted && !p.DirectiveAwarded), "equal opening and reset: " + mode + " round " + game.Round);
                Check(game.BotWpm(0) > previousWpm && game.BotAccuracy(0) > previousAccuracy &&
                    game.BotWpm(0) < game.BotWpm(1) && game.BotWpm(1) < game.BotWpm(2) &&
                    game.BotAccuracy(0) < game.BotAccuracy(1) && game.BotAccuracy(1) < game.BotAccuracy(2),
                    "bot difficulty and distinct slots: " + mode + " round " + game.Round);
                previousWpm = game.BotWpm(0);
                previousAccuracy = game.BotAccuracy(0);
                while (game.Phase == Phase.Running)
                {
                    game.Tick(.2f);
                    if (game.Phase == Phase.Running) TypeCorrect(game, 1);
                }
                for (int i = 0; i < runningTotals.Length; i++) runningTotals[i] += game.Players[i].RoundScore;
                Check(game.Players.Select(p => p.TotalScore).SequenceEqual(runningTotals) &&
                    game.Players.Where(p => p.Bot).All(p => p.Correct > 0), "complete round tally: " + mode + " round " + game.Round);
            }
            Check(openings.SequenceEqual(openings.OrderBy(n => n)) && openings[0] < openings[^1],
                "opening length progresses: " + mode);
            Check(game.Phase == Phase.Finished && game.Ranking().Select(p => p.TotalScore)
                .SequenceEqual(runningTotals.OrderByDescending(n => n)) &&
                game.Winners().Length == runningTotals.Count(n => n == runningTotals.Max()) &&
                game.Winners().All(p => p.TotalScore == runningTotals.Max()), "final standings: " + mode);
        }

        var clean = new Competition(content: new ContentBank { classic = new[] { "ab cd" } });
        clean.StartRound();
        TypeCorrect(clean, 5);
        Check(clean.Players[0].RoundScore == 5 + 2 * clean.Rules.wordBonus, "complete clean words earn the word bonus");
        var error = new Competition(content: new ContentBank { classic = new[] { "ab cd" } });
        error.StartRound();
        TypeCorrect(error, 1);
        error.Input(0, '#');
        TypeCorrect(error, 4);
        Check(error.Players[0].RoundScore == 5 + error.Rules.wordBonus, "a typo cancels the current word bonus only");

        var combo = Game();
        TypeCorrect(combo, combo.Rules.streakStep * combo.Rules.maxMultiplier + 1);
        int score = combo.Players[0].RoundScore;
        TypeCorrect(combo, 1);
        Check(combo.Players[0].RoundScore - score == combo.Rules.maxMultiplier ||
            combo.Players[0].RoundScore - score == combo.Rules.maxMultiplier + combo.Rules.wordBonus,
            "combo multiplier respects its cap");
    }

    static void SimulateMatches()
    {
        Console.WriteLine("Mode,WPM,Accuracy,Wins,Eliminations,Mean score,Mean best rival,Bonus percent,ECHO completed/accepted");
        var rules = LoadResource<Rules>("last_key_rules.json");
        var content = LoadResource<ContentBank>("last_key_content.json");
        foreach (var (mode, profile) in from mode in Enum.GetValues<RoundMode>()
            from profile in new[] { (Wpm: 24, Accuracy: 80), (Wpm: 35, Accuracy: 90), (Wpm: 48, Accuracy: 97) }
            select (mode, profile))
        {
            var (wpm, accuracy) = profile;
            int score = 0, bonus = 0, wins = 0, knockouts = 0, accepts = 0, successes = 0;
            double rivalMax = 0;
            for (int seed = 1; seed <= 30; seed++)
            {
                var game = new Competition(rules, content, seed);
                var human = game.Players[0];
                for (int round = 0; round < rules.rounds; round++)
                {
                    game.StartRound(mode);
                    double credit = 0;
                    int attempts = 0;
                    while (game.Phase == Phase.Running)
                    {
                        game.Tick(.1f);
                        if (game.Phase != Phase.Running || human.Eliminated) continue;
                        if (game.EchoOffered && !human.EchoAccepted && !human.EchoResolved && human.Danger < 50)
                            if (game.AcceptEcho(0)) accepts++;
                        bool echo = human.EchoAccepted && !human.EchoResolved;
                        if (!echo && mode == RoundMode.Memory && game.Elapsed < human.MemoryRevealUntil) continue;
                        credit += .1 * wpm * 5 / 60;
                        if (credit < 1) continue;
                        credit--;
                        int previousBonus = human.Bonus;
                        char expected = echo ? Competition.EchoText[human.EchoCursor] : game.Text[human.Cursor];
                        bool correct = ((attempts + 1) * accuracy / 100) > (attempts * accuracy / 100);
                        attempts++;
                        game.Input(0, correct ? expected : '#');
                        if (echo && human.EchoResolved && human.Bonus >= previousBonus + rules.echoReward) successes++;
                    }
                    if (human.Eliminated) knockouts++;
                    bonus += human.Bonus;
                }
                if (game.Winners().Contains(human)) wins++;
                score += human.TotalScore;
                rivalMax += game.Players.Skip(1).Max(p => p.TotalScore);
            }
            Console.WriteLine(FormattableString.Invariant($"{mode},{wpm},{accuracy},{wins},{knockouts},{score / 30.0:F1},{rivalMax / 30:F1},{100.0 * bonus / score:F1},{successes}/{accepts}"));
        }
    }

    static void TestChaos()
    {
        var rules = LoadResource<Rules>("last_key_rules.json");
        var content = LoadResource<ContentBank>("last_key_content.json");
        var seen = new HashSet<ChaosModifier>();
        for (int seed = 1; seed <= 20; seed++)
        {
            var game = new Competition(rules, content, seed);
            game.StartRound(RoundMode.Chaos);
            Check(game.Mode == RoundMode.Chaos && game.Chaos != ChaosModifier.None,
                "chaos selects a modifier: seed " + seed);
            seen.Add(game.Chaos);
            switch (game.Chaos)
            {
                case ChaosModifier.Overload:
                    game.Input(0, '#');
                    Check(Math.Abs(game.Players[0].Danger - rules.errorDanger * rules.chaosOverloadMultiplier) < .01,
                        "chaos overload increases danger");
                    break;
                case ChaosModifier.Rush:
                    Check(Math.Abs(game.RoundDuration - rules.roundSeconds * rules.chaosRushScale) < .01,
                        "chaos rush shortens round");
                    break;
                case ChaosModifier.EchoStorm:
                    Check(game.EchoReward == (int)Math.Round(rules.echoReward * rules.chaosEchoRewardScale),
                        "chaos echo storm raises reward");
                    break;
                case ChaosModifier.SlowRecovery:
                    game.Players[0].Danger = 50;
                    game.Input(0, game.Text[game.Players[0].Cursor]);
                    Check(Math.Abs(game.Players[0].Danger - (50 - rules.recoveryPerCharacter * rules.chaosRecoveryScale)) < .01,
                        "chaos slow recovery reduces recovery");
                    break;
            }
        }
        Check(seen.SetEquals(Enum.GetValues<ChaosModifier>().Where(m => m != ChaosModifier.None)),
            "chaos uses every modifier");
        var classic = new Competition(rules, content);
        classic.StartRound(RoundMode.Classic);
        Check(classic.Chaos == ChaosModifier.None && classic.RoundDuration == rules.roundSeconds,
            "classic has no chaos modifier");
    }

    static void Main(string[] args)
    {
        if (args.Contains("--simulate-balance"))
        {
            SimulateMatches();
            return;
        }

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
        var e = Game(); e.Tick(34); e.AcceptEcho(0); e.Tick(e.Rules.echoSeconds + .1f);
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
        var combo = Game(); for(int i=0;i<combo.Rules.streakStep;i++)combo.Input(0,combo.Text[combo.Players[0].Cursor]);int previous=combo.Players[0].RoundScore;
        combo.Input(0,combo.Text[combo.Players[0].Cursor]);Check(combo.Players[0].RoundScore-previous>=2,"clean combo multiplies score");
        TestDirectives();
        TestDanger();
        TestEcho();
        TestContent();
        TestChaos();
        TestCompetitiveBalance();
        Console.WriteLine("TOTAL " + passed + " PASS");
    }
}
