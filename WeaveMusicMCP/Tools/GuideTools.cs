using System.ComponentModel;
using ModelContextProtocol.Server;

namespace WeaveMusicMCP.Tools;

// 知识层：核心指南（零基础友好，控制在 8000 字符内）+ 按需查询的完整参考数据
[McpServerToolType]
public static class GuideTools
{
    [McpServerTool, Description("【必读，必须最先调用】零基础音乐创作指南。包含音符/拍/小节/音高基础概念、标准创作流程、写旋律/和弦/鼓的方法、22个工具速查、音高/tick/力度速查、常用20音色、常用15鼓件、10种情绪配方、完整示例、常见错误。读完后即可开始创作。遇到特殊需求（完整128音色、完整鼓件、音阶、和弦、和弦进行、单情绪详细配方）时，再调用 get_reference_data 查询。")]
    public static string GetCompositionGuide()
    {
        return """
# WeaveMusic 零基础创作指南

## 第 1 章：4 个基本概念

**音符**：在某个时间点，用某个音高，响一段时间。工具里长这样：
```json
{ "pitch": 60, "startTick": 0, "duration": 480, "velocity": 100 }
```
`pitch:60`=中央C，`startTick:0`=从开头，`duration:480`=响1拍，`velocity:100`=力度较大。

**拍**：打拍子"哒"一下就是1拍。BPM=120 表示每分钟120拍（每0.5秒一拍）。绝大多数歌是4拍一小节（4/4拍）。

**小节**：每4拍=1小节。工具里时间用 tick 计量：**480 tick = 1 拍，1920 tick = 1 小节**。第N小节起点 = `(N-1) × 1920`。

**音高**：0-127，**60 = 中央C**，72 = 高八度C。常用：60(C) 62(D) 64(E) 65(F) 67(G) 69(A) 71(B)。

## 第 2 章：创作流程

```
1. get_composition_guide()        ← 你在读这个
2. create_project()                → project_id
3. add_instrument_track / add_drum_track → track_id
4. add_notes()                     ← 填音符（一次1-4小节）
5. get_track_notes()               ← 检查
6. update_note / delete_notes      ← 修正
7. export_midi(projectId, outputPath) → midi_path
8. render_audio(midiPath, outputPath) → audio_path
```

**轨道** = 乐队里的一个乐手。钢琴轨用 `add_instrument_track(channel:0, gmProgram:0)`，鼓轨用 `add_drum_track()`。

**通道**：0-15。**9号位永远留给鼓**，其他乐器不能用9。推荐：钢琴0、和弦1、贝斯2、鼓9（自动）。

## 第 3 章：写旋律

旋律 = 一串单音符按顺序播放。每个音的 `startTick` = 前面所有音 `duration` 之和。

**音阶**（随便挑都不会难听）：
- 大调（开心）：60 62 64 65 67 69 71 72 74 76 77 79 81 83
- 小调（悲伤）：60 62 63 65 67 68 70 72 74 75 77 79 80
- **五声音阶（最安全）**：60 62 64 67 69 72 74 76 79 81

**力度**：主旋律90-110，伴奏60-80，轻柔40-60，激烈110-127。**不要所有音都100**，让力度有起伏。

## 第 4 章：写和弦

和弦 = 3个或更多音符同时响。**把几个音的 `startTick` 填成同一个值**就是和弦：
```json
[
  {"pitch":60,"startTick":0,"duration":1920,"velocity":90},
  {"pitch":64,"startTick":0,"duration":1920,"velocity":90},
  {"pitch":67,"startTick":0,"duration":1920,"velocity":90}
]
```

**3 个万能和弦进行**（每个和弦写满1小节，duration:1920）：
- **C-G-Am-F**（最流行）：60 64 67 | 55 59 62 | 57 60 64 | 53 57 60
- **C-Am-F-G**（怀旧）：60 64 67 | 57 60 64 | 53 57 60 | 55 59 62
- **Am-F-C-G**（悲伤/史诗）：57 60 64 | 53 57 60 | 60 64 67 | 55 59 62

更多和弦（七和弦、挂留、九和弦）：`get_reference_data("chords")`。

## 第 5 章：写鼓

**鼓的 pitch 不是音高，是鼓件编号！** 钢琴轨 pitch:60=中央C，鼓轨 pitch:36=底鼓。这是新手最容易犯的错。

**5 个最重要鼓件**：36=底鼓（咚）、38=军鼓（哒）、42=闭镲（呲）、46=开镲（嚓）、49=吊镲（哐）。

**万能鼓型**（4/4拍，1小节，能撑90%流行/摇滚）：
```json
[
  {"pitch":36,"startTick":0,"duration":120,"velocity":110},
  {"pitch":42,"startTick":0,"duration":120,"velocity":80},
  {"pitch":38,"startTick":480,"duration":120,"velocity":100},
  {"pitch":42,"startTick":480,"duration":120,"velocity":80},
  {"pitch":36,"startTick":960,"duration":120,"velocity":110},
  {"pitch":42,"startTick":960,"duration":120,"velocity":80},
  {"pitch":38,"startTick":1440,"duration":120,"velocity":100},
  {"pitch":42,"startTick":1440,"duration":120,"velocity":80}
]
```

鼓的 `duration` 用 120-240，不要像钢琴那样用 1920。

## 第 6 章：22 个工具速查

**工程（7个）**：`create_project`(bpm,timeSignature,name)、`list_projects`、`get_project_info`、`delete_project`、`rename_project`、`set_project_bpm`、`set_project_time_signature`

**轨道（6个）**：`add_instrument_track`(channel,gmProgram,name)、`add_drum_track`(name)、`list_tracks`、`rename_track`、`change_track_instrument`、`delete_track`

**音符（5个）**：`add_notes`(notes数组，单次最多200个)、`get_track_notes`(startTick,endTick)、`update_note`(四个new*传-1表示不改)、`delete_notes`、`repeat_section`(sourceTrackId,startTick,endTick,copyCount,targetTrackId可选,targetStartTick可选)

**输出（2个）**：`export_midi`(projectId,outputPath)、`render_audio`(midiPath,outputPath,soundfont可选)

**关键约定**：
- `add_notes` 的 `notes` **必须是数组**，单个音也要 `[{}]`
- `update_note` 的四个 `new*` 参数传 **-1 表示不修改**
- `export_midi` 和 `render_audio` 的 `outputPath` 必须是绝对路径，父目录必须已存在（不自动创建），不要用 `~`。MIDI 以 `.mid` 结尾，WAV 以 `.wav` 结尾
- `repeat_section` 把一段音符复制 N 份，`copyCount` 是额外复制份数（副歌共3次→copyCount:2）

## 第 7 章：速查表

**音高**：C3=48, G3=55, A3=57, B3=59, **C4=60**, D4=62, E4=64, F4=65, G4=67, A4=69, B4=71, **C5=72**

**时值**：全音符1920，二分960，**四分480**，八分240，十六分120，三连音160

**位置**：第1小节=0，第2小节=1920，第3小节=3840，第N小节=(N-1)×1920。公式：第N小节第M拍=(N-1)×1920+(M-1)×480

**力度**：很轻30，轻50，正常80，有力100，很重120

**音域**：主旋律60-83，和弦48-72，贝斯36-48，鼓件36-57

**常用20音色**（gmProgram）：0钢琴、4电钢琴、8钢片琴、10八音盒、11颤音琴、19教堂风琴、21手风琴、24尼龙吉他、25钢弦吉他、30失真吉他、32原声贝斯、33手指贝斯、40小提琴、42大提琴、44颤音弦乐、46竖琴、47定音鼓、48弦乐群、52人声"啊"、56小号、61铜管群、73长笛、80方波Lead、89温暖Pad

## 第 8 章：10 种情绪配方

**详细版（乐器分层、力度曲线、节奏细节）用 `get_reference_data("mood_xxx")` 查询。**

| 情绪 | BPM | 音阶 | 和弦 | 主旋律音色 | 鼓 | 力度 |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| 欢快 | 120-140 | 大调/五声 | I-V-vi-IV | 0/11/25/73 | 万能鼓型 | 90-110 |
| 悲伤 | 60-80 | 小调/五声 | i-VI-III-VII | 0独奏/40/42 | 无或极弱军鼓 | 50-75 |
| 恐怖 | 50-70 | 和声小调/全音阶 | 减和弦/小二度 | 0低音/44/52/89 | 低频底鼓或无 | 极端30↔120 |
| 史诗 | 130-150 | 小调 | i-VI-III-VII | 48/61/56/52/47 | 底鼓每拍+吊镲 | 50→120渐强 |
| 温柔 | 70-90 | 大调 | I-vi-IV-V | 0/24/25/48弱奏 | 无或轻击 | 70-90 |
| 紧张 | 140-170 | 小调 | i-VII/i-iv | 40断奏/30/33 | 双踩底鼓+十六分 | 100-120 |
| 神秘 | 80-100 | 多利亚/利底亚 | sus2/sus4/加九 | 46/8/10/11/89 | 无或铃鼓 | 50-75 |
| 愤怒 | 140-180 | 小调 | i-VII-VI/强力和弦 | 30/33 | 底鼓+军鼓重击 | 110-127 |
| 希望 | 100-130 | 大调 | IV-V-I | 56/61/48/47 | 全奏+吊镲 | 70→120 |

通用建议：主旋律100、伴奏70、鼓底鼓110、军鼓100。悲伤/氛围类要留白，不要每拍塞音。

## 第 9 章：完整示例

```
1. create_project(bpm:120, timeSignature:"4/4", name:"MyFirstSong") → p_xxx
2. add_instrument_track(projectId:"p_xxx", channel:0, gmProgram:0, name:"Piano") → t_1
3. add_notes(projectId:"p_xxx", trackId:"t_1", notes:[
     {"pitch":60,"startTick":0,"duration":480,"velocity":100},
     {"pitch":62,"startTick":480,"duration":480,"velocity":100},
     {"pitch":64,"startTick":960,"duration":480,"velocity":100},
     {"pitch":60,"startTick":1440,"duration":480,"velocity":100}
   ])
4. export_midi(projectId:"p_xxx", outputPath:"/Users/me/Music/MyFirstSong.mid") → midi_path
5. render_audio(midiPath:midi_path, outputPath:"/Users/me/Music/MyFirstSong.wav") → audio_path
```

**加鼓**：再调 `add_drum_track(projectId:"p_xxx", name:"Drums")` → t_2，然后 `add_notes(trackId:"t_2", notes:[万能鼓型的8个音符])`。

**副歌重复**：先写一次副歌（比如 8 小节），然后调 `repeat_section(startTick:3840, endTick:19200, copyCount:2)` 自动复制两次，不需要重写几百个音符。

**多轨编曲模板**：主旋律(channel 0,gmProgram 0,音域60-83,力度100) + 和弦(channel 1,gmProgram 48,音域48-72,力度75) + 贝斯(channel 2,gmProgram 33,音域36-48,力度105) + 鼓(channel 9,万能鼓型)。每条8-16小节=一首完整的歌。

## 第 10 章：常见错误

| 现象 | 原因 | 修正 |
| :--- | :--- | :--- |
| `notes 不能为空` | 传了 `{}` 而非 `[{}]` | 用 `[ ]` 包住，单个音也要 |
| 音符没声音 | duration 为0或负 | duration 必须大于 0 |
| 和弦只响一个音 | 组成音 startTick 不一致 | 所有音 startTick 相同 |
| 鼓轨乱响/没声音 | pitch 用了音高(如60) | 鼓的 pitch 只用鼓件编号 |
| 鼓听起来像旋律 | 用了 add_instrument_track | 鼓必须用 add_drum_track |
| 改一个音其他也变 | note_id 过期了 | 改前重新 get_track_notes |
| 跨小节查到前面的音 | 音符延音到下一小节 | starts_in_range:false 不重复添加 |
| WAV 无声 | soundfont 路径错误 | render_audio 不传 soundfont 走内置 |
| 导出 MIDI 报错“没有音符” | 工程为空 | 先 add_notes 写入音符 |
| 导出报错“outputPath 必须是绝对路径” | 用了相对路径或 `~` | 用完整绝对路径，如 `/Users/me/Music/song.mid` |
| 导出报错“输出目录不存在” | 父目录没创建 | 先手动创建目录，工具不会自动创建 |
| 所有音听起来一样 | 忘了切轨道音色 | 每条轨道传不同 gmProgram |
| 听感机械 | 力度全100 | 主旋律100、伴奏70、鼓点分开 |

## 第 11 章：创作规则

1. 先定情绪（第8章），照配方填 BPM、音色、和弦
2. 先写4小节核心旋律，验证后加和弦、贝斯、鼓
3. 一次 add_notes 只写1-4小节（4-16个音符），写完 get_track_notes 检查
4. 和弦从三和弦（0-4-7）开始
5. 鼓从万能鼓型开始
6. 力度要有变化，不要全填100
7. 悲伤/氛围类留长音和休止，不要每拍塞音
8. 音域：主旋律60-83，和弦48-72，贝斯36-48，鼓件36-57
9. 一首完整的歌4轨各16-32个音符，能撑8-16小节
10. 副歌、主歌重复时优先用 repeat_section，不要重复写音符
11. 不确定工程状态时先 get_project_info

## 第 12 章：参考数据

核心指南覆盖90%场景。需要完整数据时调用 `get_reference_data(topic)`：

| topic | 内容 |
| :--- | :--- |
| `gm_instruments` | 完整128音色表 |
| `drum_map` | 完整47鼓件表 |
| `scales` | 12种音阶完整音程 |
| `chords` | 18种和弦完整偏移 |
| `progressions` | 11种和弦进行 |
| `mood_happy/sad/horror/epic/gentle/tense/mysterious/angry/hopeful` | 单情绪详细配方 |
""";
    }

