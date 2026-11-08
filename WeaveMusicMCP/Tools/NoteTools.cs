using System.ComponentModel;
using Melanchall.DryWetMidi.Common;
using Melanchall.DryWetMidi.Interaction;
using ModelContextProtocol.Server;
using WeaveMusicMCP.Models;

namespace WeaveMusicMCP.Tools;

// 音符编辑层：批量添加、tick 范围查询、单个修改、批量删除、段落复制
[McpServerToolType]
public static class NoteTools
{
    // 单次 add_notes 的音符数量上限，防止一次性提交过多音符导致调试困难
    private const int MaxNotesPerCall = 200;

    [McpServerTool, Description("在指定轨道上批量添加音符。单次最多 200 个音符，超过请分批提交。返回 added（添加数量）。如需查看或修改刚添加的音符，请调用 GetTrackNotes。")]
    public static string AddNotes(
        [Description("工程 ID")] string projectId,
        [Description("轨道 ID")] string trackId,
        [Description("音符数组。必须是数组，即使只添加一个音符也要用 [ ] 包裹。格式：[{\"pitch\":60,\"startTick\":0,\"duration\":480,\"velocity\":100}]。pitch 0-127，startTick >= 0，duration > 0，velocity 0-127。单次最多 200 个音符")] NoteInput[] notes)
    {
        if (notes.Length == 0)
            return ToolResponse.Error("notes 不能为空");

        if (notes.Length > MaxNotesPerCall)
            return ToolResponse.Error(
                $"单次最多添加 {MaxNotesPerCall} 个音符，当前提交了 {notes.Length} 个。" +
                $"请分多次调用 add_notes 提交。");

        foreach (var n in notes)
        {
            if (n.Pitch is < 0 or > 127)
                return ToolResponse.Error($"pitch 超出范围 0-127: {n.Pitch}");
            if (n.Velocity is < 0 or > 127)
                return ToolResponse.Error($"velocity 超出范围 0-127: {n.Velocity}");
            if (n.Duration <= 0)
                return ToolResponse.Error($"duration 必须大于 0: {n.Duration}");
            if (n.StartTick < 0)
                return ToolResponse.Error($"startTick 不能为负: {n.StartTick}");
        }

        if (!ProjectStore.Projects.TryGetValue(projectId, out var project))
            return ToolResponse.Error($"工程不存在: {projectId}");

        lock (project.SyncRoot)
        {
            if (!project.Tracks.TryGetValue(trackId, out var track))
                return ToolResponse.Error($"轨道不存在: {trackId}");

            // ManageNotes 的 using 块必须在 lock 内，Dispose 时自动写回事件流
            // 注意：manager 的集合属性是 Objects，不是 Notes
            using (var notesManager = track.Chunk.ManageNotes())
            {
                foreach (var input in notes)
                {
                    var note = new Note(
                        (SevenBitNumber)input.Pitch,
                        input.Duration,
                        input.StartTick)
                    {
                        Velocity = (SevenBitNumber)input.Velocity,
                        Channel = (FourBitNumber)track.Channel
                    };
                    notesManager.Objects.Add(note);
                }
            }

            project.LastAccessedAt = DateTime.UtcNow;

            return ToolResponse.Ok(new { added = notes.Length });
        }
    }

    [McpServerTool, Description("按 tick 范围查看指定轨道的音符/和弦。返回与 [startTick, endTick) 有交集的音符（包括从前面延续过来的音符），按 startTick 分组。starts_in_range 表示该音符是否起始于本次查询范围。note_id 基于当前整轨排序，增删后可能变化，修改前请重新查询。")]
    public static string GetTrackNotes(
        [Description("工程 ID")] string projectId,
        [Description("轨道 ID")] string trackId,
        [Description("起始 tick（含），默认 0。480 tick = 一拍")] long startTick = 0,
        [Description("结束 tick（不含），-1 表示到轨道末尾")] long endTick = -1)
    {
        if (startTick < 0) return ToolResponse.Error("startTick 不能为负");
        if (endTick != -1 && endTick <= startTick)
            return ToolResponse.Error("endTick 必须大于 startTick，或传 -1 表示到末尾");

        if (!ProjectStore.Projects.TryGetValue(projectId, out var project))
            return ToolResponse.Error($"工程不存在: {projectId}");

        lock (project.SyncRoot)
        {
            if (!project.Tracks.TryGetValue(trackId, out var track))
                return ToolResponse.Error($"轨道不存在: {trackId}");

            var allNotes = track.Chunk.GetNotes()
                .OrderBy(n => n.Time)
                .ThenBy(n => n.NoteNumber)
                .ToList();

            if (allNotes.Count == 0)
                return ToolResponse.Ok(new
                {
                    start_tick = startTick,
                    end_tick = endTick,
                    groups = Array.Empty<object>(),
                    total_notes = 0,
                    track_end_tick = 0
                });

            // 轨道末尾 tick = 最晚音符的结束位置
            var trackEndTick = allNotes.Max(n => n.Time + n.Length);
            var effectiveEnd = endTick == -1 ? trackEndTick : endTick;

            // 与查询区间有交集的音符：起点在区间前但延音进入区间，或起点在区间内
            var pageNotes = allNotes
                .Where(n => n.Time < effectiveEnd && (n.Time + n.Length) > startTick)
                .ToList();

            var groups = pageNotes
                .GroupBy(n => n.Time)
                .OrderBy(g => g.Key)
                .Select(g => new
                {
                    type = g.Count() > 1 ? "chord" : "note",
                    start_tick = g.Key,
                    starts_in_range = g.Key >= startTick,
                    notes = g.Select(n => new
                    {
                        // SevenBitNumber 必须显式转 int，否则序列化成 {}
                        note_id = $"n_{allNotes.IndexOf(n)}",
                        pitch = (int)n.NoteNumber,
                        velocity = (int)n.Velocity,
                        duration = n.Length
                    }).ToList()
                })
                .ToList();

            return ToolResponse.Ok(new
            {
                start_tick = startTick,
                end_tick = effectiveEnd,
                groups,
                total_notes = allNotes.Count,
                track_end_tick = trackEndTick
            });
        }
    }

