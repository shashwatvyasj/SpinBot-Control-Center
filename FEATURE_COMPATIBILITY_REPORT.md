# SpinBot Clutch 500 Wireless - Feature Compatibility Report

This document outlines the confirmed hardware capabilities, software-level features, and technical limitations discovered during our hardware investigation of the **SpinBot Clutch 500 Wireless Mouse** (`ClutchGT500`).

---

## 📊 Summary Compatibility Matrix

| Feature | Support Tier | Technical Implementation | Verified Status |
| :--- | :--- | :--- | :--- |
| **Device Identification** | **Native Hardware** | Bluetooth LE GATT (`Dev_1305aa0003b0`), VID `0x1235`, PID `0xAA22` | ✅ **VERIFIED & WORKING** |
| **2.4 GHz Dongle Detection** | **Native Hardware** | USB PnP Enumeration via SetupAPI | ✅ **VERIFIED & WORKING** |
| **HID Collection Mapping** | **Native Hardware** | 4 Top-level collections (Mouse, Keyboard, Consumer, System) | ✅ **VERIFIED & WORKING** |
| **Raw Input Interception** | **Native Windows API** | `RegisterRawInputDevices` (`RIDEV_INPUTSINK`, Page 1, Usage 2) | ✅ **VERIFIED & WORKING** |
| **Physical Button Detection** | **Native Hardware** | Left, Right, Middle, Side 1 (Back), Side 2 (Forward), DPI | ✅ **VERIFIED & WORKING** |
| **Software Button Remapping** | **Software Engine** | Non-blocking `SendInput` dispatcher with `INJECTED_SIGNATURE` | ✅ **VERIFIED & WORKING** |
| **Keyboard Shortcuts** | **Software Engine** | Win32 key combinations (`Ctrl`, `Alt`, `Shift`, `Win`, Scancodes) | ✅ **VERIFIED & WORKING** |
| **Productivity Actions** | **Software Engine** | Volume controls, Explorer, Browser, Desktop, Snip, Task View | ✅ **VERIFIED & WORKING** |
| **Timeline Macro Editor** | **Software Engine** | Multi-step asynchronous macro engine with cancellation tokens | ✅ **VERIFIED & WORKING** |
| **Profile Management** | **Software Engine** | Local persistent storage in `%APPDATA%\SpinBotControlCenter` | ✅ **VERIFIED & WORKING** |
| **Per-App Auto-Switching** | **Software Engine** | Background window tracker (`GetForegroundWindow` + PID check) | ✅ **VERIFIED & WORKING** |
| **Windows Pointer Velocity** | **Native Windows API** | Win32 `SystemParametersInfo(SPI_SETMOUSESPEED)` (1-20) | ✅ **VERIFIED & WORKING** |
| **Pointer Acceleration Toggle**| **Native Windows API** | Win32 `SystemParametersInfo(SPI_SETMOUSE)` (Enhance Precision) | ✅ **VERIFIED & WORKING** |
| **Fine Software Multiplier** | **Software Engine** | Sensitivity scaling curve (0.25x to 4.0x) | ✅ **VERIFIED & WORKING** |
| **Hardware Optical Sensor DPI**| **Firmware Fixed** | 6 Onboard stages (800 / 1200 / 1600 / 2400 / 3200 / 4800 DPI) | 🟡 **FIRMWARE CONTROLLED** |
| **RGB Rainbow Breathing** | **Firmware Fixed** | Controlled via physical 3-position switch on bottom of mouse | 🟡 **FIRMWARE CONTROLLED** |
| **Profile Ambient Screen Sync**| **Software Engine** | Dynamic desktop border and UI accent synchronization | ✅ **VERIFIED & WORKING** |
| **Onboard EEPROM Button Flash**| **Unsupported by HW** | Mouse lacks programmable EEPROM for driverless offline memory | ❌ **UNSUPPORTED BY HW** |
| **Arbitrary RGB Hex Writing** | **Unsupported by HW** | Mouse lacks vendor-specific HID feature report for custom LED registers | ❌ **UNSUPPORTED BY HW** |

---

## 🔍 Detailed Protocol Findings

### 1. Optical Sensor & DPI Control
- **Optical Sensor**: PixArt / Instant Gaming Optical Sensor.
- **Hardware Stages**: 800 -> 1200 -> 1600 -> 2400 -> 3200 -> 4800 DPI.
- **Hardware Mechanism**: Cycled sequentially using the physical button on the top chassis behind the scroll wheel.
- **Software Implementation**: Rather than faking hardware register writes, SpinBot Control Center provides:
  1. An intuitive stage indicator documenting which preset stage is selected.
  2. Native Windows Pointer Speed scaling (`1` to `20`) directly synchronized via Windows kernel APIs.
  3. A software multiplier (0.25x to 4.0x) allowing custom sensitivity levels beyond the 6 fixed hardware presets.

### 2. RGB Illumination Architecture
- **Hardware Lighting**: Integrated multi-zone Rainbow Breathing effect around the lower chassis shell.
- **Physical Switch**: Underside slide switch has 3 physical states:
  - `[OFF]`: Complete power off.
  - `[ECO]`: Sensor on, RGB LEDs off (extends battery to ~42 hours).
  - `[LED ON]`: Sensor on, full Rainbow Breathing illumination.
- **Driver / Firmware Boundary**: The mouse controller does not expose proprietary vendor feature reports (Usage Page `0xFF00-0xFFFF`) for arbitrary per-LED RGB hex color assignment.
- **Zero-Deception Policy**: SpinBot Control Center documents this transparently and provides Profile Ambient Screen Sync instead of simulating fake hardware writes.

### 3. Button Remapping & Onboard Memory
- **EEPROM Storage**: The mouse does not store custom button remappings inside onboard memory. If disconnected from the PC, the mouse reverts to standard HID button behaviors.
- **Software Remapping**: SpinBot Control Center implements low-latency, non-blocking background interception via Windows Raw Input and high-speed `SendInput` simulation. This provides complete remapping freedom while the application runs quietly in the system tray.