    [McpServerTool, Description("按主题查询完整参考数据。topic 可选值：gm_instruments（完整128音色）、drum_map（完整47鼓件）、scales（12种音阶）、chords（18种和弦）、progressions（11种和弦进行）、mood_happy / mood_sad / mood_horror / mood_epic / mood_gentle / mood_tense / mood_mysterious / mood_angry / mood_hopeful（单情绪详细配方）。当核心指南的精简表不够用时调用。")]
    public static string GetReferenceData(
        [Description("主题名，见工具描述中的可选值列表")] string topic)
    {
        return topic switch
        {
            "gm_instruments" => GmInstruments,
            "drum_map" => DrumMap,
            "scales" => Scales,
            "chords" => Chords,
            "progressions" => Progressions,
            "mood_happy" => MoodHappy,
            "mood_sad" => MoodSad,
            "mood_horror" => MoodHorror,
            "mood_epic" => MoodEpic,
            "mood_gentle" => MoodGentle,
            "mood_tense" => MoodTense,
            "mood_mysterious" => MoodMysterious,
            "mood_angry" => MoodAngry,
            "mood_hopeful" => MoodHopeful,
            _ => "无效的 topic: \"" + topic + "\"。可用值：gm_instruments, drum_map, scales, chords, progressions, mood_happy, mood_sad, mood_horror, mood_epic, mood_gentle, mood_tense, mood_mysterious, mood_angry, mood_hopeful"
        };
    }

