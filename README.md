# HeadsetBattery

A small Windows tray app that shows the battery level of a SteelSeries Arctis Pro Wireless headset.

![HeadsetBattery's menu, its tray icon and a battery reading](screenshot.png)

The menu, tray icon and reading, enlarged and placed together.

## Features

- Shows the battery level in the system tray, in 25% steps (that's all the headset reports)
- Notifies you at about 25%, and again when it's almost empty
- Shows when the headset is off or not connected
- Can start with Windows

## Requirements

- Windows with .NET Framework 4.x
- A SteelSeries Arctis Pro Wireless with its base station connected by USB (USB ID `1038:1290`). Other headsets aren't supported.

## Usage

1. Download `HeadsetBattery.exe` and run it. There is no installer.
2. Right-click the tray icon for **Refresh now**, **Start with Windows** and **Exit**.

The app isn't code-signed, so Windows may show a SmartScreen warning the first time you run it.

## Build from source

Run `build.bat`. It uses the C# compiler that comes with .NET Framework, so there is nothing else to install. The app is a single file, `HeadsetBattery.cs`.

## Privacy

The app has no network code. If you turn on **Start with Windows**, it adds one entry to your user startup settings in the registry.

## Uninstall

Turn off **Start with Windows**, choose **Exit**, then delete the file.

---

Not affiliated with or endorsed by SteelSeries.
