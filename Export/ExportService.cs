using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace PianoVideoExporter.Export;

/// <summary>
/// 调用 Neothesia CLI 渲染画面，再用 ffmpeg 把外部音轨合入。
/// 不包含任何界面代码，可直接从 WinForms 事件处理器中 await。
/// </summary>
public sealed class ExportService
{
    private static readonly Regex PercentRegex = new(@"(\d{1,3})\s*%", RegexOptions.Compiled);
    private int _busy;

    /// <summary>
    /// 导出视频。渲染阶段通过 progress 报告 0-100 百分比；合成音轨阶段只有阶段状态。
    /// 取消时抛出 OperationCanceledException，临时文件会自动清理。
    /// </summary>
    public async Task<ExportResult> ExportAsync(
        ExportOptions options,
        IProgress<ExportProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        if (options == null)
        {
            throw new ArgumentNullException(nameof(options));
        }

        ValidateOptions(options);
        cancellationToken.ThrowIfCancellationRequested();

        if (Interlocked.CompareExchange(ref _busy, 1, 0) != 0)
        {
            throw new InvalidOperationException("已有导出任务正在运行。");
        }

        var stopwatch = Stopwatch.StartNew();
        string? renderTempPath = null;
        string? muxTempPath = null;

        try
        {
            string midiPath = Path.GetFullPath(options.MidiPath);
            string outputPath = Path.GetFullPath(options.OutputPath);
            string outputDirectory = Path.GetDirectoryName(outputPath) ?? Environment.CurrentDirectory;
            Directory.CreateDirectory(outputDirectory);

            string token = Guid.NewGuid().ToString("N").Substring(0, 8);
            string baseName = Path.GetFileNameWithoutExtension(outputPath);
            renderTempPath = Path.Combine(outputDirectory, $".{baseName}.{token}.render.mp4");

            string? toolsDirectory = options.ToolsDirectory;
            if (string.IsNullOrWhiteSpace(toolsDirectory))
            {
                progress?.Report(new ExportProgress
                {
                    Stage = ExportStage.Preparing,
                    Message = "正在准备内置组件…"
                });

                toolsDirectory = await Task.Run(
                    () => EmbeddedTools.EnsureExtracted(cancellationToken),
                    cancellationToken).ConfigureAwait(false);
            }

            string cliPath = ToolLocator.FindNeothesiaCli(options.Codec, toolsDirectory);
            string searchPath = ToolLocator.GetRuntimeSearchPath(toolsDirectory, cliPath);

            progress?.Report(new ExportProgress
            {
                Stage = ExportStage.Preparing,
                Message = "使用编码器：" + Path.GetFileName(cliPath)
            });

            var renderError = new StringBuilder();
            bool renderStarted = false;
            Action<string> onRenderOutput = line =>
            {
                Match match = PercentRegex.Match(line);
                if (match.Success &&
                    double.TryParse(match.Groups[1].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out double percent))
                {
                    progress?.Report(new ExportProgress
                    {
                        Stage = ExportStage.Rendering,
                        Percent = ClampPercent(percent),
                        Message = line.Trim()
                    });
                    return;
                }

                if (!renderStarted && line.IndexOf("Encoding started", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    renderStarted = true;
                    progress?.Report(new ExportProgress
                    {
                        Stage = ExportStage.Rendering,
                        Percent = 0,
                        Message = "开始渲染画面…"
                    });
                }
            };
            var renderRequest = new ProcessRequest
            {
                FileName = cliPath,
                Arguments = new List<string>
                {
                    midiPath,
                    renderTempPath,
                    "--width",
                    options.Width.ToString(CultureInfo.InvariantCulture),
                    "--height",
                    options.Height.ToString(CultureInfo.InvariantCulture)
                },
                WorkingDirectory = Path.GetDirectoryName(midiPath) ?? outputDirectory,
                AdditionalSearchPath = searchPath
            };

            int renderExitCode = await ProcessRunner.RunAsync(
                renderRequest,
                onRenderOutput,
                line => AppendLimited(renderError, line),
                cancellationToken).ConfigureAwait(false);

            if (renderExitCode != 0)
            {
                throw new ExportException(
                    BuildFailureMessage("Neothesia 渲染失败", renderExitCode, renderError.ToString()),
                    renderExitCode);
            }

            if (!File.Exists(renderTempPath) || new FileInfo(renderTempPath).Length == 0)
            {
                throw new ExportException("Neothesia 没有生成有效的视频文件。");
            }

            cancellationToken.ThrowIfCancellationRequested();

            bool hasAudio = !string.IsNullOrWhiteSpace(options.AudioPath);
            bool quickTime = options.Codec == VideoCodec.QuickTimeH264;
            string outputExtension = Path.GetExtension(outputPath).ToLowerInvariant();

            if (!hasAudio && !quickTime)
            {
                MoveFileReplacing(renderTempPath, outputPath);
                renderTempPath = null;
            }
            else
            {
                string ffmpegPath = ToolLocator.FindFfmpeg(toolsDirectory);
                muxTempPath = Path.Combine(outputDirectory, $".{baseName}.{token}.mux{outputExtension}");

                var ffmpegError = new StringBuilder();
                var ffmpegArguments = new List<string>
                {
                    "-y",
                    "-hide_banner",
                    "-loglevel", "error",
                    "-nostats",
                    "-i", renderTempPath
                };

                if (hasAudio)
                {
                    string audioPath = Path.GetFullPath(options.AudioPath!);
                    ffmpegArguments.AddRange(new[]
                    {
                        "-itsoffset", options.AudioOffsetSeconds.ToString("0.###", CultureInfo.InvariantCulture),
                        "-i", audioPath,
                        "-map", "0:v:0",
                        "-map", "1:a:0",
                        "-c:v", "copy",
                        "-c:a", "aac",
                        "-b:a", "320k",
                        "-shortest"
                    });

                    progress?.Report(new ExportProgress
                    {
                        Stage = ExportStage.Muxing,
                        Message = "正在合成音轨…"
                    });
                }
                else
                {
                    // QuickTime 模式下即使没有外部音轨，也需要把 Neothesia 的 MP4 重新封装成 MOV。
                    ffmpegArguments.AddRange(new[] { "-map", "0:v:0", "-c:v", "copy", "-an" });
                    progress?.Report(new ExportProgress
                    {
                        Stage = ExportStage.Muxing,
                        Message = "正在封装 QuickTime（.mov）…"
                    });
                }

                if (quickTime)
                {
                    ffmpegArguments.AddRange(new[] { "-movflags", "+faststart" });
                }

                ffmpegArguments.Add(muxTempPath);

                var muxRequest = new ProcessRequest
                {
                    FileName = ffmpegPath,
                    Arguments = ffmpegArguments,
                    WorkingDirectory = outputDirectory
                };

                int muxExitCode = await ProcessRunner.RunAsync(
                    muxRequest,
                    _ => { },
                    line => AppendLimited(ffmpegError, line),
                    cancellationToken).ConfigureAwait(false);

                if (muxExitCode != 0)
                {
                    throw new ExportException(
                        BuildFailureMessage("FFmpeg 合成音轨失败", muxExitCode, ffmpegError.ToString()),
                        muxExitCode);
                }

                if (!File.Exists(muxTempPath) || new FileInfo(muxTempPath).Length == 0)
                {
                    throw new ExportException("FFmpeg 没有生成有效的输出文件。");
                }

                cancellationToken.ThrowIfCancellationRequested();
                MoveFileReplacing(muxTempPath, outputPath);
                muxTempPath = null;
            }

            stopwatch.Stop();
            progress?.Report(new ExportProgress
            {
                Stage = ExportStage.Completed,
                Percent = 100,
                Message = "导出完成。"
            });

            return new ExportResult
            {
                OutputPath = outputPath,
                FileSize = new FileInfo(outputPath).Length,
                Elapsed = stopwatch.Elapsed
            };
        }
        finally
        {
            TryDelete(renderTempPath);
            TryDelete(muxTempPath);
            Interlocked.Exchange(ref _busy, 0);
        }
    }

    private static void AppendLimited(StringBuilder builder, string line)
    {
        lock (builder)
        {
            if (builder.Length < 16_000)
            {
                builder.AppendLine(line);
            }
        }
    }

    private static string BuildFailureMessage(string prefix, int exitCode, string errorLog)
    {
        string detail = errorLog.Trim();
        if (detail.Length > 2_000)
        {
            detail = detail.Substring(detail.Length - 2_000);
        }

        // 0xC0000135 = STATUS_DLL_NOT_FOUND
        if (exitCode == unchecked((int)0xC0000135))
        {
            detail = "缺少 FFmpeg 运行库 DLL（avcodec-62.dll、avformat-62.dll、" +
                     "avutil-60.dll、swresample-6.dll、swscale-9.dll）。" +
                     (detail.Length == 0 ? string.Empty : "\r\n" + detail);
        }

        return detail.Length == 0
            ? $"{prefix}（退出码 {exitCode}）。"
            : $"{prefix}（退出码 {exitCode}）。\r\n{detail}";
    }

    private static void TryDelete(string? path)
    {
        if (string.IsNullOrEmpty(path))
        {
            return;
        }

        try
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }

    private static double ClampPercent(double value)
    {
        if (value < 0)
        {
            return 0;
        }

        if (value > 100)
        {
            return 100;
        }

        return value;
    }

    /// <summary>.NET Framework 的 File.Move 没有 overwrite 参数。</summary>
    private static void MoveFileReplacing(string source, string destination)
    {
        if (File.Exists(destination))
        {
            File.Delete(destination);
        }

        File.Move(source, destination);
    }

    private static void ValidateOptions(ExportOptions options)
    {
        if (string.IsNullOrWhiteSpace(options.MidiPath))
        {
            throw new ArgumentException("请选择 MIDI 文件。", nameof(options));
        }

        string midiPath = Path.GetFullPath(options.MidiPath);
        if (!File.Exists(midiPath))
        {
            throw new FileNotFoundException("MIDI 文件不存在。", midiPath);
        }

        if (string.IsNullOrWhiteSpace(options.OutputPath))
        {
            throw new ArgumentException("请选择输出视频路径。", nameof(options));
        }

        string outputPath = Path.GetFullPath(options.OutputPath);
        if (Directory.Exists(outputPath))
        {
            throw new ArgumentException("输出路径是一个文件夹，请填写视频文件名。", nameof(options));
        }

        string requiredExtension = options.Codec == VideoCodec.QuickTimeH264 ? ".mov" : ".mp4";
        if (!outputPath.EndsWith(requiredExtension, StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException(
                options.Codec == VideoCodec.QuickTimeH264
                    ? "QuickTime 编码要求输出文件扩展名是 .mov。"
                    : "当前编码要求输出文件扩展名是 .mp4。",
                nameof(options));
        }

        if (string.Equals(outputPath, midiPath, StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException("输出路径不能和 MIDI 文件相同。", nameof(options));
        }

        if (options.Width <= 0 || options.Height <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(options), "分辨率必须大于 0。");
        }

        if (options.Width % 2 != 0 || options.Height % 2 != 0)
        {
            throw new ArgumentException("Neothesia 要求宽度和高度都是偶数。", nameof(options));
        }

        if (double.IsNaN(options.AudioOffsetSeconds) ||
            double.IsInfinity(options.AudioOffsetSeconds) ||
            options.AudioOffsetSeconds < 0)
        {
            throw new ArgumentException("音频偏移必须是非负数字。", nameof(options));
        }

        if (!Enum.IsDefined(typeof(VideoCodec), options.Codec))
        {
            throw new ArgumentException("不支持的编码方式。", nameof(options));
        }

        if (!string.IsNullOrWhiteSpace(options.AudioPath))
        {
            string audioPath = Path.GetFullPath(options.AudioPath);
            if (!File.Exists(audioPath))
            {
                throw new FileNotFoundException("音轨文件不存在。", audioPath);
            }

            if (string.Equals(audioPath, outputPath, StringComparison.OrdinalIgnoreCase))
            {
                throw new ArgumentException("输出路径不能和音轨文件相同。", nameof(options));
            }
        }
    }
}
