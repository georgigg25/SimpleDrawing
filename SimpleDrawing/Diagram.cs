﻿using System;
using System.Collections.Generic;
using System.Linq;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Runtime.Serialization;
using System.Windows.Forms;

namespace SimpleDrawing
{
    /// <summary>
    /// Една линия от графиката (резултатите на един участник в модела).
    /// Полетата са запазени заради съвместимост със старите .mdl файлове.
    /// </summary>
    [Serializable()]
    class ChartObject
    {
        #region Members

        private string _name;
        private List<double> _items;

        private List<PointF> _dots;
        private Color _color;

        [OptionalField]
        private string _kind;

        #endregion

        #region Propertys

        public List<PointF> Dots
        {
            get { return _dots; }
            set { _dots = value; }
        }

        public Color Color
        {
            get { return _color; }
            set { _color = value; }
        }

        public string Name
        {
            get { return _name; }
            set { _name = value; }
        }

        public List<double> Values
        {
            get { return _items; }
            set { _items = value; }
        }

        public string Kind
        {
            get { return _kind; }
            set { _kind = value; }
        }

        #endregion

        #region Constructors

        public ChartObject(string name, List<double> items) : this()
        {
            this._items = items;
            this._name = name;
        }

        public ChartObject()
        {
        }

        #endregion
    }

    /// <summary>
    /// Графика с резултатите от симулацията.
    /// Поддържа: времева графика (Time series), XY графика (Scatter) и логаритмична скала по Y.
    /// </summary>
    [Serializable()]
    public class Diagram : IDrawable, ITransformable, IEditable, IResizable, ICloneable
    {
        #region Members

        private Rectangle _rect;
        private string _name;

        private List<ChartObject> _items;

        private const string ObjectName = "Diagram ";
        private static int ObjectCount;

        private Size _minSize = new Size(180, 120);

        // Полета от старата версия - оставени за съвместимост на файловете
        private int Cells = 6;
        private double? Max = null;
        private bool RecalcNeed = true;

        // Нови полета (OptionalField - старите файлове се зареждат без тях)
        [OptionalField]
        private List<double> _time;
        [OptionalField]
        private bool _logScale;
        [OptionalField]
        private bool _scatter;
        [OptionalField]
        private string _variables;

        private static readonly Color[] Palette = new Color[] {
            Color.FromArgb(31, 119, 180), Color.FromArgb(214, 39, 40), Color.FromArgb(44, 160, 44),
            Color.FromArgb(255, 127, 14), Color.FromArgb(148, 103, 189), Color.FromArgb(140, 86, 75),
            Color.FromArgb(227, 119, 194), Color.FromArgb(127, 127, 127), Color.FromArgb(188, 189, 34),
            Color.FromArgb(23, 190, 207)
        };

        #endregion

        #region Properties

        public string Name
        {
            get { return _name; }
        }

        /// <summary>Логаритмична скала по оста Y (при Scatter - и по двете оси).</summary>
        public bool LogScale
        {
            get { return _logScale; }
            set { _logScale = value; }
        }

        /// <summary>XY графика: първата избрана променлива е по X, останалите по Y.</summary>
        public bool Scatter
        {
            get { return _scatter; }
            set { _scatter = value; }
        }

        /// <summary>Кои променливи да се показват: ALL, STOCKS, FLOWS или имена, разделени със запетая.</summary>
        public string Variables
        {
            get { return string.IsNullOrEmpty(_variables) ? "ALL" : _variables; }
            set { _variables = value; }
        }

        public bool HasData
        {
            get { return _items != null && _items.Count > 0; }
        }

        #endregion

        #region Constructors

        public Diagram()
        {
            ObjectCount++;
            this._name = ObjectName + ObjectCount.ToString();
            this._variables = "ALL";
        }

        public Diagram(Rectangle rect) : this()
        {
            this._rect = rect;
        }

        public Diagram(Diagram source)
        {
            _rect = source._rect;
            _name = source._name;
            _items = source._items;
            Cells = source.Cells;
            Max = source.Max;
            RecalcNeed = source.RecalcNeed;
            _time = source._time;
            _logScale = source._logScale;
            _scatter = source._scatter;
            _variables = source._variables;
        }

        #endregion

        #region IEditable Members

        public object this[string key]
        {
            get
            {
                if (key == "NAME")
                    return _name;
                else if (key == "VARIABLES")
                    return Variables;
                else if (key == "SCALE")
                    return _logScale ? "Log" : "Linear";
                else if (key == "TYPE")
                    return _scatter ? "Scatter" : "Time";
                else
                    return null;
            }

