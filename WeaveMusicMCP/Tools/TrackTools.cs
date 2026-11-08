using System.ComponentModel;
using Melanchall.DryWetMidi.Common;
using Melanchall.DryWetMidi.Core;
using Melanchall.DryWetMidi.Interaction;
using ModelContextProtocol.Server;
using WeaveMusicMCP.Models;

namespace WeaveMusicMCP.Tools;

// 轨道管理层：添加、列出、修改、删除乐器轨道
[McpServerToolType]
public static class TrackTools
{
    [McpServerTool, Description("在指定工程中添加一条乐器轨道（钢琴、吉他、弦乐等）。返回 track_id、name、channel、gm_program。")]
    public static string AddInstrumentTrack(
        [Description("工程 ID")] string projectId,
        [Description("MIDI 通道 0-15，不能是 9（9 留给鼓）")] int channel,
        [Description("GM 音色编号 0-127，如 0=钢琴、40=小提琴")] int gmProgram,
        [Description("轨道名称，如 Piano、Strings")] string name)
    {
        if (channel < 0 || channel > 15)
            return ToolResponse.Error("channel 必须在 0-15");
        if (channel == 9)
            return ToolResponse.Error("channel 9 是鼓轨专用，乐器轨请用 AddDrumTrack");
        if (gmProgram is < 0 or > 127)
            return ToolResponse.Error("gmProgram 必须在 0-127");

        if (!ProjectStore.Projects.TryGetValue(projectId, out var project))
            return ToolResponse.Error($"工程不存在: {projectId}");

        lock (project.SyncRoot)
        {
            var trackId = project.NextTrackId();
            var track = new Track
            {
                Id = trackId,
                Name = string.IsNullOrWhiteSpace(name) ? $"Track {trackId}" : name.Trim(),
                Channel = channel,
                GmProgram = gmProgram
            };

            // 非鼓轨道：在事件流最前面插入 ProgramChangeEvent，指定音色
            track.Chunk.Events.Add(
                new ProgramChangeEvent((SevenBitNumber)gmProgram)
                {
                    Channel = (FourBitNumber)channel,
                    DeltaTime = 0
                });

            project.Tracks[trackId] = track;
            project.MidiFile.Chunks.Add(track.Chunk);   // 必须加入 MidiFile.Chunks

            project.LastAccessedAt = DateTime.UtcNow;

            return ToolResponse.Ok(new
            {
                track_id = trackId,
                name = track.Name,
                channel,
                gm_program = gmProgram
            });
        }
    }

    [McpServerTool, Description("在指定工程中添加一条鼓轨道（通道固定为 9）。返回 track_id、name、channel。")]
    public static string AddDrumTrack(
        [Description("工程 ID")] string projectId,
        [Description("轨道名称，如 Drums")] string name)
    {
        if (!ProjectStore.Projects.TryGetValue(projectId, out var project))
            return ToolResponse.Error($"工程不存在: {projectId}");

        lock (project.SyncRoot)
        {
            var trackId = project.NextTrackId();
            var track = new Track
            {
                Id = trackId,
                Name = string.IsNullOrWhiteSpace(name) ? $"Drums {trackId}" : name.Trim(),
                Channel = 9,
                GmProgram = null   // 鼓轨不需要音色
            };

            project.Tracks[trackId] = track;
            project.MidiFile.Chunks.Add(track.Chunk);   // 必须加入 MidiFile.Chunks

            project.LastAccessedAt = DateTime.UtcNow;

            return ToolResponse.Ok(new
            {
                track_id = trackId,
                name = track.Name,
                channel = 9
            });
        }
    }

