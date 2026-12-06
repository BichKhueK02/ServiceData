namespace ServiceData
{
    partial class Form1_KhoiPhuc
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
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(Form1_KhoiPhuc));
            treeView1 = new TreeView();
            tableLayoutPanel1 = new TableLayoutPanel();
            tableLayoutPanel4 = new TableLayoutPanel();
            pictureBox2_HinhDaiDien = new PictureBox();
            label1 = new Label();
            groupBox1 = new GroupBox();
            tableLayoutPanel2 = new TableLayoutPanel();
            krypTon_KhoiPhucMacDinhBanXuatXuong = new Krypton.Toolkit.KryptonButton();
            label1_DuongLuongThuMuc = new Label();
            label1_TenThuMuc = new Label();
            krypTon_KhoiPhucTuBanSaoLuu = new Krypton.Toolkit.KryptonButton();
            groupBox2 = new GroupBox();
            statusStrip1 = new StatusStrip();
            toolStripStatusLabel1 = new ToolStripStatusLabel();
            toolStripProgressBar1_TienTrinh = new ToolStripProgressBar();
            toolStripStatusLabel3_TongSoBanSaoLuu = new ToolStripStatusLabel();
            toolTip1 = new ToolTip(components);
            tableLayoutPanel1.SuspendLayout();
            tableLayoutPanel4.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)pictureBox2_HinhDaiDien).BeginInit();
            groupBox1.SuspendLayout();
            tableLayoutPanel2.SuspendLayout();
            groupBox2.SuspendLayout();
            statusStrip1.SuspendLayout();
            SuspendLayout();
            // 
            // treeView1
            // 
            treeView1.Dock = DockStyle.Fill;
            treeView1.Font = new Font("Segoe UI", 12F, FontStyle.Italic, GraphicsUnit.Point, 0);
            treeView1.ForeColor = Color.Blue;
            treeView1.Location = new Point(3, 24);
            treeView1.Name = "treeView1";
            treeView1.Size = new Size(1250, 376);
            treeView1.TabIndex = 0;
            treeView1.AfterSelect += treeView1_AfterSelect;
            // 
            // tableLayoutPanel1
            // 
            tableLayoutPanel1.ColumnCount = 1;
            tableLayoutPanel1.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            tableLayoutPanel1.Controls.Add(tableLayoutPanel4, 0, 0);
            tableLayoutPanel1.Controls.Add(groupBox1, 0, 2);
            tableLayoutPanel1.Controls.Add(groupBox2, 0, 1);
            tableLayoutPanel1.Dock = DockStyle.Fill;
            tableLayoutPanel1.Location = new Point(0, 0);
            tableLayoutPanel1.Name = "tableLayoutPanel1";
            tableLayoutPanel1.RowCount = 3;
            tableLayoutPanel1.RowStyles.Add(new RowStyle(SizeType.Percent, 11.3003092F));
            tableLayoutPanel1.RowStyles.Add(new RowStyle(SizeType.Percent, 63.46749F));
            tableLayoutPanel1.RowStyles.Add(new RowStyle(SizeType.Percent, 25.3869972F));
            tableLayoutPanel1.RowStyles.Add(new RowStyle(SizeType.Absolute, 20F));
            tableLayoutPanel1.Size = new Size(1262, 646);
            tableLayoutPanel1.TabIndex = 1;
            // 
            // tableLayoutPanel4
            // 
            tableLayoutPanel4.ColumnCount = 2;
            tableLayoutPanel4.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 9.713376F));
            tableLayoutPanel4.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 90.28662F));
            tableLayoutPanel4.Controls.Add(pictureBox2_HinhDaiDien, 0, 0);
            tableLayoutPanel4.Controls.Add(label1, 1, 0);
            tableLayoutPanel4.Dock = DockStyle.Fill;
            tableLayoutPanel4.Location = new Point(3, 3);
            tableLayoutPanel4.Name = "tableLayoutPanel4";
            tableLayoutPanel4.RowCount = 1;
            tableLayoutPanel4.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            tableLayoutPanel4.Size = new Size(1256, 66);
            tableLayoutPanel4.TabIndex = 6;
            // 
            // pictureBox2_HinhDaiDien
            // 
            pictureBox2_HinhDaiDien.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            pictureBox2_HinhDaiDien.Image = (Image)resources.GetObject("pictureBox2_HinhDaiDien.Image");
            pictureBox2_HinhDaiDien.Location = new Point(3, 3);
            pictureBox2_HinhDaiDien.Name = "pictureBox2_HinhDaiDien";
            pictureBox2_HinhDaiDien.Size = new Size(116, 60);
            pictureBox2_HinhDaiDien.SizeMode = PictureBoxSizeMode.StretchImage;
            pictureBox2_HinhDaiDien.TabIndex = 1;
            pictureBox2_HinhDaiDien.TabStop = false;
            // 
            // label1
            // 
            label1.Anchor = AnchorStyles.Left;
            label1.AutoSize = true;
            label1.Font = new Font("Courier New", 18F, FontStyle.Italic, GraphicsUnit.Point, 0);
            label1.ForeColor = Color.FromArgb(0, 0, 192);
            label1.Location = new Point(125, 16);
            label1.Name = "label1";
            label1.Size = new Size(933, 34);
            label1.TabIndex = 2;
            label1.Text = "Dịch vụ khôi phục cơ sở dữ liệu - PhanMemThiDua2026";
            // 
            // groupBox1
            // 
            groupBox1.Controls.Add(tableLayoutPanel2);
            groupBox1.Dock = DockStyle.Fill;
            groupBox1.Font = new Font("Segoe UI Semibold", 9.216F, FontStyle.Bold | FontStyle.Italic, GraphicsUnit.Point, 0);
            groupBox1.ForeColor = Color.Red;
            groupBox1.Location = new Point(3, 484);
            groupBox1.Name = "groupBox1";
            groupBox1.Size = new Size(1256, 159);
            groupBox1.TabIndex = 2;
            groupBox1.TabStop = false;
            groupBox1.Text = "2. Bản khôi phục bạn đã chọn";
            // 
            // tableLayoutPanel2
            // 
            tableLayoutPanel2.ColumnCount = 2;
            tableLayoutPanel2.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 69.84F));
            tableLayoutPanel2.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 30.16F));
            tableLayoutPanel2.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 20F));
            tableLayoutPanel2.Controls.Add(krypTon_KhoiPhucMacDinhBanXuatXuong, 1, 1);
            tableLayoutPanel2.Controls.Add(label1_DuongLuongThuMuc, 0, 1);
            tableLayoutPanel2.Controls.Add(label1_TenThuMuc, 0, 0);
            tableLayoutPanel2.Controls.Add(krypTon_KhoiPhucTuBanSaoLuu, 1, 0);
            tableLayoutPanel2.Dock = DockStyle.Fill;
            tableLayoutPanel2.Location = new Point(3, 24);
            tableLayoutPanel2.Name = "tableLayoutPanel2";
            tableLayoutPanel2.RowCount = 2;
            tableLayoutPanel2.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
            tableLayoutPanel2.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
            tableLayoutPanel2.Size = new Size(1250, 132);
            tableLayoutPanel2.TabIndex = 0;
            // 
            // krypTon_KhoiPhucMacDinhBanXuatXuong
            // 
            krypTon_KhoiPhucMacDinhBanXuatXuong.Anchor = AnchorStyles.None;
            krypTon_KhoiPhucMacDinhBanXuatXuong.Location = new Point(933, 77);
            krypTon_KhoiPhucMacDinhBanXuatXuong.Margin = new Padding(3, 2, 3, 2);
            krypTon_KhoiPhucMacDinhBanXuatXuong.Name = "krypTon_KhoiPhucMacDinhBanXuatXuong";
            krypTon_KhoiPhucMacDinhBanXuatXuong.Size = new Size(256, 44);
            krypTon_KhoiPhucMacDinhBanXuatXuong.StateCommon.Border.Rounding = 16F;
            krypTon_KhoiPhucMacDinhBanXuatXuong.StateTracking.Back.Color1 = Color.FromArgb(255, 255, 128);
            krypTon_KhoiPhucMacDinhBanXuatXuong.StateTracking.Back.Color2 = Color.FromArgb(255, 255, 128);
            krypTon_KhoiPhucMacDinhBanXuatXuong.TabIndex = 6;
            krypTon_KhoiPhucMacDinhBanXuatXuong.Values.DropDownArrowColor = Color.Empty;
            krypTon_KhoiPhucMacDinhBanXuatXuong.Values.Image = (Image)resources.GetObject("krypTon_KhoiPhucMacDinhBanXuatXuong.Values.Image");
            krypTon_KhoiPhucMacDinhBanXuatXuong.Values.Text = "Khôi phục mặc định";
            krypTon_KhoiPhucMacDinhBanXuatXuong.Click += krypTon_KhoiPhucMacDinhBanXuatXuong_Click;
            // 
            // label1_DuongLuongThuMuc
            // 
            label1_DuongLuongThuMuc.Anchor = AnchorStyles.Left;
            label1_DuongLuongThuMuc.AutoSize = true;
            label1_DuongLuongThuMuc.Font = new Font("Segoe UI", 10.2F, FontStyle.Italic);
            label1_DuongLuongThuMuc.ForeColor = Color.FromArgb(0, 0, 192);
            label1_DuongLuongThuMuc.Location = new Point(3, 87);
            label1_DuongLuongThuMuc.Name = "label1_DuongLuongThuMuc";
            label1_DuongLuongThuMuc.Size = new Size(53, 23);
            label1_DuongLuongThuMuc.TabIndex = 4;
            label1_DuongLuongThuMuc.Text = "label3";
            // 
            // label1_TenThuMuc
            // 
            label1_TenThuMuc.Anchor = AnchorStyles.Left;
            label1_TenThuMuc.AutoSize = true;
            label1_TenThuMuc.Font = new Font("Segoe UI", 10.2F, FontStyle.Italic);
            label1_TenThuMuc.ForeColor = Color.FromArgb(0, 0, 192);
            label1_TenThuMuc.Location = new Point(3, 21);
            label1_TenThuMuc.Name = "label1_TenThuMuc";
            label1_TenThuMuc.Size = new Size(53, 23);
            label1_TenThuMuc.TabIndex = 3;
            label1_TenThuMuc.Text = "label2";
            // 
            // krypTon_KhoiPhucTuBanSaoLuu
            // 
            krypTon_KhoiPhucTuBanSaoLuu.Anchor = AnchorStyles.None;
            krypTon_KhoiPhucTuBanSaoLuu.Location = new Point(933, 11);
            krypTon_KhoiPhucTuBanSaoLuu.Margin = new Padding(3, 2, 3, 2);
            krypTon_KhoiPhucTuBanSaoLuu.Name = "krypTon_KhoiPhucTuBanSaoLuu";
            krypTon_KhoiPhucTuBanSaoLuu.Size = new Size(256, 44);
            krypTon_KhoiPhucTuBanSaoLuu.StateCommon.Border.Rounding = 16F;
            krypTon_KhoiPhucTuBanSaoLuu.StateTracking.Back.Color1 = Color.FromArgb(128, 128, 255);
            krypTon_KhoiPhucTuBanSaoLuu.StateTracking.Back.Color2 = Color.FromArgb(128, 128, 255);
            krypTon_KhoiPhucTuBanSaoLuu.TabIndex = 5;
            krypTon_KhoiPhucTuBanSaoLuu.Values.DropDownArrowColor = Color.Empty;
            krypTon_KhoiPhucTuBanSaoLuu.Values.Image = (Image)resources.GetObject("krypTon_KhoiPhucTuBanSaoLuu.Values.Image");
            krypTon_KhoiPhucTuBanSaoLuu.Values.Text = "Khôi phục từ bản lưu";
            krypTon_KhoiPhucTuBanSaoLuu.Click += krypTon_KhoiPhucTuBanSaoLuu_Click;
            // 
            // groupBox2
            // 
            groupBox2.Controls.Add(treeView1);
            groupBox2.Dock = DockStyle.Fill;
            groupBox2.Font = new Font("Segoe UI Semibold", 9.216F, FontStyle.Bold | FontStyle.Italic, GraphicsUnit.Point, 0);
            groupBox2.ForeColor = Color.Red;
            groupBox2.Location = new Point(3, 75);
            groupBox2.Name = "groupBox2";
            groupBox2.Size = new Size(1256, 403);
            groupBox2.TabIndex = 3;
            groupBox2.TabStop = false;
            groupBox2.Text = "1. Chọn bản sao lưu để tiến hành khôi phục";
            // 
            // statusStrip1
            // 
            statusStrip1.ImageScalingSize = new Size(21, 21);
            statusStrip1.Items.AddRange(new ToolStripItem[] { toolStripStatusLabel1, toolStripProgressBar1_TienTrinh, toolStripStatusLabel3_TongSoBanSaoLuu });
            statusStrip1.Location = new Point(0, 646);
            statusStrip1.Name = "statusStrip1";
            statusStrip1.Padding = new Padding(1, 0, 12, 0);
            statusStrip1.Size = new Size(1262, 27);
            statusStrip1.TabIndex = 5;
            statusStrip1.Text = "statusStrip1";
            // 
            // toolStripStatusLabel1
            // 
            toolStripStatusLabel1.ForeColor = Color.FromArgb(0, 0, 192);
            toolStripStatusLabel1.Image = (Image)resources.GetObject("toolStripStatusLabel1.Image");
            toolStripStatusLabel1.Name = "toolStripStatusLabel1";
            toolStripStatusLabel1.Size = new Size(172, 21);
            toolStripStatusLabel1.Text = "toolStripStatusLabel1";
            toolStripStatusLabel1.VisitedLinkColor = Color.Green;
            toolStripStatusLabel1.Click += toolStripStatusLabel1_Click;
            // 
            // toolStripProgressBar1_TienTrinh
            // 
            toolStripProgressBar1_TienTrinh.Name = "toolStripProgressBar1_TienTrinh";
            toolStripProgressBar1_TienTrinh.Size = new Size(100, 19);
            // 
            // toolStripStatusLabel3_TongSoBanSaoLuu
            // 
            toolStripStatusLabel3_TongSoBanSaoLuu.ForeColor = Color.FromArgb(0, 0, 192);
            toolStripStatusLabel3_TongSoBanSaoLuu.Image = (Image)resources.GetObject("toolStripStatusLabel3_TongSoBanSaoLuu.Image");
            toolStripStatusLabel3_TongSoBanSaoLuu.Name = "toolStripStatusLabel3_TongSoBanSaoLuu";
            toolStripStatusLabel3_TongSoBanSaoLuu.Size = new Size(172, 21);
            toolStripStatusLabel3_TongSoBanSaoLuu.Text = "toolStripStatusLabel3";
            // 
            // Form1_KhoiPhuc
            // 
            AutoScaleDimensions = new SizeF(8F, 20F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(1262, 673);
            Controls.Add(tableLayoutPanel1);
            Controls.Add(statusStrip1);
            Icon = (Icon)resources.GetObject("$this.Icon");
            Name = "Form1_KhoiPhuc";
            Text = "Phần mềm ServiceRestore";
            Load += Form1_KhoiPhuc_Load;
            tableLayoutPanel1.ResumeLayout(false);
            tableLayoutPanel4.ResumeLayout(false);
            tableLayoutPanel4.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)pictureBox2_HinhDaiDien).EndInit();
            groupBox1.ResumeLayout(false);
            tableLayoutPanel2.ResumeLayout(false);
            tableLayoutPanel2.PerformLayout();
            groupBox2.ResumeLayout(false);
            statusStrip1.ResumeLayout(false);
            statusStrip1.PerformLayout();
            ResumeLayout(false);
            PerformLayout();
        }
        #endregion
        private TreeView treeView1;
        private TableLayoutPanel tableLayoutPanel1;
        private GroupBox groupBox1;
        private TableLayoutPanel tableLayoutPanel2;
        private GroupBox groupBox2;
        private StatusStrip statusStrip1;
        private ToolStripStatusLabel toolStripStatusLabel1;
        private TableLayoutPanel tableLayoutPanel4;
        private PictureBox pictureBox2_HinhDaiDien;
        private Label label1;
        private ToolStripProgressBar toolStripProgressBar1_TienTrinh;
        private ToolStripStatusLabel toolStripStatusLabel3_TongSoBanSaoLuu;
        private Label label1_DuongLuongThuMuc;
        private Label label1_TenThuMuc;
        private Krypton.Toolkit.KryptonButton krypTon_KhoiPhucMacDinhBanXuatXuong;
        private Krypton.Toolkit.KryptonButton krypTon_KhoiPhucTuBanSaoLuu;
        private ToolTip toolTip1;
    }
}
