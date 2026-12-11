using System;
using System.Drawing;
using System.Windows.Forms;

namespace SimpleDrawing
{
    /// <summary>
    /// Диалог "About" - информация за програмата и автора.
    /// </summary>
    public class frmAbout : Form
    {
        public const string AuthorName = "Георги Георгиев Георгиев";
        public const string FacultyNumber = "2301262013";
        public const string Specialty = "Информатика - задочно обучение";

        public const string ProgramName = "Stella v1.0 - система за симулация на математически модели";

        public frmAbout()
        {
            this.Text = "About";
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.ShowInTaskbar = false;
            this.StartPosition = FormStartPosition.CenterParent;
            this.ClientSize = new Size(460, 300);
            this.BackColor = Color.White;
            this.Font = new Font("Tahoma", 9F);

            PictureBox icon = new PictureBox();
            icon.Image = Properties.Resources._006_simulator;
            icon.SizeMode = PictureBoxSizeMode.Zoom;
            icon.Location = new Point(20, 20);
            icon.Size = new Size(64, 64);
            this.Controls.Add(icon);

            Label title = new Label();
            title.Text = ProgramName;
            title.Font = new Font("Tahoma", 11F, FontStyle.Bold);
            title.Location = new Point(100, 20);
            title.Size = new Size(340, 44);
            this.Controls.Add(title);

            Label info = new Label();
            info.Text =
                "Графична система за системно-динамично моделиране\r\n" +
                "(запаси, потоци, коефициенти, връзки, таблици и графики).\r\n\r\n" +
                "Автор:  " + AuthorName + "\r\n" +
                "Факултетен номер:  " + FacultyNumber + "\r\n" +
                Specialty + "\r\n\r\n" +
                "Курсов проект по Информационно моделиране, " + DateTime.Now.Year;
            info.Location = new Point(100, 70);
            info.Size = new Size(345, 170);
            this.Controls.Add(info);

            Button ok = new Button();
            ok.Text = "OK";
            ok.DialogResult = DialogResult.OK;
            ok.Location = new Point(this.ClientSize.Width - 95, this.ClientSize.Height - 40);
            ok.Size = new Size(75, 25);
            this.Controls.Add(ok);
            this.AcceptButton = ok;
            this.CancelButton = ok;
        }
    }
}
