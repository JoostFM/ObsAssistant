namespace ObsAssistant.WinForms;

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
        this.contentPanel = new System.Windows.Forms.FlowLayoutPanel();
        this.btnAddContent = new System.Windows.Forms.Button();
        this.btnSave = new System.Windows.Forms.Button();
        this.lblTitle = new System.Windows.Forms.Label();
        this.txtContent = new System.Windows.Forms.TextBox();
        this.cmbType = new System.Windows.Forms.ComboBox();
        this.groupBoxEditor = new System.Windows.Forms.GroupBox();
        this.lblObsStatus = new System.Windows.Forms.Label();
        this.cmbScenes = new System.Windows.Forms.ComboBox();
        this.btnSwitchScene = new System.Windows.Forms.Button();
        this.ObsStatusTimer = new System.Windows.Forms.Timer();
        this.groupBoxEditor.SuspendLayout();
        this.SuspendLayout();

        //
        // contentPanel
        //
        this.contentPanel.Anchor = (System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left);
        this.contentPanel.Location = new System.Drawing.Point(30, 500);
        this.contentPanel.Name = "contentPanel";
        this.contentPanel.Size = new System.Drawing.Size(740, 250);
        this.contentPanel.TabIndex = 0;

        //
        // btnAddContent
        //
        this.btnAddContent.Location = new System.Drawing.Point(30, 380);
        this.btnAddContent.Name = "btnAddContent";
        this.btnAddContent.Size = new System.Drawing.Size(150, 30);
        this.btnAddContent.TabIndex = 1;
        this.btnAddContent.Text = "Add Content";
        this.btnAddContent.Click += new System.EventHandler(this.btnAddContent_Click);

        //
        // btnSave
        //
        this.btnSave.Location = new System.Drawing.Point(190, 380);
        this.btnSave.Name = "btnSave";
        this.btnSave.Size = new System.Drawing.Size(100, 30);
        this.btnSave.TabIndex = 2;
        this.btnSave.Text = "Save";
        this.btnSave.Click += new System.EventHandler(this.btnSave_Click);

        //
        // lblTitle
        //
        this.lblTitle.AutoSize = true;
        this.lblTitle.Location = new System.Drawing.Point(30, 380);
        this.lblTitle.Name = "lblTitle";
        this.lblTitle.Size = new System.Drawing.Size(40, 13);
        this.lblTitle.Text = "Title:";

        //
        // txtContent
        //
        this.txtContent.Location = new System.Drawing.Point(30, 420);
        this.txtContent.Name = "txtContent";
        this.txtContent.Size = new System.Drawing.Size(740, 20);
        this.txtContent.TabIndex = 3;

        //
        // cmbType
        //
        this.cmbType.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
        this.cmbType.FormattingEnabled = true;
        this.cmbType.Location = new System.Drawing.Point(30, 450);
        this.cmbType.Name = "cmbType";
        this.cmbType.Size = new System.Drawing.Size(150, 20);
        this.cmbType.TabIndex = 4;
        this.cmbType.Text = "Type";

        //
        // groupBoxEditor
        //
        this.groupBoxEditor.Controls.Add(this.lblTitle);
        this.groupBoxEditor.Controls.Add(this.txtContent);
        this.groupBoxEditor.Controls.Add(this.cmbType);
        this.groupBoxEditor.Controls.Add(this.btnAddContent);
        this.groupBoxEditor.Controls.Add(this.btnSave);
        this.groupBoxEditor.Location = new System.Drawing.Point(30, 120);
        this.groupBoxEditor.Name = "groupBoxEditor";
        this.groupBoxEditor.Size = new System.Drawing.Size(740, 350);
        this.groupBoxEditor.TabIndex = 5;
        this.groupBoxEditor.TabStop = false;
        this.groupBoxEditor.Text = "Content Editor";

        //
        // lblObsStatus
        //
        this.lblObsStatus.AutoSize = true;
        this.lblObsStatus.Location = new System.Drawing.Point(12, 12);
        this.lblObsStatus.Name = "lblObsStatus";
        this.lblObsStatus.Size = new System.Drawing.Size(90, 13);
        this.lblObsStatus.Text = "○ Disconnected";

        //
        // cmbScenes
        //
        this.cmbScenes.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
        this.cmbScenes.FormattingEnabled = true;
        this.cmbScenes.Location = new System.Drawing.Point(12, 40);
        this.cmbScenes.Name = "cmbScenes";
        this.cmbScenes.Size = new System.Drawing.Size(300, 20);
        this.cmbScenes.TabIndex = 6;

        //
        // btnSwitchScene
        //
        this.btnSwitchScene.Location = new System.Drawing.Point(12, 70);
        this.btnSwitchScene.Name = "btnSwitchScene";
        this.btnSwitchScene.Size = new System.Drawing.Size(150, 30);
        this.btnSwitchScene.TabIndex = 7;
        this.btnSwitchScene.Text = "Switch Scene";
        this.btnSwitchScene.Click += new System.EventHandler(this.btnSwitchScene_Click);

        //
        // ObsStatusTimer
        //
        this.ObsStatusTimer.Enabled = true;
        this.ObsStatusTimer.Interval = 1000;
        this.ObsStatusTimer.Tick += new System.EventHandler(this.ObsStatusTimer_Tick);

        //
        // Form1
        //
        this.AutoScaleDimensions = new System.Drawing.SizeF(6.0F, 13.5F);
        this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
        this.ClientSize = new System.Drawing.Size(800, 800);
        this.Controls.Add(this.groupBoxEditor);
        this.Controls.Add(this.contentPanel);
        this.Controls.Add(this.lblObsStatus);
        this.Controls.Add(this.cmbScenes);
        this.Controls.Add(this.btnSwitchScene);
        this.Name = "Form1";
        this.Text = "ObsAssistant";

        this.ResumeLayout(false);
    }

    private System.Windows.Forms.FlowLayoutPanel contentPanel;
    private System.Windows.Forms.Button btnAddContent;
    private System.Windows.Forms.Button btnSave;
    private System.Windows.Forms.Label lblTitle;
    private System.Windows.Forms.TextBox txtContent;
    private System.Windows.Forms.ComboBox cmbType;
    private System.Windows.Forms.GroupBox groupBoxEditor;
    private System.Windows.Forms.Label lblObsStatus;
    private System.Windows.Forms.ComboBox cmbScenes;
    private System.Windows.Forms.Button btnSwitchScene;
    private System.Windows.Forms.Timer ObsStatusTimer;
}
    #endregion