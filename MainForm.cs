using System.Diagnostics;
using System.Globalization;
using System.Text.RegularExpressions;
using PianoVideoExporter.Export;

namespace PianoVideoExporter;

public partial class MainForm : Form
{
    private static readonly Regex ResolutionPattern =
        new(@"^\s*(\d+)\s*[*xX×]\s*(\d+)\s*$", RegexOptions.Compiled);

    private readonly ExportService _exportService = new();
    private CancellationTokenSource? _exportCts;
    private bool _isExporting;

    public MainForm()
    {
        InitializeComponent();

        button1.Click += ChooseMidi_Click;
        button2.Click += ChooseOutput_Click;
        export.Click += Export_Click;
        comboBox1.SelectedIndexChanged += Codec_SelectedIndexChanged;

        progressBar1.Minimum = 0;
        progressBar1.Maximum = 100;
        progressBar1.Value = 0;
        SelectComboItem(resolution, "3840*2160");
        SelectComboItem(comboBox1, "h.265");
        toolStripStatusLabel1.Text = "就绪";
    }

    private static void SelectComboItem(ComboBox comboBox, string preferred)
    {
        for (int i = 0; i < comboBox.Items.Count; i++)
        {
            if (string.Equals(comboBox.Items[i]?.ToString(), preferred, StringComparison.OrdinalIgnoreCase))
            {
                comboBox.SelectedIndex = i;
                return;
            }
        }

        if (comboBox.SelectedIndex < 0 && comboBox.Items.Count > 0)
        {
            comboBox.SelectedIndex = 0;
        }
    }