    // ==================== 参考数据 ====================

    private const string GmInstruments = """
# 完整 GM 音色表（gmProgram 0-127）

| 编号 | 英文名 | 中文名 |
| :--- | :--- | :--- |
| 0 | Acoustic Grand Piano | 大钢琴 |
| 1 | Bright Acoustic Piano | 亮钢琴 |
| 2 | Electric Grand Piano | 电大钢琴 |
| 3 | Honky-tonk Piano | 酒吧钢琴 |
| 4 | Electric Piano 1 | 电钢琴 1 |
| 5 | Electric Piano 2 | 电钢琴 2 |
| 6 | Harpsichord | 拨弦古钢琴 |
| 7 | Clavinet | 击弦古钢琴 |
| 8 | Celesta | 钢片琴 |
| 9 | Glockenspiel | 钟琴 |
| 10 | Music Box | 八音盒 |
| 11 | Vibraphone | 颤音琴 |
| 12 | Marimba | 马林巴 |
| 13 | Xylophone | 木琴 |
| 14 | Tubular Bells | 管钟 |
| 15 | Dulcimer | 扬琴 |
| 16 | Drawbar Organ | 拉杆风琴 |
| 17 | Percussive Organ | 打击风琴 |
| 18 | Rock Organ | 摇滚风琴 |
| 19 | Church Organ | 教堂风琴 |
| 20 | Reed Organ | 簧风琴 |
| 21 | Accordion | 手风琴 |
| 22 | Harmonica | 口琴 |
| 23 | Tango Accordion | 探戈手风琴 |
| 24 | Acoustic Guitar (nylon) | 尼龙吉他 |
| 25 | Acoustic Guitar (steel) | 钢弦吉他 |
| 26 | Electric Guitar (jazz) | 爵士电吉他 |
| 27 | Electric Guitar (clean) | 清音电吉他 |
| 28 | Electric Guitar (muted) | 闷音电吉他 |
| 29 | Overdriven Guitar | 过载吉他 |
| 30 | Distortion Guitar | 失真吉他 |
| 31 | Guitar Harmonics | 吉他泛音 |
| 32 | Acoustic Bass | 原声贝斯 |
| 33 | Electric Bass (finger) | 手指贝斯 |
| 34 | Electric Bass (pick) | 拨片贝斯 |
| 35 | Fretless Bass | 无品贝斯 |
| 36 | Slap Bass 1 | 击弦贝斯 1 |
| 37 | Slap Bass 2 | 击弦贝斯 2 |
| 38 | Synth Bass 1 | 合成贝斯 1 |
| 39 | Synth Bass 2 | 合成贝斯 2 |
| 40 | Violin | 小提琴 |
| 41 | Viola | 中提琴 |
| 42 | Cello | 大提琴 |
| 43 | Contrabass | 低音提琴 |
| 44 | Tremolo Strings | 颤音弦乐 |
| 45 | Pizzicato Strings | 拨奏弦乐 |
| 46 | Orchestral Harp | 竖琴 |
| 47 | Timpani | 定音鼓 |
| 48 | String Ensemble 1 | 弦乐群 1 |
| 49 | String Ensemble 2 | 弦乐群 2 |
| 50 | Synth Strings 1 | 合成弦乐 1 |
| 51 | Synth Strings 2 | 合成弦乐 2 |
| 52 | Choir Aahs | 人声"啊" |
| 53 | Voice Oohs | 人声"呜" |
| 54 | Synth Voice | 合成人声 |
| 55 | Orchestra Hit | 管弦乐重击 |
| 56 | Trumpet | 小号 |
| 57 | Trombone | 长号 |
| 58 | Tuba | 大号 |
| 59 | Muted Trumpet | 弱音小号 |
| 60 | French Horn | 圆号 |
| 61 | Brass Section | 铜管群 |
| 62 | Synth Brass 1 | 合成铜管 1 |
| 63 | Synth Brass 2 | 合成铜管 2 |
| 64 | Soprano Sax | 高音萨克斯 |
| 65 | Alto Sax | 中音萨克斯 |
| 66 | Tenor Sax | 次中音萨克斯 |
| 67 | Baritone Sax | 上低音萨克斯 |
| 68 | Oboe | 双簧管 |
| 69 | English Horn | 英国管 |
| 70 | Bassoon | 大管 |
| 71 | Clarinet | 单簧管 |
| 72 | Piccolo | 短笛 |
| 73 | Flute | 长笛 |
| 74 | Recorder | 竖笛 |
| 75 | Pan Flute | 排箫 |
| 76 | Blown Bottle | 吹瓶 |
| 77 | Shakuhachi | 尺八 |
| 78 | Whistle | 口哨 |
| 79 | Ocarina | 陶笛 |
| 80 | Lead 1 (square) | 方波主音 |
| 81 | Lead 2 (sawtooth) | 锯齿波主音 |
| 82 | Lead 3 (calliope) | 汽笛主音 |
| 83 | Lead 4 (chiff) | 气声主音 |
| 84 | Lead 5 (charang) | 查朗主音 |
| 85 | Lead 6 (voice) | 人声主音 |
| 86 | Lead 7 (fifths) | 五度主音 |
| 87 | Lead 8 (bass+lead) | 贝斯+主音 |
| 88 | Pad 1 (new age) | 新纪元 Pad |
| 89 | Pad 2 (warm) | 温暖 Pad |
| 90 | Pad 3 (polysynth) | 复音合成 Pad |
| 91 | Pad 4 (choir) | 合唱 Pad |
| 92 | Pad 5 (bowed) | 弓弦 Pad |
| 93 | Pad 6 (metallic) | 金属 Pad |
| 94 | Pad 7 (halo) | 光环 Pad |
| 95 | Pad 8 (sweep) | 扫频 Pad |
| 96 | FX 1 (rain) | 雨声 |
| 97 | FX 2 (soundtrack) | 配乐 |
| 98 | FX 3 (crystal) | 水晶 |
| 99 | FX 4 (atmosphere) | 气氛 |
| 100 | FX 5 (brightness) | 明亮 |
| 101 | FX 6 (goblins) | 妖怪 |
| 102 | FX 7 (echoes) | 回声 |
| 103 | FX 8 (sci-fi) | 科幻 |
| 104 | Sitar | 西塔琴 |
| 105 | Banjo | 班卓琴 |
| 106 | Shamisen | 三味线 |
| 107 | Koto | 日本筝 |
| 108 | Kalimba | 卡林巴 |
| 109 | Bagpipe | 风笛 |
| 110 | Fiddle | 民间提琴 |
| 111 | Shanai | 唢呐 |
| 112 | Tinkle Bell | 叮当铃 |
| 113 | Agogo | 阿哥哥铃 |
| 114 | Steel Drums | 钢鼓 |
| 115 | Woodblock | 木鱼 |
| 116 | Taiko Drum | 太鼓 |
| 117 | Melodic Tom | 旋律嗵鼓 |
| 118 | Synth Drum | 合成鼓 |
| 119 | Reverse Cymbal | 反向镲 |
| 120 | Guitar Fret Noise | 吉他换品声 |
| 121 | Breath Noise | 呼吸声 |
| 122 | Seashore | 海浪 |
| 123 | Bird Tweet | 鸟鸣 |
| 124 | Telephone Ring | 电话铃 |
| 125 | Helicopter | 直升机 |
| 126 | Applause | 掌声 |
| 127 | Gunshot | 枪声 |
""";

