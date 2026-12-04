using System;
using System.Collections.Generic;
using System.Linq;

namespace LastKey.Core
{
    public enum Phase { Ready, Running, Results, Finished }
    public enum RoundMode { Classic, Code, Numbers, Memory, SuddenDeath, Chaos }
    public enum Directive { None, PrecisionProtocol, SpeedCheck, CleanStreak }
    public enum ChaosModifier { None, Overload, Rush, EchoStorm, SlowRecovery }

    [Serializable] public class Rules
    {
        public int rounds = 5;
        public float roundSeconds = 60;
        public int characterPoints = 1, wordBonus = 5, streakStep = 24, maxMultiplier = 3;
        public float errorDanger = 6, recoveryPerCharacter = .95f;
        public float suddenDeathDangerMultiplier = 3, precisionDangerMultiplier = 2;
        public int directiveBonus = 75, cleanTarget = 25, precisionTarget = 12;
        public float speedTarget = 30, directiveSeconds = 12, memoryRevealSeconds = 4;
        public int echoReward = 80;
        public float echoRecovery = 18, echoPenalty = 12, echoSeconds = 14, echoOfferSeconds = 8;
        public float chaosRushScale = .75f, chaosOverloadMultiplier = 2, chaosRecoveryScale = .5f, chaosEchoRewardScale = 1.5f, chaosEchoOfferAt = .3f;
        public float[] botWpm = { 27, 33, 42 };
        public float[] botAccuracy = { .88f, .92f, .96f };
        public float botWpmVariation = .15f, botAccuracyVariation = .02f;
    }

    [Serializable] public class ContentBank
    {
        public string[] classic = {
            "La pantalla se apagó, pero el contador siguió avanzando.",
            "No confíes en la señal. Comprueba primero los registros.",
            "Cada tecla cuenta. Respira y mantén el ritmo.",
            "La puerta sigue cerrada. Una nueva ronda está por comenzar.",
            "Escribe con calma. La precisión también gana carreras."
        };
        public string[] code = { "if (ready) return true;", "score += bonus;", "count = count + 1;" };
        public string[] numbers = { "4821-73-906", "0703-4821", "906 274 831 560" };
        public string[] memory = { "Luz azul.", "La clave duerme.", "Tres luces marcan el canal." };
    }

    public sealed class Competitor
    {
        public readonly string Name;
        public readonly bool Bot;
        public int Correct, Errors, Combo, BestCombo, RoundScore, TotalScore, Cursor, Completed;
        public float Danger, ActiveSeconds;
        public string Prompt="";
        public float MemoryRevealUntil;
        public int Bonus;
        public bool Eliminated { get { return Danger >= 100; } }
        public float Accuracy { get { return Correct + Errors == 0 ? 100 : 100f * Correct / (Correct + Errors); } }
        public float Wpm { get { return ActiveSeconds <= 0 ? 0 : Correct / 5f * 60f / ActiveSeconds; } }
        public bool DirectiveAwarded, EchoAccepted, EchoResolved;
        public int DirectiveStreak, EchoCursor;
        internal int DirectiveStartCorrect, DirectiveStartErrors;
        public float EchoRemaining;
        internal float BotCredit, PausedMemoryReveal;
        internal int WordCorrect;
        internal bool WordHadError;
        public Competitor(string name, bool bot) { Name = name; Bot = bot; }
        internal void Reset()
        {
            Correct = Errors = Combo = BestCombo = RoundScore = Cursor = Completed = 0;
            Bonus=0;
            Danger = ActiveSeconds = BotCredit = 0; WordCorrect = 0; WordHadError = false;
            DirectiveAwarded = EchoAccepted = EchoResolved = false;
            DirectiveStreak = EchoCursor = 0; EchoRemaining = PausedMemoryReveal = 0;
        }
    }

