# WeaveMusicMCP

> 让 LLM 直接织出**可编辑**的音乐。无需音乐生成模型，无需 DAW，无需联网，直接输出分轨 MIDI 和 WAV 音频。

[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](https://opensource.org/licenses/MIT)
[![.NET](https://img.shields.io/badge/.NET-10.0-512BD4?logo=dotnet)](https://dotnet.microsoft.com/)
[![MCP](https://img.shields.io/badge/MCP-Compatible-4A90E2)](https://modelcontextprotocol.io/)
[![Platform](https://img.shields.io/badge/Platform-Windows%20%7C%20macOS%20%7C%20Linux-lightgrey)]()
[![npm version](https://img.shields.io/npm/v/weavemusic-mcp.svg)](https://www.npmjs.com/package/weavemusic-mcp)
[![npm downloads](https://img.shields.io/npm/dm/weavemusic-mcp.svg)](https://www.npmjs.com/package/weavemusic-mcp)

---

## 这是什么？

WeaveMusicMCP 是一个 **Model Context Protocol (MCP) 服务器**。当你把它接入 Claude Desktop、Cursor 等 AI 客户端后，你只需要用日常语言对 AI 描述你的音乐需求，AI 就能直接为你写出**可分轨、可改音符、可导入任何 DAW 继续编辑**的 MIDI 工程，并同时渲染成可以直接收听的 WAV。

**它和 Suno / Sora 的根本区别：**
你得到的不是一个“抽卡生成、无法修改”的黑盒音频，而是一份**结构化的乐谱（MIDI）**。如果你觉得某一段旋律不对，或者鼓点太吵，你可以直接告诉 AI“把第 3 小节的钢琴调高一点”，AI 会直接修改对应的音符，重新为你渲染。你可以把它当作一个**懂乐理、会打谱、秒出草稿的“数字助理”**。

---

## 核心特性

- 🎼 **纯文本驱动，输出真实乐谱**：不是生成音频波形，而是直接控制标准 MIDI。每一个音符、力度、轨道都清晰可见、可改。
- 🚫 **零外部依赖**：音色库、合成器、响度分析全部内置。不需要安装 FluidSynth、Python 或任何第三方软件。
- 💻 **全平台原生支持**：Windows / macOS / Linux 开箱即用。纯 C# 编写，自包含单文件，甚至不需要预先安装 .NET 运行时。
- 🔌 **任意 MCP 客户端**：Claude Desktop、Cursor、VS Code、Windsurf 等均可无缝接入。
- 🔒 **纯本地、绝对隐私**：不需要 API Key，不联网，不上传任何数据，所有运算都在你的电脑本地完成。
- 🔊 **专业级的响度标准**：自动将所有导出的音频归一化到 **-18 LUFS** 并做 -1 dBFS 软限幅。无论稀疏钢琴还是满编曲，听感音量始终一致且不爆音。

---

## 接入 AI 客户端

WeaveMusicMCP 已发布到 npm（包名 `weavemusic-mcp`），**覆盖 Windows / macOS / Linux 全平台**。只要安装 [Node.js 18+](https://nodejs.org/)，用 `npx` 即可直接启动，无需下载文件、无需编译。也可使用源码构建的可执行文件，详见下方「从源码构建」。

配置有两种方式，任选其一。

### 方式一：JSON 配置文件

**使用 npx（推荐）：**

```json
{
  "mcpServers": {
    "weavemusic": {
      "command": "npx",
      "args": ["-y", "weavemusic-mcp"]
    }
  }
}
```

**使用源码构建的可执行文件：**

```json
{
  "mcpServers": {
    "weavemusic": {
      "command": "/绝对路径/publish/WeaveMusicMCP",
      "args": []
    }
  }
}
```

### 方式二：图形界面表单

**使用 npx（推荐）：**

| 字段 | 填什么 |
| :--- | :--- |
| **Name** | `weavemusic` |
| **Type / Transport** | `stdio` |
| **Command** | `npx` |
| **Arguments** | `-y weavemusic-mcp` |
| **Environment Variables** | 留空 |

**使用源码构建的可执行文件：**

| 字段 | 填什么 |
| :--- | :--- |
| **Name** | `weavemusic` |
| **Type / Transport** | `stdio` |
| **Command** | `/绝对路径/publish/WeaveMusicMCP` |
| **Arguments** | 留空 |
| **Environment Variables** | 留空 |

---

## 使用示例

接入成功后，直接用日常语言和 AI 对话即可。

> **你**：帮我写一段 4 小节的钢琴旋律，感觉像“下雨天在房间里发呆”，保存到 `/Users/me/Music/rain.mid` 和 `/Users/me/Music/rain.wav`。

AI 会自动：
1. 查阅内置创作指南，判断情绪为“悲伤/温柔”，选用小调、BPM 70、钢琴音色。
2. 建立工程、添加轨道、写入符合该情绪的旋律音符。
3. 将工程导出为 `rain.mid`，并渲染为 `rain.wav` 交付给你。

> **你**：我觉得鼓点太吵了，把军鼓的声音调小一点，然后重新导出一版。

AI 会自动：
1. 找到鼓轨中的军鼓音符。
2. 将它们的力度（Velocity）从 100 降到 70。
3. 重新为你渲染 `rain.wav`。

---

## 完整工具库（共 22 个）

AI 能完成上述所有操作，是因为底层提供了以下 22 个专业工具。你不需要手动调用它们，但了解它们能让你更好地向 AI 下达指令。

### 🧠 知识层

| 工具名 | 功能说明 | 核心参数 |
| :--- | :--- | :--- |
| `get_composition_guide` | **核心创作指南（强制首选）**。包含乐理基础、MIDI 概念、常用音色和情绪配方。 | 无 |
| `get_reference_data` | 按需查询完整参考数据。 | `topic`（如 `gm_instruments`、`drum_map`、`scales` 等） |

### 📁 工程管理

| 工具名 | 功能说明 | 核心参数 |
| :--- | :--- | :--- |
| `create_project` | 新建工程。 | `bpm`（速度）、`timeSignature`（拍号）、`name`（工程名） |
| `list_projects` | 列出当前内存中的所有工程。 | 无 |
| `get_project_info` | 查看工程概况（轨道数、音符总数等）。 | `projectId` |
| `delete_project` | 删除整个工程。 | `projectId` |
| `rename_project` | 修改工程名称。 | `projectId`、`newName` |
| `set_project_bpm` | 修改全局速度（仅从开头生效）。 | `projectId`、`newBpm` |
| `set_project_time_signature` | 修改全局拍号（仅从开头生效）。 | `projectId`、`newTimeSignature` |

### 🎹 轨道管理

| 工具名 | 功能说明 | 核心参数 |
| :--- | :--- | :--- |
| `add_instrument_track` | 添加乐器轨道。 | `channel`（0-15，避开9）、`gmProgram`（音色编号）、`name` |
| `add_drum_track` | 添加鼓轨。自动固定占用 MIDI 通道 9。 | `name` |
| `list_tracks` | 列出工程内的所有轨道。 | `projectId` |
| `rename_track` | 给指定的轨道改名。 | `projectId`、`trackId`、`newTrackName` |
| `change_track_instrument` | 切换轨道音色。鼓轨不可用。 | `projectId`、`trackId`、`newGmProgram` |
| `delete_track` | 删除整条轨道及其所有音符。 | `projectId`、`trackId` |

### ✏️ 音符编辑

| 工具名 | 功能说明 | 核心参数 |
| :--- | :--- | :--- |
| `add_notes` | 批量添加音符（单次最多 200 个）。同 `startTick` 构成和弦。 | `projectId`、`trackId`、`notes[]` |
| `get_track_notes` | 按 tick 范围查询音符，返回带 `note_id` 的列表。 | `projectId`、`trackId`、`startTick`、`endTick` |
| `update_note` | 修改单个音符属性（传 `-1` 表示不改该项）。 | `projectId`、`trackId`、`noteId`、`newPitch` 等 |
| `delete_notes` | 删除一个或多个音符。 | `projectId`、`trackId`、`noteIds[]` |
| `repeat_section` | 段落复制。将一段音符复制 N 份。 | `projectId`、`sourceTrackId`、`startTick`、`endTick`、`copyCount` |

### 💾 输出

| 工具名 | 功能说明 | 核心参数与输出规格（必看） |
| :--- | :--- | :--- |
| `export_midi` | 将工程导出为 `.mid` 文件。 | **`outputPath`**（绝对路径，以 `.mid` 结尾）。<br>⚠️ 父目录必须已存在，不支持 `~` 缩写。工程为空时拒绝导出。 |
| `render_audio` | 将 `.mid` 渲染为 `.wav` 音频。 | **`outputPath`**（绝对路径，以 `.wav` 结尾）。<br>⚠️ 父目录必须已存在，不支持 `~` 缩写。<br>🎵 **音频硬编码参数**：<br>• 格式：WAV (PCM 44100Hz / 16-bit / 立体声)<br>• 响度：自动归一化至 **-18 LUFS**<br>• 峰值：软限幅保护 **≤ -1 dBFS** 绝对不爆音<br>• 支持传 `soundfont` 替换默认音色库。 |

---

## 常见问题 (FAQ)

**Q：我完全不懂乐理，能用吗？**
**能。** 你只需要告诉 AI 你的感受（比如“想要一首在宇宙里漂浮的电子乐”），AI 会自己去查阅内置的乐理指南，帮你算好 BPM、调式、配器和和弦走向。

**Q：我是专业音乐人/制作人，用这个有意义吗？**
**非常有意义。** LLM 的编曲可能达不到你的成品要求，但它是一个极佳的**起稿工具（Sketching）**。你可以让 AI 几秒钟生成包含多轨的完整 MIDI 骨架，然后直接拖进 Logic、Ableton 等 DAW 里，把它们替换成你昂贵的音源，再进行深度混音。这能帮你省去大量从零开始的繁琐工作。

**Q：能在 DAW 里继续编辑吗？**
**能。** 导出的 `.mid` 是标准格式，可以导入任何主流 DAW（Ableton Live, Logic Pro, FL Studio, Cubase, REAPER 等），所有轨道、音符、力度和速度信息都完整保留。

**Q：为什么只输出 WAV，没有 MP3？**
因为 MP3 / M4A 需要依赖原生编码器，会破坏本项目“零外部依赖、纯本地单文件”的核心理念。WAV 是无损格式，你拿到后随时可以用任何工具转码。如果你后期要进 DAW，WAV 也是更好的选择。

**Q：为什么音色库只有 GeneralUser GS？可以换吗？**
GeneralUser GS 约 30MB，是体积与音质的完美平衡点。如果你有更好的 `.sf2` 文件，可以在调用渲染时，通过 `soundfont` 参数传入你本地音色库的绝对路径。

---

## 从源码构建

如果你需要自己编译可执行文件（如用于内网分发或二次开发）：

需要 [.NET 10 SDK](https://dotnet.microsoft.com/download)。

```bash
git clone https://github.com/Xcodeeee/WeaveMusicMCP.git
cd WeaveMusicMCP

# 发布为单文件（以 macOS Apple Silicon 为例）
dotnet publish WeaveMusicMCP -c Release -r osx-arm64 \
  --self-contained true \
  -p:PublishSingleFile=true \
  -o ./publish
```

其他平台的 `-r` 参数：
* Windows: `win-x64`
* macOS (Intel): `osx-x64`
* Linux: `linux-x64`

---

## 许可证

本项目采用 [MIT License](LICENSE) 发布。

内置音色库 GeneralUser GS 由 Stephen Christian Collins 创作，遵循其[官方许可](https://schristiancollins.com/generaluser.php)，允许免费商用。该音色库的许可与本项目的 MIT 许可相互独立。

---

<p align="center">
  <b>WeaveMusicMCP</b> — 让 LLM 直接织出可编辑的音乐。
  <br/>
  <i>Weave editable music, not waveforms.</i>
</p>