    private const string DrumMap = """
# 完整鼓件表（鼓轨 pitch，通道 9）

| pitch | 英文名 | 中文名 |
| :--- | :--- | :--- |
| 35 | Acoustic Bass Drum | 原声底鼓 |
| 36 | Bass Drum 1 | 标准底鼓 |
| 37 | Side Stick | 鼓边 |
| 38 | Acoustic Snare | 标准军鼓 |
| 39 | Hand Clap | 拍手 |
| 40 | Electric Snare | 电军鼓 |
| 41 | Low Floor Tom | 低地嗵 |
| 42 | Closed Hi-Hat | 闭镲 |
| 43 | High Floor Tom | 高地嗵 |
| 44 | Pedal Hi-Hat | 踩镲 |
| 45 | Low Tom | 低嗵 |
| 46 | Open Hi-Hat | 开镲 |
| 47 | Low-Mid Tom | 中低嗵 |
| 48 | Hi-Mid Tom | 中高嗵 |
| 49 | Crash Cymbal 1 | 吊镲 1 |
| 50 | High Tom | 高嗵 |
| 51 | Ride Cymbal 1 | 叮叮镲 1 |
| 52 | Chinese Cymbal | 中国镲 |
| 53 | Ride Bell | 叮叮镲帽 |
| 54 | Tambourine | 铃鼓 |
| 55 | Splash Cymbal | 水镲 |
| 56 | Cowbell | 牛铃 |
| 57 | Crash Cymbal 2 | 吊镲 2 |
| 58 | Vibraslap | 颤音器 |
| 59 | Ride Cymbal 2 | 叮叮镲 2 |
| 60 | Hi Bongo | 高音邦戈 |
| 61 | Low Bongo | 低音邦戈 |
| 62 | Mute Hi Conga | 闷高音康加 |
| 63 | Open Hi Conga | 开高音康加 |
| 64 | Low Conga | 低音康加 |
| 65 | High Timbale | 高音蒂姆巴尔 |
| 66 | Low Timbale | 低音蒂姆巴尔 |
| 67 | High Agogo | 高音阿哥哥 |
| 68 | Low Agogo | 低音阿哥哥 |
| 69 | Cabasa | 沙锤 |
| 70 | Maracas | 沙铃 |
| 71 | Short Whistle | 短哨 |
| 72 | Long Whistle | 长哨 |
| 73 | Short Guiro | 短刮瓜 |
| 74 | Long Guiro | 长刮瓜 |
| 75 | Claves | 响棒 |
| 76 | Hi Wood Block | 高音木鱼 |
| 77 | Low Wood Block | 低音木鱼 |
| 78 | Mute Cuica | 闷库伊卡 |
| 79 | Open Cuica | 开库伊卡 |
| 80 | Mute Triangle | 闷三角铁 |
| 81 | Open Triangle | 开三角铁 |

标准 4/4 鼓型（一小节）：

```json
[
  {"pitch":36,"startTick":0,"duration":120,"velocity":110},
  {"pitch":42,"startTick":0,"duration":120,"velocity":80},
  {"pitch":38,"startTick":480,"duration":120,"velocity":100},
  {"pitch":42,"startTick":480,"duration":120,"velocity":80},
  {"pitch":36,"startTick":960,"duration":120,"velocity":110},
  {"pitch":42,"startTick":960,"duration":120,"velocity":80},
  {"pitch":38,"startTick":1440,"duration":120,"velocity":100},
  {"pitch":42,"startTick":1440,"duration":120,"velocity":80}
]
```

变体：
- 摇滚：底鼓在 0、480、960、1440 加切分
- 爵士：叮叮镲 51 打每拍，军鼓轻击 2/4 拍
- 电子：42 换成十六分音符（每 120 tick 一个）
""";