    public sealed class Competition
    {
        public readonly Rules Rules;
        public readonly ContentBank Content;
        public readonly Competitor[] Players;
        public readonly int HumanIndex;
        readonly PromptManager[] prompts=new PromptManager[4];
        public Phase Phase { get; private set; } = Phase.Ready;
        public int Round { get; private set; }
        public RoundMode Mode { get; private set; }
        public float Difficulty => Rules.rounds == 1 ? .5f : Math.Max(0, (Round - 1f) / (Rules.rounds - 1));
        public float Remaining { get; private set; }
        public float RoundDuration { get; private set; }
        public float Elapsed { get { return RoundDuration - Remaining; } }
        public ChaosModifier Chaos { get; private set; }
        public int EchoReward { get { return Chaos == ChaosModifier.EchoStorm ? (int)Math.Round(Rules.echoReward * Rules.chaosEchoRewardScale) : Rules.echoReward; } }
        public Directive ActiveDirective { get; private set; }
        public float DirectiveRemaining { get; private set; }
        public bool EchoOffered { get; private set; }
        public float EchoOfferRemaining { get; private set; }
        public const string EchoText = "NODE-07-RECOVERY";
        public string Text { get {return Players[HumanIndex].Prompt;} }
        public string Target(int index){return Players[index].Prompt;}
        public string LastEvent { get; private set; } = "Preparado para la competencia.";
        readonly Random random;
        readonly ChaosModifier[] chaosOrder;
        int chaosIndex;
        bool directiveIssued, echoIssued;

        public Competition(Rules rules = null, ContentBank content = null, int seed = 4207, int humanIndex=0)
        {
            if(humanIndex<0||humanIndex>3)throw new ArgumentException("Invalid human selection");
            HumanIndex=humanIndex;var names=new[]{"CIPHER","UPLINK","RELAY","VECTOR"};
            Players=names.Select((n,i)=>new Competitor(n,i!=humanIndex)).ToArray();
            for(int i=0;i<4;i++)prompts[i]=new PromptManager(seed);
            Rules = rules ?? new Rules(); Content = content ?? new ContentBank(); random = new Random(seed);
            var chaosRandom = new Random(seed ^ 0x2f6e2b1);
            chaosOrder = new[]{ChaosModifier.Overload,ChaosModifier.Rush,ChaosModifier.EchoStorm,ChaosModifier.SlowRecovery}.OrderBy(_ => chaosRandom.Next()).ToArray();
            if (Rules.rounds < 1 || Rules.roundSeconds <= 0 || Rules.directiveSeconds <= 0 ||
                Rules.errorDanger <= 0 || Rules.recoveryPerCharacter < 0 ||
                Rules.suddenDeathDangerMultiplier < 1 || Rules.precisionDangerMultiplier < 1 ||
                Rules.echoSeconds <= 0 || Rules.echoOfferSeconds <= 0 || Rules.echoRecovery < 0 ||
                Rules.echoPenalty < 0 || Rules.echoReward < 0 || Rules.botWpmVariation < 0 || Rules.botWpmVariation >= 1 || Rules.botAccuracyVariation < 0 ||
                Rules.precisionTarget < 1 || Rules.streakStep < 1 || Rules.maxMultiplier < 1 || Rules.botWpm == null ||
                Rules.botWpm.Length != 3 || Rules.botAccuracy == null || Rules.botAccuracy.Length != 3 ||
                Rules.chaosRushScale <= 0 || Rules.chaosRushScale > 1 || Rules.chaosOverloadMultiplier < 1 ||
                Rules.chaosRecoveryScale < 0 || Rules.chaosRecoveryScale > 1 || Rules.chaosEchoRewardScale < 1 ||
                Rules.chaosEchoOfferAt <= 0 || Rules.chaosEchoOfferAt >= 1)
                throw new ArgumentException("Invalid competition rules");
        }

