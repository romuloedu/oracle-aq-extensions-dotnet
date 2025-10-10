namespace SquareLabs.OracleAQ.ObjectGenerator.Forms
{
    partial class MainForm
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
            txtSelect = new TextBox();
            btnGenerate = new Button();
            tabControl = new TabControl();
            tabQueue = new TabPage();
            txtQueue = new TextBox();
            btnCopyQueue = new Button();
            tabTrigger = new TabPage();
            txtTrigger = new TextBox();
            btnCopyTrigger = new Button();
            lblSelect = new Label();
            lblObjectName = new Label();
            txtObjectName = new TextBox();
            lblOwner = new Label();
            txtOwner = new TextBox();
            grpTriggerOptions = new GroupBox();
            chkInsert = new CheckBox();
            chkUpdate = new CheckBox();
            chkDelete = new CheckBox();
            chkForEachRow = new CheckBox();
            lblSpecificColumns = new Label();
            txtSpecificColumns = new TextBox();
            tabControl.SuspendLayout();
            tabQueue.SuspendLayout();
            tabTrigger.SuspendLayout();
            grpTriggerOptions.SuspendLayout();
            SuspendLayout();
            // 
            // txtSelect
            // 
            txtSelect.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            txtSelect.Location = new Point(12, 35);
            txtSelect.Multiline = true;
            txtSelect.Name = "txtSelect";
            txtSelect.ScrollBars = ScrollBars.Vertical;
            txtSelect.Size = new Size(776, 100);
            txtSelect.TabIndex = 0;
            // 
            // btnGenerate
            // 
            btnGenerate.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnGenerate.Location = new Point(713, 285);
            btnGenerate.Name = "btnGenerate";
            btnGenerate.Size = new Size(75, 23);
            btnGenerate.TabIndex = 4;
            btnGenerate.Text = "Gerar";
            btnGenerate.UseVisualStyleBackColor = true;
            btnGenerate.Click += btnGenerate_Click;
            // 
            // tabControl
            // 
            tabControl.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            tabControl.Controls.Add(tabQueue);
            tabControl.Controls.Add(tabTrigger);
            tabControl.Location = new Point(12, 314);
            tabControl.Name = "tabControl";
            tabControl.SelectedIndex = 0;
            tabControl.Size = new Size(776, 314);
            tabControl.TabIndex = 5;
            // 
            // tabQueue
            // 
            tabQueue.Controls.Add(btnCopyQueue);
            tabQueue.Controls.Add(txtQueue);
            tabQueue.Location = new Point(4, 24);
            tabQueue.Name = "tabQueue";
            tabQueue.Padding = new Padding(3);
            tabQueue.Size = new Size(768, 286);
            tabQueue.TabIndex = 0;
            tabQueue.Text = "Queue";
            tabQueue.UseVisualStyleBackColor = true;
            // 
            // txtQueue
            // 
            txtQueue.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            txtQueue.Font = new Font("Consolas", 9F);
            txtQueue.Location = new Point(6, 6);
            txtQueue.Multiline = true;
            txtQueue.Name = "txtQueue";
            txtQueue.ReadOnly = true;
            txtQueue.ScrollBars = ScrollBars.Both;
            txtQueue.Size = new Size(756, 245);
            txtQueue.TabIndex = 0;
            // 
            // btnCopyQueue
            // 
            btnCopyQueue.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            btnCopyQueue.Location = new Point(687, 257);
            btnCopyQueue.Name = "btnCopyQueue";
            btnCopyQueue.Size = new Size(75, 23);
            btnCopyQueue.TabIndex = 1;
            btnCopyQueue.Text = "Copiar";
            btnCopyQueue.UseVisualStyleBackColor = true;
            btnCopyQueue.Click += btnCopyQueue_Click;
            // 
            // tabTrigger
            // 
            tabTrigger.Controls.Add(btnCopyTrigger);
            tabTrigger.Controls.Add(txtTrigger);
            tabTrigger.Location = new Point(4, 24);
            tabTrigger.Name = "tabTrigger";
            tabTrigger.Padding = new Padding(3);
            tabTrigger.Size = new Size(768, 286);
            tabTrigger.TabIndex = 1;
            tabTrigger.Text = "Trigger";
            tabTrigger.UseVisualStyleBackColor = true;
            // 
            // txtTrigger
            // 
            txtTrigger.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            txtTrigger.Font = new Font("Consolas", 9F);
            txtTrigger.Location = new Point(6, 6);
            txtTrigger.Multiline = true;
            txtTrigger.Name = "txtTrigger";
            txtTrigger.ReadOnly = true;
            txtTrigger.ScrollBars = ScrollBars.Both;
            txtTrigger.Size = new Size(756, 245);
            txtTrigger.TabIndex = 0;
            // 
            // btnCopyTrigger
            // 
            btnCopyTrigger.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            btnCopyTrigger.Location = new Point(687, 257);
            btnCopyTrigger.Name = "btnCopyTrigger";
            btnCopyTrigger.Size = new Size(75, 23);
            btnCopyTrigger.TabIndex = 1;
            btnCopyTrigger.Text = "Copiar";
            btnCopyTrigger.UseVisualStyleBackColor = true;
            btnCopyTrigger.Click += btnCopyTrigger_Click;
            // 
            // lblSelect
            // 
            lblSelect.AutoSize = true;
            lblSelect.Location = new Point(12, 17);
            lblSelect.Name = "lblSelect";
            lblSelect.Size = new Size(103, 15);
            lblSelect.TabIndex = 6;
            lblSelect.Text = "Instrução SELECT:";
            // 
            // lblObjectName
            // 
            lblObjectName.AutoSize = true;
            lblObjectName.Location = new Point(12, 149);
            lblObjectName.Name = "lblObjectName";
            lblObjectName.Size = new Size(104, 15);
            lblObjectName.TabIndex = 7;
            lblObjectName.Text = "Nome do Objeto:";
            // 
            // txtObjectName
            // 
            txtObjectName.Location = new Point(122, 146);
            txtObjectName.Name = "txtObjectName";
            txtObjectName.Size = new Size(200, 23);
            txtObjectName.TabIndex = 1;
            // 
            // lblOwner
            // 
            lblOwner.AutoSize = true;
            lblOwner.Location = new Point(328, 149);
            lblOwner.Name = "lblOwner";
            lblOwner.Size = new Size(43, 15);
            lblOwner.TabIndex = 9;
            lblOwner.Text = "Owner:";
            // 
            // txtOwner
            // 
            txtOwner.Location = new Point(377, 146);
            txtOwner.Name = "txtOwner";
            txtOwner.Size = new Size(150, 23);
            txtOwner.TabIndex = 2;
            // 
            // grpTriggerOptions
            // 
            grpTriggerOptions.Controls.Add(chkInsert);
            grpTriggerOptions.Controls.Add(chkUpdate);
            grpTriggerOptions.Controls.Add(chkDelete);
            grpTriggerOptions.Controls.Add(chkForEachRow);
            grpTriggerOptions.Controls.Add(lblSpecificColumns);
            grpTriggerOptions.Controls.Add(txtSpecificColumns);
            grpTriggerOptions.Location = new Point(12, 180);
            grpTriggerOptions.Name = "grpTriggerOptions";
            grpTriggerOptions.Size = new Size(776, 99);
            grpTriggerOptions.TabIndex = 3;
            grpTriggerOptions.TabStop = false;
            grpTriggerOptions.Text = "Opções da Trigger";
            // 
            // chkInsert
            // 
            chkInsert.AutoSize = true;
            chkInsert.Checked = true;
            chkInsert.CheckState = CheckState.Checked;
            chkInsert.Location = new Point(15, 22);
            chkInsert.Name = "chkInsert";
            chkInsert.Size = new Size(58, 19);
            chkInsert.TabIndex = 0;
            chkInsert.Text = "INSERT";
            chkInsert.UseVisualStyleBackColor = true;
            // 
            // chkUpdate
            // 
            chkUpdate.AutoSize = true;
            chkUpdate.Checked = true;
            chkUpdate.CheckState = CheckState.Checked;
            chkUpdate.Location = new Point(79, 22);
            chkUpdate.Name = "chkUpdate";
            chkUpdate.Size = new Size(68, 19);
            chkUpdate.TabIndex = 1;
            chkUpdate.Text = "UPDATE";
            chkUpdate.UseVisualStyleBackColor = true;
            // 
            // chkDelete
            // 
            chkDelete.AutoSize = true;
            chkDelete.Location = new Point(153, 22);
            chkDelete.Name = "chkDelete";
            chkDelete.Size = new Size(64, 19);
            chkDelete.TabIndex = 2;
            chkDelete.Text = "DELETE";
            chkDelete.UseVisualStyleBackColor = true;
            // 
            // chkForEachRow
            // 
            chkForEachRow.AutoSize = true;
            chkForEachRow.Checked = true;
            chkForEachRow.CheckState = CheckState.Checked;
            chkForEachRow.Location = new Point(250, 22);
            chkForEachRow.Name = "chkForEachRow";
            chkForEachRow.Size = new Size(100, 19);
            chkForEachRow.TabIndex = 3;
            chkForEachRow.Text = "FOR EACH ROW";
            chkForEachRow.UseVisualStyleBackColor = true;
            // 
            // lblSpecificColumns
            // 
            lblSpecificColumns.AutoSize = true;
            lblSpecificColumns.Location = new Point(15, 51);
            lblSpecificColumns.Name = "lblSpecificColumns";
            lblSpecificColumns.Size = new Size(247, 15);
            lblSpecificColumns.TabIndex = 4;
            lblSpecificColumns.Text = "Colunas específicas (separadas por vírgula):";
            // 
            // txtSpecificColumns
            // 
            txtSpecificColumns.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            txtSpecificColumns.Location = new Point(15, 70);
            txtSpecificColumns.Name = "txtSpecificColumns";
            txtSpecificColumns.PlaceholderText = "Ex: COLUNA1, COLUNA2 (deixe vazio para monitorar todas as colunas)";
            txtSpecificColumns.Size = new Size(750, 23);
            txtSpecificColumns.TabIndex = 5;
            // 
            // MainForm
            // 
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(800, 640);
            Controls.Add(grpTriggerOptions);
            Controls.Add(txtOwner);
            Controls.Add(lblOwner);
            Controls.Add(txtObjectName);
            Controls.Add(lblObjectName);
            Controls.Add(lblSelect);
            Controls.Add(tabControl);
            Controls.Add(btnGenerate);
            Controls.Add(txtSelect);
            MinimumSize = new Size(600, 500);
            Name = "MainForm";
            StartPosition = FormStartPosition.CenterScreen;
            Text = "Oracle AQ Object Generator";
            tabControl.ResumeLayout(false);
            tabQueue.ResumeLayout(false);
            tabQueue.PerformLayout();
            tabTrigger.ResumeLayout(false);
            tabTrigger.PerformLayout();
            grpTriggerOptions.ResumeLayout(false);
            grpTriggerOptions.PerformLayout();
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private TextBox txtSelect;
        private Button btnGenerate;
        private TabControl tabControl;
        private TabPage tabQueue;
        private TextBox txtQueue;
        private Button btnCopyQueue;
        private TabPage tabTrigger;
        private TextBox txtTrigger;
        private Button btnCopyTrigger;
        private Label lblSelect;
        private Label lblObjectName;
        private TextBox txtObjectName;
        private Label lblOwner;
        private TextBox txtOwner;
        private GroupBox grpTriggerOptions;
        private CheckBox chkInsert;
        private CheckBox chkUpdate;
        private CheckBox chkDelete;
        private CheckBox chkForEachRow;
        private Label lblSpecificColumns;
        private TextBox txtSpecificColumns;
    }
}