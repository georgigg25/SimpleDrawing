﻿using System;
using System.Collections.Generic;
using System.Text;

namespace SimpleDrawing
{
    /// <summary>
    /// Параметри на симулацията (Run Specs в Stella).
    /// </summary>
    public class SimulationSettings
    {
        public double StartTime = 0;
        public double StopTime = 12;
        public double DT = 1;
        public bool RungeKutta = false; // false = Euler, true = Runge-Kutta 4
    }

    /// <summary>
    /// Резултатите за един участник в модела.
    /// </summary>
    [Serializable()]
    public class SeriesData
    {
        public string Name;
        public string Kind; // "Stock", "Flow", "Coefficient"
        public List<double> Values = new List<double>();

        public SeriesData(string name, string kind)
        {
            Name = name;
            Kind = kind;
        }
    }

    /// <summary>
    /// Резултат от симулацията: времената и стойностите на всички участници.
    /// </summary>
    [Serializable()]
    public class SimulationResult
    {
        public List<double> Time = new List<double>();
        public List<SeriesData> Series = new List<SeriesData>();
        public string Method = "Euler";
        public double DT = 1;

        public SeriesData Find(string name)
        {
            string n = ExpressionParser.NormalizeName(name);
            foreach (SeriesData s in Series)
                if (ExpressionParser.NormalizeName(s.Name) == n) return s;
            return null;
        }
    }

    /// <summary>
    /// Системно-динамичен симулатор: запаси (Stock), потоци (Flow) и коефициенти (Coefficient).
    ///   Stock(t) = Stock(t - dt) + (Inflow - Outflow) * dt
    /// Потоците и коефициентите се преизчисляват на всяка стъпка (в правилния ред на зависимостите).
    /// </summary>
    public static class Simulation
    {
        #region Model description

        private class StockDef
        {
            public string Key;
            public string Name;
            public double Initial;
            public string Inflow;  // нормализирано име или null
            public string Outflow; // нормализирано име или null
        }

        private class AuxDef
        {
            public string Key;
            public string Name;
            public string Kind;
            public string Formula;
            public ExprNode Expr;
        }

        private class Model
        {
            public List<StockDef> Stocks = new List<StockDef>();
            public Dictionary<string, AuxDef> Aux = new Dictionary<string, AuxDef>();
            public List<AuxDef> AuxOrder = new List<AuxDef>();
        }

        private static Model BuildModel(List<IDrawable> items)
        {
            Model m = new Model();
            Dictionary<string, string> names = new Dictionary<string, string>(); // key -> вид

            foreach (IDrawable item in items)
            {
                Stock stock = item as Stock;
                Flow flow = item as Flow;
                Coefficient coef = item as Coefficient;

                string name = null, kind = null;
                if (stock != null) { name = stock.Name; kind = "Stock"; }
                else if (flow != null) { name = flow.Name; kind = "Flow"; }
                else if (coef != null) { name = coef.Name; kind = "Coefficient"; }
                else continue;

                if (name == null || name.Trim().Length == 0)
                    throw new ExpressionException("A " + kind.ToLower() + " has no name. Double-click it and enter a name.");
                if (!ExpressionParser.IsValidName(name))
                    throw new ExpressionException("Invalid name '" + name + "'. Use letters, digits and '_' (must start with a letter).");

                string key = ExpressionParser.NormalizeName(name);
                if (names.ContainsKey(key))
                    throw new ExpressionException("The name '" + name + "' is used more than once.");
                names.Add(key, kind);

                if (stock != null)
                {
                    StockDef s = new StockDef();
                    s.Key = key;
                    s.Name = name;
                    s.Initial = Convert.ToDouble(stock["INITIAL_VALUE"]);
                    // потокът трябва да е още на работното поле (може да е бил изтрит)
                    s.Inflow = (stock.InFlow != null && items.Contains(stock.InFlow)) ? ExpressionParser.NormalizeName(stock.InFlow.Name) : null;
                    s.Outflow = (stock.OutFlow != null && items.Contains(stock.OutFlow)) ? ExpressionParser.NormalizeName(stock.OutFlow.Name) : null;
                    m.Stocks.Add(s);
                }
                else
                {
                    AuxDef a = new AuxDef();
                    a.Key = key;
                    a.Name = name;
                    a.Kind = kind;
                    a.Formula = flow != null ? flow.Forumla : coef.Formula;
                    if (a.Formula == null || a.Formula.Trim().Length == 0)
                        throw new ExpressionException(kind + " '" + name + "' has no formula. Double-click it and enter one.");
                    try
                    {
                        a.Expr = ExpressionParser.Parse(a.Formula);
                    }
                    catch (ExpressionException ex)
                    {
                        throw new ExpressionException(kind + " '" + name + "': " + ex.Message);
                    }
                    m.Aux.Add(key, a);
                    m.AuxOrder.Add(a);
                }
            }

            if (m.Stocks.Count == 0 && m.Aux.Count == 0)
                throw new ExpressionException("The model is empty. Add stocks, flows and coefficients first.");

            return m;
        }