        public void StartRound(RoundMode mode = RoundMode.Classic)
        {
            if (Phase != Phase.Ready && Phase != Phase.Results) return;
            if (Round >= Rules.rounds) return;
            string[] bank;
            switch (mode)
            {
                case RoundMode.Code: bank = Content.code; break;
                case RoundMode.Numbers: bank = Content.numbers; break;
                case RoundMode.Memory: bank = Content.memory ?? Content.classic; break;
                default: bank = Content.classic; break;
            }
            if (bank == null || bank.Length == 0 || bank.Any(string.IsNullOrWhiteSpace))
                throw new ArgumentException("Empty content bank");

            Round++; Mode = mode;
            Chaos = mode == RoundMode.Chaos ? chaosOrder[chaosIndex++ % chaosOrder.Length] : ChaosModifier.None;
            RoundDuration = Chaos == ChaosModifier.Rush ? Rules.roundSeconds * Rules.chaosRushScale : Rules.roundSeconds;
            Remaining = RoundDuration;
            foreach (var p in Players) p.Reset();
            ActiveDirective = Directive.None; DirectiveRemaining = 0;
            directiveIssued = echoIssued = EchoOffered = false;
            EchoOfferRemaining = 0;
            for (int i = 0; i < Players.Length; i++)
            {
                prompts[i].BeginRound(bank, mode, Difficulty);
                Players[i].Prompt = prompts[i].Next();
                Players[i].MemoryRevealUntil = Rules.memoryRevealSeconds;
            }
            Phase = Phase.Running; LastEvent = "RONDA " + Round + " — " + mode;
        }

        internal float BotWpm(int slot) => Rules.botWpm[slot] * (1 + (2 * Difficulty - 1) * Rules.botWpmVariation);
        internal float BotAccuracy(int slot) => Math.Max(0, Math.Min(1,
            Rules.botAccuracy[slot] + (2 * Difficulty - 1) * Rules.botAccuracyVariation));

        public void Tick(float dt)
        {
            if (Phase != Phase.Running || dt <= 0) return;
            // Small steps keep event and bot simulation stable under different frame rates.
            while (dt > 0 && Phase == Phase.Running)
            {
                float step = Math.Min(dt, .05f); dt -= step; Step(step);
            }
        }

        void Step(float dt)
        {
            dt = Math.Min(dt, Remaining); Remaining = Math.Max(0, Remaining - dt);
            if (EchoOffered)
            {
                EchoOfferRemaining = Math.Max(0, EchoOfferRemaining - dt);
                if (EchoOfferRemaining <= 0) CloseEchoOffer();
            }
            for (int i = 0; i < Players.Length; i++)
            {
                var p = Players[i]; if (p.Eliminated) continue;
                p.ActiveSeconds += dt;
                if (p.EchoAccepted && !p.EchoResolved)
                {
                    p.EchoRemaining = Math.Max(0, p.EchoRemaining - dt);
                    if (p.EchoRemaining <= 0) ResolveEcho(p, false);
                }
                if (!p.Bot) continue;
                int botSlot=i<HumanIndex?i:i-1;
                if (EchoOffered && !p.EchoAccepted && !p.EchoResolved && p.Danger < 50 && botSlot!=0) AcceptEcho(i);
                if (IsMemorizing(p)) continue;
                p.BotCredit += dt * BotWpm(botSlot) * 5 / 60;
                while (p.BotCredit >= 1 && !p.Eliminated)
                {
                    p.BotCredit--;
                    string target = p.EchoAccepted && !p.EchoResolved ? EchoText : p.Prompt;
                    int cursor = p.EchoAccepted && !p.EchoResolved ? p.EchoCursor : p.Cursor;
                    char expected = target[cursor];
                    Input(i, random.NextDouble() < BotAccuracy(botSlot) ? expected : (expected == 'x' ? 'z' : 'x'));
                }
            }
            if (ActiveDirective != Directive.None)
            {
                DirectiveRemaining = Math.Max(0, DirectiveRemaining - dt);
                if (DirectiveRemaining <= 0)
                {
                    foreach (var p in Players)
                    {
                        if (p.Eliminated) continue;
                        if (ActiveDirective == Directive.SpeedCheck && (p.Correct-p.DirectiveStartCorrect)/5f*60/Rules.directiveSeconds >= Rules.speedTarget) AwardDirective(p);
                        if (ActiveDirective == Directive.PrecisionProtocol && p.Errors == p.DirectiveStartErrors &&
                            p.Correct - p.DirectiveStartCorrect >= Rules.precisionTarget) AwardDirective(p);
                    }
                    ActiveDirective = Directive.None;
                }
            }
            if (Remaining <= 0 || Players.All(p => p.Eliminated)) EndRound();
            else
            {
                if (!directiveIssued && Elapsed >= RoundDuration * .2f)
                    BeginDirective((Directive)(1 + (Round - 1) % 3));
                float echoAt = Chaos == ChaosModifier.EchoStorm ? Rules.chaosEchoOfferAt : .55f;
                if (!echoIssued && Elapsed >= RoundDuration * echoAt)
                {
                    echoIssued = true;
                    EchoOfferRemaining = Math.Max(0, Math.Min(Rules.echoOfferSeconds, Remaining - Rules.echoSeconds));
                    EchoOffered = EchoOfferRemaining > 0;
                    if (EchoOffered) LastEvent = "ECHO: reto opcional disponible";
                }
            }
        }

