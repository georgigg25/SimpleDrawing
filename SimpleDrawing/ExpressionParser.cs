using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace SimpleDrawing
{
    /// <summary>
    /// Грешка при разбор или изчисляване на израз.
    /// </summary>
    public class ExpressionException : Exception
    {
        public ExpressionException(string message) : base(message) { }
    }

    /// <summary>
    /// Контекст, в който се изчислява израз: стойности на променливите и параметрите на симулацията.
    /// </summary>
    public interface IEvalContext
    {
        /// <summary>Връща стойността на променлива (запас, поток, коефициент).</summary>
        bool TryGetVariable(string name, out double value);
        double Time { get; }
        double DT { get; }
        double StartTime { get; }
        double StopTime { get; }
    }

    #region Синтактично дърво

    public abstract class ExprNode
    {
        public abstract double Eval(IEvalContext ctx);
        public virtual void CollectVariables(List<string> result) { }
    }

    public class NumberNode : ExprNode
    {
        private double _value;
        public NumberNode(double value) { _value = value; }
        public override double Eval(IEvalContext ctx) { return _value; }
    }

    public class VariableNode : ExprNode
    {
        private string _name;
        public string Name { get { return _name; } }
        public VariableNode(string name) { _name = name; }

        public override double Eval(IEvalContext ctx)
        {
            double value;
            if (ctx.TryGetVariable(_name, out value))
                return value;

            // Вградени "променливи" на Stella (ако няма елемент на модела със същото име)
            switch (_name)
            {
                case "time": return ctx.Time;
                case "dt": return ctx.DT;
                case "starttime": return ctx.StartTime;
                case "stoptime": return ctx.StopTime;
                case "pi": return Math.PI;
                case "e": return Math.E;
            }
            throw new ExpressionException("Unknown variable '" + _name + "'");
        }

        public override void CollectVariables(List<string> result)
        {
            if (!result.Contains(_name)) result.Add(_name);
        }
    }

    public class UnaryNode : ExprNode
    {
        private string _op;
        private ExprNode _child;
        public UnaryNode(string op, ExprNode child) { _op = op; _child = child; }

        public override double Eval(IEvalContext ctx)
        {
            double v = _child.Eval(ctx);
            switch (_op)
            {
                case "-": return -v;
                case "NOT": return v != 0 ? 0 : 1;
                default: return v;
            }
        }

        public override void CollectVariables(List<string> result) { _child.CollectVariables(result); }
    }

    public class BinaryNode : ExprNode
    {
        private string _op;
        private ExprNode _left, _right;
        public BinaryNode(string op, ExprNode left, ExprNode right) { _op = op; _left = left; _right = right; }

        public override double Eval(IEvalContext ctx)
        {
            // AND / OR се изчисляват "накъсо"
            if (_op == "AND")
                return (_left.Eval(ctx) != 0 && _right.Eval(ctx) != 0) ? 1 : 0;
            if (_op == "OR")
                return (_left.Eval(ctx) != 0 || _right.Eval(ctx) != 0) ? 1 : 0;

            double a = _left.Eval(ctx);
            double b = _right.Eval(ctx);
            switch (_op)
            {
                case "+": return a + b;
                case "-": return a - b;
                case "*": return a * b;
                case "/":
                    if (b == 0) throw new ExpressionException("Division by zero");
                    return a / b;
                case "^": return Math.Pow(a, b);
                case "=": return a == b ? 1 : 0;
                case "<>": return a != b ? 1 : 0;
                case "<": return a < b ? 1 : 0;
                case ">": return a > b ? 1 : 0;
                case "<=": return a <= b ? 1 : 0;
                case ">=": return a >= b ? 1 : 0;
            }
            throw new ExpressionException("Unknown operator '" + _op + "'");
        }

        public override void CollectVariables(List<string> result)
        {
            _left.CollectVariables(result);
            _right.CollectVariables(result);
        }
    }

    public class IfNode : ExprNode
    {
        private ExprNode _cond, _then, _else;
        public IfNode(ExprNode cond, ExprNode thenPart, ExprNode elsePart) { _cond = cond; _then = thenPart; _else = elsePart; }

        public override double Eval(IEvalContext ctx)
        {
            return _cond.Eval(ctx) != 0 ? _then.Eval(ctx) : _else.Eval(ctx);
        }

        public override void CollectVariables(List<string> result)
        {
            _cond.CollectVariables(result);
            _then.CollectVariables(result);
            _else.CollectVariables(result);
        }
    }

    public class FunctionNode : ExprNode
    {
        private string _name;
        private List<ExprNode> _args;
        private Random _random; // за RANDOM / NORMAL (със seed - възпроизводими резултати)

        public FunctionNode(string name, List<ExprNode> args)
        {
            _name = name;
            _args = args;
            BuiltinFunctions.CheckArity(name, args.Count);
        }

        public override void CollectVariables(List<string> result)
        {
            foreach (ExprNode a in _args) a.CollectVariables(result);
        }

        private double Arg(IEvalContext ctx, int i) { return _args[i].Eval(ctx); }

        private Random GetRandom(IEvalContext ctx, int seedIndex)
        {
            if (_random == null)
            {
                if (_args.Count > seedIndex)
                    _random = new Random((int)Arg(ctx, seedIndex));
                else
                    _random = new Random();
            }
            return _random;
        }

        public override double Eval(IEvalContext ctx)
        {
            int n = _args.Count;
            switch (_name)
            {
                // Математически
                case "ABS": return Math.Abs(Arg(ctx, 0));
                case "EXP": return Math.Exp(Arg(ctx, 0));
                case "LOGN":
                    {
                        double x = Arg(ctx, 0);
                        if (x <= 0) throw new ExpressionException("LOGN argument must be positive (got " + x + ")");
                        return Math.Log(x);
                    }
                case "LOG10":
                    {
                        double x = Arg(ctx, 0);
                        if (x <= 0) throw new ExpressionException("LOG10 argument must be positive (got " + x + ")");
                        return Math.Log10(x);
                    }
                case "SQRT":
                    {
                        double x = Arg(ctx, 0);
                        if (x < 0) throw new ExpressionException("SQRT argument must not be negative (got " + x + ")");
                        return Math.Sqrt(x);
                    }
                case "INT": return Math.Floor(Arg(ctx, 0));
                case "ROUND": return Math.Round(Arg(ctx, 0), MidpointRounding.AwayFromZero);
                case "MOD":
                    {
                        double a = Arg(ctx, 0), b = Arg(ctx, 1);
                        if (b == 0) throw new ExpressionException("MOD by zero");
                        return a - b * Math.Floor(a / b);
                    }
                case "POWER": return Math.Pow(Arg(ctx, 0), Arg(ctx, 1));
                case "MIN":
                    {
                        double r = Arg(ctx, 0);
                        for (int i = 1; i < n; i++) r = Math.Min(r, Arg(ctx, i));
                        return r;
                    }
                case "MAX":
                    {
                        double r = Arg(ctx, 0);
                        for (int i = 1; i < n; i++) r = Math.Max(r, Arg(ctx, i));
                        return r;
                    }
                case "SUM":
                    {
                        double r = 0;
                        for (int i = 0; i < n; i++) r += Arg(ctx, i);
                        return r;
                    }
                case "MEAN":
                    {
                        double r = 0;
                        for (int i = 0; i < n; i++) r += Arg(ctx, i);
                        return r / n;
                    }
                case "PCT": return Arg(ctx, 0) * 100.0;

                // Тригонометрични
                case "SIN": return Math.Sin(Arg(ctx, 0));
                case "COS": return Math.Cos(Arg(ctx, 0));
                case "TAN": return Math.Tan(Arg(ctx, 0));
                case "ARCSIN": return Math.Asin(Arg(ctx, 0));
                case "ARCCOS": return Math.Acos(Arg(ctx, 0));
                case "ARCTAN": return Math.Atan(Arg(ctx, 0));
                case "SINWAVE":
                    {
                        double period = Arg(ctx, 1);
                        if (period == 0) throw new ExpressionException("SINWAVE period must not be 0");
                        return Arg(ctx, 0) * Math.Sin(2 * Math.PI * ctx.Time / period);
                    }
                case "COSWAVE":
                case "COSWAV":
                    {
                        double period = Arg(ctx, 1);
                        if (period == 0) throw new ExpressionException("COSWAVE period must not be 0");
                        return Arg(ctx, 0) * Math.Cos(2 * Math.PI * ctx.Time / period);
                    }

                // Тестови входове
                case "STEP":
                    return ctx.Time >= Arg(ctx, 1) - ctx.DT * 1e-6 ? Arg(ctx, 0) : 0;
                case "RAMP":
                    {
                        double start = n > 1 ? Arg(ctx, 1) : ctx.StartTime;
                        return ctx.Time > start ? Arg(ctx, 0) * (ctx.Time - start) : 0;
                    }
                case "PULSE":
                    {
                        double volume = Arg(ctx, 0);
                        double first = n > 1 ? Arg(ctx, 1) : ctx.StartTime;
                        double interval = n > 2 ? Arg(ctx, 2) : ctx.DT;
                        double eps = ctx.DT * 1e-6;
                        double t = ctx.Time;
                        if (t < first - eps) return 0;
                        bool fire;
                        if (interval <= 0)
                            fire = Math.Abs(t - first) < ctx.DT / 2;
                        else
                        {
                            double k = Math.Round((t - first) / interval);
                            fire = Math.Abs(t - (first + k * interval)) < ctx.DT / 2;
                        }
                        return fire ? volume / ctx.DT : 0;
                    }

                // Логически
                case "IF_FUNC": // IF(условие, а, б) - алтернативен запис
                    return Arg(ctx, 0) != 0 ? Arg(ctx, 1) : Arg(ctx, 2);

                // Статистически
                case "RANDOM":
                    {
                        double min = Arg(ctx, 0), max = Arg(ctx, 1);
                        return min + GetRandom(ctx, 2).NextDouble() * (max - min);
                    }
                case "NORMAL":
                    {
                        double mean = Arg(ctx, 0), sd = Arg(ctx, 1);
                        Random r = GetRandom(ctx, 2);
                        // Box-Muller
                        double u1 = 1.0 - r.NextDouble();
                        double u2 = r.NextDouble();
                        double z = Math.Sqrt(-2.0 * Math.Log(u1)) * Math.Sin(2.0 * Math.PI * u2);
                        return mean + sd * z;
                    }

                // Специални
                case "TIME": return ctx.Time;
                case "DT": return ctx.DT;
                case "STARTTIME": return ctx.StartTime;
                case "STOPTIME": return ctx.StopTime;
                case "PI": return Math.PI;
            }
            throw new ExpressionException("Unknown function '" + _name + "'");
        }
    }

    #endregion

    /// <summary>
    /// Описание на вградените функции (използва се и в прозореца Help -> Functions).
    /// </summary>
    public static class BuiltinFunctions
    {
        // име -> {минимален брой аргументи, максимален брой (-1 = неограничен), описание}
        private static readonly Dictionary<string, object[]> _functions = CreateTable();

        private static Dictionary<string, object[]> CreateTable()
        {
            Dictionary<string, object[]> t = new Dictionary<string, object[]>();
            t.Add("ABS", new object[] { 1, 1, "ABS(x) - absolute value" });
            t.Add("EXP", new object[] { 1, 1, "EXP(x) - e raised to the power x" });
            t.Add("LOGN", new object[] { 1, 1, "LOGN(x) - natural logarithm" });
            t.Add("LOG10", new object[] { 1, 1, "LOG10(x) - base 10 logarithm" });
            t.Add("SQRT", new object[] { 1, 1, "SQRT(x) - square root" });
            t.Add("INT", new object[] { 1, 1, "INT(x) - largest integer <= x" });
            t.Add("ROUND", new object[] { 1, 1, "ROUND(x) - rounds to the nearest integer" });
            t.Add("MOD", new object[] { 2, 2, "MOD(x, m) - remainder of x / m" });
            t.Add("POWER", new object[] { 2, 2, "POWER(x, y) - x raised to y (same as x^y)" });
            t.Add("MIN", new object[] { 1, -1, "MIN(a, b, ...) - smallest value" });
            t.Add("MAX", new object[] { 1, -1, "MAX(a, b, ...) - largest value" });
            t.Add("SUM", new object[] { 1, -1, "SUM(a, b, ...) - sum of the values" });
            t.Add("MEAN", new object[] { 1, -1, "MEAN(a, b, ...) - average of the values" });
            t.Add("PCT", new object[] { 1, 1, "PCT(x) - x * 100" });
            t.Add("SIN", new object[] { 1, 1, "SIN(x) - sine (radians)" });
            t.Add("COS", new object[] { 1, 1, "COS(x) - cosine (radians)" });
            t.Add("TAN", new object[] { 1, 1, "TAN(x) - tangent (radians)" });
            t.Add("ARCSIN", new object[] { 1, 1, "ARCSIN(x) - arc sine" });
            t.Add("ARCCOS", new object[] { 1, 1, "ARCCOS(x) - arc cosine" });
            t.Add("ARCTAN", new object[] { 1, 1, "ARCTAN(x) - arc tangent" });
            t.Add("SINWAVE", new object[] { 2, 2, "SINWAVE(amplitude, period) - amplitude*SIN(2*PI*TIME/period)" });
            t.Add("COSWAVE", new object[] { 2, 2, "COSWAVE(amplitude, period) - amplitude*COS(2*PI*TIME/period)" });
            t.Add("COSWAV", new object[] { 2, 2, null });
            t.Add("STEP", new object[] { 2, 2, "STEP(height, time) - 0 before time, height after" });
            t.Add("RAMP", new object[] { 1, 2, "RAMP(slope [, time]) - slope*(TIME - time) after time" });
            t.Add("PULSE", new object[] { 1, 3, "PULSE(volume [, first, interval]) - volume/DT at pulse times" });
            t.Add("RANDOM", new object[] { 2, 3, "RANDOM(min, max [, seed]) - uniform random number" });
            t.Add("NORMAL", new object[] { 2, 3, "NORMAL(mean, std_dev [, seed]) - normally distributed random number" });
            t.Add("IF_FUNC", new object[] { 3, 3, null });
            t.Add("TIME", new object[] { 0, 0, "TIME - current simulation time" });
            t.Add("DT", new object[] { 0, 0, "DT - simulation time step" });
            t.Add("STARTTIME", new object[] { 0, 0, "STARTTIME - start time of the simulation" });
            t.Add("STOPTIME", new object[] { 0, 0, "STOPTIME - stop time of the simulation" });
            t.Add("PI", new object[] { 0, 0, "PI - 3.14159..." });
            return t;
        }

        public static bool IsFunction(string upperName)
        {
            return _functions.ContainsKey(upperName);
        }

        public static void CheckArity(string upperName, int count)
        {
            object[] def;
            if (!_functions.TryGetValue(upperName, out def))
                throw new ExpressionException("Unknown function '" + upperName + "'");
            int min = (int)def[0], max = (int)def[1];
            if (count < min || (max >= 0 && count > max))
            {
                string expected = (max == min) ? min.ToString() : (max < 0 ? "at least " + min : min + " to " + max);
                throw new ExpressionException("Function " + upperName + " expects " + expected + " argument(s), got " + count);
            }
        }

        public static string GetHelpText()
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("OPERATORS (by priority, low to high):");
            sb.AppendLine("  IF condition THEN a ELSE b");
            sb.AppendLine("  OR    AND    NOT");
            sb.AppendLine("  =  <>  <  >  <=  >=");
            sb.AppendLine("  +  -");
            sb.AppendLine("  *  /");
            sb.AppendLine("  ^  (power), unary minus");
            sb.AppendLine();
            sb.AppendLine("Decimal separator is '.', arguments are separated by ','.");
            sb.AppendLine("Names are not case sensitive; spaces in names are replaced by '_'.");
            sb.AppendLine();
            sb.AppendLine("BUILTIN FUNCTIONS:");
            foreach (KeyValuePair<string, object[]> f in _functions)
            {
                if (f.Value[2] != null)
                    sb.AppendLine("  " + (string)f.Value[2]);
            }
            sb.AppendLine();
            sb.AppendLine("EXAMPLES:");
            sb.AppendLine("  rabbits*birth_rate");
            sb.AppendLine("  IF TIME > 10 THEN 5 ELSE 0");
            sb.AppendLine("  100 + STEP(50, 5) + PULSE(20, 3, 4)");
            sb.AppendLine("  MAX(0, food - consumption) * LOGN(1 + population)");
            return sb.ToString();
        }
    }

    /// <summary>
    /// Рекурсивен низходящ парсер на изрази в стил Stella.
    /// Граматика:
    ///   expr    := IF expr THEN expr ELSE expr | or
    ///   or      := and (OR and)*
    ///   and     := not (AND not)*
    ///   not     := NOT not | cmp
    ///   cmp     := add [(= | &lt;&gt; | &lt; | &gt; | &lt;= | &gt;=) add]
    ///   add     := mul ((+|-) mul)*
    ///   mul     := unary ((*|/) unary)*
    ///   unary   := (-|+) unary | power
    ///   power   := primary [^ unary]
    ///   primary := number | name | name '(' args ')' | '(' expr ')' | IF ...
    /// </summary>
    public class ExpressionParser
    {
        private enum TokenType { Number, Name, Op, LParen, RParen, Comma, End }

        private class Token
        {
            public TokenType Type;
            public string Text;
            public double Number;
            public int Position;
        }

        private List<Token> _tokens;
        private int _pos;

        public static ExprNode Parse(string text)
        {
            if (text == null || text.Trim().Length == 0)
                throw new ExpressionException("Empty expression");
            ExpressionParser p = new ExpressionParser();
            p._tokens = Tokenize(text);
            p._pos = 0;
            ExprNode node = p.ParseExpr();
            if (p.Current.Type != TokenType.End)
                throw new ExpressionException("Unexpected '" + p.Current.Text + "' at position " + (p.Current.Position + 1));
            return node;
        }

        /// <summary>Нормализира име на елемент: малки букви, интервалите стават '_'.</summary>
        public static string NormalizeName(string name)
        {
            if (name == null) return "";
            StringBuilder sb = new StringBuilder();
            foreach (char c in name.Trim())
                sb.Append(char.IsWhiteSpace(c) ? '_' : char.ToLowerInvariant(c));
            return sb.ToString();
        }

        public static bool IsValidName(string name)
        {
            string n = NormalizeName(name);
            if (n.Length == 0) return false;
            if (!(char.IsLetter(n[0]) || n[0] == '_')) return false;
            foreach (char c in n)
                if (!(char.IsLetterOrDigit(c) || c == '_')) return false;
            string upper = n.ToUpperInvariant();
            if (upper == "IF" || upper == "THEN" || upper == "ELSE" || upper == "AND" || upper == "OR" || upper == "NOT")
                return false;
            return true;
        }

        #region Tokenizer

        private static List<Token> Tokenize(string s)
        {
            List<Token> tokens = new List<Token>();
            int i = 0;
            while (i < s.Length)
            {
                char c = s[i];
                if (char.IsWhiteSpace(c)) { i++; continue; }

                Token t = new Token();
                t.Position = i;

                if (char.IsDigit(c) || (c == '.' && i + 1 < s.Length && char.IsDigit(s[i + 1])))
                {
                    int start = i;
                    while (i < s.Length && (char.IsDigit(s[i]) || s[i] == '.')) i++;
                    if (i < s.Length && (s[i] == 'e' || s[i] == 'E'))
                    {
                        int save = i;
                        i++;
                        if (i < s.Length && (s[i] == '+' || s[i] == '-')) i++;
                        if (i < s.Length && char.IsDigit(s[i]))
                            while (i < s.Length && char.IsDigit(s[i])) i++;
                        else
                            i = save; // не е експонента, а напр. име
                    }
                    t.Type = TokenType.Number;
                    t.Text = s.Substring(start, i - start);
                    if (!double.TryParse(t.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out t.Number))
                        throw new ExpressionException("Invalid number '" + t.Text + "' at position " + (start + 1));
                }
                else if (char.IsLetter(c) || c == '_')
                {
                    int start = i;
                    while (i < s.Length && (char.IsLetterOrDigit(s[i]) || s[i] == '_')) i++;
                    t.Type = TokenType.Name;
                    t.Text = s.Substring(start, i - start);
                }
                else if (c == '(') { t.Type = TokenType.LParen; t.Text = "("; i++; }
                else if (c == ')') { t.Type = TokenType.RParen; t.Text = ")"; i++; }
                else if (c == ',' || c == ';') { t.Type = TokenType.Comma; t.Text = ","; i++; }
                else if (c == '<' || c == '>')
                {
                    t.Type = TokenType.Op;
                    if (i + 1 < s.Length && (s[i + 1] == '=' || (c == '<' && s[i + 1] == '>')))
                    {
                        t.Text = s.Substring(i, 2);
                        i += 2;
                    }
                    else
                    {
                        t.Text = c.ToString();
                        i++;
                    }
                }
                else if ("+-*/^=".IndexOf(c) >= 0)
                {
                    t.Type = TokenType.Op;
                    t.Text = c.ToString();
                    i++;
                    // "==" се приема като "="
                    if (c == '=' && i < s.Length && s[i] == '=') i++;
                }
                else
                    throw new ExpressionException("Unexpected character '" + c + "' at position " + (i + 1));

                tokens.Add(t);
            }
            Token end = new Token();
            end.Type = TokenType.End;
            end.Text = "end of expression";
            end.Position = s.Length;
            tokens.Add(end);
            return tokens;
        }

        #endregion

        #region Parser

        private Token Current { get { return _tokens[_pos]; } }

        private bool IsKeyword(string keyword)
        {
            return Current.Type == TokenType.Name && string.Compare(Current.Text, keyword, StringComparison.OrdinalIgnoreCase) == 0;
        }

        private bool IsOp(string op)
        {
            return Current.Type == TokenType.Op && Current.Text == op;
        }

        private void Expect(TokenType type, string what)
        {
            if (Current.Type != type)
                throw new ExpressionException("Expected " + what + " but found '" + Current.Text + "' at position " + (Current.Position + 1));
            _pos++;
        }

        private void ExpectKeyword(string keyword)
        {
            if (!IsKeyword(keyword))
                throw new ExpressionException("Expected " + keyword + " but found '" + Current.Text + "' at position " + (Current.Position + 1));
            _pos++;
        }

        private ExprNode ParseExpr()
        {
            // IF ... THEN ... ELSE се разпознава в ParsePrimary
            return ParseOr();
        }

        private ExprNode ParseIf()
        {
            ExpectKeyword("IF");
            ExprNode cond = ParseExpr();
            ExpectKeyword("THEN");
            ExprNode a = ParseExpr();
            ExpectKeyword("ELSE");
            ExprNode b = ParseExpr();
            return new IfNode(cond, a, b);
        }

        private ExprNode ParseOr()
        {
            ExprNode left = ParseAnd();
            while (IsKeyword("OR"))
            {
                _pos++;
                left = new BinaryNode("OR", left, ParseAnd());
            }
            return left;
        }

        private ExprNode ParseAnd()
        {
            ExprNode left = ParseNot();
            while (IsKeyword("AND"))
            {
                _pos++;
                left = new BinaryNode("AND", left, ParseNot());
            }
            return left;
        }

        private ExprNode ParseNot()
        {
            if (IsKeyword("NOT"))
            {
                _pos++;
                return new UnaryNode("NOT", ParseNot());
            }
            return ParseCompare();
        }

        private ExprNode ParseCompare()
        {
            ExprNode left = ParseAdd();
            if (Current.Type == TokenType.Op)
            {
                string op = Current.Text;
                if (op == "=" || op == "<>" || op == "<" || op == ">" || op == "<=" || op == ">=")
                {
                    _pos++;
                    left = new BinaryNode(op, left, ParseAdd());
                }
            }
            return left;
        }

        private ExprNode ParseAdd()
        {
            ExprNode left = ParseMul();
            while (IsOp("+") || IsOp("-"))
            {
                string op = Current.Text;
                _pos++;
                left = new BinaryNode(op, left, ParseMul());
            }
            return left;
        }

        private ExprNode ParseMul()
        {
            ExprNode left = ParseUnary();
            while (IsOp("*") || IsOp("/"))
            {
                string op = Current.Text;
                _pos++;
                left = new BinaryNode(op, left, ParseUnary());
            }
            return left;
        }

        private ExprNode ParseUnary()
        {
            if (IsOp("-"))
            {
                _pos++;
                return new UnaryNode("-", ParseUnary());
            }
            if (IsOp("+"))
            {
                _pos++;
                return ParseUnary();
            }
            return ParsePower();
        }

        private ExprNode ParsePower()
        {
            ExprNode b = ParsePrimary();
            if (IsOp("^"))
            {
                _pos++;
                return new BinaryNode("^", b, ParseUnary()); // дясно асоциативно
            }
            return b;
        }

        private ExprNode ParsePrimary()
        {
            Token t = Current;
            switch (t.Type)
            {
                case TokenType.Number:
                    _pos++;
                    return new NumberNode(t.Number);

                case TokenType.LParen:
                    {
                        _pos++;
                        ExprNode e = ParseExpr();
                        Expect(TokenType.RParen, "')'");
                        return e;
                    }

                case TokenType.Name:
                    {
                        if (IsKeyword("IF"))
                        {
                            // IF( cond, a, b ) или IF cond THEN a ELSE b
                            if (_tokens[_pos + 1].Type == TokenType.LParen && LooksLikeIfFunction())
                            {
                                _pos++;
                                return new FunctionNode("IF_FUNC", ParseArguments());
                            }
                            return ParseIf();
                        }
                        if (IsKeyword("THEN") || IsKeyword("ELSE") || IsKeyword("AND") || IsKeyword("OR"))
                            throw new ExpressionException("Unexpected '" + t.Text + "' at position " + (t.Position + 1));

                        _pos++;
                        string upper = t.Text.ToUpperInvariant();
                        if (Current.Type == TokenType.LParen)
                        {
                            if (!BuiltinFunctions.IsFunction(upper))
                                throw new ExpressionException("Unknown function '" + t.Text + "' at position " + (t.Position + 1));
                            return new FunctionNode(upper, ParseArguments());
                        }
                        return new VariableNode(NormalizeName(t.Text));
                    }
            }
            throw new ExpressionException("Unexpected '" + t.Text + "' at position " + (t.Position + 1));
        }

        /// <summary>Проверява дали "IF(" е функционален запис IF(a,b,c), т.е. има запетая на първо ниво в скобите.</summary>
        private bool LooksLikeIfFunction()
        {
            int depth = 0;
            for (int i = _pos + 1; i < _tokens.Count; i++)
            {
                TokenType tt = _tokens[i].Type;
                if (tt == TokenType.LParen) depth++;
                else if (tt == TokenType.RParen)
                {
                    depth--;
                    if (depth == 0) return false;
                }
                else if (tt == TokenType.Comma && depth == 1) return true;
                else if (tt == TokenType.End) return false;
            }
            return false;
        }

        private List<ExprNode> ParseArguments()
        {
            List<ExprNode> args = new List<ExprNode>();
            Expect(TokenType.LParen, "'('");
            if (Current.Type == TokenType.RParen)
            {
                _pos++;
                return args;
            }
            while (true)
            {
                args.Add(ParseExpr());
                if (Current.Type == TokenType.Comma)
                {
                    _pos++;
                    continue;
                }
                Expect(TokenType.RParen, "')' or ','");
                return args;
            }
        }

        #endregion
    }
}
