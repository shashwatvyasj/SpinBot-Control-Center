using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Microsoft.Win32;

namespace SpinBotSetup
{
    public class SetupProgram : Application
    {
        private const string AppDisplayName = "SpinBot Control Center";
        private const string AppVersion = "2.0.0";
        private const string ExeFileName = "SpinBotControlCenter.exe";
        private const string DiagFileName = "SpinBotDiagnostic.exe";

        private static string GetInstallDir()
        {
            string localApp = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            return Path.Combine(localApp, "Programs", "SpinBotControlCenter");
        }

        [STAThread]
        public static int Main(string[] args)
        {
            bool silent = false;
            bool uninstall = false;

            if (args != null)
            {
                foreach (string arg in args)
                {
                    if (arg.Equals("/S", StringComparison.OrdinalIgnoreCase) ||
                        arg.Equals("--silent", StringComparison.OrdinalIgnoreCase) ||
                        arg.Equals("-silent", StringComparison.OrdinalIgnoreCase))
                    {
                        silent = true;
                    }
                    else if (arg.Equals("/uninstall", StringComparison.OrdinalIgnoreCase) ||
                             arg.Equals("--uninstall", StringComparison.OrdinalIgnoreCase))
                    {
                        uninstall = true;
                    }
                }
            }

            try
            {
                if (uninstall)
                {
                    PerformUninstall();
                    if (!silent)
                    {
                        MessageBox.Show("SpinBot Control Center has been uninstalled cleanly.", AppDisplayName + " Setup", MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                    return 0;
                }

                if (silent)
                {
                    PerformInstall(true, true, false, false);
                    return 0;
                }

                var app = new SetupProgram();
                app.Run(new SetupWindow());
                return 0;
            }
            catch (Exception ex)
            {
                try
                {
                    File.WriteAllText(Path.Combine(Path.GetTempPath(), "spinbot_setup_error.log"), ex.ToString());
                }
                catch { }
                if (!silent)
                {
                    MessageBox.Show("Setup failed:\n" + ex.Message, AppDisplayName + " Setup", MessageBoxButton.OK, MessageBoxImage.Error);
                }
                return 1;
            }
        }

        public static void PerformInstall(bool desktopShortcut, bool startMenuShortcut, bool startWithWindows, bool launchAfter)
        {
            // Ensure previous running instance does not lock SpinBotControlCenter.exe
            try
            {
                foreach (var p in Process.GetProcessesByName("SpinBotControlCenter"))
                {
                    try
                    {
                        p.Kill();
                        p.WaitForExit(2000);
                    }
                    catch { }
                }
            }
            catch { }

            string installDir = GetInstallDir();
            if (!Directory.Exists(installDir))
            {
                Directory.CreateDirectory(installDir);
            }

            string targetExe = Path.Combine(installDir, ExeFileName);
            string targetDiag = Path.Combine(installDir, DiagFileName);
            string uninstallerExe = Path.Combine(installDir, "Uninstall.exe");

            ExtractEmbeddedResource(ExeFileName, targetExe);
            ExtractEmbeddedResource(DiagFileName, targetDiag);

            try
            {
                string selfPath = Assembly.GetExecutingAssembly().Location;
                if (!string.IsNullOrEmpty(selfPath) && File.Exists(selfPath) &&
                    !selfPath.Equals(uninstallerExe, StringComparison.OrdinalIgnoreCase))
                {
                    File.Copy(selfPath, uninstallerExe, true);
                }
            }
            catch { }

            if (desktopShortcut)
            {
                string deskPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), AppDisplayName + ".lnk");
                CreateShortcut(deskPath, targetExe, "SpinBot Control Center — Clutch 500 Wireless Utility");
            }

            if (startMenuShortcut)
            {
                string smPrograms = Environment.GetFolderPath(Environment.SpecialFolder.Programs);
                string smFolder = Path.Combine(smPrograms, AppDisplayName);
                if (!Directory.Exists(smFolder)) Directory.CreateDirectory(smFolder);
                CreateShortcut(Path.Combine(smFolder, AppDisplayName + ".lnk"), targetExe, "SpinBot Control Center — Clutch 500 Wireless Utility");
                if (File.Exists(uninstallerExe))
                {
                    CreateShortcut(Path.Combine(smFolder, "Uninstall SpinBot Control Center.lnk"), uninstallerExe, "Uninstall SpinBot Control Center", "/uninstall");
                }
            }

            if (startWithWindows)
            {
                try
                {
                    using (var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", true))
                    {
                        if (key != null) key.SetValue("SpinBotControlCenter", "\"" + targetExe + "\" --tray");
                    }
                }
                catch { }
            }

            RegisterAddRemovePrograms(installDir, targetExe, uninstallerExe);

            if (launchAfter)
            {
                try
                {
                    Process.Start(new ProcessStartInfo(targetExe) { WorkingDirectory = installDir, UseShellExecute = true });
                }
                catch { }
            }
        }

        private static void PerformUninstall()
        {
            try
            {
                foreach (var p in Process.GetProcessesByName("SpinBotControlCenter"))
                {
                    try { p.Kill(); p.WaitForExit(2000); } catch { }
                }
            }
            catch { }

            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", true))
                {
                    if (key != null) key.DeleteValue("SpinBotControlCenter", false);
                }
            }
            catch { }

            try
            {
                Registry.CurrentUser.DeleteSubKeyTree(@"Software\Microsoft\Windows\CurrentVersion\Uninstall\SpinBotControlCenter", false);
            }
            catch { }

            try
            {
                string deskLnk = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), AppDisplayName + ".lnk");
                if (File.Exists(deskLnk)) File.Delete(deskLnk);
            }
            catch { }

