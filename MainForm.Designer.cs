#nullable disable

namespace PianoVideoExporter;

partial class MainForm
{
    private System.ComponentModel.IContainer components = null;

    protected override void Dispose(bool disposing)
    {
        if (disposing && (components != null))
        {
            components.Dispose();
        }

        base.Dispose(disposing);
    }

    #region Windows Form Designer generated code

    private void InitializeComponent()
    {
        label1 = new Label();
        resolution = new ComboBox();
        label2 = new Label();
        comboBox1 = new ComboBox();
        export = new Button();
        statusStrip1 = new StatusStrip();
        toolStripStatusLabel1 = new ToolStripStatusLabel();
        label3 = new Label();
        label4 = new Label();
        textBox1 = new TextBox();
        button1 = new Button();
        button2 = new Button();
        textBox2 = new TextBox();
        progressBar1 = new ProgressBar();
        linkLabel1 = new LinkLabel();
        versionLabel = new Label();
        statusStrip1.SuspendLayout();
        SuspendLayout();
        // 
        // label1
        // 
        label1.AutoSize = true;
        label1.Font = new Font("Microsoft YaHei UI", 12F, FontStyle.Bold);
        label1.Location = new Point(6, 35);
        label1.Name = "label1";
        label1.Size = new Size(74, 21);
        label1.TabIndex = 0;
        label1.Text = "分辨率：";
        label1.Click += label1_Click;
        // 
        // resolution
        // 
        resolution.FormattingEnabled = true;
        resolution.Items.AddRange(new object[] { "1280*720", "1920*1080", "2560*1440", "3840*2160", "7680*4320" });
        resolution.Location = new Point(68, 34);
        resolution.Name = "resolution";
        resolution.Size = new Size(121, 24);
        resolution.TabIndex = 1;
        // 
        // label2
        // 
        label2.AutoSize = true;
        label2.Font = new Font("Microsoft YaHei UI", 12F, FontStyle.Bold);
        label2.Location = new Point(193, 36);
        label2.Name = "label2";
        label2.Size = new Size(58, 21);
        label2.TabIndex = 2;
        label2.Text = "编码：";
        // 
        // comboBox1
        // 
        comboBox1.FormattingEnabled = true;
        comboBox1.Items.AddRange(new object[] { "h.265", "h.264", "AV1", "Quicktime" });
        comboBox1.Location = new Point(246, 34);
        comboBox1.Name = "comboBox1";
        comboBox1.Size = new Size(121, 24);
        comboBox1.TabIndex = 3;
        comboBox1.SelectedIndexChanged += comboBox1_SelectedIndexChanged;
        // 
        // export
        // 
        export.Font = new Font("Microsoft YaHei UI", 12F, FontStyle.Bold);
        export.Location = new Point(319, 94);
        export.Name = "export";
        export.Size = new Size(75, 33);
        export.TabIndex = 4;
        export.Text = "导出";
        export.UseVisualStyleBackColor = true;
        // 
        // statusStrip1
        // 
        statusStrip1.Items.AddRange(new ToolStripItem[] { toolStripStatusLabel1 });
        statusStrip1.Location = new Point(0, 160);
        statusStrip1.Name = "statusStrip1";
        statusStrip1.Size = new Size(398, 22);
        statusStrip1.TabIndex = 5;
        statusStrip1.Text = "statusStrip1";
        // 
        // toolStripStatusLabel1
        // 
        toolStripStatusLabel1.Name = "toolStripStatusLabel1";
        toolStripStatusLabel1.Size = new Size(140, 17);
        toolStripStatusLabel1.Text = "toolStripStatusLabel1";
        // 
        // label3
        // 
        label3.AutoSize = true;
        label3.Font = new Font("Microsoft YaHei UI", 12F, FontStyle.Bold);
        label3.Location = new Point(6, 8);
        label3.Name = "label3";
        label3.Size = new Size(93, 21);
        label3.TabIndex = 6;
        label3.Text = "MIDI文件：";
        // 
        // label4
        // 
        label4.AutoSize = true;
        label4.Font = new Font("Microsoft YaHei UI", 12F, FontStyle.Bold);
        label4.Location = new Point(6, 63);
        label4.Name = "label4";
        label4.Size = new Size(90, 21);
        label4.TabIndex = 7;
        label4.Text = "导出位置：";
        label4.Click += label4_Click;
        // 
        // textBox1
        // 
        textBox1.Location = new Point(87, 6);
        textBox1.Name = "textBox1";
        textBox1.Size = new Size(266, 23);
        textBox1.TabIndex = 8;
        // 
        // button1
        // 
        button1.Location = new Point(359, 6);
        button1.Name = "button1";
        button1.Size = new Size(27, 23);
        button1.TabIndex = 9;
        button1.Text = "...";
        button1.UseVisualStyleBackColor = true;
        // 
        // button2
        // 
        button2.Location = new Point(359, 63);
        button2.Name = "button2";
        button2.Size = new Size(27, 23);
        button2.TabIndex = 11;
        button2.Text = "...";
        button2.UseVisualStyleBackColor = true;
        // 
        // textBox2
        // 
        textBox2.Location = new Point(87, 62);
        textBox2.Name = "textBox2";
        textBox2.Size = new Size(266, 23);
        textBox2.TabIndex = 10;
        // 
        // progressBar1
        // 
        progressBar1.Location = new Point(10, 98);
        progressBar1.Name = "progressBar1";
        progressBar1.Size = new Size(305, 23);
        progressBar1.TabIndex = 12;
        // 
        // linkLabel1
        // 
        linkLabel1.AutoSize = true;
        linkLabel1.Location = new Point(337, 140);
        linkLabel1.Name = "linkLabel1";
        linkLabel1.Size = new Size(56, 16);
        linkLabel1.TabIndex = 13;
        linkLabel1.TabStop = true;
        linkLabel1.Text = "项目地址";
        linkLabel1.LinkClicked += linkLabel1_LinkClicked;
        // 
        // versionLabel
        // 
        versionLabel.AutoSize = true;
        versionLabel.Location = new Point(6, 140);
        versionLabel.Name = "versionLabel";
        versionLabel.Size = new Size(52, 16);
        versionLabel.TabIndex = 14;
        versionLabel.Text = "版本 0.1";
        // 
        // MainForm
        // 
        AutoScaleDimensions = new SizeF(7F, 16F);
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(398, 182);
        Controls.Add(versionLabel);
        Controls.Add(linkLabel1);
        Controls.Add(progressBar1);
        Controls.Add(button2);
        Controls.Add(textBox2);
        Controls.Add(button1);
        Controls.Add(textBox1);
        Controls.Add(label4);
        Controls.Add(label3);
        Controls.Add(statusStrip1);
        Controls.Add(export);
        Controls.Add(comboBox1);
        Controls.Add(label2);
        Controls.Add(resolution);
        Controls.Add(label1);
        Name = "MainForm";
        Text = "neothesia 视频导出GUI";
        statusStrip1.ResumeLayout(false);
        statusStrip1.PerformLayout();
        ResumeLayout(false);
        PerformLayout();
    }

    #endregion

    private Label label1;
    private ComboBox resolution;
    private Label label2;
    private ComboBox comboBox1;
    private Button export;
    private StatusStrip statusStrip1;
    private ToolStripStatusLabel toolStripStatusLabel1;
    private Label label3;
    private Label label4;
    private TextBox textBox1;
    private Button button1;
    private Button button2;
    private TextBox textBox2;
    private ProgressBar progressBar1;
    private LinkLabel linkLabel1;
    private Label versionLabel;
}
