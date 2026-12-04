using System;
using System.Collections.Generic;
using System.Linq;
using System.Globalization;

namespace LastKey.Core
{
    // A round consumes each entry at most once and deprioritizes the previous opening entries.
    public sealed class PromptManager
    {
        readonly Random random;
        readonly Queue<string> recent=new Queue<string>();
        readonly Queue<string> bag=new Queue<string>();
        readonly HashSet<string> used=new HashSet<string>();
        int fallback;
        RoundMode mode;
        public PromptManager(int seed){random=new Random(seed);}
        public void BeginRound(string[] bank, RoundMode mode = RoundMode.Classic, float difficulty = 0)
        {
            if(bank==null||bank.Length==0||bank.Any(string.IsNullOrWhiteSpace))throw new ArgumentException("Empty content bank");
            this.mode = mode;
            used.Clear();bag.Clear();
            var sorted = bank.Distinct().OrderBy(s => s.Length).ToArray();
            int bands = Math.Min(5, sorted.Length);
            int preferred = (int)Math.Round(Math.Max(0, Math.Min(1, difficulty)) * (bands - 1));
            // Start in this round's length band, then use nearby bands when it runs out.
            foreach (int band in Enumerable.Range(0, bands).OrderBy(b => Math.Abs(b - preferred)))
            {
                int start = band * sorted.Length / bands;
                int end = (band + 1) * sorted.Length / bands;
                var chunk = sorted.Skip(start).Take(end - start).OrderBy(_ => random.Next()).ToArray();
                foreach (var text in chunk.Where(s => !recent.Contains(s)).Concat(chunk.Where(s => recent.Contains(s))))
                    bag.Enqueue(text);
            }
            recent.Clear();
            foreach (var text in bag.Take(5)) recent.Enqueue(text);
        }
        string Fallback()
        {
            string id = (++fallback).ToString(CultureInfo.InvariantCulture);
            switch (mode)
            {
                case RoundMode.Code: return "buffer[" + id + "] = signal;";
                case RoundMode.Numbers: return "906-" + fallback.ToString("D6", CultureInfo.InvariantCulture) + "-274";
                case RoundMode.Memory: return "Memoriza la clave " + id + ".";
                case RoundMode.SuddenDeath: return "Señal " + id + ". Cada tecla cuenta.";
                case RoundMode.Chaos: return "Caos " + id + ": adapta el ritmo y sigue la señal.";
                default: return "Registro " + id + ": conserva el ritmo y verifica cada tecla.";
            }
        }

        public string Next()
        {
            string text;
            do { text = bag.Count > 0 ? bag.Dequeue() : Fallback(); } while (!used.Add(text));
            return text;
        }
    }
}
