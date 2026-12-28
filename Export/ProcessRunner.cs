using System.ComponentModel;
using System.Diagnostics;
using System.Text;

namespace PianoVideoExporter.Export;

internal sealed class ProcessRequest
{
    public string FileName { get; set; } = string.Empty;
    public IList<string> Arguments { get; set; } = new List<string>();
    public string? WorkingDirectory { get; set; }
    public string? AdditionalSearchPath { get; set; }
}

internal static class ProcessRunner
{
    public static async Task<int> RunAsync(
        ProcessRequest request,
        Action<string>? onOutput,
        Action<string>? onError,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var startInfo = new ProcessStartInfo
        {
            FileName = request.FileName,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            WorkingDirectory = request.WorkingDirectory ?? Path.GetDirectoryName(request.FileName) ?? Environment.CurrentDirectory,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8,
            Arguments = string.Join(" ", request.Arguments.Select(QuoteArgument))
        };

        if (!string.IsNullOrWhiteSpace(request.AdditionalSearchPath))
        {
            string existing = startInfo.EnvironmentVariables["PATH"] ?? string.Empty;
            startInfo.EnvironmentVariables["PATH"] = string.IsNullOrEmpty(existing)
                ? request.AdditionalSearchPath
                : request.AdditionalSearchPath + Path.PathSeparator + existing;
        }

        var exitSource = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);

        using (var process = new Process { StartInfo = startInfo, EnableRaisingEvents = true })
        {
            process.OutputDataReceived += (_, e) =>
            {
                if (e.Data is not null)
                {
                    onOutput?.Invoke(e.Data);
                }
            };
            process.ErrorDataReceived += (_, e) =>
            {
                if (e.Data is not null)
                {
                    onError?.Invoke(e.Data);
                }
            };
            process.Exited += (_, _) => exitSource.TrySetResult(true);

            if (!process.Start())
            {
                throw new InvalidOperationException("无法启动进程：" + request.FileName);
            }

            process.BeginOutputReadLine();
            process.BeginErrorReadLine();

            if (process.HasExited)
            {
                exitSource.TrySetResult(true);
            }

            using (cancellationToken.Register(() =>
            {
                try
                {
                    if (!process.HasExited)
                    {
                        process.Kill();
                    }
                }
                catch (InvalidOperationException)
                {
                }
                catch (Win32Exception)
                {
                }
            }))
            {
                await exitSource.Task.ConfigureAwait(false);
                process.WaitForExit(); // 等待异步 stdout / stderr 读取回调结束
                cancellationToken.ThrowIfCancellationRequested();
                return process.ExitCode;
            }
        }
    }

    /// <summary>按 Windows 命令行规则给单个参数加引号（等价于 ArgumentList 的行为）。</summary>
    private static string QuoteArgument(string argument)
    {
        if (argument == null)
        {
            throw new ArgumentNullException(nameof(argument));
        }

        if (argument.Length == 0)
        {
            return "\"\"";
        }

        bool needsQuotes = false;
        foreach (char c in argument)
        {
            if (char.IsWhiteSpace(c) || c == '"')
            {
                needsQuotes = true;
                break;
            }
        }

        if (!needsQuotes)
        {
            return argument;
        }

        var result = new StringBuilder();
        result.Append('"');
        int backslashes = 0;

        foreach (char c in argument)
        {
            if (c == '\\')
            {
                backslashes++;
            }
            else if (c == '"')
            {
                result.Append('\\', backslashes * 2 + 1);
                result.Append('"');
                backslashes = 0;
            }
            else
            {
                if (backslashes > 0)
                {
                    result.Append('\\', backslashes);
                    backslashes = 0;
                }

                result.Append(c);
            }
        }

        if (backslashes > 0)
        {
            result.Append('\\', backslashes * 2);
        }

        result.Append('"');
        return result.ToString();
    }
}
