# HoverSpeak

**鼠标指到单词，就能听到发音。选中一句话，就能听到整句朗读。**

**Hover over a word to hear it. Select a sentence to hear the whole sentence.**

[简体中文](#简体中文) · [English](#english)

[下载 / Download](https://github.com/tigaotg/HoverSpeak/releases/tag/v0.3) · [所有版本 / All releases](https://github.com/tigaotg/HoverSpeak/releases) · [反馈问题 / Report an issue](https://github.com/tigaotg/HoverSpeak/issues)

---

## 简体中文

### 这是什么软件？

HoverSpeak 是一款免费的 Windows 英语学习小工具，目前为早期测试版本。它适合阅读英语网页、文章、电子书或学习材料的人，尤其适合希望通过听和读来学习英语、而不是频繁查看中文翻译的人。

例如，读到不熟悉的单词 **outside** 时，只需要把鼠标停在它上面，就可以听到发音。如果想听完整的一句话，例如 **She wants to go outside.**，开启框选朗读后，用鼠标选中这句话即可。

程序不会自动翻译英文，也不需要每次切换到词典窗口。

### 下载安装

1. 打开 [v0.3 下载页面](https://github.com/tigaotg/HoverSpeak/releases/tag/v0.3)。
2. 在 Assets（附件）中下载 `HoverSpeak_v0.3_Windows.zip`。
3. 解压 ZIP 文件，双击 `HoverSpeak.exe`。不需要安装软件。
4. 在设置窗口选择一个英语语音，点击「播放试读」，确认能听到声音。
5. 隐藏到系统托盘，即可在阅读其他内容时使用。

**系统要求：** Windows 10 / Windows 11（64 位）、.NET Framework 4.8，以及可用的 Windows 英语语音包。更新前请从系统托盘完全退出旧版。

### 如何使用

| 功能 | 操作 |
| --- | --- |
| 朗读单词 | 开启「悬停发音」，把鼠标停在单词上约 600 毫秒 |
| 朗读句子或段落 | 开启「框选朗读」，用鼠标选中文字后松开左键 |
| 主动朗读光标下的单词 | Ctrl + Alt + Space |
| 主动朗读选中文字 | Ctrl + Alt + R（v0.3） |
| 暂停或恢复悬停发音 | Ctrl + Alt + P |
| 朗读剪贴板 | 先复制英文文字，再点击「朗读剪贴板」（v0.3） |
| 重听 | 点击「重读上次」，重复听最近一次识别或选中的内容 |

悬停发音和框选朗读是两个独立开关，你可以只使用其中一个，也可以同时开启。框选朗读默认关闭，读句子时不会被悬停单词自动打断。

### 如果没有声音怎么办？

1. 点击「重新检测」，查看是否存在可用的英语语音。
2. 如果没有语音或合成测试失败，点击「安装英语语音」，进入 Windows 官方系统设置。
3. 添加并下载英语（英国或美国）的文本转语音功能。安装完成后，重新检测，必要时重启 HoverSpeak。
4. 如果显示合成成功但听不到声音，请检查默认扬声器、系统音量和音量混合器。
5. 仍有问题时，可以点击「复制诊断」，将诊断结果粘贴到 [GitHub Issues](https://github.com/tigaotg/HoverSpeak/issues) 中。

### 版本记录

| 版本 | 更新内容 | 源代码 | 下载 |
| --- | --- | --- | --- |
| v0.3 | 框选朗读、两个独立开关、快捷键、剪贴板朗读 | [查看](versions/v0.3) | [下载](https://github.com/tigaotg/HoverSpeak/releases/tag/v0.3) |
| v0.2 | 英语语音自动检测、合成诊断、语音安装入口和播放机制调整 | [查看](versions/v0.2) | [下载](https://github.com/tigaotg/HoverSpeak/releases/tag/v0.2) |
| v0.1 | 首个版本：悬停识别单词、发音速度调节、托盘运行 | [查看](versions/v0.1) | [下载](https://github.com/tigaotg/HoverSpeak/releases/tag/v0.1) |

### 隐私与使用限制

- 屏幕文字识别和语音合成在电脑本地进行，不保存或上传屏幕截图和选中文字。
- 自动框选不会模拟复制操作，也不会覆盖你的剪贴板。程序仅在用户主动选择「朗读剪贴板」时读取剪贴板文字。
- 框选功能目前只适用于能够选中文字并且支持 Windows 文本选择接口的应用。图片等不能直接选中文字的内容，可以尝试悬停识别单词。
- 程序未签名，Windows 可能显示安全提示。当前版本已通过编译和基础识别逻辑测试，但不同软件的兼容性、实际语音播放仍需要进一步测试。

---

## English

### What is HoverSpeak?

HoverSpeak is a free Windows utility for English learners, currently available as an early test release. It is designed for people who want to read English websites, articles, e-books and learning materials while hearing pronunciation instead of constantly switching to a dictionary or translation app.

For example, hover over the word **outside** to hear its pronunciation. If you want to hear the whole sentence **She wants to go outside.**, enable selection reading and select the sentence with your mouse.

The application does not automatically translate English or open a dictionary window every time you read a word.

### Download and get started

1. Open the [v0.3 release page](https://github.com/tigaotg/HoverSpeak/releases/tag/v0.3).
2. Download `HoverSpeak_v0.3_Windows.zip` from the Assets section.
3. Extract the ZIP file and double-click `HoverSpeak.exe`. No installer is required.
4. In the settings window, choose an English voice and click **Playback test** (播放试读) to check the sound.
5. Hide HoverSpeak to the system tray and continue reading in other applications.

**Requirements:** 64-bit Windows 10 or Windows 11, .NET Framework 4.8, and a working Windows English text-to-speech voice. Fully exit the previous version from the system tray before updating.

### How to use

| Feature | How to use it |
| --- | --- |
| Read a word | Enable hover reading (悬停发音) and hover over a word for approximately 600 ms |
| Read a sentence or paragraph | Enable selection reading (框选朗读), drag to select text, and release the left mouse button |
| Manually read a word under the pointer | Ctrl + Alt + Space |
| Manually read selected text | Ctrl + Alt + R (v0.3) |
| Pause or resume hover reading | Ctrl + Alt + P |
| Read the clipboard | Copy English text, then choose **Read clipboard** (朗读剪贴板; v0.3) |
| Hear the last text again | Choose **Repeat last** (重读上次) |

Hover reading and selection reading are independent settings. You can enable either feature or both. Selection reading is off by default, and hover reading is temporarily blocked while a selected sentence is being read.

**Interface note:** The current application interface is in Simplified Chinese. The English names in the table above explain the corresponding controls.

### What if I cannot hear any sound?

1. Click **Rescan voices** (重新检测) to see whether English voices are available.
2. If no voice is available or synthesis fails, click **Install English voices** (安装英语语音) to open the official Windows Settings page.
3. Download the English (United Kingdom or United States) text-to-speech feature. Rescan after installation and restart HoverSpeak if necessary.
4. If synthesis succeeds but there is no audible sound, check the default speakers, system volume, and Windows volume mixer.
5. If the problem persists, use **Copy diagnostics** (复制诊断) and paste the results into a [GitHub issue](https://github.com/tigaotg/HoverSpeak/issues).

### Version history

| Version | Changes | Source | Download |
| --- | --- | --- | --- |
| v0.3 | Selection reading, independent toggles, keyboard shortcut and clipboard reading | [View](versions/v0.3) | [Release](https://github.com/tigaotg/HoverSpeak/releases/tag/v0.3) |
| v0.2 | Voice detection, synthesis diagnostics, voice installation links and playback changes | [View](versions/v0.2) | [Release](https://github.com/tigaotg/HoverSpeak/releases/tag/v0.2) |
| v0.1 | Initial release: hover-to-speak OCR, speech rate adjustment and system tray | [View](versions/v0.1) | [Release](https://github.com/tigaotg/HoverSpeak/releases/tag/v0.1) |

### Privacy and limitations

- Screen OCR and speech synthesis run locally. Screenshots and selected text are not saved or uploaded.
- Automatic selection reading does not simulate the copy command or overwrite the clipboard. Clipboard text is read only when the user explicitly chooses the clipboard-reading command.
- Selection reading currently requires selectable text and an application that exposes a compatible Windows text selection interface. For images where text cannot be selected, try hover OCR on individual words.
- The application is unsigned and may trigger a Windows security prompt. Compilation and basic recognition logic have been tested, but compatibility across applications and actual audio playback still need further testing.

---

## 开发与构建 / Development and build

每个历史版本都保留了独立的 C# 源代码、编译脚本以及使用说明。

Each historical version has its own C# source, build script and usage notes.

| 文件 / File | 说明 / Description |
| --- | --- |
| `HoverSpeak.cs` | C# 完整源代码 / Complete C# source |
| `build.ps1` | Windows 编译脚本 / Windows build script |
| `README.txt` | 对应版本的使用说明 / Original version-specific instructions |

在 Windows 上安装 Windows SDK 和 .NET Framework 后，进入对应版本目录并运行 `build.ps1`。

Install the Windows SDK and .NET Framework on Windows, then run `build.ps1` in the chosen version directory.

```powershell
cd versions/v0.3
.\build.ps1
```

欢迎通过 [Issues](https://github.com/tigaotg/HoverSpeak/issues) 提交问题和功能建议。

Feedback and feature requests are welcome via [Issues](https://github.com/tigaotg/HoverSpeak/issues).

**许可证 / License:** 目前源代码已公开，尚未选定开源许可证。The source code is public; an open-source license has not yet been selected.
