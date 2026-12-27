# neothesia Video Export GUI

一个非官方的 Windows Forms 图形界面：调用 [Neothesia](https://github.com/PolyMeilex/Neothesia) 命令行工具，把 MIDI 文件渲染成钢琴瀑布流视频。

> 本项目不是 Neothesia 官方项目。

## 功能

- 选择 MIDI 输入路径和输出视频路径
- 调节输出分辨率
- 选择视频编码
- 显示导出进度与状态

导出只生成视频画面，不合并外部音轨。

### 编码选项

| 下拉框 | 实际输出 |
|---|---|
| `h.265` | H.265 / HEVC，NVENC 硬件编码，`.mp4` |
| `h.264` | H.264 / AVC，NVENC 硬件编码，`.mp4` |
| `AV1` | AV1，SVT-AV1 软件编码，`.mp4` |
| `Quicktime` | H.264 / QuickTime，`.mov` |

### 分辨率

界面提供 `800*600`、`1280*720`、`1920*1080`、`2560*1440`、`3840*2160`、`7680*4320`。

Neothesia 的 wgpu 回读缓冲区要求宽度是 64 的倍数，所以 `800*600` 会提示不支持；其它选项可用。默认选中 `3840*2160` 和 `h.265`。

## 环境要求

- Windows 10 / 11 x64
- [.NET 10 SDK](https://dotnet.microsoft.com/download)（构建）；运行需要 .NET 10 Desktop Runtime
- 支持 NVENC 的 NVIDIA 显卡（`h.265`、`h.264` 和 `Quicktime`）
- 下文列出的 Neothesia CLI 和 FFmpeg 工具

已在 RTX 3060 Laptop GPU 上验证：4K H.265，以及 1280×720 的 H.265、H.264、AV1 和 QuickTime 导出。

## 构建和运行

用 Visual Studio 打开 `PianoVideoExporter.sln`，或者在仓库目录执行：

```powershell
dotnet build .\PianoVideoExporter.sln -c Release
.\bin\Release\net10.0-windows\PianoVideoExporter.exe
```

## 外部工具

界面只是一个外壳，渲染由外部 Neothesia CLI 完成。把工具放在 exe 同目录的 `tools` 文件夹，或通过环境变量 `PIANO_EXPORTER_TOOLS` 指定文件夹。

| 文件 | 用途 |
|---|---|
| `neothesia-cli.exe` | AV1（Neothesia 原版 CLI） |
| `neothesia-cli-hevc.exe` | H.265 / HEVC，NVENC |
| `neothesia-cli-h264.exe` | H.264，NVENC；QuickTime 也使用它 |
| `avcodec-62.dll`、`avformat-62.dll`、`avutil-60.dll`、`swresample-6.dll`、`swscale-9.dll` | Neothesia CLI 需要的 FFmpeg 8.1.2 运行库 |
| `ffmpeg.exe` | QuickTime `.mov` 封装；找不到时会查 PATH |

`neothesia-cli-hevc.exe` 和 `neothesia-cli-h264.exe` 是基于 Neothesia v0.5.1 CLI 的修改版，仅把编码器从 AV1 软件编码切换为 NVENC 的 `hevc_nvenc` / `h264_nvenc`。它们不是 Neothesia 官方发布的原版程序。

当前仓库只包含 GUI 源码，不包含这些第三方工具的可执行文件。

## 代码结构

- `MainForm.cs`：控件事件接入和导出流程
- `MainForm.Designer.cs`：WinForms 设计器布局
- `Export/ExportOptions.cs`：导出参数和编码枚举
- `Export/ExportService.cs`：调用 Neothesia CLI 渲染画面，并处理 QuickTime 封装
- `Export/ToolLocator.cs`：查找 Neothesia CLI、FFmpeg 和 DLL
- `Export/ProcessRunner.cs`：启动、读取和等待子进程

## 致谢与许可

- 钢琴瀑布流画面由 [Neothesia](https://github.com/PolyMeilex/Neothesia) 生成，其许可证为 GPL-3.0。
- 视频封装使用 [FFmpeg](https://ffmpeg.org/)。
- 本项目的 GUI 只是独立的外壳，与 Neothesia 官方无关。

如果之后在 Release 中分发修改过的 Neothesia CLI，需要同时遵守 GPL-3.0：注明修改、附带许可证，并提供对应的源码或补丁。
