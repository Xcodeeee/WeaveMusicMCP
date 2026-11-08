using System.ComponentModel;
using Melanchall.DryWetMidi.Core;
using Melanchall.DryWetMidi.Interaction;
using ModelContextProtocol.Server;
using WeaveMusicMCP.Models;

namespace WeaveMusicMCP.Tools;

// 官方标准形态：静态类，静态同步方法
[McpServerToolType]
public static class ProjectTools
{
    [McpServerTool, Description("创建一个新的音乐工程。返回 project_id、name、bpm、time_signature。")]
    public static string CreateProject(
        [Description("BPM，默认 120")] int bpm = 120,
        [Description("拍号，如 4/4，默认 4/4")] string timeSignature = "4/4",
        [Description("工程名称，默认 Untitled")] string name = "Untitled")
    {
        if (bpm <= 0) return ToolResponse.Error("bpm 必须大于 0");
        if (string.IsNullOrWhiteSpace(name)) return ToolResponse.Error("name 不能为空");

        var (numerator, denominator, err) = ParseTimeSignature(timeSignature);
        if (err != null) return ToolResponse.Error(err);

        var project = new Project
        {
            Name = name.Trim(),
            Bpm = bpm,
            TimeSignature = timeSignature
        };

        // 指挥轨：只承载速度和拍号事件
        project.MidiFile.Chunks.Add(new TrackChunk());

        var eventsCollections = project.MidiFile.GetTrackChunks()
            .Select(c => c.Events)
            .ToList();

        using (var tempoMapManager = new TempoMapManager(
            project.MidiFile.TimeDivision, eventsCollections))
        {
            tempoMapManager.SetTempo(0, Tempo.FromBeatsPerMinute(bpm));
            tempoMapManager.SetTimeSignature(0, new TimeSignature(numerator, denominator));
        }

        ProjectStore.Projects[project.Id] = project;

        return ToolResponse.Ok(new
        {
            project_id = project.Id,
            name = project.Name,
            bpm,
            time_signature = timeSignature
        });
    }

    [McpServerTool, Description("列出当前进程内所有工程。返回 projects 数组，每项含 project_id、name、track_count、bpm、time_signature、created_at。工程仅驻内存，进程重启后清空。")]
    public static string ListProjects()
    {
        var snapshot = ProjectStore.Projects.Values.ToArray();

        var list = snapshot
            .OrderByDescending(p => p.CreatedAt)
            .Select(p => new
            {
                project_id = p.Id,
                name = p.Name,
                track_count = p.Tracks.Count,
                bpm = p.Bpm,
                time_signature = p.TimeSignature,
                created_at = p.CreatedAt.ToString("O")
            })
            .ToList();

        return ToolResponse.Ok(new { projects = list });
    }

    [McpServerTool, Description("返回指定工程的概况。返回 project_id、name、bpm、time_signature、track_count、total_notes、created_at。")]
    public static string GetProjectInfo(
        [Description("工程 ID")] string projectId)
    {
        if (!ProjectStore.Projects.TryGetValue(projectId, out var project))
            return ToolResponse.Error($"工程不存在: {projectId}");

        lock (project.SyncRoot)
        {
            var totalNotes = project.Tracks.Values
                .Sum(t => t.Chunk.GetNotes().Count());

            return ToolResponse.Ok(new
            {
                project_id = project.Id,
                name = project.Name,
                bpm = project.Bpm,
                time_signature = project.TimeSignature,
                track_count = project.Tracks.Count,
                total_notes = totalNotes,
                created_at = project.CreatedAt.ToString("O")
            });
        }
    }

    [McpServerTool, Description("删除整个工程及其所有轨道和音符。返回 deleted、project_id。")]
    public static string DeleteProject(
        [Description("工程 ID")] string projectId)
    {
        if (!ProjectStore.Projects.TryRemove(projectId, out _))
            return ToolResponse.Error($"工程不存在: {projectId}");

        return ToolResponse.Ok(new { deleted = true, project_id = projectId });
    }

