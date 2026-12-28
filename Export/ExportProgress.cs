namespace PianoVideoExporter.Export;

public enum ExportStage
{
    Preparing,
    Rendering,
    Muxing,
    Completed
}

/// <summary>导出过程中通过 IProgress&lt;ExportProgress&gt; 报告的状态。</summary>
public sealed class ExportProgress
{
    public ExportStage Stage { get; set; }

    /// <summary>渲染阶段的 0-100 进度；其他阶段为 null。</summary>
    public double? Percent { get; set; }

    /// <summary>供日志区显示的文本。</summary>
    public string Message { get; set; } = string.Empty;
}

public sealed class ExportResult
{
    public string OutputPath { get; set; } = string.Empty;
    public long FileSize { get; set; }
    public TimeSpan Elapsed { get; set; }
}

public sealed class ExportException : Exception
{
    public ExportException(string message, int? exitCode = null, Exception? innerException = null)
        : base(message, innerException)
    {
        ExitCode = exitCode;
    }

    public int? ExitCode { get; }
}
