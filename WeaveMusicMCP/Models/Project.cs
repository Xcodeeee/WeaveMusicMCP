using System.Collections.Concurrent;
using Melanchall.DryWetMidi.Core;

namespace WeaveMusicMCP.Models;

// 一个音乐工程的内存表示。只有 export_midi 才会写成 .mid 文件。
public class Project
{
    // 工程 ID，格式 "p_xxxxxxxx"，创建时自动生成
    public string Id { get; init; } = $"p_{Guid.NewGuid():N}"[..10];
    
    // 工程名称，ExportMidi 用它作为 .mid 文件名
    public string Name { get; set; } = "Untitled";

    // DryWetMIDI 顶层文件容器，所有 TrackChunk 都必须加进它的 Chunks
    // TimeDivision 必须显式设为 480 PPQ，与指南中的 tick 换算一致
    public MidiFile MidiFile { get; init; } = CreateMidiFileWith480Ppq();

    private static MidiFile CreateMidiFileWith480Ppq()
    {
        var midiFile = new MidiFile();
        midiFile.TimeDivision = new TicksPerQuarterNoteTimeDivision(480);
        return midiFile;
    }

    // BPM，仅用于展示和快速查询；真正的速度事件在 MidiFile 的 TempoMap 里
    public int Bpm { get; set; } = 120;

    // 拍号，如 "4/4"，仅用于展示；真正的拍号事件在 MidiFile 的 TempoMap 里
    public string TimeSignature { get; set; } = "4/4";

    // 创建时间（UTC）
    public DateTime CreatedAt { get; init; } = DateTime.UtcNow;

    // 最后访问时间（UTC），用于清理闲置工程
    public DateTime LastAccessedAt { get; set; } = DateTime.UtcNow;

    // 轨道索引：track_id → Track，仅用于按 ID 查找
    public ConcurrentDictionary<string, Track> Tracks { get; } = new();

    // 写操作锁，覆盖“读 Manager → 改 → Dispose 写回”的完整临界区
    public object SyncRoot { get; } = new();

    private int _nextTrackId = 1;

    // 生成下一个轨道 ID（"t_1"、"t_2"……），需在 lock 内调用
    public string NextTrackId() => $"t_{_nextTrackId++}";
}