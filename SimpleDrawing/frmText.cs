using System;
using System.Drawing;
using System.Windows.Forms;

namespace SimpleDrawing
{
    /// <summary>
    /// Прозорец за показване на текст (уравнения на модела, списък с функции).
    /// </summary>
    public class frmText : Form
    {
        public frmText(string title, string text)
        {
            this.Text = title;
            this.Size = new Size(640, 480);
            this.StartPosition = FormStartPosition.CenterParent;
            this.ShowInTaskbar = false;
            this.Icon = Properties.Resources.icon;

            TextBox tb = new TextBox();
            tb.Multiline = true;
            tb.ReadOnly = true;
            tb.ScrollBars = ScrollBars.Both;
            tb.WordWrap = false;
            tb.Dock = DockStyle.Fill;
            tb.BackColor = Color.White;
            tb.Font = new Font("Consolas", 10F);
            tb.Text = text.Replace("\r\n", "\n").Replace("\n", "\r\n");
            tb.SelectionStart = 0;
            this.Controls.Add(tb);
        }
    }
}
