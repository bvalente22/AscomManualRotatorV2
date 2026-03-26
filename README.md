# PHD Manual ASCOM Rotator V2

A virtual ASCOM IRotatorV2 driver that provides a manual angle-entry interface for PHD2 guiding software. Instead of controlling physical rotator hardware, the user enters the camera's current rotation angle through a simple UI window. PHD2 (or any ASCOM-compatible application) reads this angle via the standard ASCOM IRotatorV2 interface to keep guiding calibration in sync with camera orientation.

## Why Use This?

When you rotate your imaging camera manually (e.g., to frame a target), PHD2 needs to know the new camera angle so it can adjust its guiding calibration. This driver gives PHD2 that information without requiring a motorized rotator.

## Features

- **Manual angle entry** -- type any angle or use quick-set buttons (0, 90, 180, 270, -90, -180, -270)
- **Short-path rotation** -- automatically takes the shorter arc (<=180) when moving between angles
- **Simulated rotation speed** -- optionally animates position changes at a configurable rate (1-360 deg/sec) so ASCOM clients see a smooth transition rather than an instant jump
- **Night mode** -- red-on-black color scheme to preserve dark adaptation at the telescope
- **Reverse direction** -- inverts the rotation direction to match your optical train
- **Persistent state** -- remembers the last angle and all settings between sessions
- **Trace logging** -- optional diagnostic logging for troubleshooting

## Requirements

- **Windows** (64-bit or 32-bit)
- **[ASCOM Platform](https://ascom-standards.org/)** 6.x or later
- **.NET Framework 4.8** (included in Windows 10 1903+ and Windows 11)

## Installation

1. Download the latest `PHDManualRotatorV2.Setup.exe` from the [Releases](../../releases) page.
2. Run the installer. It will:
   - Verify that the ASCOM Platform is installed
   - Copy the driver DLL to the ASCOM Rotator directory
   - Register the driver for COM (both 32-bit and 64-bit)
3. The driver will now appear as **"PHD Manual ASCOM Rotator V2"** in any ASCOM Rotator chooser.

## Usage

### Connecting in PHD2

1. Open PHD2 and go to the connection dialog.
2. Under **Rotator**, click the dropdown and choose **PHD Manual ASCOM Rotator V2**.
3. Click **Connect**. The manual rotator control window will appear:

![Control Window](docs/images/control-form-light.png)

### Setting the Camera Angle

- **Numeric input**: Type the angle into the input field and click **Set Angle** (or press Enter).
- **Quick-set buttons**: Click one of the preset buttons (0, 90, 180, 270, -90, -180, -270) for common orientations.
- The **Current Angle** readout at the top of the window always shows the active position.

### Setup Dialog

Access the setup dialog through the ASCOM Chooser (click the wrench/properties icon next to the driver name) **before** connecting.

![Setup Dialog](docs/images/setup-dialog.png)

Options include:

| Setting | Description |
|---|---|
| **Rotator Name** | Custom display name for the driver |
| **Reverse Direction** | Inverts the direction of relative moves |
| **Enable Trace Logging** | Writes detailed diagnostic logs via the ASCOM TraceLogger |
| **Short-path rotation** | When enabled, always takes the shorter arc (<=180) between current and target angles |
| **Simulate rotation speed** | When enabled, animates angle changes at the configured speed instead of jumping instantly |
| **Speed** | Rotation animation speed in degrees per second (1-360) |

### Night Mode

Check the **Night Mode** box on the control window to switch to a red-on-black color scheme that preserves your dark adaptation while observing.

![Night Mode](docs/images/control-form-night.png)

## Building from Source

### Prerequisites

- Visual Studio 2019 or later (with .NET desktop development workload)
- ASCOM Platform 6.x installed
- [Inno Setup](https://jrsoftware.org/isinfo.php) (to build the installer)

### Build Steps

1. Clone this repository.
2. Open `AscomManualRotatorV2.sln` in Visual Studio.
3. Build the solution in **Release** configuration.
4. To create the installer, open `Installer/PHDManualRotatorV2 Setup.iss` in Inno Setup and compile it.

## Troubleshooting

### Driver does not appear in ASCOM Chooser

- Ensure the ASCOM Platform is installed. Download it from [ascom-standards.org](https://ascom-standards.org/).
- Re-run the installer to re-register the COM component.
- If you built from source, open an Administrator command prompt and run:
  ```
  C:\Windows\Microsoft.NET\Framework64\v4.0.30319\regasm.exe /codebase "C:\Program Files (x86)\Common Files\ASCOM\Rotator\ASCOM.PHDManualV2.Rotator.dll"
  ```

### "ASCOM Platform is not installed" error during setup

- Install the ASCOM Platform from [ascom-standards.org](https://ascom-standards.org/) before running the driver installer.

### Control window does not appear after connecting

- The window may have opened behind another application. Check the taskbar for "PHD Manual Rotator V2".
- If you closed the window while connected, disconnect and reconnect to re-open it.

### Angle resets to 0 on reconnect

- The driver persists the last angle in the ASCOM Profile (Windows Registry). If it resets, trace logging may reveal the cause. Enable **Trace Logging** in the setup dialog and check the ASCOM log files (typically in `Documents\ASCOM`).

### PHD2 does not pick up angle changes

- Ensure the driver is connected (the control window should show "Status: Connected" in green).
- PHD2 polls the rotator position periodically. There may be a short delay before it reflects the new angle.

### Simulated movement appears jerky

- The movement animation runs at approximately 30 fps (33ms timer interval). On heavily loaded systems, timer precision may degrade. This is cosmetic only -- the final position will always be correct.

## Project Structure

```
AscomManualRotatorV2/
  AscomManualRotatorV2.sln          Solution file
  ASCOM.PHDManualV2.Rotator/
    Driver.cs                       ASCOM IRotatorV2 implementation
    RotatorControlForm.cs           Manual angle-entry UI window
    SetupDialogForm.cs              Configuration dialog
    Properties/AssemblyInfo.cs      Assembly metadata
    ASCOM.PHDManualV2.Rotator.csproj  Project file
  Installer/
    PHDManualRotatorV2 Setup.iss    Inno Setup installer script
```

## License

This project is released under the [MIT License](LICENSE).

## Credits

Developed by Brian Valente with [Claude Code](https://claude.ai/code) (Anthropic) as an AI-assisted coding tool.

Structural foundation based on [USB_Focus_Rotator](https://github.com/manojkoushik/USB_Focus_Rotator).
