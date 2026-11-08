using System.ComponentModel;
using Melanchall.DryWetMidi.Core;
using Melanchall.DryWetMidi.Interaction;
using MeltySynth;
using ModelContextProtocol.Server;
using R128Net;
using WeaveMusicMCP.Models;

namespace WeaveMusicMCP.Tools;

// 输出层：导出 MIDI、渲染 WAV（LUFS 归一化 + 软限幅 + 响度报告）
[McpServerToolType]
public static class OutputTools
{
    // 嵌入资源的完整名称
    private const string SoundFontResourceName =
        "WeaveMusicMCP.SoundFonts.GeneralUser-GS.sf2";

    // 默认 SoundFont：懒加载，只在真正渲染音频时才提取嵌入资源
    private static readonly Lazy<string> DefaultSoundFont =
        new(() => ExtractEmbeddedSoundFont(), LazyThreadSafetyMode.ExecutionAndPublication);

    // 目标集成响度：-18 LUFS（草稿级标准，为后续处理留 4 dB 余量）
    private const double TargetLufs = -18.0;

    // 峰值上限：-1 dBFS，防削波
    private const float MaxPeakLinear = 0.891f;

    // ==================== 导出 MIDI ====================

    [McpServerTool, Description("将内存工程导出为 .mid 文件。outputPath 必须是 .mid 结尾的绝对路径，父目录必须已存在。工程为空（无轨道或无音符）时拒绝导出。工程仅驻内存，进程重启后清空；如需保留，请导出 MIDI。返回 midi_path、track_count、bpm。直接使用返回的 midi_path，不要复制或移动文件。")]
    public static string ExportMidi(
        [Description("工程 ID")] string projectId,
        [Description("MIDI 输出文件的绝对路径，必须以 .mid 结尾，父目录必须已存在。Windows 例 C:\\Users\\me\\Music\\song.mid，macOS 例 /Users/me/Music/song.mid。不要用 ~ 波浪号")] string outputPath)
    {
        if (!ProjectStore.Projects.TryGetValue(projectId, out var project))
            return ToolResponse.Error($"工程不存在: {projectId}");

        // 输出路径校验：只允许绝对路径，父目录必须已存在，不自动创建
        if (string.IsNullOrWhiteSpace(outputPath))
            return ToolResponse.Error("outputPath 不能为空");
        if (!Path.IsPathRooted(outputPath))
            return ToolResponse.Error($"outputPath 必须是绝对路径: {outputPath}。不要用 ~ 波浪号。");
        if (!outputPath.EndsWith(".mid", StringComparison.OrdinalIgnoreCase))
            return ToolResponse.Error($"outputPath 必须以 .mid 结尾: {outputPath}");

        var fullOutputPath = Path.GetFullPath(outputPath);
        var outputDir = Path.GetDirectoryName(fullOutputPath);
        if (string.IsNullOrEmpty(outputDir))
            return ToolResponse.Error($"无法解析父目录: {outputPath}");
        if (!Directory.Exists(outputDir))
            return ToolResponse.Error($"输出目录不存在: {outputDir}。请先手动创建该目录。不会自动创建。");

        lock (project.SyncRoot)
        {
            // 工程校验：拒绝导出空工程，避免写出 0 字节废文件
            if (project.Tracks.Count == 0)
                return ToolResponse.Error("工程没有轨道，无法导出 MIDI。请先调用 add_instrument_track 或 add_drum_track。");

            var totalNotes = project.Tracks.Values.Sum(t => t.Chunk.GetNotes().Count());
            if (totalNotes == 0)
                return ToolResponse.Error("工程没有音符，无法导出 MIDI。请先调用 add_notes。");

            // 强制 480 PPQ，与指南中的 tick 换算一致
            project.MidiFile.TimeDivision = new TicksPerQuarterNoteTimeDivision(480);

            try
            {
                project.MidiFile.Write(fullOutputPath, overwriteFile: true);
            }
            catch (UnauthorizedAccessException)
            {
                return ToolResponse.Error($"没有写入权限: {fullOutputPath}。请检查目录访问权限。");
            }
            catch (DirectoryNotFoundException)
            {
                return ToolResponse.Error($"目标目录不存在: {outputDir}");
            }
            catch (IOException ex)
            {
                return ToolResponse.Error($"写入 MIDI 失败: {ex.Message}");
            }

            project.LastAccessedAt = DateTime.UtcNow;

            return ToolResponse.Ok(new
            {
                midi_path = fullOutputPath,
                track_count = project.Tracks.Count,
                bpm = project.Bpm
            });
        }
    }