            set
            {
                string text = Convert.ToString(value).Trim();
                if (key == "NAME")
                    _name = text;
                else if (key == "VARIABLES")
                    _variables = text.Length == 0 ? "ALL" : text;
                else if (key == "SCALE")
                    _logScale = text.ToLower().StartsWith("log");
                else if (key == "TYPE")
                    _scatter = text.ToLower().StartsWith("sc") || text.ToLower().StartsWith("xy");
            }
        }

        public List<PropertyDescriptor> GetEditableProperties()
        {
            List<PropertyDescriptor> editableProperties = new List<PropertyDescriptor>();

            editableProperties.Add(new PropertyDescriptor("Name:", "NAME", typeof(String)));
            editableProperties.Add(new PropertyDescriptor("Variables:", "VARIABLES", typeof(String)));
            editableProperties.Add(new PropertyDescriptor("Scale (Linear/Log):", "SCALE", typeof(String)));
            editableProperties.Add(new PropertyDescriptor("Type (Time/Scatter):", "TYPE", typeof(String)));

            return editableProperties;
        }

        #endregion

        #region ITransformable Members

        public void Translate(int dX, int dY, int item)
        {
            if (item == 0)
            {
                int newX = dX + _rect.X;
                int newY = dY + _rect.Y;
                _rect = new Rectangle(newX, newY, _rect.Width, _rect.Height);
            }
        }

        public int Contains(int X, int Y)
        {
            int rArea = 4; //px

            Rectangle t, r, d, l, tl, tr, br, bl;

            t = new Rectangle(_rect.Location, new Size(_rect.Width, rArea));
            r = new Rectangle(new Point(_rect.Right - rArea, _rect.Top), new Size(rArea, _rect.Height));
            d = new Rectangle(new Point(_rect.Left, _rect.Bottom - rArea), new Size(_rect.Width, rArea));
            l = new Rectangle(_rect.Location, new Size(rArea, _rect.Height));

            tl = new Rectangle(_rect.Location, new Size(rArea, rArea));
            tr = new Rectangle(new Point(_rect.Right - rArea, _rect.Top), new Size(rArea, rArea));
            br = new Rectangle(new Point(_rect.Right - rArea, _rect.Bottom - rArea), new Size(rArea, rArea));
            bl = new Rectangle(new Point(_rect.Left, _rect.Bottom - rArea), new Size(rArea, rArea));

            if (tl.Contains(X, Y)) return 1;
            else if (tr.Contains(X, Y)) return 2;
            else if (br.Contains(X, Y)) return 3;
            else if (bl.Contains(X, Y)) return 4;
            else if (t.Contains(X, Y)) return 5;
            else if (r.Contains(X, Y)) return 6;
            else if (d.Contains(X, Y)) return 7;
            else if (l.Contains(X, Y)) return 8;
            return _rect.Contains(X, Y) ? 0 : -1;
        }

        public Rectangle GetBounds()
        {
            return this._rect;
        }

        #endregion

        #region IDrawable Members

        public void Draw(object sender, Graphics g, params Brush[] colours)
        {
            DrawChart(g, _rect);
        }

        #endregion

        #region Functions

        /// <summary>Зарежда резултатите от симулацията в графиката.</summary>
        public void PopulateDiagram(SimulationResult result)
        {
            this._items = new List<ChartObject>();
            this._time = null;
            if (result == null) return;

            this._time = new List<double>(result.Time);
            int i = 0;
            foreach (SeriesData sd in result.Series)
            {
                ChartObject obj = new ChartObject(sd.Name, new List<double>(sd.Values));
                obj.Kind = sd.Kind;
                obj.Color = Palette[i % Palette.Length];
                this._items.Add(obj);
                i++;
            }
        }

