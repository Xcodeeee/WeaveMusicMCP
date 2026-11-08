using System.Text.Json;

namespace WeaveMusicMCP.Tools;

// 统一的工具返回格式，所有工具类共用
public static class ToolResponse
{
    // 成功：把任意对象序列化成 JSON
    public static string Ok(object data) => JsonSerializer.Serialize(data);

    // 失败：返回 { "error": "..." } 结构
    public static string Error(string message) =>
        JsonSerializer.Serialize(new { error = message });
}