    private const string Scales = """
# 音阶完整表（以 C 为根音）

| 音阶 | 音程（半音） | C 根音的音符（pitch） |
| :--- | :--- | :--- |
| 大调 | 2-2-1-2-2-2-1 | 60 62 64 65 67 69 71 |
| 自然小调 | 2-1-2-2-1-2-2 | 60 62 63 65 67 68 70 |
| 和声小调 | 2-1-2-2-1-3-1 | 60 62 63 65 67 68 71 |
| 旋律小调（上行） | 2-1-2-2-2-2-1 | 60 62 63 65 67 69 71 |
| 大调五声 | 2-2-3-2-3 | 60 62 64 67 69 |
| 小调五声 | 3-2-2-3-2 | 60 63 65 67 70 |
| 蓝调 | 3-2-1-1-3-2 | 60 63 65 66 67 70 |
| 全音阶 | 2-2-2-2-2-2 | 60 62 64 66 68 70 |
| 多利亚 | 2-1-2-2-2-1-2 | 62 64 65 67 69 71 72 |
| 弗里几亚 | 1-2-2-2-1-2-2 | 64 65 67 69 71 72 74 |
| 利底亚 | 2-2-2-1-2-2-1 | 65 67 69 71 72 74 76 |
| 混合利底亚 | 2-2-1-2-2-1-2 | 67 69 71 72 74 76 77 |

换根音：把上表每个数字加上 (新根音 pitch - 60)。

例：A 小调五声（A=69）= 60 63 65 67 70 各加 9 = 69 72 74 76 79。

使用建议：
- 不确定时用五声音阶（大调五声、小调五声），任意排列都不难听。
- 大调/小调是最常用的。
- 蓝调用于蓝调、爵士、摇滚。
- 多利亚/利底亚/混合利底亚用于爵士、融合。
""";

