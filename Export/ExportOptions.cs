namespace PianoVideoExporter.Export;

/// <summary>视频编码方式。</summary>
public enum VideoCodec
{
    /// <summary>H.265 / HEVC，NVIDIA NVENC 硬件编码（需要 neothesia-cli-hevc.exe）。</summary>
    HevcNvenc,

    /// <summary>H.264 / AVC，NVIDIA NVENC 硬件编码（需要 neothesia-cli-h264.exe）。</summary>
    H264Nvenc,

    /// <summary>AV1，Neothesia 原版使用的软件编码，速度较慢（需要 neothesia-cli.exe）。</summary>
    Av1Software,

    /// <summary>QuickTime（.mov 容器，H.264 视频，NVENC 硬件编码）。</summary>
    QuickTimeH264
}

/// <summary>一次导出任务的参数。</summary>
public sealed class ExportOptions
{
    /// <summary>输入 MIDI 文件路径。</summary>
    public string MidiPath { get; set; } = string.Empty;

    /// <summary>可选：要合入视频的 MP3 / WAV / FLAC 等音轨路径。留空则输出无声视频。</summary>
    public string? AudioPath { get; set; }

    /// <summary>输出视频路径。普通编码用 .mp4；QuickTimeH264 用 .mov。</summary>
    public string OutputPath { get; set; } = string.Empty;

    /// <summary>编码方式，默认 H.265 / HEVC NVENC。</summary>
    public VideoCodec Codec { get; set; } = VideoCodec.HevcNvenc;

    /// <summary>输出宽度，必须为偶数。</summary>
    public int Width { get; set; } = 3840;

    /// <summary>输出高度，必须为偶数。</summary>
    public int Height { get; set; } = 2160;

    /// <summary>
    /// 外部音轨相对画面开头的延迟（秒）。Neothesia CLI 固定带 3 秒预落时间，
    /// 所以从第一个音符开始导出的 MP3 通常填 3。
    /// </summary>
    public double AudioOffsetSeconds { get; set; } = 3.0;

    /// <summary>
    /// 可选的工具文件夹，里面需要有对应的 Neothesia CLI、FFmpeg DLL（以及合成音轨用的 ffmpeg.exe）。
    /// 留空时自动查找项目目录、环境变量 PIANO_EXPORTER_TOOLS、默认工具目录和 PATH。
    /// </summary>
    public string? ToolsDirectory { get; set; }
}