        /// <summary>Линиите, които трябва да се покажат според настройката Variables.</summary>
        private List<ChartObject> GetVisibleItems()
        {
            List<ChartObject> result = new List<ChartObject>();
            if (_items == null) return result;

            string vars = Variables.Trim();
            string upper = vars.ToUpperInvariant();

            if (upper == "ALL")
            {
                result.AddRange(_items);
            }
            else if (upper == "STOCKS" || upper == "FLOWS" || upper == "COEFFICIENTS")
            {
                string kind = upper == "STOCKS" ? "Stock" : (upper == "FLOWS" ? "Flow" : "Coefficient");
                foreach (ChartObject o in _items)
                    if (o.Kind == kind) result.Add(o);
            }
            else
            {
                foreach (string part in vars.Split(new char[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    string n = ExpressionParser.NormalizeName(part);
                    foreach (ChartObject o in _items)
                        if (ExpressionParser.NormalizeName(o.Name) == n && !result.Contains(o))
                            result.Add(o);
                }
            }
            return result;
        }

        public void SetRectangle(Rectangle rect)
        {
            this._rect = rect;
        }

        private bool IsCorrectSize(Rectangle rect)
        {
            return (rect.Width > _minSize.Width && rect.Height > _minSize.Height);
        }

        #endregion

        #region Axis helpers

        private static string FormatNumber(double v)
        {
            double a = Math.Abs(v);
            if (a != 0 && (a >= 1e6 || a < 1e-3))
                return v.ToString("0.##E+0", CultureInfo.InvariantCulture);
            return Math.Round(v, 6).ToString("0.###", CultureInfo.InvariantCulture);
        }

        private static double NiceStep(double range, int count)
        {
            if (range <= 0 || count <= 0) return 1;
            double raw = range / count;
            double mag = Math.Pow(10, Math.Floor(Math.Log10(raw)));
            double norm = raw / mag;
            double nice;
            if (norm < 1.5) nice = 1;
            else if (norm < 3) nice = 2;
            else if (norm < 7) nice = 5;
            else nice = 10;
            return nice * mag;
        }

        /// <summary>Описание на една ос - линейна или логаритмична.</summary>
        private class Axis
        {
            public double Min, Max;
            public bool Log;
            public List<double> Ticks = new List<double>();
            public List<double> MinorTicks = new List<double>();

            public bool IsValid(double v)
            {
                if (double.IsNaN(v) || double.IsInfinity(v)) return false;
                return !Log || v > 0;
            }

            /// <summary>Относителна позиция (0..1) на стойността по оста.</summary>
            public double Fraction(double v)
            {
                if (Log)
                    return (Math.Log10(v) - Math.Log10(Min)) / (Math.Log10(Max) - Math.Log10(Min));
                return (v - Min) / (Max - Min);
            }

            public static Axis Create(List<double> values, bool log, int tickCount)
            {
                if (values == null) return null;
                Axis a = new Axis();
                a.Log = log;
                double min = double.MaxValue, max = double.MinValue;
                foreach (double v in values)
                {
                    if (!a.IsValid(v)) continue;
                    if (v < min) min = v;
                    if (v > max) max = v;
                }
                if (min > max) return null; // няма валидни стойности

                if (log)
                {
                    double lo = Math.Floor(Math.Log10(min));
                    double hi = Math.Ceiling(Math.Log10(max));
                    if (hi <= lo) hi = lo + 1;
                    a.Min = Math.Pow(10, lo);
                    a.Max = Math.Pow(10, hi);
                    int decades = (int)(hi - lo);
                    int every = Math.Max(1, decades / Math.Max(1, tickCount));
                    for (int e = (int)lo; e <= (int)hi; e++)
                    {
                        if ((e - (int)lo) % every == 0)
                            a.Ticks.Add(Math.Pow(10, e));
                        if (e < (int)hi && decades <= 6)
                            for (int m = 2; m <= 9; m++)
                                a.MinorTicks.Add(m * Math.Pow(10, e));
                    }
                }
                else
                {
                    if (max == min)
                    {
                        double d = Math.Abs(max) > 0 ? Math.Abs(max) * 0.1 : 1;
                        min -= d;
                        max += d;
                    }
                    double step = NiceStep(max - min, tickCount);
                    a.Min = Math.Floor(min / step) * step;
                    a.Max = Math.Ceiling(max / step) * step;
                    for (double t = a.Min; t <= a.Max + step * 1e-9; t += step)
                        a.Ticks.Add(Math.Abs(t) < step * 1e-9 ? 0 : t);
                }
                return a;
            }
        }

        #endregion

        #region Painting

        /// <summary>Рисува графиката в зададения правоъгълник (използва се и от прозореца frmDiagram).</summary>
        public void DrawChart(Graphics g, Rectangle bounds)
        {
            SmoothingMode oldMode = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            using (Font font = new Font("Tahoma", 8))
            using (Font titleFont = new Font("Tahoma", 9, FontStyle.Bold))
            using (Pen border = new Pen(Color.Black, 2))
            using (Pen axisPen = new Pen(Color.DimGray, 1))
            using (Pen gridPen = new Pen(Color.Gainsboro, 1))
            using (Pen minorPen = new Pen(Color.FromArgb(242, 242, 242), 1))
            {
                g.FillRectangle(Brushes.White, bounds);
                g.DrawRectangle(border, bounds);

                string title = _name;
                if (_logScale) title += "  (log scale)";
                if (_scatter) title += "  [scatter]";
                StringFormat center = new StringFormat();
                center.Alignment = StringAlignment.Center;
                center.LineAlignment = StringAlignment.Near;
                g.DrawString(title, titleFont, Brushes.Black, new RectangleF(bounds.X, bounds.Y + 3, bounds.Width, 18), center);

                List<ChartObject> visible = GetVisibleItems();

                // Легенда
                int legendTop = bounds.Y + 22;
                int lx = bounds.X + 10;
                int ly = legendTop;
                List<ChartObject> legendItems = visible;
                if (_scatter && visible.Count > 1) legendItems = visible.GetRange(1, visible.Count - 1);
                foreach (ChartObject o in legendItems)
                {
                    SizeF sz = g.MeasureString(o.Name, font);
                    if (lx + 22 + sz.Width > bounds.Right - 10 && lx > bounds.X + 10)
                    {
                        lx = bounds.X + 10;
                        ly += 14;
                    }
                    using (Pen p = new Pen(o.Color, 2))
                        g.DrawLine(p, lx, ly + 7, lx + 16, ly + 7);
                    using (Brush b = new SolidBrush(o.Color))
                        g.DrawString(o.Name, font, b, lx + 19, ly);
                    lx += 22 + (int)sz.Width + 10;
                }
                int legendHeight = legendItems.Count > 0 ? (ly - legendTop) + 16 : 0;

                Rectangle plot = new Rectangle(bounds.X + 65, legendTop + legendHeight + 6,
                                               bounds.Width - 65 - 15, bounds.Height - (legendTop - bounds.Y) - legendHeight - 6 - 38);

                if (plot.Width < 30 || plot.Height < 30)
                {
                    g.SmoothingMode = oldMode;
                    return;
                }

                // Данни
                string message = null;
                List<double> xValues = null;
                string xTitle = "Time";
                List<ChartObject> ySeries = new List<ChartObject>();

                if (!HasData)
                    message = "No data. Run the simulation (Simulation -> Run).";
                else if (visible.Count == 0)
                    message = "No variables match '" + Variables + "'. Edit the diagram.";
                else if (_scatter)
                {
                    if (visible.Count < 2)
                        message = "Scatter plot needs at least 2 variables (X, Y...). Set 'Variables', e.g. a, b";
                    else
                    {
                        xValues = visible[0].Values;
                        xTitle = visible[0].Name;
                        ySeries = visible.GetRange(1, visible.Count - 1);
                    }
                }
                else
                {
                    ySeries = visible;
                    xValues = _time;
                    if (xValues == null && visible[0].Values != null)
                    {
                        xValues = new List<double>(); // стари файлове без време - използваме номера на стъпката
                        for (int i = 0; i < visible[0].Values.Count; i++) xValues.Add(i);
                        xTitle = "Step";
                    }
                }

                if (message == null && xValues == null)
                    message = "No data. Run the simulation (Simulation -> Run).";

                Axis xAxis = null, yAxis = null;
                if (message == null)
                {
                    List<double> allY = new List<double>();
                    foreach (ChartObject o in ySeries)
                        if (o.Values != null) allY.AddRange(o.Values);

                    xAxis = Axis.Create(xValues, _scatter && _logScale, Math.Max(2, plot.Width / 70));
                    yAxis = Axis.Create(allY, _logScale, Math.Max(2, plot.Height / 35));
                    if (xAxis == null || yAxis == null)
                        message = _logScale ? "Logarithmic scale needs positive values." : "No valid values to display.";
                }

                if (message != null)
                {
                    g.DrawRectangle(axisPen, plot);
                    StringFormat mid = new StringFormat();
                    mid.Alignment = StringAlignment.Center;
                    mid.LineAlignment = StringAlignment.Center;
                    g.DrawString(message, font, Brushes.Gray, plot, mid);
                    g.SmoothingMode = oldMode;
                    return;
                }

                StringFormat right = new StringFormat();
                right.Alignment = StringAlignment.Far;
                right.LineAlignment = StringAlignment.Center;
                StringFormat top = new StringFormat();
                top.Alignment = StringAlignment.Center;
                top.LineAlignment = StringAlignment.Near;

                // Мрежа и надписи по Y
                foreach (double v in yAxis.MinorTicks)
                {
                    float y = (float)(plot.Bottom - yAxis.Fraction(v) * plot.Height);
                    g.DrawLine(minorPen, plot.Left, y, plot.Right, y);
                }
                foreach (double v in yAxis.Ticks)
                {
                    float y = (float)(plot.Bottom - yAxis.Fraction(v) * plot.Height);
                    g.DrawLine(gridPen, plot.Left, y, plot.Right, y);
                    g.DrawLine(axisPen, plot.Left - 4, y, plot.Left, y);
                    g.DrawString(FormatNumber(v), font, Brushes.Black, plot.Left - 6, y, right);
                }

                // Мрежа и надписи по X
                foreach (double v in xAxis.MinorTicks)
                {
                    float x = (float)(plot.Left + xAxis.Fraction(v) * plot.Width);
                    g.DrawLine(minorPen, x, plot.Top, x, plot.Bottom);
                }
                foreach (double v in xAxis.Ticks)
                {
                    float x = (float)(plot.Left + xAxis.Fraction(v) * plot.Width);
                    g.DrawLine(gridPen, x, plot.Top, x, plot.Bottom);
                    g.DrawLine(axisPen, x, plot.Bottom, x, plot.Bottom + 4);
                    g.DrawString(FormatNumber(v), font, Brushes.Black, x, plot.Bottom + 6, top);
                }

                g.DrawRectangle(axisPen, plot);
                g.DrawString(xTitle, font, Brushes.DimGray, plot.Left + plot.Width / 2, plot.Bottom + 20, top);

                // Линия на нулата при линейна скала
                if (!yAxis.Log && yAxis.Min < 0 && yAxis.Max > 0)
                {
                    float y0 = (float)(plot.Bottom - yAxis.Fraction(0) * plot.Height);
                    g.DrawLine(axisPen, plot.Left, y0, plot.Right, y0);
                }

                // Линиите
                Region oldClip = g.Clip;
                Rectangle clip = plot;
                clip.Inflate(3, 3);
                g.SetClip(clip);

                foreach (ChartObject o in ySeries)
                {
                    if (o.Values == null) continue;
                    int count = Math.Min(o.Values.Count, xValues.Count);
                    bool dots = count <= 60;

                    using (Pen p = new Pen(o.Color, 2))
                    using (Brush b = new SolidBrush(o.Color))
                    {
                        PointF? prev = null;
                        for (int i = 0; i < count; i++)
                        {
                            double xv = xValues[i], yv = o.Values[i];
                            if (!xAxis.IsValid(xv) || !yAxis.IsValid(yv))
                            {
                                prev = null; // прекъсване на линията (напр. 0 при лог. скала)
                                continue;
                            }
                            PointF pt = new PointF((float)(plot.Left + xAxis.Fraction(xv) * plot.Width),
                                                   (float)(plot.Bottom - yAxis.Fraction(yv) * plot.Height));
                            if (prev != null)
                                g.DrawLine(p, prev.Value, pt);
                            if (dots || _scatter)
                                g.FillEllipse(b, pt.X - 2.5f, pt.Y - 2.5f, 5, 5);
                            prev = pt;
                        }
                    }
                }

                g.Clip = oldClip;
            }

            g.SmoothingMode = oldMode;
        }

        #endregion

        #region IResizable Members

        public bool Resize(int x, int y, int Index)
        {
            Rectangle buffer = _rect;

            switch (Index)
            {
                case 1:
                    buffer.Offset(x, y);
                    buffer.Width -= x;
                    buffer.Height -= y;
                    break;
                case 2:
                    buffer.Offset(0, y);
                    buffer.Width += x;
                    buffer.Height -= y;
                    break;
                case 3:
                    buffer.Width += x;
                    buffer.Height += y;
                    break;
                case 4:
                    buffer.Offset(x, 0);
                    buffer.Width -= x;
                    buffer.Height += y;
                    break;
                case 5:
                    buffer.Offset(0, y);
                    buffer.Height -= y;
                    break;
                case 6:
                    buffer.Width += x;
                    break;
                case 7:
                    buffer.Height += y;
                    break;
                case 8:
                    buffer.Offset(x, 0);
                    buffer.Width -= x;
                    break;
            }

            if (IsCorrectSize(buffer))
            {
                _rect = buffer;
                return true;
            }
            return false;
        }

        public Cursor GetCursor(int Index)
        {
            switch (Index)
            {
                case 1:
                case 3:
                    return Cursors.SizeNWSE;
                case 2:
                case 4:
                    return Cursors.SizeNESW;
                case 5:
                case 7:
                    return Cursors.SizeNS;
                case 6:
                case 8:
                    return Cursors.SizeWE;
                default:
                    return Cursors.Default;
            }
        }

        #endregion

        #region ICloneable Members

        public object Clone()
        {
            return new Diagram(this);
        }

        #endregion
    }
}
