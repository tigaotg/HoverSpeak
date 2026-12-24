# HoverSpeak

Windows English immersion tool · Windows 英语沉浸式学习朗读工具

HoverSpeak automatically reads English words when the pointer hovers over them. Version 0.3 adds optional reading of selected text (sentences and paragraphs). It uses local Windows OCR and installed Windows text-to-speech voices without uploading screen captures or selected text.

## Download / 下载

Download the portable ZIP from [Releases](../../releases). Exit any older version from the system tray before starting the new one. Extract the ZIP and run `HoverSpeak.exe`.

## Version history / 版本记录

| Version | Features | Source |
| --- | --- | --- |
| v0.3 | Independent selection-to-read switch, Ctrl+Alt+R, clipboard reading, sentence playback protection | [Source / 源码](versions/v0.3) |
| v0.2 | Voice detection and synthesis diagnostic, Windows speech installation links, playback changes | [Source / 源码](versions/v0.2) |
| v0.1 | Local OCR hover-to-speak, settings, tray menu and keyboard shortcuts | [Source / 源码](versions/v0.1) |

## Usage / 使用

- Windows 10/11 x64; .NET Framework 4.8.
- Hover over English words to read them aloud.
- In v0.3, enable **框选朗读** to read selected text after a mouse drag.
- **Ctrl+Alt+Space**: read word under the pointer.
- **Ctrl+Alt+R**: read selected text (v0.3).
- **Ctrl+Alt+P**: toggle hover reading.
- If a program does not expose text selection through Windows UI Automation, copy the text manually and use the clipboard-reading command.
- The program uses installed English voices; see the voice detection and Windows voice installation buttons in v0.2 and later.

## Build / 编译

Each version's directory contains its original `HoverSpeak.cs`, `build.ps1` and `README.txt`. On Windows, install the Windows SDK and .NET Framework, then run that version's build script.

## Status / 当前状态

These are early, unsigned prototypes. Compilation and basic OCR/selection-logic tests passed; real-world selection compatibility and speaker playback require further testing. An installed voice may still fail synthesis. The source is publicly available; no additional license has been selected yet.