        public void BeginDirective(Directive directive)
        {
            if (Phase != Phase.Running) return;
            directiveIssued = true;
            ActiveDirective = directive; DirectiveRemaining = Rules.directiveSeconds;
            foreach (var p in Players) { p.DirectiveAwarded = false; p.DirectiveStreak = 0; p.DirectiveStartCorrect=p.Correct; p.DirectiveStartErrors=p.Errors; }
            LastEvent = "NULL: " + directive;
        }

        public float CurrentErrorDanger
        {
            get
            {
                float modeMultiplier = Mode == RoundMode.SuddenDeath ? Rules.suddenDeathDangerMultiplier : 1;
                float directiveMultiplier = ActiveDirective == Directive.PrecisionProtocol ? Rules.precisionDangerMultiplier : 1;
                float chaosMultiplier = Chaos == ChaosModifier.Overload ? Rules.chaosOverloadMultiplier : 1;
                return Rules.errorDanger * Math.Max(modeMultiplier, directiveMultiplier) * chaosMultiplier;
            }
        }

        void IncreaseDanger(Competitor player, float amount)
        {
            player.Danger = Math.Min(100, player.Danger + amount);
            if (player.Eliminated) LastEvent = player.Name + " fuera de esta ronda. Vuelve en la siguiente.";
        }

        bool IsMemorizing(Competitor player)
        {
            return Mode == RoundMode.Memory && Elapsed < player.MemoryRevealUntil &&
                (!player.EchoAccepted || player.EchoResolved);
        }

        public bool Input(int index, char typed)
        {
            if (Phase != Phase.Running || index < 0 || index >= Players.Length) return false;
            var p = Players[index]; if (p.Eliminated || IsMemorizing(p)) return false;
            bool echo = p.EchoAccepted && !p.EchoResolved;
            string target = echo ? EchoText : p.Prompt; int cursor = echo ? p.EchoCursor : p.Cursor;
            if (typed != target[cursor])
            {
                p.Errors++; p.Combo = p.DirectiveStreak = 0;
                if (!echo) p.WordHadError = true;
                IncreaseDanger(p, CurrentErrorDanger);
                if (echo && p.Eliminated) ResolveEcho(p, false);
                return false;
            }
            p.Correct++; p.Combo++; p.BestCombo = Math.Max(p.BestCombo, p.Combo); p.DirectiveStreak++;
            p.RoundScore += Rules.characterPoints * Math.Min(Rules.maxMultiplier, 1 + p.Combo / Rules.streakStep);
            float recovery = Rules.recoveryPerCharacter * (Chaos == ChaosModifier.SlowRecovery ? Rules.chaosRecoveryScale : 1);
            p.Danger = Math.Max(0, p.Danger - recovery);
            if (ActiveDirective == Directive.CleanStreak && p.DirectiveStreak >= Rules.cleanTarget) AwardDirective(p);
            if (echo)
            {
                p.EchoCursor++; if (p.EchoCursor >= EchoText.Length) ResolveEcho(p, true);
            }
            else
            {
                if (typed != ' ') p.WordCorrect++;
                if (typed == ' ' || cursor == target.Length - 1)
                {
                    if (p.WordCorrect > 0 && !p.WordHadError) p.RoundScore += Rules.wordBonus;
                    p.WordCorrect = 0;
                    p.WordHadError = false;
                }
                p.Cursor++; if (p.Cursor >= target.Length) { p.Cursor = 0; p.Completed++;p.Prompt=prompts[index].Next();p.MemoryRevealUntil=Elapsed+Rules.memoryRevealSeconds; }
            }
            return true;
        }