    private const string Chords = """
# 和弦完整表（根音半音偏移）

| 和弦 | 英文 | 偏移 | C 根音示例 |
| :--- | :--- | :--- | :--- |
| 大三 | M / maj | 0-4-7 | 60 64 67 |
| 小三 | m / min | 0-3-7 | 60 63 67 |
| 减三 | dim | 0-3-6 | 60 63 66 |
| 增三 | aug | 0-4-8 | 60 64 68 |
| 挂二 | sus2 | 0-2-7 | 60 62 67 |
| 挂四 | sus4 | 0-5-7 | 60 65 67 |
| 大六 | 6 | 0-4-7-9 | 60 64 67 69 |
| 小六 | m6 | 0-3-7-9 | 60 63 67 69 |
| 大七 | maj7 | 0-4-7-11 | 60 64 67 71 |
| 小七 | m7 | 0-3-7-10 | 60 63 67 70 |
| 属七 | 7 | 0-4-7-10 | 60 64 67 70 |
| 减七 | dim7 | 0-3-6-9 | 60 63 66 69 |
| 半减七 | m7b5 | 0-3-6-10 | 60 63 66 70 |
| 增大七 | maj7#5 | 0-4-8-11 | 60 64 68 71 |
| 加九 | add9 | 0-4-7-14 | 60 64 67 74 |
| 小加九 | madd9 | 0-3-7-14 | 60 63 67 74 |
| 九和弦 | 9 | 0-4-7-10-14 | 60 64 67 70 74 |
| 小九 | m9 | 0-3-7-10-14 | 60 63 67 70 74 |

写和弦：所有组成音放进同一个 `add_notes` 数组，`startTick` 相同。

换根音：每个偏移加上 (新根音 - 60)。
例：G 大三（G=67）= 60 64 67 各加 7 = 67 71 74。
""";