    private void ChooseMidi_Click(object? sender, EventArgs e)
    {
        if (_isExporting)
        {
            return;
        }

        using var dialog = new OpenFileDialog
        {
            Title = "选择 MIDI 文件",
            Filter = "MIDI 文件 (*.mid;*.midi)|*.mid;*.midi|所有文件 (*.*)|*.*",
            CheckFileExists = true,
            Multiselect = false
        };

        string? directory = TryGetDirectory(textBox1.Text);
        if (directory is not null)
        {
            dialog.InitialDirectory = directory;
        }

        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            textBox1.Text = dialog.FileName;
        }
    }

    private void ChooseOutput_Click(object? sender, EventArgs e)
    {
        if (_isExporting)
        {
            return;
        }

        bool quickTime = GetSelectedCodec() == VideoCodec.QuickTimeH264;
        using var dialog = new SaveFileDialog
        {
            Title = "选择输出视频",
            Filter = quickTime
                ? "QuickTime 视频 (*.mov)|*.mov"
                : "MP4 视频 (*.mp4)|*.mp4",
            DefaultExt = quickTime ? "mov" : "mp4",
            AddExtension = true,
            OverwritePrompt = true
        };

        string? directory = TryGetDirectory(textBox2.Text) ?? TryGetDirectory(textBox1.Text);
        if (directory is not null)
        {
            dialog.InitialDirectory = directory;
        }

        string current = textBox2.Text.Trim().Trim('"');
        if (!string.IsNullOrWhiteSpace(current))
        {
            try
            {
                string name = Path.GetFileName(current);
                if (!string.IsNullOrEmpty(name))
                {
                    dialog.FileName = name;
                }
            }
            catch (ArgumentException)
            {
            }
        }

        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            textBox2.Text = dialog.FileName;
        }
    }

    private void Codec_SelectedIndexChanged(object? sender, EventArgs e)
    {
        string current = textBox2.Text.Trim().Trim('"');
        if (string.IsNullOrWhiteSpace(current))
        {
            return;
        }

        string desiredExtension = GetSelectedCodec() == VideoCodec.QuickTimeH264 ? ".mov" : ".mp4";
        string currentExtension = Path.GetExtension(current);

        if (currentExtension.Length == 0 ||
            currentExtension.Equals(".mp4", StringComparison.OrdinalIgnoreCase) ||
            currentExtension.Equals(".mov", StringComparison.OrdinalIgnoreCase))
        {
            try
            {
                textBox2.Text = Path.ChangeExtension(current, desiredExtension);
            }
            catch (ArgumentException)
            {
            }
        }
    }

    private async void Export_Click(object? sender, EventArgs e)
    {
        if (_isExporting)
        {
            export.Enabled = false;
            _exportCts?.Cancel();
            return;
        }

        ExportOptions? options = BuildExportOptions();
        if (options is null)
        {
            return;
        }

        _exportCts?.Dispose();
        _exportCts = new CancellationTokenSource();
        _isExporting = true;
        export.Text = "停止";
        SetBusy(true);
        progressBar1.Style = ProgressBarStyle.Continuous;
        progressBar1.Value = 0;
        toolStripStatusLabel1.Text = "准备导出…";

        ExportResult? result = null;
        Exception? error = null;
        bool canceled = false;

        try
        {
            var progress = new Progress<ExportProgress>(UpdateExportProgress);
            result = await _exportService.ExportAsync(options, progress, _exportCts.Token);
        }
        catch (OperationCanceledException)
        {
            canceled = true;
        }
        catch (Exception ex)
        {
            error = ex;
        }
        finally
        {
            _exportCts?.Dispose();
            _exportCts = null;
            _isExporting = false;
            export.Text = "导出";
            SetBusy(false);
        }

        if (result is not null)
        {
            progressBar1.Style = ProgressBarStyle.Continuous;
            progressBar1.Value = 100;
            toolStripStatusLabel1.Text = "导出完成";

            MessageBox.Show(
                this,
                "导出完成：\n" + result.OutputPath,
                "导出完成",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }
        else if (canceled)
        {
            progressBar1.Style = ProgressBarStyle.Continuous;
            progressBar1.Value = 0;
            toolStripStatusLabel1.Text = "已停止";
        }
        else if (error is not null)
        {
            progressBar1.Style = ProgressBarStyle.Continuous;
            progressBar1.Value = 0;
            toolStripStatusLabel1.Text = "导出失败";
            MessageBox.Show(this, error.Message, "导出失败", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void SetBusy(bool busy)
    {
        export.Enabled = true;
        button1.Enabled = !busy;
        button2.Enabled = !busy;
        textBox1.Enabled = !busy;
        textBox2.Enabled = !busy;
        resolution.Enabled = !busy;
        comboBox1.Enabled = !busy;
    }

    private void UpdateExportProgress(ExportProgress progress)
    {
        if (IsDisposed)
        {
            return;
        }

        switch (progress.Stage)
        {
            case ExportStage.Preparing:
                progressBar1.Style = ProgressBarStyle.Continuous;
                progressBar1.Value = 0;
                toolStripStatusLabel1.Text = string.IsNullOrWhiteSpace(progress.Message)
                    ? "准备导出…"
                    : progress.Message;
                break;

            case ExportStage.Rendering:
                if (progress.Percent is double percent)
                {
                    progressBar1.Style = ProgressBarStyle.Continuous;
                    progressBar1.Value = Math.Min(100, Math.Max(0, (int)Math.Round(percent)));
                    toolStripStatusLabel1.Text = $"正在渲染… {percent:0}%";
                }

                break;

            case ExportStage.Muxing:
                progressBar1.Style = ProgressBarStyle.Marquee;
                progressBar1.MarqueeAnimationSpeed = 30;
                toolStripStatusLabel1.Text = string.IsNullOrWhiteSpace(progress.Message)
                    ? "正在处理视频…"
                    : progress.Message;
                break;

            case ExportStage.Completed:
                progressBar1.Style = ProgressBarStyle.Continuous;
                progressBar1.Value = 100;
                toolStripStatusLabel1.Text = "导出完成";
                break;
        }
    }

    private ExportOptions? BuildExportOptions()
    {
        string midiPath = textBox1.Text.Trim().Trim('"');
        if (midiPath.Length == 0)
        {
            ShowWarning("请选择 MIDI 文件。", textBox1);
            return null;
        }

        try
        {
            midiPath = Path.GetFullPath(midiPath);
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
            ShowWarning("MIDI 路径无效：" + ex.Message, textBox1);
            return null;
        }

        if (!File.Exists(midiPath))
        {
            ShowWarning("MIDI 文件不存在：\n" + midiPath, textBox1);
            return null;
        }

        VideoCodec? codec = GetSelectedCodec();
        if (codec is null)
        {
            ShowWarning("请选择编码方式。", comboBox1);
            return null;
        }

        if (!TryParseResolution(resolution.SelectedItem?.ToString(), out int width, out int height))
        {
            ShowWarning("请选择分辨率。", resolution);
            return null;
        }

        if (width <= 0 || height <= 0 || width % 2 != 0 || height % 2 != 0)
        {
            ShowWarning("宽度和高度必须是正偶数。", resolution);
            return null;
        }

        if (width % 64 != 0)
        {
            ShowWarning("Neothesia 要求宽度是 64 的倍数，请选择其他分辨率。", resolution);
            return null;
        }

        string outputPath = textBox2.Text.Trim().Trim('"');
        if (outputPath.Length == 0)
        {
            ShowWarning("请选择输出位置。", textBox2);
            return null;
        }

        try
        {
            outputPath = Path.GetFullPath(outputPath);
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
            ShowWarning("输出路径无效：" + ex.Message, textBox2);
            return null;
        }

        string requiredExtension = codec == VideoCodec.QuickTimeH264 ? ".mov" : ".mp4";
        if (!outputPath.EndsWith(requiredExtension, StringComparison.OrdinalIgnoreCase))
        {
            ShowWarning(
                codec == VideoCodec.QuickTimeH264
                    ? "QuickTime 编码需要使用 .mov 输出文件。"
                    : "当前编码需要使用 .mp4 输出文件。",
                textBox2);
            return null;
        }

        return new ExportOptions
        {
            MidiPath = midiPath,
            OutputPath = outputPath,
            Codec = codec.Value,
            Width = width,
            Height = height
        };
    }

    private VideoCodec? GetSelectedCodec()
    {
        string name = (comboBox1.SelectedItem?.ToString() ?? string.Empty).Trim().ToLowerInvariant();

        return name switch
        {
            "h.265" or "h265" or "hevc" => VideoCodec.HevcNvenc,
            "h.264" or "h264" or "avc" => VideoCodec.H264Nvenc,
            "av1" => VideoCodec.Av1Software,
            "quicktime" or "quick time" or "mov" => VideoCodec.QuickTimeH264,
            _ => null
        };
    }

    private static bool TryParseResolution(string? text, out int width, out int height)
    {
        width = 0;
        height = 0;

        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        Match match = ResolutionPattern.Match(text);
        if (!match.Success)
        {
            return false;
        }

        return int.TryParse(match.Groups[1].Value, NumberStyles.None, CultureInfo.InvariantCulture, out width)
            && int.TryParse(match.Groups[2].Value, NumberStyles.None, CultureInfo.InvariantCulture, out height);
    }

    private static string? TryGetDirectory(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return null;
        }

        try
        {
            string full = Path.GetFullPath(path.Trim().Trim('"'));
            string? directory = Directory.Exists(full) ? full : Path.GetDirectoryName(full);
            return !string.IsNullOrEmpty(directory) && Directory.Exists(directory) ? directory : null;
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return null;
        }
    }

    private void ShowWarning(string message, Control focusControl)
    {
        MessageBox.Show(this, message, "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        focusControl.Focus();
    }

    // 下面这些空处理器由 WinForms 设计器保留，请不要删除。
    private void label1_Click(object? sender, EventArgs e)
    {
    }

    private void label4_Click(object? sender, EventArgs e)
    {
    }

    private void label2_Click(object? sender, EventArgs e)
    {
    }

    private void textBox3_TextChanged(object? sender, EventArgs e)
    {
    }

    private void comboBox1_SelectedIndexChanged(object sender, EventArgs e)
    {

    }

    private void linkLabel1_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
    {
        try
        {
            linkLabel1.LinkVisited = true;
            Process.Start(new ProcessStartInfo("https://github.com/Wetgoto/neothesia-video-export-gui")
            {
                UseShellExecute = true
            });
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "无法打开项目地址：" + ex.Message, "错误",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
