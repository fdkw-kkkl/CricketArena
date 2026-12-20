using System;
using System.Globalization;

namespace CricketArena
{
    // 限制长度和操作数范围。只读取本回合属性快照，不执行脚本或反射。
    internal sealed class MoveFormula
    {
        internal const int Native = -1, Miss = -2, MaxDamage = 99999;
        private readonly string text;
        private readonly Func<string, int> read;
        private int pos;

        private MoveFormula(string formula, Func<string, int> read)
        {
            text = formula.ToLowerInvariant();
            this.read = read;
        }

        internal static bool Valid(string formula) => Evaluate(formula, null, out _);
        internal static bool Evaluate(string formula, Func<string, int> read, out int amount)
        {
            amount = 0;
            if (string.IsNullOrWhiteSpace(formula) || formula.Length > 160) return false;
            try
            {
                var p = new MoveFormula(formula, read);
                decimal result = p.Sum(0) ?? 0m;
                p.Space();
                if (p.pos != p.text.Length) return false;
                amount = (int)Math.Round(Math.Max(0m, Math.Min(MaxDamage, result)), MidpointRounding.AwayFromZero);
                return true;
            }
            catch (FormatException) { return false; }
            catch (ArithmeticException) { return false; }
        }

        private void Space()
        {
            while (pos < text.Length && char.IsWhiteSpace(text[pos])) pos++;
        }

        private bool Eat(char c)
        {
            Space();
            if (pos >= text.Length || text[pos] != c) return false;
            pos++;
            return true;
        }

        private decimal? Sum(int depth)
        {
            decimal? n = Product(depth);
            while (true)
            {
                if (Eat('+')) n += Product(depth);
                else if (Eat('-')) n -= Product(depth);
                else return n;
            }
        }

        private decimal? Product(int depth)
        {
            decimal? n = Atom(depth);
            while (true)
            {
                if (Eat('*')) n *= Atom(depth);
                else if (Eat('/'))
                {
                    var divisor = Atom(depth);
                    if (divisor == 0) throw new DivideByZeroException();
                    n /= divisor;
                }
                else return n;
            }
        }

        private decimal? Atom(int depth)
        {
            if (depth > 16) throw new FormatException();
            if (Eat('-')) return -Atom(depth + 1);
            if (Eat('+')) return Atom(depth + 1);
            if (Eat('('))
            {
                decimal? v = Sum(depth + 1);
                if (!Eat(')')) throw new FormatException();
                return v;
            }
            int start = pos;
            while (pos < text.Length && (char.IsDigit(text[pos]) || text[pos] == '.')) pos++;
            if (pos > start)
                return decimal.Parse(text.Substring(start, pos - start), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture);
            while (pos < text.Length && text[pos] >= 'a' && text[pos] <= 'z') pos++;
            string key = text.Substring(start, pos - start);
            string stat = key.StartsWith("foe", StringComparison.Ordinal) ? key.Substring(3) : key;
            switch (stat)
            {
                case "str": case "sta": case "dex": case "sword": case "fist": case "wpn":
                case "talk": case "def": case "hp": case "mp": break;
                case "lv": if (key != "lv") throw new FormatException(); break;
                default: throw new FormatException();
            }
            // 校验时保留未知数，实战时按本回合属性检查除零。
            return read?.Invoke(key);
        }
    }
}