    // ==================== 渲染 WAV ====================

    [McpServerTool, Description("将 .mid 渲染为 WAV。输出音量自动归一化到 -18 LUFS（集成响度），超出 -1 dBFS 的峰值用软限幅处理，并报告 peak_dbfs、rms_dbfs、lufs。outputPath 必须是 .wav 结尾的绝对路径，父目录必须已存在。每次渲染独立，输出路径由 outputPath 决定，多工程渲染互不影响。返回 audio_path、file_size_bytes、duration_sec、peak_dbfs、rms_dbfs、lufs。直接使用返回的 audio_path，不要复制或移动文件。")]
    public static string RenderAudio(
        [Description("MIDI 文件路径。可以是 ExportMidi 返回的路径，也可以是用户自己电脑上任意位置的 .mid 文件（绝对路径）")] string midiPath,
        [Description("WAV 输出文件的绝对路径，必须以 .wav 结尾，父目录必须已存在。Windows 例 C:\\Users\\me\\Music\\song.wav，macOS 例 /Users/me/Music/song.wav。不要用 ~ 波浪号")] string outputPath,
        [Description("SoundFont .sf2 路径。不传则使用内置音色库。如需使用其他音色库，传 .sf2 文件的绝对路径")] string soundfont = "")
    {
        // 输入 MIDI 校验：只要求文件存在，不限制来源
        var fullMidiPath = Path.GetFullPath(midiPath);
        if (!File.Exists(fullMidiPath))
            return ToolResponse.Error($"MIDI 文件不存在: {midiPath}");

        // 输出路径校验：只允许绝对路径，父目录必须已存在，不自动创建
        if (string.IsNullOrWhiteSpace(outputPath))
            return ToolResponse.Error("outputPath 不能为空");
        if (!Path.IsPathRooted(outputPath))
            return ToolResponse.Error($"outputPath 必须是绝对路径: {outputPath}。不要用 ~ 波浪号。");
        if (!outputPath.EndsWith(".wav", StringComparison.OrdinalIgnoreCase))
            return ToolResponse.Error($"outputPath 必须以 .wav 结尾: {outputPath}");

        var fullOutputPath = Path.GetFullPath(outputPath);
        var outputDir = Path.GetDirectoryName(fullOutputPath);
        if (string.IsNullOrEmpty(outputDir))
            return ToolResponse.Error($"无法解析父目录: {outputPath}");
        if (!Directory.Exists(outputDir))
            return ToolResponse.Error($"输出目录不存在: {outputDir}。请先手动创建该目录。不会自动创建。");

        // 音色库校验
        var sf2Path = string.IsNullOrEmpty(soundfont) ? DefaultSoundFont.Value : soundfont;
        if (!File.Exists(sf2Path))
            return ToolResponse.Error($"SoundFont 不存在: {sf2Path}");

        // ---- 渲染为 PCM 波形 ----
        float[] left, right;
        const int sampleRate = 44100;

        try
        {
            // 每次调用创建独立的 Synthesizer，避免 MeltySynth 的线程安全问题
            var synthesizer = new Synthesizer(sf2Path, sampleRate);
            var midiFile = new MeltySynth.MidiFile(fullMidiPath);
            var sequencer = new MidiFileSequencer(synthesizer);
            sequencer.Play(midiFile, false);

            var totalSamples = (int)(sampleRate * midiFile.Length.TotalSeconds);
            left = new float[totalSamples];
            right = new float[totalSamples];
            sequencer.Render(left, right);
        }
        catch (Exception ex)
        {
            return ToolResponse.Error($"MeltySynth 渲染失败: {ex.Message}");
        }

        var sampleCount = Math.Min(left.Length, right.Length);
        if (sampleCount == 0)
            return ToolResponse.Error("渲染结果为空，MIDI 文件可能不包含任何音符");

        // ---- LUFS 测量（带异常兜底） ----
        if (!TryMeasureLoudness(left, right, sampleRate, out var lufsBefore, out _, out _, out var measureError))
            return ToolResponse.Error(measureError);

        // ---- 增益到目标 LUFS ----
        if (lufsBefore > -70.0 && lufsBefore < 0)
        {
            var gainDb = TargetLufs - lufsBefore;
            var gainLinear = (float)Math.Pow(10.0, gainDb / 20.0);
            ApplyGain(left, right, sampleCount, gainLinear);
        }

        // ---- 软限幅：超过 -1 dBFS 的部分平滑压缩，保留 LUFS 目标 ----
        ApplySoftLimiter(left, right, sampleCount, MaxPeakLinear);

        // ---- 归一化后的实测响度 ----
        if (!TryMeasureLoudness(left, right, sampleRate, out var lufsAfter, out var peakAfter, out var rmsAfter, out var measureError2))
            return ToolResponse.Error(measureError2);

        // ---- 写 WAV ----
        var durationSec = (double)sampleCount / sampleRate;
        try
        {
            WriteWav(fullOutputPath, left, right, sampleCount, sampleRate);
        }
        catch (UnauthorizedAccessException)
        {
            return ToolResponse.Error($"没有写入权限: {fullOutputPath}。请检查目录访问权限。");
        }
        catch (IOException ex)
        {
            return ToolResponse.Error($"写入 WAV 失败: {ex.Message}");
        }

        var wavInfo = new FileInfo(fullOutputPath);
        return ToolResponse.Ok(new
        {
            audio_path = fullOutputPath,
            file_size_bytes = wavInfo.Length,
            duration_sec = durationSec,
            peak_dbfs = LinearToDb((float)peakAfter),
            rms_dbfs = LinearToDb((float)rmsAfter),
            lufs = lufsAfter
        });
    }