    private const string Progressions = """
# 常用和弦进行

## C 大调（大调曲）

| 进行 | 和弦序列 | 风格 |
| :--- | :--- | :--- |
| I-V-vi-IV | C G Am F | 流行万能 |
| I-vi-IV-V | C Am F G | 50年代怀旧 |
| I-IV-V | C F G | 摇滚基础 |
| ii-V-I | Dm G C | 爵士标准 |
| vi-IV-I-V | Am F C G | 抒情流行 |
| I-V-vi-iii-IV-I-IV-V | C G Am Em F C F G | 卡农进行 |
| I-iii-IV-V | C Em F G | 温暖 |
| I-V-IV-V | C G F G | 简单有力 |

## A 小调（小调曲）

| 进行 | 和弦序列 | 风格 |
| :--- | :--- | :--- |
| i-VI-III-VII | Am F C G | 史诗/悲伤 |
| i-VII-VI-VII | Am G F G | 悲壮 |
| i-iv-VII-III | Am Dm G C | 抒情 |
| i-VI-VII | Am F G | 简单哀伤 |

## 12 小节蓝调（C）

C C C C F F C C G F C G

## 使用建议

- 每个和弦一小节（duration=1920），4 小节就是一个完整段落。
- I-V-vi-IV 最万能，不知道用什么就用它。
- 小调曲用 i-VI-III-VII 最稳。
""";

    private const string MoodHappy = """
# 欢快 / 快乐 / 活泼（mood_happy）

- BPM：120~140
- 调式：大调（C、G、D、F 大调）
- 音阶：大调或大调五声
- 和弦进行：I-V-vi-IV、I-IV-V
- 旋律特征：八分音符驱动，跳跃感，切分节奏，音域 60~83
- 力度：90~110，饱满有力
- 主旋律音色：0 钢琴高音区、11 颤音琴、73 长笛、25 钢弦吉他、114 钢鼓
- 和声/伴奏：25 钢弦吉他扫弦、0 钢琴柱式和弦，力度 70~85
- 贝斯：33 手指贝斯，每拍根音
- 鼓：底鼓 36 在 1、3 拍（tick 0、960），军鼓 38 在 2、4 拍（480、1440），闭镲 42 每拍（0、480、960、1440）
- 织体：密集，多层叠加，不要留太多空白
""";

    private const string MoodSad = """
# 悲伤 / 抒情 / 孤独（mood_sad）

- BPM：60~80
- 调式：小调（A、D、E 小调）
- 音阶：自然小调、小调五声
- 和弦进行：i-VI-III-VII、i-iv-VII-III
- 旋律特征：长音（480~960），稀疏，留白多，音域 60~79
- 力度：50~75，柔和
- 主旋律音色：0 钢琴独奏、40 小提琴独奏、42 大提琴
- 和声/伴奏：48 弦乐群弱奏（力度 60~70）、0 钢琴分解和弦
- 贝斯：42 大提琴或 32 原声贝斯，长音
- 鼓：无鼓，或极弱的军鼓 38 轻击 2、4 拍（velocity 40~60）
- 织体：稀薄，留白是灵魂
""";

    private const string MoodHorror = """
# 恐怖 / 悬疑 / 诡异（mood_horror）

- BPM：50~70（极慢压抑）或不规则变速
- 调式：小调 + 减和弦 + 三全音（减五度）
- 音阶：和声小调、全音阶、无调性片段
- 和声：小二度冲突、减五度、减七和弦
- 旋律特征：不规则停顿，突然断裂，音域可跨越极大
- 力度：极端动态——pp（30）突强到 ff（120），sforzando
- 主旋律音色：44 颤音弦乐、0 钢琴低音区、40 小提琴滑音
- 和声/垫底：89 温暖 Pad 变调、52 人声"啊"低频
- 低频：0 钢琴最低音区或合成器低频轰鸣
- 鼓：低频底鼓 36 弱奏（velocity 40~60），或不规则敲击
- 织体：大段留白 + 突然爆发，不协和是核心
""";