    [McpServerTool, Description("列出指定工程下所有乐器轨道。返回 tracks 数组，每项含 track_id、name、channel、gm_program、is_drum、note_count。")]
    public static string ListTracks(
        [Description("工程 ID")] string projectId)
    {
        if (!ProjectStore.Projects.TryGetValue(projectId, out var project))
            return ToolResponse.Error($"工程不存在: {projectId}");

        lock (project.SyncRoot)
        {
            var tracks = project.Tracks.Values
                .OrderBy(t => t.Id)
                .Select(t => new
                {
                    track_id = t.Id,
                    name = t.Name,
                    channel = t.Channel,
                    gm_program = t.GmProgram,
                    is_drum = t.IsDrum,
                    note_count = t.Chunk.GetNotes().Count()
                })
                .ToList();

            return ToolResponse.Ok(new { project_id = projectId, tracks });
        }
    }

    [McpServerTool, Description("重命名指定轨道。返回 modified、track_id、name。")]
    public static string RenameTrack(
        [Description("工程 ID")] string projectId,
        [Description("轨道 ID")] string trackId,
        [Description("新轨道名称")] string newTrackName)
    {
        if (string.IsNullOrWhiteSpace(newTrackName))
            return ToolResponse.Error("newTrackName 不能为空");

        if (!ProjectStore.Projects.TryGetValue(projectId, out var project))
            return ToolResponse.Error($"工程不存在: {projectId}");

        lock (project.SyncRoot)
        {
            if (!project.Tracks.TryGetValue(trackId, out var track))
                return ToolResponse.Error($"轨道不存在: {trackId}");

            track.Name = newTrackName.Trim();
            project.LastAccessedAt = DateTime.UtcNow;

            return ToolResponse.Ok(new
            {
                modified = true,
                track_id = trackId,
                name = track.Name
            });
        }
    }

    [McpServerTool, Description("修改指定乐器轨道的音色（GM 编号）。鼓轨道不可用。返回 modified、track_id、gm_program。")]
    public static string ChangeTrackInstrument(
        [Description("工程 ID")] string projectId,
        [Description("轨道 ID")] string trackId,
        [Description("新 GM 音色编号 0-127")] int newGmProgram)
    {
        if (newGmProgram is < 0 or > 127)
            return ToolResponse.Error("newGmProgram 必须在 0-127");

        if (!ProjectStore.Projects.TryGetValue(projectId, out var project))
            return ToolResponse.Error($"工程不存在: {projectId}");

        lock (project.SyncRoot)
        {
            if (!project.Tracks.TryGetValue(trackId, out var track))
                return ToolResponse.Error($"轨道不存在: {trackId}");
            if (track.IsDrum)
                return ToolResponse.Error("鼓轨道不能修改 instrument，鼓的音色由 pitch 决定");

            // 移除旧的 ProgramChangeEvent，插入新的
            var oldProgramEvents = track.Chunk.Events
                .OfType<ProgramChangeEvent>()
                .ToList();
            foreach (var old in oldProgramEvents)
                track.Chunk.Events.Remove(old);

            track.Chunk.Events.Insert(0, new ProgramChangeEvent((SevenBitNumber)newGmProgram)
            {
                Channel = (FourBitNumber)track.Channel,
                DeltaTime = 0
            });

            track.GmProgram = newGmProgram;
            project.LastAccessedAt = DateTime.UtcNow;

            return ToolResponse.Ok(new
            {
                modified = true,
                track_id = trackId,
                gm_program = newGmProgram
            });
        }
    }

    [McpServerTool, Description("删除指定轨道及其所有音符，不影响其他轨道。返回 deleted、track_id。")]
    public static string DeleteTrack(
        [Description("工程 ID")] string projectId,
        [Description("轨道 ID")] string trackId)
    {
        if (!ProjectStore.Projects.TryGetValue(projectId, out var project))
            return ToolResponse.Error($"工程不存在: {projectId}");

        lock (project.SyncRoot)
        {
            if (!project.Tracks.Remove(trackId, out var track))
                return ToolResponse.Error($"轨道不存在: {trackId}");

            // 从 MidiFile.Chunks 中移除对应的 TrackChunk
            project.MidiFile.Chunks.Remove(track.Chunk);

            project.LastAccessedAt = DateTime.UtcNow;

            return ToolResponse.Ok(new { deleted = true, track_id = trackId });
        }
    }
}