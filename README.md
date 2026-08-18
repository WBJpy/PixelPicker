# PixelPicker

一个轻量、开源的 Windows 屏幕取色器。按下全局快捷键即可呼出带放大镜的吸管，点取屏幕上任意像素，并同步显示该颜色在颜色面板中的位置、RGB 数值与十六进制色值。

A lightweight, open-source Windows screen color picker. Press a global hotkey to bring up a magnifier eyedropper, click any pixel on screen, and instantly see its position in a Photoshop-style color panel, its RGB values, and its hex code.

## Features

- **Global eyedropper** — press the hotkey (default `Ctrl+Shift+P`) to pick any pixel on screen; the hex value is copied to the clipboard automatically
- **Magnifier loupe** — zoomed pixel grid with live RGB / hex readout for precise picking
- **Color panel** — Photoshop-style saturation/value square plus a hue bar; the marker shows exactly where the picked color sits, and you can click or drag to adjust
- **RGB sliders** — R/G/B gradient sliders with 0–255 inputs and a live `#RRGGBB` display
- **Custom hotkey** — record any Ctrl / Alt / Shift combination; it persists across restarts
- **Always on top** — pin the window above everything else with one click
- **Draggable frameless UI** — drag the window from any blank area of the title bar
- **Settings persistence** — hotkey, pin state and window position are remembered

## Screenshot

![PixelPicker](docs/screenshot.png)

## Usage

1. Run `PixelPicker.exe` — no installation required (.NET Framework 4.8 ships with Windows 10 / 11).
2. Press `Ctrl+Shift+P` (or the hotkey you set in panel ③). The screen enters magnifier mode.
3. Left-click to pick a color, right-click or press `Esc` to cancel.
4. The picked color is shown in the panel with its exact position, RGB values and hex code.

## Build from source

Requires Windows and the .NET Framework 4.8 compiler (`csc.exe`, included with Windows):

```powershell
powershell -ExecutionPolicy Bypass -File build.ps1
```

The exe is written to `bin/PixelPicker.exe`. The app icon can be regenerated with `make_icon.ps1`.

## License

MIT © PixelPicker contributors
