# GTA Mouse Macro

> Want the same side-button clicker alongside keyboard controls? [Game Input Hub](https://github.com/iloveyouopenai-oss/game-input-hub) adds an English input lock, Sticky Keys shortcut control and a Win key blocker. Each switch works independently.
>
> [整合版中文说明](https://github.com/iloveyouopenai-oss/game-input-hub/blob/main/README.zh-CN.md) · 保留侧键连点，新增三个独立的键盘开关。

A lightweight, zero-dependency Windows auto-clicker triggered by your mouse side buttons (`XButton1` / `XButton2`). Press or hold a side button to rapidly click the left mouse button—ideal for grabbing cash, gold, or loot quickly during GTA Online heists.

## Features

- **Zero Dependencies**: Standalone `MouseMacro.exe` compiled with Windows' built-in .NET Framework 4—no Python, AutoHotkey, or extra runtimes needed.
- **Zero Mouse Aim Lag**: Uses lightweight background key-state polling (`GetAsyncKeyState`) instead of a global mouse movement hook, preserving high-polling-rate gaming mouse smoothness.
- **Frame-Drop Resistant Timing**: Holds each left-click for ~14–25ms so 60 FPS games reliably register every click, with optional randomized timing jitter.
- **Two Trigger Modes**:
  - **Hold to Click** (default): Rapid-clicks while holding a side button and stops the instant you release.
  - **Toggle On/Off**: Press once to start clicking and press again to stop (handy for clearing full loot tables).
- **Global Pause Hotkey**: Press `F8` (customizable to `F6`–`F10` or disabled) to pause/resume anytime with optional audio feedback, preventing accidental clicks while browsing outside the game.
- **Live Test Area & One-Click Elevation**: Test your real-time CPS directly inside the app, and click **Run as Admin** if an elevated game blocks standard-privilege input.

## Usage

1. Run `MouseMacro.exe` (if it doesn't respond in-game, click **Run as Admin** in the bottom-right corner or right-click → *Run as administrator*).
2. Hover your cursor over the **Live Test Area** at the bottom of the window and press a mouse side button to verify click speed.
3. **Recommended Settings for GTA Online**:
   - **Trigger Key**: `Any Side Button` (or restrict to Side Button 1 / Side Button 2)
   - **Click Speed**: `12–18 CPS` (GTA Online's loot-grab animation caps out around ~15 CPS)
   - **Anti-drop timing jitter**: `Checked`
4. Press `F8` to pause when alt-tabbing out of the game.

## Building from Source

No Visual Studio or external SDK is required on Windows 10/11. After editing `MouseMacro.cs`, run:

```bat
build.bat
```

This invokes the built-in 64-bit .NET Framework compiler (`csc.exe`) to produce `MouseMacro.exe`.

## Notes & Disclaimer

- Make sure your mouse side buttons remain mapped to their default **Back / Forward** (`XButton1` / `XButton2`) actions in your mouse driver; remapping them to keyboard keys will prevent this tool from detecting them.
- **Online Play Notice**: This utility only uses standard Windows input APIs (`SendInput` / `GetAsyncKeyState`) and never reads or modifies game memory. However, GTA Online uses BattlEye anti-cheat, and using any third-party automation software online may carry ToS risks—use at your own discretion (or consider configuring a hardware macro via your mouse vendor's software such as Logitech G HUB or Razer Synapse).
