using Melanchall.DryWetMidi.Core;

namespace WeaveMusicMCP.Models;

// 一条轨道，包装 TrackChunk 并附带通道、音色等元数据
public class Track
{
    // 轨道 ID，格式 "t_1"、"t_2"……只在工程内唯一
    public string Id { get; init; } = "";

    // 轨道名称，仅用于展示
    public string Name { get; set; } = "";

    // MIDI 通道（0–15）。鼓轨道必须为 9
    public int Channel { get; set; }

    // GM 音色编号（0–127）。鼓轨道为 null
    public int? GmProgram { get; set; }

    // 是否为鼓轨道（Channel == 9）
    public bool IsDrum => Channel == 9;

    // DryWetMIDI 真实轨道容器；必须同时加入 MidiFile.Chunks
    public TrackChunk Chunk { get; init; } = new();
}