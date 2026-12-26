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
        components = new System.ComponentModel.Container();
        contentPanel = new FlowLayoutPanel();
        btnAddContent = new Button();
        btnSave = new Button();
        lblTitle = new Label();
        txtContent = new TextBox();
        cmbType = new ComboBox();
        groupBoxEditor = new GroupBox();
        lblObsStatus = new Label();
        cmbScenes = new ComboBox();
        btnSwitchScene = new Button();
        lblMicStatus = new Label();
        chkMicEvents = new CheckBox();
        btnDefaultScene = new Button();
        btnNowPlayingVisible = new Button();
        btnNowPlayingHidden = new Button();
        cmbBillboards = new ComboBox();
        btnApplyBillboard = new Button();
        groupBoxSceneControls = new GroupBox();
        ObsStatusTimer = new System.Windows.Forms.Timer(components);
        groupBoxEditor.SuspendLayout();
        SuspendLayout();
        // 
        // contentPanel
        // 
        contentPanel.FlowDirection = FlowDirection.TopDown;
        contentPanel.Location = new Point(35, 133);
        contentPanel.Margin = new Padding(4, 3, 4, 3);
        contentPanel.Name = "contentPanel";
        contentPanel.Size = new Size(412, 701);
        contentPanel.TabIndex = 0;
        // 
        // btnAddContent
        // 
        btnAddContent.Location = new Point(35, 422);
        btnAddContent.Margin = new Padding(4, 3, 4, 3);
        btnAddContent.Name = "btnAddContent";
        btnAddContent.Size = new Size(175, 33);
        btnAddContent.TabIndex = 1;
        btnAddContent.Text = "Add Content";
        btnAddContent.Click += btnAddContent_Click;
        // 
        // btnSave
        // 
        btnSave.Location = new Point(222, 422);
        btnSave.Margin = new Padding(4, 3, 4, 3);
        btnSave.Name = "btnSave";
        btnSave.Size = new Size(117, 33);
        btnSave.TabIndex = 2;
        btnSave.Text = "Save";
        // 
        // lblTitle
        // 
        lblTitle.AutoSize = true;
        lblTitle.Location = new Point(35, 422);
        lblTitle.Margin = new Padding(4, 0, 4, 0);
        lblTitle.Name = "lblTitle";
        lblTitle.Size = new Size(33, 15);
        lblTitle.TabIndex = 0;
        lblTitle.Text = "Title:";
        // 
        // txtContent
        // 
        txtContent.Location = new Point(35, 467);
        txtContent.Margin = new Padding(4, 3, 4, 3);
        txtContent.Name = "txtContent";
        txtContent.Size = new Size(863, 23);
        txtContent.TabIndex = 3;
        // 
        // cmbType
        // 
        cmbType.DropDownStyle = ComboBoxStyle.DropDownList;
        cmbType.FormattingEnabled = true;
        cmbType.Location = new Point(35, 500);
        cmbType.Margin = new Padding(4, 3, 4, 3);
        cmbType.Name = "cmbType";
        cmbType.Size = new Size(174, 23);
        cmbType.TabIndex = 4;
        // 
        // groupBoxEditor
        // 
        groupBoxEditor.Controls.Add(lblTitle);
        groupBoxEditor.Controls.Add(txtContent);
        groupBoxEditor.Controls.Add(cmbType);
        groupBoxEditor.Controls.Add(btnAddContent);
        groupBoxEditor.Controls.Add(btnSave);
        groupBoxEditor.Location = new Point(482, 133);
        groupBoxEditor.Margin = new Padding(4, 3, 4, 3);
        groupBoxEditor.Name = "groupBoxEditor";
        groupBoxEditor.Padding = new Padding(4, 3, 4, 3);
        groupBoxEditor.Size = new Size(416, 701);
        groupBoxEditor.TabIndex = 5;
        groupBoxEditor.TabStop = false;
        groupBoxEditor.Text = "Content Editor";
        // 
        // lblObsStatus
        // 
        lblObsStatus.BackColor = Color.Firebrick;
        lblObsStatus.BorderStyle = BorderStyle.FixedSingle;
        lblObsStatus.Font = new Font("Segoe UI", 12F, FontStyle.Bold);
        lblObsStatus.ForeColor = Color.White;
        lblObsStatus.Location = new Point(14, 12);
        lblObsStatus.Margin = new Padding(4, 0, 4, 0);
        lblObsStatus.Name = "lblObsStatus";
        lblObsStatus.Size = new Size(190, 44);
        lblObsStatus.TabIndex = 6;
        lblObsStatus.Text = "OBS DISCONNECTED";
        lblObsStatus.TextAlign = ContentAlignment.MiddleCenter;
        // 
        // cmbScenes
        // 
        cmbScenes.DropDownStyle = ComboBoxStyle.DropDownList;
        cmbScenes.FormattingEnabled = true;
        cmbScenes.Location = new Point(14, 66);
        cmbScenes.Margin = new Padding(4, 3, 4, 3);
        cmbScenes.Name = "cmbScenes";
        cmbScenes.Size = new Size(349, 23);
        cmbScenes.TabIndex = 6;
        // 
        // btnSwitchScene
        // 
        btnSwitchScene.Location = new Point(14, 100);
        btnSwitchScene.Margin = new Padding(4, 3, 4, 3);
        btnSwitchScene.Name = "btnSwitchScene";
        btnSwitchScene.Size = new Size(175, 33);
        btnSwitchScene.TabIndex = 7;
        btnSwitchScene.Text = "Switch Scene";
        btnSwitchScene.Click += btnSwitchScene_Click;
        //
        // lblMicStatus
        //
        lblMicStatus.BackColor = Color.Firebrick;
        lblMicStatus.BorderStyle = BorderStyle.FixedSingle;
        lblMicStatus.Font = new Font("Segoe UI", 12F, FontStyle.Bold);
        lblMicStatus.ForeColor = Color.White;
        lblMicStatus.Location = new Point(220, 12);
        lblMicStatus.Name = "lblMicStatus";
        lblMicStatus.Size = new Size(190, 44);
        lblMicStatus.TabIndex = 8;
        lblMicStatus.Text = "MIC OFF";
        lblMicStatus.TextAlign = ContentAlignment.MiddleCenter;
        //
        // chkMicEvents
        //
        chkMicEvents.AutoSize = true;
        chkMicEvents.Location = new Point(220, 107);
        chkMicEvents.Name = "chkMicEvents";
        chkMicEvents.Size = new Size(173, 19);
        chkMicEvents.TabIndex = 9;
        chkMicEvents.Text = "Microphone scene switching";
        chkMicEvents.CheckedChanged += chkMicEvents_CheckedChanged;
        //
        // groupBoxSceneControls
        //
        groupBoxSceneControls.Controls.Add(btnDefaultScene);
        groupBoxSceneControls.Controls.Add(btnNowPlayingVisible);
        groupBoxSceneControls.Controls.Add(btnNowPlayingHidden);
        groupBoxSceneControls.Controls.Add(cmbBillboards);
        groupBoxSceneControls.Controls.Add(btnApplyBillboard);
        groupBoxSceneControls.Location = new Point(482, 13);
        groupBoxSceneControls.Name = "groupBoxSceneControls";
        groupBoxSceneControls.Size = new Size(416, 112);
        groupBoxSceneControls.TabIndex = 10;
        groupBoxSceneControls.TabStop = false;
        groupBoxSceneControls.Text = "OBS Scene Controls";
        //
        // btnDefaultScene
        //
        btnDefaultScene.Location = new Point(12, 22);
        btnDefaultScene.Name = "btnDefaultScene";
        btnDefaultScene.Size = new Size(120, 30);
        btnDefaultScene.TabIndex = 11;
        btnDefaultScene.Text = "Default Scene";
        btnDefaultScene.Click += btnDefaultScene_Click;
        //
        // btnNowPlayingVisible
        //
        btnNowPlayingVisible.Location = new Point(138, 22);
        btnNowPlayingVisible.Name = "btnNowPlayingVisible";
        btnNowPlayingVisible.Size = new Size(125, 30);
        btnNowPlayingVisible.TabIndex = 12;
        btnNowPlayingVisible.Text = "Now Playing Visible";
        btnNowPlayingVisible.Click += btnNowPlayingVisible_Click;
        //
        // btnNowPlayingHidden
        //
        btnNowPlayingHidden.Location = new Point(269, 22);
        btnNowPlayingHidden.Name = "btnNowPlayingHidden";
        btnNowPlayingHidden.Size = new Size(135, 30);
        btnNowPlayingHidden.TabIndex = 13;
        btnNowPlayingHidden.Text = "Now Playing Hidden";
        btnNowPlayingHidden.Click += btnNowPlayingHidden_Click;
        //
        // cmbBillboards
        //
        cmbBillboards.DropDownStyle = ComboBoxStyle.DropDownList;
        cmbBillboards.Location = new Point(12, 68);
        cmbBillboards.Name = "cmbBillboards";
        cmbBillboards.Size = new Size(251, 23);
        cmbBillboards.TabIndex = 14;
        //
        // btnApplyBillboard
        //
        btnApplyBillboard.Location = new Point(269, 66);
        btnApplyBillboard.Name = "btnApplyBillboard";
        btnApplyBillboard.Size = new Size(135, 30);
        btnApplyBillboard.TabIndex = 15;
        btnApplyBillboard.Text = "Show Billboard";
        btnApplyBillboard.Click += btnApplyBillboard_Click;
        // 
        // ObsStatusTimer
        // 
        ObsStatusTimer.Enabled = true;
        ObsStatusTimer.Interval = 1000;
        ObsStatusTimer.Tick += ObsStatusTimer_Tick;
        // 
        // Form1
        // 
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(933, 889);
        Controls.Add(groupBoxEditor);
        Controls.Add(contentPanel);
        Controls.Add(lblObsStatus);
        Controls.Add(cmbScenes);
        Controls.Add(btnSwitchScene);
        Controls.Add(lblMicStatus);
        Controls.Add(chkMicEvents);
        Controls.Add(groupBoxSceneControls);
        Margin = new Padding(4, 3, 4, 3);
        Name = "Form1";
        Text = "ObsAssistant";
        groupBoxEditor.ResumeLayout(false);
        groupBoxEditor.PerformLayout();
        ResumeLayout(false);
        PerformLayout();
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
    private System.Windows.Forms.Label lblMicStatus;
    private System.Windows.Forms.CheckBox chkMicEvents;
    private System.Windows.Forms.Button btnDefaultScene;
    private System.Windows.Forms.Button btnNowPlayingVisible;
    private System.Windows.Forms.Button btnNowPlayingHidden;
    private System.Windows.Forms.ComboBox cmbBillboards;
    private System.Windows.Forms.Button btnApplyBillboard;
    private System.Windows.Forms.GroupBox groupBoxSceneControls;
    private System.Windows.Forms.Timer ObsStatusTimer;
}
    #endregion