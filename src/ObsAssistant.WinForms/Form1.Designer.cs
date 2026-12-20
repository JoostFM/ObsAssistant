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
        this.groupBoxEditor.SuspendLayout();
        this.SuspendLayout();

        //
        // contentPanel
        //
        this.contentPanel.Anchor = (System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left);
        this.contentPanel.Location = new System.Drawing.Point(12, 12);
        this.contentPanel.Name = "contentPanel";
        this.contentPanel.Size = new System.Drawing.Size(580, 250);
        this.contentPanel.TabIndex = 0;

        //
        // btnAddContent
        //
        this.btnAddContent.Location = new System.Drawing.Point(12, 270);
        this.btnAddContent.Name = "btnAddContent";
        this.btnAddContent.Size = new System.Drawing.Size(150, 30);
        this.btnAddContent.TabIndex = 1;
        this.btnAddContent.Text = "Add Content";
        this.btnAddContent.Click += new System.EventHandler(this.btnAddContent_Click);

        //
        // btnSave
        //
        this.btnSave.Location = new System.Drawing.Point(170, 270);
        this.btnSave.Name = "btnSave";
        this.btnSave.Size = new System.Drawing.Size(100, 30);
        this.btnSave.TabIndex = 2;
        this.btnSave.Text = "Save";
        this.btnSave.Click += new System.EventHandler(this.btnSave_Click);

        //
        // lblTitle
        //
        this.lblTitle.AutoSize = true;
        this.lblTitle.Location = new System.Drawing.Point(12, 270);
        this.lblTitle.Name = "lblTitle";
        this.lblTitle.Size = new System.Drawing.Size(40, 13);
        this.lblTitle.Text = "Title:";

        //
        // txtContent
        //
        this.txtContent.Location = new System.Drawing.Point(12, 310);
        this.txtContent.Name = "txtContent";
        this.txtContent.Size = new System.Drawing.Size(580, 20);
        this.txtContent.TabIndex = 3;

        //
        // cmbType
        //
        this.cmbType.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
        this.cmbType.FormattingEnabled = true;
        this.cmbType.Location = new System.Drawing.Point(12, 335);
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
        this.groupBoxEditor.Location = new System.Drawing.Point(12, 12);
        this.groupBoxEditor.Name = "groupBoxEditor";
        this.groupBoxEditor.Size = new System.Drawing.Size(600, 370);
        this.groupBoxEditor.TabIndex = 5;
        this.groupBoxEditor.TabStop = false;
        this.groupBoxEditor.Text = "Content Editor";

        //
        // Form1
        //
        this.AutoScaleDimensions = new System.Drawing.SizeF(6.0F, 13.5F);
        this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
        this.ClientSize = new System.Drawing.Size(620, 400);
        this.Controls.Add(this.groupBoxEditor);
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
}
    #endregion