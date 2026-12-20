namespace ObsStudioTest
{
    partial class Form1
    {
        /// <summary>
        ///  Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        ///  Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        ///  Required method for Designer support - do not modify
        ///  the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            pnlStartStop = new Panel();
            btnStart = new Button();
            btnStop = new Button();
            pnlLog = new Panel();
            tbLog = new TextBox();
            label1 = new Label();
            pnlStartStop.SuspendLayout();
            pnlLog.SuspendLayout();
            SuspendLayout();
            // 
            // pnlStartStop
            // 
            pnlStartStop.Controls.Add(btnStart);
            pnlStartStop.Controls.Add(btnStop);
            pnlStartStop.Dock = DockStyle.Bottom;
            pnlStartStop.Location = new Point(0, 545);
            pnlStartStop.Margin = new Padding(3, 4, 3, 4);
            pnlStartStop.MinimumSize = new Size(229, 0);
            pnlStartStop.Name = "pnlStartStop";
            pnlStartStop.Size = new Size(914, 55);
            pnlStartStop.TabIndex = 0;
            // 
            // btnStart
            // 
            btnStart.Dock = DockStyle.Left;
            btnStart.Location = new Point(0, 0);
            btnStart.Margin = new Padding(3, 4, 3, 4);
            btnStart.Name = "btnStart";
            btnStart.Size = new Size(80, 55);
            btnStart.TabIndex = 0;
            btnStart.Text = "Start";
            btnStart.UseVisualStyleBackColor = true;
            btnStart.Click += btnStart_Click;
            // 
            // btnStop
            // 
            btnStop.Dock = DockStyle.Right;
            btnStop.Location = new Point(828, 0);
            btnStop.Margin = new Padding(3, 4, 3, 4);
            btnStop.Name = "btnStop";
            btnStop.Size = new Size(86, 55);
            btnStop.TabIndex = 1;
            btnStop.Text = "Stop";
            btnStop.UseVisualStyleBackColor = true;
            btnStop.Click += btnStop_Click;
            // 
            // pnlLog
            // 
            pnlLog.Controls.Add(tbLog);
            pnlLog.Controls.Add(label1);
            pnlLog.Dock = DockStyle.Fill;
            pnlLog.Location = new Point(0, 0);
            pnlLog.Margin = new Padding(3, 4, 3, 4);
            pnlLog.Name = "pnlLog";
            pnlLog.Size = new Size(914, 545);
            pnlLog.TabIndex = 2;
            // 
            // tbLog
            // 
            tbLog.Dock = DockStyle.Fill;
            tbLog.Location = new Point(0, 20);
            tbLog.Margin = new Padding(3, 4, 3, 4);
            tbLog.Multiline = true;
            tbLog.Name = "tbLog";
            tbLog.ScrollBars = ScrollBars.Both;
            tbLog.Size = new Size(914, 525);
            tbLog.TabIndex = 2;
            // 
            // label1
            // 
            label1.AutoSize = true;
            label1.Dock = DockStyle.Top;
            label1.Location = new Point(0, 0);
            label1.Name = "label1";
            label1.Size = new Size(37, 20);
            label1.TabIndex = 3;
            label1.Text = "Log:";
            // 
            // Form1
            // 
            AutoScaleDimensions = new SizeF(8F, 20F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(914, 600);
            Controls.Add(pnlLog);
            Controls.Add(pnlStartStop);
            Margin = new Padding(3, 4, 3, 4);
            MinimumSize = new Size(226, 47);
            Name = "Form1";
            Text = "Form1";
            pnlStartStop.ResumeLayout(false);
            pnlLog.ResumeLayout(false);
            pnlLog.PerformLayout();
            ResumeLayout(false);
        }

        #endregion

        private Panel pnlStartStop;
        private Button btnStart;
        private Button btnStop;
        private Panel pnlLog;
        private TextBox tbLog;
        private Label label1;
    }
}