        void AwardDirective(Competitor p)
        {
            if (p.Eliminated || p.DirectiveAwarded) return;
            p.DirectiveAwarded = true; p.RoundScore += Rules.directiveBonus;p.Bonus+=Rules.directiveBonus;
            LastEvent = p.Name + ": Directiva NULL cumplida +" + Rules.directiveBonus;
        }
        public bool AcceptEcho(int index)
        {
            if (Phase != Phase.Running || !EchoOffered || index < 0 || index >= Players.Length) return false;
            var p = Players[index]; if (p.Eliminated || p.EchoAccepted || p.EchoResolved) return false;
            if (IsMemorizing(p)) p.PausedMemoryReveal = p.MemoryRevealUntil - Elapsed;
            p.EchoAccepted = true; p.EchoRemaining = Rules.echoSeconds; p.EchoCursor = 0;
            LastEvent = p.Name + " acepta ECHO INTERCEPT"; return true;
        }
        public void IgnoreEcho(int index)
        {
            if (Phase == Phase.Running && EchoOffered && index >= 0 && index < Players.Length && !Players[index].EchoAccepted) Players[index].EchoResolved = true;
        }
        void CloseEchoOffer()
        {
            EchoOffered = false;
            EchoOfferRemaining = 0;
            foreach (var player in Players)
                if (!player.EchoAccepted) player.EchoResolved = true;
        }

        void ResolveEcho(Competitor p, bool success)
        {
            if (!p.EchoAccepted || p.EchoResolved) return;
            p.EchoResolved = true;
            p.EchoRemaining = 0;
            if (p.PausedMemoryReveal > 0)
            {
                p.MemoryRevealUntil = Elapsed + p.PausedMemoryReveal;
                p.PausedMemoryReveal = 0;
            }
            if (p.Eliminated) return;

            if (success)
            {
                p.RoundScore += EchoReward;
                p.Bonus += EchoReward;
                p.Danger = Math.Max(0, p.Danger - Rules.echoRecovery);
                LastEvent = p.Name + " ECHO completado +" + EchoReward;
            }
            else
            {
                LastEvent = p.Name + " ECHO fallido +" + Rules.echoPenalty + " Danger";
                IncreaseDanger(p, Rules.echoPenalty);
            }
        }
        public void EndRound()
        {
            if (Phase != Phase.Running) return;
            if (echoIssued) CloseEchoOffer();
            foreach (var p in Players)
            {
                if (p.EchoAccepted && !p.EchoResolved) ResolveEcho(p, false);
                p.TotalScore += p.RoundScore;
            }
            ActiveDirective = Directive.None;
            DirectiveRemaining = 0;
            Phase = Round >= Rules.rounds ? Phase.Finished : Phase.Results;
            LastEvent = Phase == Phase.Finished ? "THE LAST KEY — " + string.Join(" / ",Winners().Select(p=>p.Name)) : "Resultados de ronda " + Round;
        }
        // Total score always decides victory. Alphabetical ordering only stabilizes tied display rows.
        public Competitor[] Ranking() { return Players.OrderByDescending(p => p.TotalScore + (Phase == Phase.Running ? p.RoundScore : 0)).ThenBy(p => p.Name).ToArray(); }
        public Competitor[] Winners() { int max = Players.Max(p => p.TotalScore); return Players.Where(p => p.TotalScore == max).ToArray(); }
    }
}
