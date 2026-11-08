using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.Protocol;

namespace WeaveMusicMCP;

public class Program
{
    public static async Task Main(string[] args)
    {
        // 防止第三方库意外向 stdout 写入非协议内容，污染 MCP 的 JSON-RPC 通道
        Console.SetOut(TextWriter.Null);

        var builder = Host.CreateApplicationBuilder(args);

        // 防止 SDK 内部的日志输出干扰 stdio 的协议通信
        builder.Logging.ClearProviders();

        builder.Services
            .AddMcpServer(options =>
            {
                options.ServerInfo = new Implementation
                {
                    Name = "WeaveMusicMCP",
                    Version = "1.0.0",
                    Description = "让 LLM 直接创作可编辑的分轨音乐，输出 MIDI 和 WAV。"
                };

                options.ServerInstructions =
                    "本服务器让大语言模型直接创作可编辑的分轨音乐：先生成结构化 MIDI，再渲染为 WAV。\n" +
                    "创作前必须先调用 GetCompositionGuide 获取核心指南，包含完整创作流程、参数说明、乐理基础、常用音色与鼓件、情绪配方和示例。\n" +
                    "需要更完整的参考数据（128 音色表、47 鼓件表、音阶、和弦、和弦进行、单情绪详细配方）时，调用 GetReferenceData(topic) 按需查询。\n" +
                    "具体创作节奏和工具用法以 GetCompositionGuide 的指引为准。";
            })
            .WithStdioServerTransport()
            .WithToolsFromAssembly();

        await builder.Build().RunAsync();
    }
}