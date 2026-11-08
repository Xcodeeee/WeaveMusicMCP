namespace WeaveMusicMCP.Models;

// 音符输入 DTO，对应 AddNotes 的 notes 参数
public class NoteInput
{
    // MIDI 音高 0-127，60 = 中央 C
    public int Pitch { get; set; }

    // 起始 tick，480 = 一拍
    public long StartTick { get; set; }

    // 持续 tick，必须大于 0
    public long Duration { get; set; }

    // 力度 0-127
    public int Velocity { get; set; }
}