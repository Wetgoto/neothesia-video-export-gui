namespace PianoVideoExporter.Export;

/// <summary>查找 Neothesia CLI、其 FFmpeg DLL 和 ffmpeg.exe。</summary>
internal static class ToolLocator
{
    public const string DefaultNeothesiaDirectory = @"D:\App\neothesia MIDI visible\Export Video";
    private const string DefaultFfmpegPath = @"D:\App\ffmpeg\bin\ffmpeg.exe";
    private const string RuntimeDll = "avcodec-62.dll";

    public static string FindNeothesiaCli(VideoCodec codec, string? toolsDirectory)
    {
        string exeName = codec switch
        {
            VideoCodec.HevcNvenc => "neothesia-cli-hevc.exe",
            VideoCodec.H264Nvenc or VideoCodec.QuickTimeH264 => "neothesia-cli-h264.exe",
            VideoCodec.Av1Software => "neothesia-cli.exe",
            _ => throw new ArgumentOutOfRangeException(nameof(codec), codec, "不支持的编码方式。")
        };

        foreach (string directory in GetCandidateDirectories(toolsDirectory))
        {
            string candidate = Path.Combine(directory, exeName);
            if (File.Exists(candidate))
            {
                return Path.GetFullPath(candidate);
            }
        }

        throw new FileNotFoundException(
            $"找不到 {exeName}。请把 Neothesia CLI 和 FFmpeg DLL 放到同一个文件夹，" +
            "然后在 ExportOptions.ToolsDirectory 中指定这个文件夹。",
            exeName);
    }

    public static string FindFfmpeg(string? toolsDirectory)
    {
        foreach (string directory in GetCandidateDirectories(toolsDirectory))
        {
            string candidate = Path.Combine(directory, "ffmpeg.exe");
            if (File.Exists(candidate))
            {
                return Path.GetFullPath(candidate);
            }
        }

        string? pathVariable = Environment.GetEnvironmentVariable("PATH");
        if (!string.IsNullOrEmpty(pathVariable))
        {
            foreach (string entry in pathVariable.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries))
            {
                string directory = entry.Trim().Trim('"');
                if (directory.Length == 0)
                {
                    continue;
                }

                string candidate = Path.Combine(directory, "ffmpeg.exe");
                if (File.Exists(candidate))
                {
                    return Path.GetFullPath(candidate);
                }
            }
        }

        if (File.Exists(DefaultFfmpegPath))
        {
            return DefaultFfmpegPath;
        }

        throw new FileNotFoundException(
            "找不到 ffmpeg.exe。请将它放到工具文件夹或加入 PATH。",
            "ffmpeg.exe");
    }

    /// <summary>供子进程的 PATH 使用，让不在工具目录里的 Neothesia 副本也能找到 FFmpeg DLL。</summary>
    public static string GetRuntimeSearchPath(string? toolsDirectory, string cliPath)
    {
        var directories = new List<string>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        void Add(string? directory)
        {
            if (string.IsNullOrWhiteSpace(directory))
            {
                return;
            }

            try
            {
                string full = Path.GetFullPath(directory);
                if (seen.Add(full))
                {
                    directories.Add(full);
                }
            }
            catch (ArgumentException)
            {
            }
            catch (NotSupportedException)
            {
            }
        }

        Add(Path.GetDirectoryName(cliPath));
        foreach (string directory in GetCandidateDirectories(toolsDirectory))
        {
            if (File.Exists(Path.Combine(directory, RuntimeDll)))
            {
                Add(directory);
            }
        }

        return string.Join(Path.PathSeparator, directories);
    }

    public static List<string> GetCandidateDirectories(string? toolsDirectory)
    {
        var result = new List<string>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        void Add(string? directory)
        {
            if (string.IsNullOrWhiteSpace(directory))
            {
                return;
            }

            try
            {
                string full = Path.GetFullPath(directory.Trim().Trim('"'));
                if (seen.Add(full) && Directory.Exists(full))
                {
                    result.Add(full);
                }
            }
            catch (ArgumentException)
            {
            }
            catch (NotSupportedException)
            {
            }
        }

        Add(toolsDirectory);
        Add(Environment.GetEnvironmentVariable("PIANO_EXPORTER_TOOLS"));

        string baseDirectory = AppContext.BaseDirectory;
        Add(Path.Combine(baseDirectory, "tools"));
        Add(baseDirectory);
        Add(DefaultNeothesiaDirectory);

        DirectoryInfo? current = new DirectoryInfo(baseDirectory);
        for (int depth = 0; depth < 8 && current is not null; depth++, current = current.Parent)
        {
            Add(Path.Combine(current.FullName, "tools"));
            Add(current.FullName);
        }

        return result;
    }
}