    [McpServerTool, Description("修改单个音符的属性。note_id 基于当前整轨排序，增删后可能变化，修改前请重新查询。返回 modified、note_id。")]
    public static string UpdateNote(
        [Description("工程 ID")] string projectId,
        [Description("轨道 ID")] string trackId,
        [Description("音符 ID，如 n_5")] string noteId,
        [Description("新音高 0-127，-1 表示不修改")] int newPitch = -1,
        [Description("新起始 tick，-1 表示不修改")] long newStartTick = -1,
        [Description("新持续 tick，-1 表示不修改")] long newDuration = -1,
        [Description("新力度 0-127，-1 表示不修改")] int newVelocity = -1)
    {
        if (newPitch != -1 && (newPitch < 0 || newPitch > 127))
            return ToolResponse.Error("newPitch 必须在 0-127 或 -1");
        if (newVelocity != -1 && (newVelocity < 0 || newVelocity > 127))
            return ToolResponse.Error("newVelocity 必须在 0-127 或 -1");
        if (newDuration != -1 && newDuration <= 0)
            return ToolResponse.Error("newDuration 必须大于 0 或 -1");
        if (newStartTick != -1 && newStartTick < 0)
            return ToolResponse.Error("newStartTick 不能为负或 -1");

        if (!int.TryParse(noteId.Replace("n_", ""), out var index))
            return ToolResponse.Error($"无效的 note_id: {noteId}");

        if (!ProjectStore.Projects.TryGetValue(projectId, out var project))
            return ToolResponse.Error($"工程不存在: {projectId}");

        lock (project.SyncRoot)
        {
            if (!project.Tracks.TryGetValue(trackId, out var track))
                return ToolResponse.Error($"轨道不存在: {trackId}");

            // ManageNotes 的 using 块必须在 lock 内
            // 注意：manager 的集合属性是 Objects，不是 Notes
            using (var notesManager = track.Chunk.ManageNotes())
            {
                var notes = notesManager.Objects
                    .OrderBy(n => n.Time)
                    .ThenBy(n => n.NoteNumber)
                    .ToList();

                if (index < 0 || index >= notes.Count)
                    return ToolResponse.Error($"note_id 越界，当前轨道共 {notes.Count} 个音符");

                var note = notes[index];
                if (newPitch != -1) note.NoteNumber = (SevenBitNumber)newPitch;
                if (newStartTick != -1) note.Time = newStartTick;
                if (newDuration != -1) note.Length = newDuration;
                if (newVelocity != -1) note.Velocity = (SevenBitNumber)newVelocity;

                project.LastAccessedAt = DateTime.UtcNow;

                return ToolResponse.Ok(new
                {
                    modified = true,
                    note_id = noteId
                });
            }
        }
    }

    [McpServerTool, Description("批量删除音符。传一个元素即删除单个。note_id 基于当前整轨排序，增删后可能变化，删除前请重新查询。返回 deleted。")]
    public static string DeleteNotes(
        [Description("工程 ID")] string projectId,
        [Description("轨道 ID")] string trackId,
        [Description("要删除的 note_id 数组，如 [\"n_1\",\"n_5\"]")] string[] noteIds)
    {
        if (noteIds.Length == 0)
            return ToolResponse.Error("noteIds 不能为空");

        var indices = new List<int>();
        foreach (var id in noteIds)
        {
            if (!int.TryParse(id.Replace("n_", ""), out var idx) || idx < 0)
                return ToolResponse.Error($"无效的 note_id: {id}");
            indices.Add(idx);
        }

        if (!ProjectStore.Projects.TryGetValue(projectId, out var project))
            return ToolResponse.Error($"工程不存在: {projectId}");

        lock (project.SyncRoot)
        {
            if (!project.Tracks.TryGetValue(trackId, out var track))
                return ToolResponse.Error($"轨道不存在: {trackId}");

            // ManageNotes 的 using 块必须在 lock 内
            // 注意：manager 的集合属性是 Objects，不是 Notes
            using (var notesManager = track.Chunk.ManageNotes())
            {
                var notes = notesManager.Objects
                    .OrderBy(n => n.Time)
                    .ThenBy(n => n.NoteNumber)
                    .ToList();

                // 按索引从大到小删除，避免索引偏移
                var validIndices = indices
                    .Where(i => i >= 0 && i < notes.Count)
                    .Distinct()
                    .OrderByDescending(i => i)
                    .ToList();

                foreach (var i in validIndices)
                    notesManager.Objects.Remove(notes[i]);

                project.LastAccessedAt = DateTime.UtcNow;

                return ToolResponse.Ok(new { deleted = validIndices.Count });
            }
        }
    }

