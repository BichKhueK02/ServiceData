namespace ServiceData
{
    partial class Form1_Saoluu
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
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(Form1_Saoluu));
            tableLayoutPanel1 = new TableLayoutPanel();
            tableLayoutPanel3 = new TableLayoutPanel();
            label1 = new Label();
            pictureBox1_HinhDaiDien = new PictureBox();
            groupBox1 = new GroupBox();
            treeView1 = new TreeView();
            groupBox2 = new GroupBox();
            tableLayoutPanel2 = new TableLayoutPanel();
            kryptonButton2_TaoBanSaoLuu = new Krypton.Toolkit.KryptonButton();
            label1_TenThuMucVuaTao = new Label();
            kryptonButton1_XoaBanSaoLuu = new Krypton.Toolkit.KryptonButton();
            statusStrip1 = new StatusStrip();
            toolStripStatusLabel1 = new ToolStripStatusLabel();
            toolStripStatusLabel2 = new ToolStripStatusLabel();
            sqliteCommand1 = new Microsoft.Data.Sqlite.SqliteCommand();
            toolTip1 = new ToolTip(components);
            tableLayoutPanel1.SuspendLayout();
            tableLayoutPanel3.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)pictureBox1_HinhDaiDien).BeginInit();
            groupBox1.SuspendLayout();
            groupBox2.SuspendLayout();
            tableLayoutPanel2.SuspendLayout();
            statusStrip1.SuspendLayout();
            SuspendLayout();
            // 
            // tableLayoutPanel1
            // 
            tableLayoutPanel1.ColumnCount = 1;
            tableLayoutPanel1.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            tableLayoutPanel1.Controls.Add(tableLayoutPanel3, 0, 0);
            tableLayoutPanel1.Controls.Add(groupBox1, 0, 1);
            tableLayoutPanel1.Controls.Add(groupBox2, 0, 2);
            tableLayoutPanel1.Controls.Add(statusStrip1, 0, 3);
            tableLayoutPanel1.Dock = DockStyle.Fill;
            tableLayoutPanel1.Location = new Point(0, 0);
            tableLayoutPanel1.Name = "tableLayoutPanel1";
            tableLayoutPanel1.RowCount = 4;
            tableLayoutPanel1.RowStyles.Add(new RowStyle(SizeType.Percent, 13.07578F));
            tableLayoutPanel1.RowStyles.Add(new RowStyle(SizeType.Percent, 64.933136F));
            tableLayoutPanel1.RowStyles.Add(new RowStyle(SizeType.Percent, 17.0876675F));
            tableLayoutPanel1.RowStyles.Add(new RowStyle(SizeType.Percent, 5.34918261F));
            tableLayoutPanel1.Size = new Size(1262, 673);
            tableLayoutPanel1.TabIndex = 0;
            // 
            // tableLayoutPanel3
            // 
            tableLayoutPanel3.ColumnCount = 2;
            tableLayoutPanel3.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 10.5095539F));
            tableLayoutPanel3.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 89.49045F));
            tableLayoutPanel3.Controls.Add(label1, 1, 0);
            tableLayoutPanel3.Controls.Add(pictureBox1_HinhDaiDien, 0, 0);
            tableLayoutPanel3.Dock = DockStyle.Fill;
            tableLayoutPanel3.Location = new Point(3, 3);
            tableLayoutPanel3.Name = "tableLayoutPanel3";
            tableLayoutPanel3.RowCount = 1;
            tableLayoutPanel3.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            tableLayoutPanel3.Size = new Size(1256, 81);
            tableLayoutPanel3.TabIndex = 3;
            // 
            // label1
            // 
            label1.Anchor = AnchorStyles.Left;
            label1.AutoSize = true;
            label1.Font = new Font("Courier New", 18F, FontStyle.Italic, GraphicsUnit.Point, 0);
            label1.ForeColor = Color.MediumBlue;
            label1.Location = new Point(135, 23);
            label1.Name = "label1";
            label1.Size = new Size(897, 34);
            label1.TabIndex = 0;
            label1.Text = "Dịch vụ sao lưu cơ sở dữ liệu - PhanMemThiDua2026";
            // 
            // pictureBox1_HinhDaiDien
            // 
            pictureBox1_HinhDaiDien.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            pictureBox1_HinhDaiDien.Image = (Image)resources.GetObject("pictureBox1_HinhDaiDien.Image");
            pictureBox1_HinhDaiDien.Location = new Point(3, 3);
            pictureBox1_HinhDaiDien.Name = "pictureBox1_HinhDaiDien";
            pictureBox1_HinhDaiDien.Size = new Size(126, 75);
            pictureBox1_HinhDaiDien.SizeMode = PictureBoxSizeMode.StretchImage;
            pictureBox1_HinhDaiDien.TabIndex = 1;
            pictureBox1_HinhDaiDien.TabStop = false;
            // 
            // groupBox1
            // 
            groupBox1.Controls.Add(treeView1);
            groupBox1.Dock = DockStyle.Fill;
            groupBox1.Font = new Font("Segoe UI Semibold", 9.792F, FontStyle.Bold | FontStyle.Italic, GraphicsUnit.Point, 0);
            groupBox1.ForeColor = Color.Red;
            groupBox1.Location = new Point(3, 90);
            groupBox1.Name = "groupBox1";
            groupBox1.Size = new Size(1256, 429);
            groupBox1.TabIndex = 0;
            groupBox1.TabStop = false;
            groupBox1.Text = "1. Bản sao lưu hiện tại của bạn";
            // 
            // treeView1
            // 
            treeView1.Dock = DockStyle.Fill;
            treeView1.Font = new Font("Segoe UI", 12F, FontStyle.Italic, GraphicsUnit.Point, 0);
            treeView1.ForeColor = Color.Blue;
            treeView1.Location = new Point(3, 25);
            treeView1.Name = "treeView1";
            treeView1.Size = new Size(1250, 401);
            treeView1.TabIndex = 0;
            // 
            // groupBox2
            // 
            groupBox2.Controls.Add(tableLayoutPanel2);
            groupBox2.Dock = DockStyle.Fill;
            groupBox2.Font = new Font("Segoe UI Semibold", 9.792F, FontStyle.Bold | FontStyle.Italic, GraphicsUnit.Point, 0);
            groupBox2.ForeColor = Color.Red;
            groupBox2.Location = new Point(3, 525);
            groupBox2.Name = "groupBox2";
            groupBox2.Size = new Size(1256, 108);
            groupBox2.TabIndex = 1;
            groupBox2.TabStop = false;
            groupBox2.Text = "2. Tạo bản sao lưu";
            // 
            // tableLayoutPanel2
            // 
            tableLayoutPanel2.ColumnCount = 3;
            tableLayoutPanel2.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 56.56F));
            tableLayoutPanel2.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 21.2F));
            tableLayoutPanel2.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 22.32F));
            tableLayoutPanel2.Controls.Add(kryptonButton2_TaoBanSaoLuu, 2, 0);
            tableLayoutPanel2.Controls.Add(label1_TenThuMucVuaTao, 0, 0);
            tableLayoutPanel2.Controls.Add(kryptonButton1_XoaBanSaoLuu, 1, 0);
            tableLayoutPanel2.Dock = DockStyle.Fill;
            tableLayoutPanel2.Location = new Point(3, 25);
            tableLayoutPanel2.Name = "tableLayoutPanel2";
            tableLayoutPanel2.RowCount = 1;
            tableLayoutPanel2.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            tableLayoutPanel2.Size = new Size(1250, 80);
            tableLayoutPanel2.TabIndex = 1;
            // 
            // kryptonButton2_TaoBanSaoLuu
            // 
            kryptonButton2_TaoBanSaoLuu.Anchor = AnchorStyles.None;
            kryptonButton2_TaoBanSaoLuu.Location = new Point(1012, 17);
            kryptonButton2_TaoBanSaoLuu.Name = "kryptonButton2_TaoBanSaoLuu";
            kryptonButton2_TaoBanSaoLuu.Size = new Size(196, 46);
            kryptonButton2_TaoBanSaoLuu.StateCommon.Border.Rounding = 16F;
            kryptonButton2_TaoBanSaoLuu.StateTracking.Back.Color1 = Color.FromArgb(128, 255, 128);
            kryptonButton2_TaoBanSaoLuu.StateTracking.Back.Color2 = Color.FromArgb(128, 255, 128);
            kryptonButton2_TaoBanSaoLuu.TabIndex = 2;
            kryptonButton2_TaoBanSaoLuu.Values.DropDownArrowColor = Color.Empty;
            kryptonButton2_TaoBanSaoLuu.Values.Image = (Image)resources.GetObject("kryptonButton2_TaoBanSaoLuu.Values.Image");
            kryptonButton2_TaoBanSaoLuu.Values.Text = "Tạo bản sao";
            kryptonButton2_TaoBanSaoLuu.Click += kryptonButton2_TaoBanSaoLuu_Click;
            // 
            // label1_TenThuMucVuaTao
            // 
            label1_TenThuMucVuaTao.Anchor = AnchorStyles.Left;
            label1_TenThuMucVuaTao.AutoSize = true;
            label1_TenThuMucVuaTao.Font = new Font("Segoe UI", 10.2F, FontStyle.Italic, GraphicsUnit.Point, 0);
            label1_TenThuMucVuaTao.ForeColor = Color.FromArgb(0, 0, 192);
            label1_TenThuMucVuaTao.Location = new Point(3, 28);
            label1_TenThuMucVuaTao.Name = "label1_TenThuMucVuaTao";
            label1_TenThuMucVuaTao.Size = new Size(0, 23);
            label1_TenThuMucVuaTao.TabIndex = 0;
            // 
            // kryptonButton1_XoaBanSaoLuu
            // 
            kryptonButton1_XoaBanSaoLuu.Anchor = AnchorStyles.None;
            kryptonButton1_XoaBanSaoLuu.Location = new Point(740, 17);
            kryptonButton1_XoaBanSaoLuu.Margin = new Padding(3, 2, 3, 2);
            kryptonButton1_XoaBanSaoLuu.Name = "kryptonButton1_XoaBanSaoLuu";
            kryptonButton1_XoaBanSaoLuu.Size = new Size(196, 46);
            kryptonButton1_XoaBanSaoLuu.StateCommon.Border.Rounding = 16F;
            kryptonButton1_XoaBanSaoLuu.StateTracking.Back.Color1 = Color.FromArgb(255, 128, 255);
            kryptonButton1_XoaBanSaoLuu.StateTracking.Back.Color2 = Color.FromArgb(255, 128, 255);
            kryptonButton1_XoaBanSaoLuu.TabIndex = 1;
            kryptonButton1_XoaBanSaoLuu.Values.DropDownArrowColor = Color.Empty;
            kryptonButton1_XoaBanSaoLuu.Values.Image = (Image)resources.GetObject("kryptonButton1_XoaBanSaoLuu.Values.Image");
            kryptonButton1_XoaBanSaoLuu.Values.Text = "Xóa bản lưu";
            kryptonButton1_XoaBanSaoLuu.Click += kryptonButton1_XoaBanSaoLuu_Click;
            // 
            // statusStrip1
            // 
            statusStrip1.Dock = DockStyle.Fill;
            statusStrip1.Font = new Font("Segoe UI", 9F, FontStyle.Regular, GraphicsUnit.Point, 0);
            statusStrip1.ImageScalingSize = new Size(21, 21);
            statusStrip1.Items.AddRange(new ToolStripItem[] { toolStripStatusLabel1, toolStripStatusLabel2 });
            statusStrip1.Location = new Point(0, 636);
            statusStrip1.Name = "statusStrip1";
            statusStrip1.Padding = new Padding(1, 0, 12, 0);
            statusStrip1.Size = new Size(1262, 37);
            statusStrip1.TabIndex = 2;
            statusStrip1.Text = "statusStrip1";
            // 
            // toolStripStatusLabel1
            // 
            toolStripStatusLabel1.ForeColor = Color.FromArgb(0, 0, 192);
            toolStripStatusLabel1.Image = (Image)resources.GetObject("toolStripStatusLabel1.Image");
            toolStripStatusLabel1.Name = "toolStripStatusLabel1";
            toolStripStatusLabel1.Size = new Size(172, 31);
            toolStripStatusLabel1.Text = "toolStripStatusLabel1";
            toolStripStatusLabel1.Click += toolStripStatusLabel1_Click;
            // 
            // toolStripStatusLabel2
            // 
            toolStripStatusLabel2.ForeColor = Color.FromArgb(0, 0, 192);
            toolStripStatusLabel2.Image = (Image)resources.GetObject("toolStripStatusLabel2.Image");
            toolStripStatusLabel2.Name = "toolStripStatusLabel2";
            toolStripStatusLabel2.Size = new Size(172, 31);
            toolStripStatusLabel2.Text = "toolStripStatusLabel2";
            // 
            // sqliteCommand1
            // 
            sqliteCommand1.CommandTimeout = 30;
            sqliteCommand1.Connection = null;
            sqliteCommand1.Transaction = null;
            sqliteCommand1.UpdatedRowSource = System.Data.UpdateRowSource.None;
            // 
            // Form1_Saoluu
            // 
            AutoScaleDimensions = new SizeF(8F, 20F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(1262, 673);
            Controls.Add(tableLayoutPanel1);
            Icon = (Icon)resources.GetObject("$this.Icon");
            Name = "Form1_Saoluu";
            Text = "Phần mềm ServiceBackup";
            tableLayoutPanel1.ResumeLayout(false);
            tableLayoutPanel1.PerformLayout();
            tableLayoutPanel3.ResumeLayout(false);
            tableLayoutPanel3.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)pictureBox1_HinhDaiDien).EndInit();
            groupBox1.ResumeLayout(false);
            groupBox2.ResumeLayout(false);
            tableLayoutPanel2.ResumeLayout(false);
            tableLayoutPanel2.PerformLayout();
            statusStrip1.ResumeLayout(false);
            statusStrip1.PerformLayout();
            ResumeLayout(false);
        }
        #endregion
        private TableLayoutPanel tableLayoutPanel1;
        private GroupBox groupBox1;
        private GroupBox groupBox2;
        private TableLayoutPanel tableLayoutPanel2;
        private Label label1_TenThuMucVuaTao;
        private StatusStrip statusStrip1;
        private ToolStripStatusLabel toolStripStatusLabel1;
        private ToolStripStatusLabel toolStripStatusLabel2;
        private TableLayoutPanel tableLayoutPanel3;
        private Label label1;
        private PictureBox pictureBox1_HinhDaiDien;
        private TreeView treeView1;
        private Krypton.Toolkit.KryptonButton kryptonButton2_TaoBanSaoLuu;
        private Krypton.Toolkit.KryptonButton kryptonButton1_XoaBanSaoLuu;
        private Microsoft.Data.Sqlite.SqliteCommand sqliteCommand1;
        private ToolTip toolTip1;
    }
}
