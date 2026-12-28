using System.IO.Compression;
using System.Reflection;

namespace PianoVideoExporter.Export;

/// <summary>首次导出时把内嵌的 Neothesia CLI、FFmpeg DLL 和 ffmpeg.exe 解压到本地缓存目录。</summary>
internal static class EmbeddedTools
{
    private const string ResourceName = "PianoVideoExporter.EmbeddedTools.tools.zip";
    private const string ToolsVersion = "0.1";

    private static readonly string[] RequiredFiles =
    {
        "neothesia-cli.exe",
        "neothesia-cli-hevc.exe",
        "neothesia-cli-h264.exe",
        "avcodec-62.dll",
        "avformat-62.dll",
        "avutil-60.dll",
        "swresample-6.dll",
        "swscale-9.dll",
        "ffmpeg.exe"
    };

    private static readonly object Gate = new object();
    private static string? _cachedDirectory;

    public static string EnsureExtracted(CancellationToken cancellationToken = default)
    {
        string? cached = _cachedDirectory;
        if (cached != null)
        {
            return cached;
        }

        lock (Gate)
        {
            if (_cachedDirectory != null)
            {
                return _cachedDirectory;
            }

            var failures = new List<string>();
            foreach (string toolsDirectory in GetCandidateDirectories())
            {
                try
                {
                    if (!IsComplete(toolsDirectory))
                    {
                        Extract(toolsDirectory, cancellationToken);
                    }

                    _cachedDirectory = toolsDirectory;
                    return toolsDirectory;
                }
                catch (OperationCanceledException)
                {
                    throw;
                }
                catch (Exception ex) when (ex is UnauthorizedAccessException ||
                                           ex is IOException ||
                                           ex is NotSupportedException)
                {
                    failures.Add(toolsDirectory + "：" + ex.Message);
                }
            }

            throw new InvalidOperationException("无法解压内置组件。\r\n" + string.Join("\r\n", failures));
        }
    }

    private static IEnumerable<string> GetCandidateDirectories()
    {
        string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        if (!string.IsNullOrEmpty(localAppData))
        {
            yield return Path.Combine(localAppData, "NeothesiaVideoExportGUI", "tools-" + ToolsVersion);
        }

        // 受限环境下 LocalApplicationData 可能不可写，退回到 exe 同目录和临时目录。
        yield return Path.Combine(AppContext.BaseDirectory, "NeothesiaVideoExportGUI-tools-" + ToolsVersion);
        yield return Path.Combine(Path.GetTempPath(), "NeothesiaVideoExportGUI", "tools-" + ToolsVersion);
    }

    private static bool IsComplete(string directory)
    {
        if (!File.Exists(Path.Combine(directory, ".complete")))
        {
            return false;
        }

        foreach (string file in RequiredFiles)
        {
            if (!File.Exists(Path.Combine(directory, file)))
            {
                return false;
            }
        }

        return true;
    }

    private static void Extract(string directory, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(directory);
        string marker = Path.Combine(directory, ".complete");
        if (File.Exists(marker))
        {
            File.Delete(marker);
        }

        using (Stream? resource = Assembly.GetExecutingAssembly().GetManifestResourceStream(ResourceName))
        {
            if (resource == null)
            {
                throw new InvalidOperationException("可执行文件中缺少内置工具资源。");
            }

            using (var archive = new ZipArchive(resource, ZipArchiveMode.Read))
            {
                foreach (ZipArchiveEntry entry in archive.Entries)
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    string name = Path.GetFileName(entry.FullName);
                    if (string.IsNullOrEmpty(name) || Array.IndexOf(RequiredFiles, name) < 0)
                    {
                        continue;
                    }

                    string destination = Path.Combine(directory, name);
                    using (Stream input = entry.Open())
                    using (var output = new FileStream(destination, FileMode.Create, FileAccess.Write, FileShare.None))
                    {
                        input.CopyTo(output);
                    }
                }
            }
        }

        File.WriteAllText(marker, ToolsVersion);
    }
}