    [McpServerTool, Description("将源轨道上 [startTick, endTick) 区间内的所有音符复制 N 份到目标轨道（可与源相同）。copyCount 表示额外复制几份，每份紧接前一份。targetStartTick 为 -1 时第一份副本从 endTick 开始，否则从 targetStartTick 开始。不删除目标位置已有的音符（如需覆盖请先 delete_notes）。返回 copied（复制的音符总数）、target_track_id。")]
    public static string RepeatSection(
        [Description("工程 ID")] string projectId,
        [Description("源轨道 ID")] string sourceTrackId,
        [Description("区间起始 tick（含）。480 tick = 一拍")] long startTick,
        [Description("区间结束 tick（不含）。必须大于 startTick")] long endTick,
        [Description("额外复制几份，必须 >= 1。例如副歌要出现 3 次，原段落 1 次 + copyCount 2 次")] int copyCount,
        [Description("目标轨道 ID。与源轨道相同时复制到同一轨道；不同时复制到另一轨道。不传则与源轨道相同")] string targetTrackId = "",
        [Description("第一份副本的起始 tick。-1 表示紧接在源区间后面（从 endTick 开始）。不传或传 -1 走默认")] long targetStartTick = -1)
    {
        if (startTick < 0)
            return ToolResponse.Error("startTick 不能为负");
        if (endTick <= startTick)
            return ToolResponse.Error("endTick 必须大于 startTick");
        if (copyCount < 1)
            return ToolResponse.Error("copyCount 必须 >= 1");
        if (targetStartTick < -1)
            return ToolResponse.Error("targetStartTick 不能小于 -1");

        if (!ProjectStore.Projects.TryGetValue(projectId, out var project))
            return ToolResponse.Error($"工程不存在: {projectId}");

        lock (project.SyncRoot)
        {
            if (!project.Tracks.TryGetValue(sourceTrackId, out var sourceTrack))
                return ToolResponse.Error($"源轨道不存在: {sourceTrackId}");

            // 目标轨道：空字符串表示与源轨道相同
            var resolvedTargetId = string.IsNullOrEmpty(targetTrackId) ? sourceTrackId : targetTrackId;
            if (!project.Tracks.TryGetValue(resolvedTargetId, out var targetTrack))
                return ToolResponse.Error($"目标轨道不存在: {resolvedTargetId}");

            // 读取源区间的音符快照（先 ToList 物化，避免后续写入影响遍历）
            var sourceNotes = sourceTrack.Chunk.GetNotes()
                .Where(n => n.Time >= startTick && n.Time < endTick)
                .Select(n => new
                {
                    Pitch = (int)n.NoteNumber,
                    Time = n.Time,
                    Length = n.Length,
                    Velocity = (int)n.Velocity
                })
                .ToList();

            if (sourceNotes.Count == 0)
                return ToolResponse.Error($"源区间 [{startTick}, {endTick}) 内没有音符");

            var segmentLength = endTick - startTick;
            var baseStart = targetStartTick == -1 ? endTick : targetStartTick;

            // 计算所有要复制的音符：第 i 份偏移 (baseStart - startTick) + segmentLength * (i - 1)
            var newNotes = new List<(int Pitch, long Time, long Length, int Velocity)>();
            for (int copy = 1; copy <= copyCount; copy++)
            {
                var offset = baseStart + segmentLength * (copy - 1) - startTick;
                foreach (var n in sourceNotes)
                {
                    newNotes.Add((
                        n.Pitch,
                        n.Time + offset,
                        n.Length,
                        n.Velocity
                    ));
                }
            }

            // 写入目标轨道
            using (var notesManager = targetTrack.Chunk.ManageNotes())
            {
                foreach (var (pitch, time, length, velocity) in newNotes)
                {
                    var note = new Note(
                        (SevenBitNumber)pitch,
                        length,
                        time)
                    {
                        Velocity = (SevenBitNumber)velocity,
                        Channel = (FourBitNumber)targetTrack.Channel
                    };
                    notesManager.Objects.Add(note);
                }
            }

            project.LastAccessedAt = DateTime.UtcNow;

            return ToolResponse.Ok(new
            {
                copied = newNotes.Count,
                target_track_id = resolvedTargetId
            });
        }
    }
}