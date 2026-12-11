using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Drawing.Imaging;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace SimpleDrawing
{
    /// <summary>
    /// Отделен прозорец с графика. Позволява смяна на линейна/логаритмична скала,
    /// времева/XY графика, избор на променливи и запис като изображение.
    /// </summary>
    public partial class frmDiagram : Form
    {
        Diagram item;

        private ToolStripMenuItem miLinear, miLog, miTime, miScatter;

        public frmDiagram(Diagram source)
        {
            item = (Diagram)source.Clone();
            InitializeComponent();
            this.Text = "Graph - " + item.Name;
            this.Icon = Properties.Resources.icon;
            this.ShowInTaskbar = true;
            this.MinimizeBox = true;
            this.Size = new Size(760, 500);

            pbSaveDlg.Filter = "PNG image|*.png|JPEG image|*.jpeg|Bitmap|*.bmp";
            pbSaveDlg.DefaultExt = "png";

            // Меню View
            ToolStripMenuItem view = new ToolStripMenuItem("&View");
            miLinear = new ToolStripMenuItem("&Linear scale", null, new EventHandler(Linear_Click));
            miLog = new ToolStripMenuItem("L&ogarithmic scale", null, new EventHandler(Log_Click));
            miTime = new ToolStripMenuItem("&Time series", null, new EventHandler(Time_Click));
            miScatter = new ToolStripMenuItem("&Scatter plot (X-Y)", null, new EventHandler(Scatter_Click));
            ToolStripMenuItem miVars = new ToolStripMenuItem("&Variables...", null, new EventHandler(Variables_Click));
            view.DropDownItems.Add(miLinear);
            view.DropDownItems.Add(miLog);
            view.DropDownItems.Add(new ToolStripSeparator());
            view.DropDownItems.Add(miTime);
            view.DropDownItems.Add(miScatter);
            view.DropDownItems.Add(new ToolStripSeparator());
            view.DropDownItems.Add(miVars);
            menuStrip1.Items.Add(view);

            UpdateChecks();
            item.SetRectangle(new Rectangle(0, 0, pbGraphic.Width - 1, pbGraphic.Height - 1));
        }

        private void UpdateChecks()
        {
            miLinear.Checked = !item.LogScale;
            miLog.Checked = item.LogScale;
            miTime.Checked = !item.Scatter;
            miScatter.Checked = item.Scatter;
        }

        private void Linear_Click(object sender, EventArgs e) { item.LogScale = false; UpdateChecks(); pbGraphic.Refresh(); }
        private void Log_Click(object sender, EventArgs e) { item.LogScale = true; UpdateChecks(); pbGraphic.Refresh(); }
        private void Time_Click(object sender, EventArgs e) { item.Scatter = false; UpdateChecks(); pbGraphic.Refresh(); }
        private void Scatter_Click(object sender, EventArgs e) { item.Scatter = true; UpdateChecks(); pbGraphic.Refresh(); }

        private void Variables_Click(object sender, EventArgs e)
        {
            frmEditIEditable editor = new frmEditIEditable(item, null);
            editor.ShowDialog(this);
            UpdateChecks();
            pbGraphic.Refresh();
        }

        private void pbGraphic_Paint(object sender, PaintEventArgs e)
        {
            item.Draw(sender, e.Graphics);
        }

        private void frmDiagram_Resize(object sender, EventArgs e)
        {
            if (pbGraphic.Width < 2 || pbGraphic.Height < 2) return;
            item.SetRectangle(new Rectangle(0, 0, pbGraphic.Width - 1, pbGraphic.Height - 1));
            pbGraphic.Refresh();
        }

        private void exitToolStripMenuItem_Click(object sender, EventArgs e)
        {
            this.Close();
        }

        private void saveAsToolStripMenuItem_Click(object sender, EventArgs e)
        {
            if (pbSaveDlg.ShowDialog(this) == DialogResult.OK)
            {
                using (Bitmap img = new Bitmap(pbGraphic.Width, pbGraphic.Height))
                {
                    using (Graphics g = Graphics.FromImage(img))
                    {
                        g.Clear(Color.White);
                        item.DrawChart(g, new Rectangle(0, 0, img.Width - 1, img.Height - 1));
                    }

                    ImageFormat format = ImageFormat.Png;
                    string ext = System.IO.Path.GetExtension(pbSaveDlg.FileName).ToLower();
                    if (ext == ".jpg" || ext == ".jpeg") format = ImageFormat.Jpeg;
                    else if (ext == ".bmp") format = ImageFormat.Bmp;
                    img.Save(pbSaveDlg.FileName, format);
                }
            }
        }
    }
}
