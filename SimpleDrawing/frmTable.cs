using System;
using System.Data;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace SimpleDrawing
{
    /// <summary>
    /// Отделен прозорец с таблицата на резултатите (с възможност за експорт в CSV).
    /// </summary>
    public class frmTable : Form
    {
        private DataGridView _grid;
        private DataTable _table;

        public frmTable(string title, DataTable table)
        {
            _table = table;

            this.Text = title;
            this.Size = new Size(700, 450);
            this.StartPosition = FormStartPosition.CenterParent;
            this.Icon = Properties.Resources.icon;

            MenuStrip menu = new MenuStrip();
            ToolStripMenuItem file = new ToolStripMenuItem("&File");
            ToolStripMenuItem export = new ToolStripMenuItem("Export to &CSV...");
            export.Click += new EventHandler(Export_Click);
            ToolStripMenuItem close = new ToolStripMenuItem("&Close");
            close.Click += new EventHandler(Close_Click);
            file.DropDownItems.Add(export);
            file.DropDownItems.Add(new ToolStripSeparator());
            file.DropDownItems.Add(close);
            menu.Items.Add(file);

            _grid = new DataGridView();
            _grid.Dock = DockStyle.Fill;
            _grid.ReadOnly = true;
            _grid.AllowUserToAddRows = false;
            _grid.AllowUserToDeleteRows = false;
            _grid.RowHeadersVisible = false;
            _grid.BackgroundColor = Color.White;
            _grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.AllCells;
            _grid.DataSource = table;

            StatusStrip status = new StatusStrip();
            int rows = table != null ? table.Rows.Count : 0;
            int cols = table != null ? table.Columns.Count : 0;
            status.Items.Add(new ToolStripStatusLabel(rows + " rows, " + cols + " columns"));

            this.Controls.Add(_grid);
            this.Controls.Add(status);
            this.Controls.Add(menu);
            this.MainMenuStrip = menu;
        }

        private void Close_Click(object sender, EventArgs e)
        {
            this.Close();
        }

        private void Export_Click(object sender, EventArgs e)
        {
            if (_table == null) return;
            using (SaveFileDialog dlg = new SaveFileDialog())
            {
                dlg.Filter = "CSV files (*.csv)|*.csv|All files (*.*)|*.*";
                dlg.DefaultExt = "csv";
                dlg.FileName = "results.csv";
                if (dlg.ShowDialog(this) != DialogResult.OK) return;

                StringBuilder sb = new StringBuilder();
                for (int c = 0; c < _table.Columns.Count; c++)
                {
                    if (c > 0) sb.Append(';');
                    sb.Append(_table.Columns[c].ColumnName);
                }
                sb.AppendLine();
                foreach (DataRow row in _table.Rows)
                {
                    for (int c = 0; c < _table.Columns.Count; c++)
                    {
                        if (c > 0) sb.Append(';');
                        object v = row[c];
                        if (v is double)
                            sb.Append(((double)v).ToString("R", CultureInfo.InvariantCulture));
                        else
                            sb.Append(Convert.ToString(v));
                    }
                    sb.AppendLine();
                }
                File.WriteAllText(dlg.FileName, sb.ToString(), Encoding.UTF8);
            }
        }
    }
}
