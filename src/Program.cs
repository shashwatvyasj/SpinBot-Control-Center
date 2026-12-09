using System;
using System.IO;
using System.Threading;
using System.Windows;
using SpinBotControlCenter.Hardware;
using SpinBotControlCenter.Input;
using SpinBotControlCenter.Profiles;
using SpinBotControlCenter.UI;

namespace SpinBotControlCenter
{
    public class Program : Application
    {
        private const string ShowWindowEventName = "SpinBotControlCenter_ShowWindow_Event";
        private static Mutex _appMutex;
        private EventWaitHandle _showWindowEvent;
        private volatile bool _isShuttingDown = false;

        private HardwareDetector _detector;
        private ProfileManager _profileManager;
        private MacroEngine _macroEngine;
        private RawInputMonitor _inputMonitor;
        private MouseGestureHook _gestureHook;
        private FloatingHudWindow _floatingHud;
        private AppWatcher _appWatcher;
        private MainWindow _mainWindow;

        [STAThread]
        public static void Main(string[] args)
        {
            bool createdNew;
            _appMutex = new Mutex(true, "SpinBotControlCenter_SingleInstance_Mutex", out createdNew);

            if (!createdNew)
            {
                // App is already running (likely minimized to tray): signal it to restore window
                try
                {
                    using (var existingEvent = EventWaitHandle.OpenExisting(ShowWindowEventName))
                    {
                        existingEvent.Set();
                    }
                }
                catch { }
                return;
            }

            try
            {
                var app = new Program();
                app.Initialize(args);
                app.Run();
            }
            finally
            {
                if (_appMutex != null)
                {
                    try { _appMutex.ReleaseMutex(); } catch { }
                    _appMutex.Dispose();
                }
            }
        }

        public void Initialize(string[] args)
        {
            this.ShutdownMode = ShutdownMode.OnExplicitShutdown;

            this.DispatcherUnhandledException += (s, e) =>
            {
                LogCrash("DispatcherUnhandledException", e.Exception);
                e.Handled = true;
            };
            AppDomain.CurrentDomain.UnhandledException += (s, e) =>
            {
                LogCrash("AppDomainUnhandledException", e.ExceptionObject as Exception);
            };

            StartShowWindowListener();

            // 1. Hardware Detection (lightweight 5s poll)
            _detector = new HardwareDetector();
            _detector.StartMonitoring(5000);

            // 2. Profile Management
            _profileManager = new ProfileManager();

            // 3. Macro Engine
            _macroEngine = new MacroEngine();

            // 4. Raw Input Monitor (UI visualizer + fallback) & Low-Level Gesture/Chord Hook
            _inputMonitor = new RawInputMonitor();
            _inputMonitor.DelegateToHook = true;

            _floatingHud = new FloatingHudWindow();
            if (_profileManager.ActiveProfile != null)
            {
                _floatingHud.IsHudEnabled = _profileManager.ActiveProfile.EnableFloatingHud;
            }

            _gestureHook = new MouseGestureHook();
            _gestureHook.ActiveProfile = _profileManager.ActiveProfile;
            _gestureHook.MacroEngine = _macroEngine;
            _gestureHook.OnHudFeedback += (icon, title, sub, pct) =>
            {
                if (_floatingHud != null)
                {
                    _floatingHud.ShowFeedback(icon, title, sub, pct);
                }
            };

            // 5. Active Window App Watcher
            _appWatcher = new AppWatcher(_profileManager);
            _appWatcher.Start(1500);

            // 6. UI Shell
            _mainWindow = new MainWindow(_detector, _profileManager, _macroEngine, _inputMonitor, _gestureHook, _floatingHud, _appWatcher);

            bool startInTray = false;
            if (args != null)
            {
                foreach (var arg in args)
                {
                    if (arg.Equals("--tray", StringComparison.OrdinalIgnoreCase))
                    {
                        startInTray = true;
                        break;
                    }
                }
            }

            if (!startInTray)
            {
                _mainWindow.Show();
            }
        }

        private void StartShowWindowListener()
        {
            try
            {
                _showWindowEvent = new EventWaitHandle(false, EventResetMode.AutoReset, ShowWindowEventName);
                var listenerThread = new Thread(() =>
                {
                    while (!_isShuttingDown && _showWindowEvent != null)
                    {
                        try
                        {
                            if (_showWindowEvent.WaitOne())
                            {
                                if (_isShuttingDown) break;
                                this.Dispatcher.BeginInvoke((Action)(() =>
                                {
                                    if (_mainWindow != null)
                                    {
                                        if (!_mainWindow.IsVisible) _mainWindow.Show();
                                        if (_mainWindow.WindowState == WindowState.Minimized) _mainWindow.WindowState = WindowState.Normal;
                                        _mainWindow.Activate();
                                    }
                                }));
                            }
                        }
                        catch { break; }
                    }
                });
                listenerThread.IsBackground = true;
                listenerThread.Start();
            }
            catch { }
        }

        private static void LogCrash(string source, Exception ex)
        {
            try
            {
                string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "SpinBotControlCenter");
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                string path = Path.Combine(dir, "crash.log");
                File.AppendAllText(path, string.Format("[{0:yyyy-MM-dd HH:mm:ss}] {1}: {2}\r\n\r\n", DateTime.Now, source, ex != null ? ex.ToString() : "Unknown"));
            }
            catch { }
        }

        protected override void OnExit(ExitEventArgs e)
        {
            _isShuttingDown = true;
            if (_showWindowEvent != null)
            {
                try { _showWindowEvent.Set(); } catch { }
                try { _showWindowEvent.Dispose(); } catch { }
                _showWindowEvent = null;
            }
            if (_appWatcher != null) _appWatcher.Stop();
            if (_detector != null) _detector.StopMonitoring();
            if (_gestureHook != null) _gestureHook.Dispose();
            if (_inputMonitor != null) _inputMonitor.Dispose();
            if (_floatingHud != null)
            {
                try { _floatingHud.Close(); } catch { }
            }
            if (_profileManager != null) _profileManager.SaveToDisk();

            base.OnExit(e);
        }
    }
}