        #endregion

        #region Evaluation context

        /// <summary>
        /// Контекст за една точка от времето: стойностите на запасите са фиксирани,
        /// потоците и коефициентите се изчисляват при поискване и се кешират.
        /// </summary>
        private class StepContext : IEvalContext
        {
            private Model _model;
            private Dictionary<string, double> _stocks;
            private Dictionary<string, double> _cache = new Dictionary<string, double>();
            private List<string> _evaluating = new List<string>();
            private double _time, _dt, _start, _stop;

            public StepContext(Model model, Dictionary<string, double> stocks, double time, SimulationSettings s)
            {
                _model = model;
                _stocks = stocks;
                _time = time;
                _dt = s.DT;
                _start = s.StartTime;
                _stop = s.StopTime;
            }

            public double Time { get { return _time; } }
            public double DT { get { return _dt; } }
            public double StartTime { get { return _start; } }
            public double StopTime { get { return _stop; } }

            public bool TryGetVariable(string name, out double value)
            {
                if (_stocks.TryGetValue(name, out value))
                    return true;

                AuxDef aux;
                if (!_model.Aux.TryGetValue(name, out aux))
                    return false;

                if (_cache.TryGetValue(name, out value))
                    return true;

                if (_evaluating.Contains(name))
                {
                    _evaluating.Add(name);
                    throw new ExpressionException("Circular reference: " + string.Join(" -> ", _evaluating.ToArray()));
                }

                _evaluating.Add(name);
                try
                {
                    value = aux.Expr.Eval(this);
                }
                catch (ExpressionException ex)
                {
                    if (ex.Message.StartsWith("Circular") || ex.Message.StartsWith("At time"))
                        throw;
                    throw new ExpressionException("At time " + _time + ", " + aux.Kind.ToLower() + " '" + aux.Name + "' = " + aux.Formula + " : " + ex.Message);
                }
                _evaluating.RemoveAt(_evaluating.Count - 1);

                if (double.IsNaN(value) || double.IsInfinity(value))
                    throw new ExpressionException("At time " + _time + ", " + aux.Kind.ToLower() + " '" + aux.Name + "' became " + value + " (formula: " + aux.Formula + ")");

                _cache[name] = value;
                return true;
            }

            public double Get(string name)
            {
                double v;
                if (!TryGetVariable(name, out v))
                    throw new ExpressionException("Unknown variable '" + name + "'");
                return v;
            }
        }

        #endregion

        #region Run

        public static SimulationResult Run(List<IDrawable> items, SimulationSettings settings)
        {
            if (settings.DT <= 0)
                throw new ExpressionException("DT must be greater than 0.");
            if (settings.StopTime <= settings.StartTime)
                throw new ExpressionException("Stop time must be greater than start time.");

            double stepsD = (settings.StopTime - settings.StartTime) / settings.DT;
            int steps = (int)Math.Round(stepsD);
            if (Math.Abs(stepsD - steps) > 1e-6) steps = (int)Math.Floor(stepsD);
            if (steps > 1000000)
                throw new ExpressionException("Too many steps (" + steps + "). Increase DT or decrease the time range.");

            Model model = BuildModel(items);

            SimulationResult result = new SimulationResult();
            result.Method = settings.RungeKutta ? "Runge-Kutta 4" : "Euler";
            result.DT = settings.DT;

            // Ред на резултатите: запаси, потоци, коефициенти (както в таблицата на Stella)
            foreach (StockDef s in model.Stocks)
                result.Series.Add(new SeriesData(s.Name, "Stock"));
            foreach (AuxDef a in model.AuxOrder)
                if (a.Kind == "Flow") result.Series.Add(new SeriesData(a.Name, a.Kind));
            foreach (AuxDef a in model.AuxOrder)
                if (a.Kind != "Flow") result.Series.Add(new SeriesData(a.Name, a.Kind));

            Dictionary<string, double> stocks = new Dictionary<string, double>();
            foreach (StockDef s in model.Stocks)
                stocks[s.Key] = s.Initial;

            for (int i = 0; i <= steps; i++)
            {
                double t = settings.StartTime + i * settings.DT;

                // Запис на текущото състояние
                StepContext ctx = new StepContext(model, stocks, t, settings);
                result.Time.Add(t);
                foreach (SeriesData sd in result.Series)
                    sd.Values.Add(ctx.Get(ExpressionParser.NormalizeName(sd.Name)));

                if (i == steps) break;

                // Интегриране до t + DT
                Dictionary<string, double> next;
                if (settings.RungeKutta)
                    next = StepRK4(model, stocks, t, settings, ctx);
                else
                    next = StepEuler(model, stocks, settings, ctx);

                foreach (KeyValuePair<string, double> kv in next)
                {
                    if (double.IsNaN(kv.Value) || double.IsInfinity(kv.Value))
                        throw new ExpressionException("At time " + (t + settings.DT) + " the value of '" + kv.Key + "' became " + kv.Value + ". Try a smaller DT.");
                }
                stocks = next;
            }

            return result;
        }

