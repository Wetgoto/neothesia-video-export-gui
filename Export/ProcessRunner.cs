using System.ComponentModel;
using System.Diagnostics;
using System.Text;

namespace PianoVideoExporter.Export;

internal sealed class ProcessRequest
{
    public required string FileName { get; init; }
    public required IList<string> Arguments { get; init; }
    public string? WorkingDirectory { get; init; }
    public string? AdditionalSearchPath { get; init; }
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
            StandardErrorEncoding = Encoding.UTF8
        };

        foreach (string argument in request.Arguments)
        {
            startInfo.ArgumentList.Add(argument);
        }

        if (!string.IsNullOrWhiteSpace(request.AdditionalSearchPath))
        {
            string existing = startInfo.Environment.TryGetValue("PATH", out string? path) && path is not null
                ? path
                : string.Empty;
            startInfo.Environment["PATH"] = string.IsNullOrEmpty(existing)
                ? request.AdditionalSearchPath
                : request.AdditionalSearchPath + Path.PathSeparator + existing;
        }

        using var process = new Process { StartInfo = startInfo };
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

        if (!process.Start())
        {
            throw new InvalidOperationException("无法启动进程：" + request.FileName);
        }

        process.BeginOutputReadLine();
        process.BeginErrorReadLine();

        using CancellationTokenRegistration registration = cancellationToken.Register(() =>
        {
            try
            {
                if (!process.HasExited)
                {
                    process.Kill(entireProcessTree: true);
                }
            }
            catch (InvalidOperationException)
            {
            }
            catch (Win32Exception)
            {
            }
        });

        try
        {
            await process.WaitForExitAsync(cancellationToken).ConfigureAwait(false);
            process.WaitForExit(); // 等待异步 stdout / stderr 读取回调结束
            cancellationToken.ThrowIfCancellationRequested();
            return process.ExitCode;
        }
        catch (OperationCanceledException)
        {
            try
            {
                if (!process.HasExited)
                {
                    process.Kill(entireProcessTree: true);
                }
            }
            catch (InvalidOperationException)
            {
            }
            catch (Win32Exception)
            {
            }

            throw;
        }
    }
}