    // ==================== LUFS 测量（带异常兜底） ====================

    // 用 R128Net 测量集成响度、峰值、RMS。失败时返回 false 并给出明确错误。
    private static bool TryMeasureLoudness(
        float[] left, float[] right, int sampleRate,
        out double lufs, out double peak, out double rms,
        out string error)
    {
        lufs = -70.0;
        peak = 0.0;
        rms = 0.0;
        error = "";

        var sampleCount = Math.Min(left.Length, right.Length);
        if (sampleCount == 0)
        {
            error = "渲染结果为空";
            return false;
        }

        try
        {
            // 转换为交错双声道 float
            var interleaved = new float[sampleCount * 2];
            for (int i = 0; i < sampleCount; i++)
            {
                interleaved[i * 2] = left[i];
                interleaved[i * 2 + 1] = right[i];
            }

            // R128Net 构造参数顺序：channels 在前，sampleRate 在后
            using var meter = new LoudnessMeter(
                channels: 2,
                sampleRate: sampleRate,
                modes: LoudnessModes.Integrated);
            meter.AddFrames(interleaved);
            lufs = meter.IntegratedLoudness;

            // 全静音或测量异常时，LUFS 可能是 NaN / -∞，归一化为 -70
            if (double.IsNaN(lufs) || double.IsInfinity(lufs))
                lufs = -70.0;
        }
        catch (Exception ex)
        {
            error = $"LUFS 测量失败: {ex.Message}";
            return false;
        }

        // 峰值与 RMS
        double sumSq = 0.0;
        for (int i = 0; i < sampleCount; i++)
        {
            var l = Math.Abs(left[i]);
            var r = Math.Abs(right[i]);
            if (l > peak) peak = l;
            if (r > peak) peak = r;
            sumSq += left[i] * left[i] + right[i] * right[i];
        }
        rms = Math.Sqrt(sumSq / (sampleCount * 2));

        return true;
    }

    // ==================== 增益与限幅 ====================

