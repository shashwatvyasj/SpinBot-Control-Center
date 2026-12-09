# SpinBot Clutch 500 - Troubleshooting & FAQ Guide

---

## 🔌 Connection & Discovery Issues

### 1. The application shows "Device Disconnected"
- **Check the bottom power switch:** Ensure the switch on the underside of your mouse is set to **ECO** or **LED ON** (not OFF).
- **Check Bluetooth pairing:** In Windows Settings -> Bluetooth & devices, verify that **ClutchGT500** shows as "Connected".
- **Wake from sleep:** If the mouse was idle for more than 5 minutes, it enters deep sleep to save battery. Click any physical button (e.g. Left Click) to wake it up.
- **Re-scan in the app:** Open SpinBot Control Center, go to the **Diagnostics** tab, and click **Re-Scan Hardware**.

### 2. Can I use the 2.4 GHz USB Dongle instead of Bluetooth?
- Yes! The SpinBot Clutch 500 includes a small USB receiver located inside the slot on the mouse's underside.
- Plug the receiver into your PC, flip the switch on the bottom of the mouse to **2.4G**, and SpinBot Control Center will detect the wireless connection.

---

## 🖲️ Button Customization & Remapping

### 1. I mapped a button to a shortcut, but nothing happens
- Check that the master switch is enabled: Go to **Device Settings** and ensure **Enable Software Button Remapping** is checked.
- Some administrative Windows dialogs (like Task Manager running as admin) prevent standard user-mode applications from injecting keyboard strokes for security. Run SpinBot Control Center with Administrator privileges if you need shortcuts to work inside elevated tools.

### 2. Emergency Input Reset
If you ever want to temporarily disable all software remappings and restore standard Windows mouse buttons:
- Open SpinBot Control Center -> go to **Device Settings** -> click **Emergency Reset: Restore Standard Windows Mouse Input**, OR
- Right-click the SpinBot icon in the Windows System Tray and uncheck **Enable Button Remapping**.

---

## 🎯 DPI & Pointer Speed

### 1. How do I change the hardware DPI?
- Press the small button located directly behind the scroll wheel on top of your mouse.
- Each click advances to the next hardware sensor stage:
  - 800 DPI (Slowest / Sniper)
  - 1200 DPI (Office)
  - 1600 DPI (Balanced default)
  - 2400 DPI (Fast gaming)
  - 3200 DPI (High-resolution screens)
  - 4800 DPI (Maximum sensor velocity)
- You can also fine-tune cursor sensitivity inside the app via the **Windows Pointer Speed** slider in the **DPI Settings** tab.

### 2. Why does my aim feel inconsistent in games?
- Go to the **DPI Settings** tab and make sure **Enhance Pointer Precision** is unchecked.
- Windows "pointer precision" is mouse acceleration (it moves farther when you flick fast). Gamers universally turn this off for consistent, muscle-memory 1:1 aiming.

---

## 🔋 Battery Life & Lighting

### 1. How can I get the longest battery life?
- Flip the switch on the bottom of your mouse to **ECO MODE**.
- In ECO mode, the optical tracking sensor works at full performance while the decorative RGB LEDs are switched off, extending battery life to up to **42 hours** on a single charge!

### 2. How do I recharge the mouse?
- Connect the included USB-C cable to the front port of the mouse and plug the other end into any USB port or phone charger.
- You can continue using the mouse normally while it charges.

---

## 🛡️ Windows Antivirus & SmartScreen Notes

- SpinBot Control Center is built using native Microsoft .NET Framework 4.8 APIs (`RegisterRawInputDevices`, `SystemParametersInfo`, `SendInput`).
- It does **not** install dangerous kernel drivers or modify firmware.
- If Windows SmartScreen displays a warning when running a newly compiled executable, click **More Info** -> **Run Anyway**.
- Running via `Launch_SpinBot_Control_Center.bat` uses trusted Windows PowerShell hosting to bypass untrusted file execution policies smoothly.
