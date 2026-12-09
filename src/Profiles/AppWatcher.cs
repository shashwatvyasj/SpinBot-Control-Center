using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using SpinBotControlCenter.Models;

namespace SpinBotControlCenter.Profiles
{
    public class AppWatcher
    {
        #region Win32 API

        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll", SetLastError = true)]
        private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr OpenProcess(uint processAccess, bool bInheritHandle, uint processId);

        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Auto)]
        private static extern bool QueryFullProcessImageName(IntPtr hProcess, uint flags, [Out] StringBuilder lpExeName, ref uint lpdwSize);

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool CloseHandle(IntPtr hObject);

        private const uint PROCESS_QUERY_LIMITED_INFORMATION = 0x1000;

        #endregion

        private readonly ProfileManager _profileManager;
        private Timer _watchTimer;
        private string _lastActiveExe = "";
        private bool _isChecking = false;

        public bool AutoSwitchEnabled { get; set; }
        public event Action<string, Profile> OnProfileAutoSwitched;
        public event Action<string> OnActiveProcessChanged;

        public AppWatcher(ProfileManager profileManager)
        {
            _profileManager = profileManager;
            AutoSwitchEnabled = true;
        }

        public void Start(int intervalMs = 1000)
        {
            _watchTimer = new Timer(OnCheckForegroundTick, null, 1000, intervalMs);
        }

        public void Stop()
        {
            if (_watchTimer != null)
            {
                _watchTimer.Dispose();
                _watchTimer = null;
            }
        }

        private void OnCheckForegroundTick(object state)
        {
            if (!AutoSwitchEnabled || _isChecking) return;
            try
            {
                _isChecking = true;
                string exeName = GetForegroundProcessName();

                if (!string.IsNullOrEmpty(exeName) && !string.Equals(exeName, _lastActiveExe, StringComparison.OrdinalIgnoreCase))
                {
                    _lastActiveExe = exeName;
                    if (OnActiveProcessChanged != null) OnActiveProcessChanged(exeName);

                    var targetProfile = _profileManager.FindProfileByProcessName(exeName);
                    if (targetProfile != null && _profileManager.ActiveProfile != null && targetProfile.Id != _profileManager.ActiveProfile.Id)
                    {
                        _profileManager.SetActiveProfile(targetProfile);
                        if (OnProfileAutoSwitched != null) OnProfileAutoSwitched(exeName, targetProfile);
                    }
                }
            }
            catch { }
            finally
            {
                _isChecking = false;
            }
        }

        public static string GetForegroundProcessName()
        {
            IntPtr hWnd = GetForegroundWindow();
            if (hWnd == IntPtr.Zero) return null;

            uint pid = 0;
            GetWindowThreadProcessId(hWnd, out pid);
            if (pid == 0) return null;

            IntPtr hProcess = OpenProcess(PROCESS_QUERY_LIMITED_INFORMATION, false, pid);
            if (hProcess != IntPtr.Zero)
            {
                try
                {
                    StringBuilder sb = new StringBuilder(1024);
                    uint size = (uint)sb.Capacity;
                    if (QueryFullProcessImageName(hProcess, 0, sb, ref size))
                    {
                        return Path.GetFileName(sb.ToString());
                    }
                }
                finally
                {
                    CloseHandle(hProcess);
                }
            }

            try
            {
                var proc = Process.GetProcessById((int)pid);
                return proc.ProcessName + ".exe";
            }
            catch
            {
                return null;
            }
        }
    }
}