    [McpServerTool, Description("重命名工程。返回 modified、project_id、name。")]
    public static string RenameProject(
        [Description("工程 ID")] string projectId,
        [Description("新名称")] string newName)
    {
        if (string.IsNullOrWhiteSpace(newName))
            return ToolResponse.Error("newName 不能为空");

        if (!ProjectStore.Projects.TryGetValue(projectId, out var project))
            return ToolResponse.Error($"工程不存在: {projectId}");

        lock (project.SyncRoot)
        {
            project.Name = newName.Trim();
            project.LastAccessedAt = DateTime.UtcNow;

            return ToolResponse.Ok(new
            {
                modified = true,
                project_id = projectId,
                name = project.Name
            });
        }
    }

    [McpServerTool, Description("设置工程全局 BPM，只从 tick 0 生效。返回 modified、project_id、bpm。")]
    public static string SetProjectBpm(
        [Description("工程 ID")] string projectId,
        [Description("新 BPM，必须大于 0")] int newBpm)
    {
        if (newBpm <= 0) return ToolResponse.Error("newBpm 必须大于 0");

        if (!ProjectStore.Projects.TryGetValue(projectId, out var project))
            return ToolResponse.Error($"工程不存在: {projectId}");

        lock (project.SyncRoot)
        {
            // 确保有轨道承载 tempo 事件
            if (!project.MidiFile.GetTrackChunks().Any())
                project.MidiFile.Chunks.Add(new TrackChunk());

            var eventsCollections = project.MidiFile.GetTrackChunks()
                .Select(c => c.Events)
                .ToList();

            using (var tempoMapManager = new TempoMapManager(
                project.MidiFile.TimeDivision, eventsCollections))
            {
                tempoMapManager.SetTempo(0, Tempo.FromBeatsPerMinute(newBpm));
            }

            project.Bpm = newBpm;
            project.LastAccessedAt = DateTime.UtcNow;

            return ToolResponse.Ok(new
            {
                modified = true,
                project_id = projectId,
                bpm = project.Bpm
            });
        }
    }

    [McpServerTool, Description("设置工程全局拍号，只从 tick 0 生效。返回 modified、project_id、time_signature。")]
    public static string SetProjectTimeSignature(
        [Description("工程 ID")] string projectId,
        [Description("新拍号，如 3/4")] string newTimeSignature)
    {
        var (numerator, denominator, err) = ParseTimeSignature(newTimeSignature);
        if (err != null) return ToolResponse.Error(err);

        if (!ProjectStore.Projects.TryGetValue(projectId, out var project))
            return ToolResponse.Error($"工程不存在: {projectId}");

        lock (project.SyncRoot)
        {
            // 确保有轨道承载 time signature 事件
            if (!project.MidiFile.GetTrackChunks().Any())
                project.MidiFile.Chunks.Add(new TrackChunk());

            var eventsCollections = project.MidiFile.GetTrackChunks()
                .Select(c => c.Events)
                .ToList();

            using (var tempoMapManager = new TempoMapManager(
                project.MidiFile.TimeDivision, eventsCollections))
            {
                tempoMapManager.SetTimeSignature(
                    0, new TimeSignature(numerator, denominator));
            }

            project.TimeSignature = newTimeSignature;
            project.LastAccessedAt = DateTime.UtcNow;

            return ToolResponse.Ok(new
            {
                modified = true,
                project_id = projectId,
                time_signature = project.TimeSignature
            });
        }
    }

    // 解析 "4/4" → (4, 4)；失败时返回错误信息
    private static (int numerator, int denominator, string? error) ParseTimeSignature(string ts)
    {
        var parts = ts.Split('/');
        if (parts.Length != 2 ||
            !int.TryParse(parts[0], out var n) ||
            !int.TryParse(parts[1], out var d))
            return (0, 0, $"无效的拍号格式: {ts}，应为 分子/分母，如 4/4");
        if (n <= 0 || d <= 0)
            return (0, 0, "拍号分子和分母必须大于 0");
        if ((d & (d - 1)) != 0)
            return (0, 0, $"拍号分母必须是 2 的幂: {d}");
        return (n, d, null);
    }
}