        /// <summary>Производни на всички запаси: Inflow - Outflow.</summary>
        private static Dictionary<string, double> Derivatives(Model model, StepContext ctx)
        {
            Dictionary<string, double> d = new Dictionary<string, double>();
            foreach (StockDef s in model.Stocks)
            {
                double v = 0;
                if (s.Inflow != null) v += ctx.Get(s.Inflow);
                if (s.Outflow != null) v -= ctx.Get(s.Outflow);
                d[s.Key] = v;
            }
            return d;
        }

        private static Dictionary<string, double> StepEuler(Model model, Dictionary<string, double> stocks, SimulationSettings s, StepContext ctx)
        {
            Dictionary<string, double> d = Derivatives(model, ctx);
            Dictionary<string, double> next = new Dictionary<string, double>();
            foreach (KeyValuePair<string, double> kv in stocks)
                next[kv.Key] = kv.Value + d[kv.Key] * s.DT;
            return next;
        }

        private static Dictionary<string, double> Add(Dictionary<string, double> y, Dictionary<string, double> k, double h)
        {
            Dictionary<string, double> r = new Dictionary<string, double>();
            foreach (KeyValuePair<string, double> kv in y)
                r[kv.Key] = kv.Value + h * k[kv.Key];
            return r;
        }

        private static Dictionary<string, double> StepRK4(Model model, Dictionary<string, double> y, double t, SimulationSettings s, StepContext ctx)
        {
            double h = s.DT;
            Dictionary<string, double> k1 = Derivatives(model, ctx);
            Dictionary<string, double> k2 = Derivatives(model, new StepContext(model, Add(y, k1, h / 2), t + h / 2, s));
            Dictionary<string, double> k3 = Derivatives(model, new StepContext(model, Add(y, k2, h / 2), t + h / 2, s));
            Dictionary<string, double> k4 = Derivatives(model, new StepContext(model, Add(y, k3, h), t + h, s));

            Dictionary<string, double> next = new Dictionary<string, double>();
            foreach (KeyValuePair<string, double> kv in y)
                next[kv.Key] = kv.Value + h / 6.0 * (k1[kv.Key] + 2 * k2[kv.Key] + 2 * k3[kv.Key] + k4[kv.Key]);
            return next;
        }

        #endregion

        #region Equations view

        /// <summary>
        /// Връща уравненията на модела в стила на "Equation" слоя на Stella.
        /// </summary>
        public static string GetEquations(List<IDrawable> items)
        {
            StringBuilder sb = new StringBuilder();
            List<Coefficient> coefs = new List<Coefficient>();
            List<Flow> flows = new List<Flow>();

            foreach (IDrawable item in items)
            {
                if (item is Coefficient) coefs.Add((Coefficient)item);
                else if (item is Flow) flows.Add((Flow)item);
            }

            sb.AppendLine("STOCKS");
            sb.AppendLine("------");
            foreach (IDrawable item in items)
            {
                Stock s = item as Stock;
                if (s == null) continue;
                string inName = s.InFlow != null ? s.InFlow.Name : null;
                string outName = s.OutFlow != null ? s.OutFlow.Name : null;
                string change = "";
                if (inName != null) change += inName;
                if (outName != null) change += " - " + outName;
                if (change.Length == 0) change = "0";

                sb.AppendLine(s.Name + "(t) = " + s.Name + "(t - dt) + (" + change.Trim() + ") * dt");
                sb.AppendLine("    INIT " + s.Name + " = " + Convert.ToString(s["INITIAL_VALUE"]));
                if (inName != null)
                    sb.AppendLine("    INFLOWS:  " + inName + " = " + s.InFlow.Forumla);
                if (outName != null)
                    sb.AppendLine("    OUTFLOWS: " + outName + " = " + s.OutFlow.Forumla);
                sb.AppendLine();
            }

            bool header = false;
            foreach (Flow f in flows)
            {
                if (f._source != null || f._destination != null) continue;
                if (!header)
                {
                    sb.AppendLine("UNCONNECTED FLOWS");
                    sb.AppendLine("-----------------");
                    header = true;
                }
                sb.AppendLine(f.Name + " = " + f.Forumla);
            }
            if (header) sb.AppendLine();

            sb.AppendLine("COEFFICIENTS (CONVERTERS)");
            sb.AppendLine("-------------------------");
            foreach (Coefficient c in coefs)
                sb.AppendLine(c.Name + " = " + c.Formula);

            return sb.ToString();
        }

        #endregion
    }
}