    private const string MoodEpic = """
# 史诗 / 燃 / 激昂（mood_epic）

- BPM：130~150
- 调式：小调（D 小调、C 小调常用），结尾可转大调表示胜利
- 音阶：自然小调、和声小调
- 和弦进行：i-VI-III-VII、i-VII-VI-VII
- 旋律特征：密集 Ostinato（固定音型），音域 60~84
- 力度：从 p（50）渐强到 ff（120）
- 主旋律音色：56 小号、48 弦乐群高音区
- 和声/伴奏：48 弦乐群、61 铜管群、52 人声"啊"垫底
- 贝斯：42 大提琴或 32 原声贝斯低音
- 打击：47 定音鼓每 2 拍重击、57 吊镲段首
- 鼓：底鼓 36 每拍重击（velocity 115），军鼓 38 在 2、4 拍，吊镲 49 每段开头
- 织体：从单一乐器开始，逐层加入，能量递增
""";

    private const string MoodGentle = """
# 温柔 / 浪漫 / 治愈（mood_gentle）

- BPM：70~90
- 调式：大调（F、C、G 大调）
- 音阶：大调、大调五声
- 和弦进行：I-vi-IV-V、I-IV-vi-V
- 旋律特征：分解和弦，八分音符均匀，音域 60~80
- 力度：70~90，柔和
- 主旋律音色：0 钢琴、24 尼龙吉他、73 长笛
- 和声/伴奏：25 钢弦吉他分解、48 弦乐群弱奏垫底（力度 60）
- 贝斯：32 原声贝斯，长音
- 鼓：无鼓，或极轻的闭镲 42 每拍（velocity 50~60）
- 织体：中等稀疏，留下呼吸空间
""";

    private const string MoodTense = """
# 紧张 / 追逐 / 动作（mood_tense）

- BPM：140~170
- 调式：小调
- 音阶：小调、和声小调、减和弦穿插
- 和弦进行：i-VII、i-iv、减和弦
- 旋律特征：十六分音符（120 tick），重复音型，音域 60~84
- 力度：100~120
- 主旋律音色：40 弦乐断奏、30 失真吉他
- 和声/伴奏：50/51 合成弦乐、48 弦乐群
- 贝斯：33 手指贝斯，十六分音符驱动
- 鼓：鼓组全开，双踩底鼓（36 每 240 tick），军鼓 38 密集，闭镲 42 十六分（每 120 tick）
- 织体：密集，不留白，持续张力
""";

    private const string MoodMysterious = """
# 神秘 / 奇幻 / 梦境（mood_mysterious）

- BPM：80~100
- 调式：多利亚、利底亚、五声音阶
- 音阶：多利亚、利底亚、大调五声
- 和声：sus2、sus4、加九和弦、挂留
- 旋律特征：自由节奏，长音配短装饰音，音域 60~84
- 力度：50~75
- 主旋律音色：46 竖琴、8 钢片琴、10 八音盒、11 颤音琴
- 和声/垫底：89 温暖 Pad、91 合唱 Pad
- 贝斯：32 原声贝斯长音
- 鼓：无鼓，或仅少量特殊打击（54 铃鼓、56 牛铃）
- 织体：稀疏，长音铺底，点缀装饰
""";

    private const string MoodAngry = """
# 愤怒 / 爆发 / 力量（mood_angry）

- BPM：140~180
- 调式：小调
- 音阶：小调、蓝调、减和弦
- 和弦进行：i-VII-VI、强力和弦（根音 + 五度，0-7）
- 旋律特征：十六分音符重击，不协和，音域 60~84
- 力度：110~127
- 主旋律音色：30 失真吉他、81 锯齿波主音
- 和声/伴奏：30 失真吉他强力和弦（只弹根音+五度）
- 贝斯：33 手指贝斯低音区、38 合成贝斯
- 鼓：底鼓 36 每拍重击（velocity 120），军鼓 38 2、4 拍重击（velocity 115），吊镲 57 每段开头
- 织体：密不透风，全频段填满
""";

    private const string MoodHopeful = """
# 希望 / 胜利 / 升华（mood_hopeful）

- BPM：100~130
- 调式：大调（结尾可转调升高半音更燃）
- 音阶：大调
- 和弦进行：IV-V-I、I-V-vi-IV 渐强
- 旋律特征：四分音符稳步推进，音域 60~84
- 力度：从 mf（85）渐强到 ff（120）
- 主旋律音色：56 小号、48 弦乐群高音区、61 铜管群
- 和声/伴奏：48 弦乐群、52 人声"啊"垫底
- 贝斯：32 原声贝斯、42 大提琴
- 打击：47 定音鼓每 2 拍
- 鼓：底鼓 36 每拍，军鼓 38 2、4 拍，吊镲 49 每段开头，全奏
- 织体：层层叠加，从弱到强，逐渐全奏
""";
}