    // 整体增益
    private static void ApplyGain(float[] left, float[] right, int sampleCount, float gain)
    {
        for (int i = 0; i < sampleCount; i++)
        {
            left[i] *= gain;
            right[i] *= gain;
        }
    }

    // 软限幅：峰值超过 threshold 的部分用 tanh 平滑压缩，保留 LUFS 目标
    // knee 以下的信号完全不变，knee 到 threshold 之间线性，超过 threshold 的平滑压缩到 threshold
    private static void ApplySoftLimiter(float[] left, float[] right, int sampleCount, float threshold)
    {
        var knee = threshold * 0.8f;
        var range = threshold - knee;
        if (range <= 0f) return;

        for (int i = 0; i < sampleCount; i++)
        {
            left[i] = SoftLimit(left[i], threshold, knee, range);
            right[i] = SoftLimit(right[i], threshold, knee, range);
        }
    }

    private static float SoftLimit(float sample, float threshold, float knee, float range)
    {
        var abs = Math.Abs(sample);
        if (abs <= knee) return sample;

        var over = abs - knee;
        var compressed = knee + range * (float)Math.Tanh(over / range);
        return Math.Sign(sample) * compressed;
    }

    // 线性值转 dBFS，静音返回 -100 而非 -∞（避免 JSON 序列化异常）
    private static double LinearToDb(float linear)
    {
        if (linear <= 1e-10f) return -100.0;
        return 20.0 * Math.Log10(linear);
    }

    // ==================== WAV 写入 ====================

    private static void WriteWav(string path, float[] left, float[] right, int sampleCount, int sampleRate)
    {
        using var stream = File.Create(path);
        using var writer = new BinaryWriter(stream);

        const int channels = 2;
        const int bitsPerSample = 16;
        var blockAlign = channels * bitsPerSample / 8;
        var byteRate = sampleRate * blockAlign;
        var dataSize = sampleCount * blockAlign;

        // RIFF 头
        writer.Write(new[] { 'R', 'I', 'F', 'F' });
        writer.Write(36 + dataSize);
        writer.Write(new[] { 'W', 'A', 'V', 'E' });

        // fmt 块
        writer.Write(new[] { 'f', 'm', 't', ' ' });
        writer.Write(16);
        writer.Write((short)1);
        writer.Write((short)channels);
        writer.Write(sampleRate);
        writer.Write(byteRate);
        writer.Write((short)blockAlign);
        writer.Write((short)bitsPerSample);

        // data 块
        writer.Write(new[] { 'd', 'a', 't', 'a' });
        writer.Write(dataSize);

        for (int i = 0; i < sampleCount; i++)
        {
            var l = (short)(Math.Clamp(left[i], -1f, 1f) * short.MaxValue);
            var r = (short)(Math.Clamp(right[i], -1f, 1f) * short.MaxValue);
            writer.Write(l);
            writer.Write(r);
        }
    }

    // ==================== 音色库提取 ====================

    // 从嵌入资源提取音色库到临时目录
    private static string ExtractEmbeddedSoundFont()
    {
        var tempPath = Path.Combine(Path.GetTempPath(), "WeaveMusicMCP", "GeneralUser-GS.sf2");

        // 已提取过且大小合理，直接复用
        if (File.Exists(tempPath) && new FileInfo(tempPath).Length > 1024 * 1024)
            return tempPath;

        Directory.CreateDirectory(Path.GetDirectoryName(tempPath)!);

        using var resourceStream = typeof(OutputTools).Assembly
            .GetManifestResourceStream(SoundFontResourceName);
        if (resourceStream == null)
            throw new FileNotFoundException($"嵌入的 SoundFont 资源不存在: {SoundFontResourceName}");

        // 先写临时副本，再原子替换，避免并发启动时读到半截文件
        var tempCopy = tempPath + "." + Guid.NewGuid().ToString("N") + ".tmp";
        using (var fileStream = File.Create(tempCopy))
            resourceStream.CopyTo(fileStream);

        try { File.Move(tempCopy, tempPath, overwrite: true); }
        catch (IOException) { try { File.Delete(tempCopy); } catch { } }

        return tempPath;
    }
}