            try
            {
                string smFolder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), AppDisplayName);
                if (Directory.Exists(smFolder)) Directory.Delete(smFolder, true);
            }
            catch { }

            string installDir = GetInstallDir();
            try
            {
                string exe = Path.Combine(installDir, ExeFileName);
                string diag = Path.Combine(installDir, DiagFileName);
                if (File.Exists(exe)) File.Delete(exe);
                if (File.Exists(diag)) File.Delete(diag);
            }
            catch { }
        }

        private static void ExtractEmbeddedResource(string resourceName, string destPath)
        {
            Assembly asm = Assembly.GetExecutingAssembly();
            for (int attempt = 0; attempt < 5; attempt++)
            {
                try
                {
                    using (Stream s = asm.GetManifestResourceStream(resourceName))
                    {
                        if (s == null) throw new InvalidOperationException("Missing embedded payload: " + resourceName);
                        using (FileStream fs = new FileStream(destPath, FileMode.Create, FileAccess.Write, FileShare.None))
                        {
                            s.CopyTo(fs);
                        }
                    }
                    return;
                }
                catch (IOException)
                {
                    if (attempt == 4) throw;
                    System.Threading.Thread.Sleep(350);
                }
            }
        }

        private static void CreateShortcut(string shortcutPath, string targetExe, string description, string arguments = "")
        {
            Type shellType = Type.GetTypeFromProgID("WScript.Shell");
            if (shellType == null) return;
            object shell = Activator.CreateInstance(shellType);
            object sc = shellType.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] { shortcutPath });
            Type scType = sc.GetType();
            scType.InvokeMember("TargetPath", BindingFlags.SetProperty, null, sc, new object[] { targetExe });
            if (!string.IsNullOrEmpty(arguments))
            {
                scType.InvokeMember("Arguments", BindingFlags.SetProperty, null, sc, new object[] { arguments });
            }
            scType.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, sc, new object[] { Path.GetDirectoryName(targetExe) });
            scType.InvokeMember("IconLocation", BindingFlags.SetProperty, null, sc, new object[] { targetExe + ",0" });
            scType.InvokeMember("Description", BindingFlags.SetProperty, null, sc, new object[] { description });
            scType.InvokeMember("Save", BindingFlags.InvokeMethod, null, sc, null);
        }

        private static void RegisterAddRemovePrograms(string installDir, string exePath, string uninstallerPath)
        {
            try
            {
                using (var key = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Uninstall\SpinBotControlCenter"))
                {
                    if (key != null)
                    {
                        key.SetValue("DisplayName", "SpinBot Control Center (Clutch 500 Edition)");
                        key.SetValue("DisplayVersion", AppVersion);
                        key.SetValue("Publisher", "Shashwat Vyas");
                        key.SetValue("DisplayIcon", exePath + ",0");
                        key.SetValue("InstallLocation", installDir);
                        key.SetValue("UninstallString", "\"" + uninstallerPath + "\" /uninstall");
                        key.SetValue("NoModify", 1, RegistryValueKind.DWord);
                        key.SetValue("NoRepair", 1, RegistryValueKind.DWord);
                    }
                }
            }
            catch { }
        }
    }

    public class SetupWindow : Window
    {
        private CheckBox _cbDesktop;
        private CheckBox _cbStartMenu;
        private CheckBox _cbAutoStart;
        private CheckBox _cbLaunch;
        private Button _btnInstall;
        private TextBlock _tbStatus;

        public SetupWindow()
        {
            this.Title = "SpinBot Control Center Setup";
            this.Width = 520;
            this.Height = 430;
            this.WindowStartupLocation = WindowStartupLocation.CenterScreen;
            this.ResizeMode = ResizeMode.NoResize;
            this.WindowStyle = WindowStyle.None;
            this.AllowsTransparency = true;
            this.Background = Brushes.Transparent;

            try
            {
                string self = Assembly.GetExecutingAssembly().Location;
                if (!string.IsNullOrEmpty(self) && File.Exists(self))
                {
                    using (var ico = System.Drawing.Icon.ExtractAssociatedIcon(self))
                    {
                        if (ico != null)
                        {
                            this.Icon = System.Windows.Interop.Imaging.CreateBitmapSourceFromHIcon(
                                ico.Handle,
                                Int32Rect.Empty,
                                System.Windows.Media.Imaging.BitmapSizeOptions.FromEmptyOptions());
                        }
                    }
                }
            }
            catch { }

            BuildUI();
        }

        private void BuildUI()
        {
            var outer = new Border
            {
                CornerRadius = new CornerRadius(16),
                Background = new LinearGradientBrush(Color.FromRgb(0x0B, 0x13, 0x0D), Color.FromRgb(0x04, 0x07, 0x05), 90.0),
                BorderBrush = new LinearGradientBrush(Color.FromRgb(0x83, 0x9D, 0x73), Color.FromRgb(0x16, 0x26, 0x1A), 45.0),
                BorderThickness = new Thickness(1.5),
                Padding = new Thickness(28)
            };

            outer.MouseLeftButtonDown += (s, e) =>
            {
                if (e.ButtonState == MouseButtonState.Pressed)
                {
                    try { this.DragMove(); } catch { }
                }
            };

            var stack = new StackPanel();

            var topBar = new Grid { Margin = new Thickness(0, 0, 0, 14) };
            topBar.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            topBar.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            topBar.Children.Add(new TextBlock
            {
                Text = "SPINBOT CONTROL CENTER • INSTALLER",
                FontSize = 11,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(Color.FromRgb(0x83, 0x9D, 0x73)),
                VerticalAlignment = VerticalAlignment.Center
            });

            var closeBtn = new Button
            {
                Content = "✕",
                Width = 28,
                Height = 28,
                Background = Brushes.Transparent,
                Foreground = new SolidColorBrush(Color.FromRgb(0xA4, 0xB3, 0x9F)),
                BorderThickness = new Thickness(0),
                Cursor = Cursors.Hand
            };
            closeBtn.Click += (s, e) => this.Close();
            Grid.SetColumn(closeBtn, 1);
            topBar.Children.Add(closeBtn);
            stack.Children.Add(topBar);

            stack.Children.Add(new TextBlock
            {
                Text = "SpinBot Clutch 500 Edition",
                FontSize = 24,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(Color.FromRgb(0xF0, 0xF4, 0xEE)),
                Margin = new Thickness(0, 0, 0, 6)
            });

            stack.Children.Add(new TextBlock
            {
                Text = "Installs the standalone Windows desktop app (v2.0) to your local Programs folder and creates quick-launch shortcuts.",
                FontSize = 12,
                Foreground = new SolidColorBrush(Color.FromRgb(0xA4, 0xB3, 0x9F)),
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 18)
            });

            var optsCard = new Border
            {
                Background = new SolidColorBrush(Color.FromRgb(0x07, 0x0C, 0x08)),
                BorderBrush = new SolidColorBrush(Color.FromRgb(0x28, 0x3D, 0x2C)),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(16),
                Margin = new Thickness(0, 0, 0, 18)
            };

            var opts = new StackPanel();
            _cbDesktop = CreateCheck("Create Desktop Shortcut (.exe icon on Desktop)", true);
            _cbStartMenu = CreateCheck("Create Start Menu Shortcut & Uninstaller", true);
            _cbAutoStart = CreateCheck("Launch silently in System Tray on Windows Startup", false);
            _cbLaunch = CreateCheck("Launch SpinBot Control Center immediately after install", true);

            opts.Children.Add(_cbDesktop);
            opts.Children.Add(_cbStartMenu);
            opts.Children.Add(_cbAutoStart);
            opts.Children.Add(_cbLaunch);
            optsCard.Child = opts;
            stack.Children.Add(optsCard);

            _tbStatus = new TextBlock
            {
                Text = "Install path: %LocalAppData%\\Programs\\SpinBotControlCenter",
                FontSize = 11,
                Foreground = new SolidColorBrush(Color.FromRgb(0x63, 0x73, 0x5F)),
                Margin = new Thickness(0, 0, 0, 16)
            };
            stack.Children.Add(_tbStatus);

            var btnRow = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };

            var btnCancel = new Button
            {
                Content = "Cancel",
                Width = 100,
                Height = 38,
                Background = new SolidColorBrush(Color.FromRgb(0x11, 0x1A, 0x13)),
                Foreground = new SolidColorBrush(Color.FromRgb(0xD5, 0xDF, 0xD2)),
                BorderBrush = new SolidColorBrush(Color.FromRgb(0x36, 0x4A, 0x39)),
                BorderThickness = new Thickness(1),
                Margin = new Thickness(0, 0, 12, 0),
                Cursor = Cursors.Hand
            };
            btnCancel.Click += (s, e) => this.Close();
            btnRow.Children.Add(btnCancel);

            _btnInstall = new Button
            {
                Content = "Install & Create Shortcut",
                Width = 200,
                Height = 38,
                Background = new LinearGradientBrush(Color.FromRgb(0x54, 0x76, 0x49), Color.FromRgb(0x20, 0x59, 0x2C), 45.0),
                Foreground = new SolidColorBrush(Color.FromRgb(0xF3, 0xF7, 0xF1)),
                FontWeight = FontWeights.Bold,
                BorderBrush = new SolidColorBrush(Color.FromRgb(0x83, 0x9D, 0x73)),
                BorderThickness = new Thickness(1),
                Cursor = Cursors.Hand
            };
            _btnInstall.Click += OnInstallClicked;
            btnRow.Children.Add(_btnInstall);

            stack.Children.Add(btnRow);
            outer.Child = stack;
            this.Content = outer;
        }

        private static CheckBox CreateCheck(string text, bool init)
        {
            return new CheckBox
            {
                Content = text,
                IsChecked = init,
                Foreground = new SolidColorBrush(Color.FromRgb(0xE8, 0xEE, 0xE5)),
                FontSize = 12,
                Margin = new Thickness(0, 5, 0, 5),
                Cursor = Cursors.Hand
            };
        }

        private void OnInstallClicked(object sender, RoutedEventArgs e)
        {
            try
            {
                _btnInstall.IsEnabled = false;
                _tbStatus.Text = "Installing SpinBotControlCenter.exe and creating shortcuts...";
                bool desk = _cbDesktop.IsChecked == true;
                bool sm = _cbStartMenu.IsChecked == true;
                bool autoStart = _cbAutoStart.IsChecked == true;
                bool launch = _cbLaunch.IsChecked == true;

                SetupProgram.PerformInstall(desk, sm, autoStart, launch);
                this.Close();
            }
            catch (Exception ex)
            {
                _btnInstall.IsEnabled = true;
                _tbStatus.Text = "Install error: " + ex.Message;
                MessageBox.Show("Installation failed:\n" + ex.Message, "SpinBot Setup Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}
