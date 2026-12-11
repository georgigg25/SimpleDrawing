using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace SimpleDrawing
{
    /// <summary>
    /// Диалог с параметрите на симулацията (Run Specs): начало, край, DT и метод на интегриране.
    /// </summary>
    public partial class frmRun : Form
    {
        SimulationSettings settings;

        public frmRun(SimulationSettings settings)
        {
            this.settings = settings;
            InitializeComponent();

            tbStart.Text = settings.StartTime.ToString(CultureInfo.InvariantCulture);
            tbStop.Text = settings.StopTime.ToString(CultureInfo.InvariantCulture);
            tbStep.Text = settings.DT.ToString(CultureInfo.InvariantCulture);
            cbMethod.SelectedIndex = settings.RungeKutta ? 1 : 0;
        }

        /// <summary>Приема и десетична точка, и десетична запетая.</summary>
        private static bool TryParseNumber(string text, out double value)
        {
            text = text.Trim().Replace(',', '.');
            return double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value);
        }

        private void btnOk_Click(object sender, EventArgs e)
        {
            errorProvider.Clear();
            double start, stop, dt;
            bool ok = true;

            if (!TryParseNumber(tbStart.Text, out start))
            {
                errorProvider.SetError(tbStart, "Enter a number");
                ok = false;
            }
            if (!TryParseNumber(tbStop.Text, out stop))
            {
                errorProvider.SetError(tbStop, "Enter a number");
                ok = false;
            }
            else if (ok && stop <= start)
            {
                errorProvider.SetError(tbStop, "Stop time must be greater than start time");
                ok = false;
            }
            if (!TryParseNumber(tbStep.Text, out dt) || dt <= 0)
            {
                errorProvider.SetError(tbStep, "DT must be a positive number");
                ok = false;
            }
            else if (ok && (stop - start) / dt > 1000000)
            {
                errorProvider.SetError(tbStep, "Too many steps - increase DT");
                ok = false;
            }

            if (!ok) return;

            settings.StartTime = start;
            settings.StopTime = stop;
            settings.DT = dt;
            settings.RungeKutta = cbMethod.SelectedIndex == 1;

            this.DialogResult = DialogResult.OK;
        }
    }
}
