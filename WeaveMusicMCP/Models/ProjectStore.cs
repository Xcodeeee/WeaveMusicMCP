using System.Collections.Concurrent;

namespace WeaveMusicMCP.Models;

// 全局工程字典，整个进程内唯一
public static class ProjectStore
{
    // project_id → Project，字典持有引用，工程不会因方法返回被 GC 回收
    public static readonly ConcurrentDictionary<string, Project> Projects = new();
}