using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using SpinBotControlCenter.Hardware;
using SpinBotControlCenter.Models;

namespace SpinBotControlCenter.Profiles
{
    public class ProfileManager
    {
        private readonly List<Profile> _profiles;
        private Profile _activeProfile;
        private readonly string _storageDir;
        private readonly string _storageFile;

        public event Action<Profile> OnActiveProfileChanged;
        public event Action<string> OnProfileManagerLog;

        public List<Profile> Profiles
        {
            get { return _profiles; }
        }

        public Profile ActiveProfile
        {
            get { return _activeProfile; }
        }

        public ProfileManager()
        {
            _profiles = new List<Profile>();
            _storageDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "SpinBotControlCenter");
            _storageFile = Path.Combine(_storageDir, "profiles.dat");

            InitializeDefaultProfiles();
            LoadFromDisk();
        }

        private void InitializeDefaultProfiles()
        {
            _profiles.Clear();
            _profiles.Add(Profile.CreateDailyProductivity());
            _profiles.Add(Profile.CreateCoding());
            _profiles.Add(Profile.CreateGaming());
            _profiles.Add(Profile.CreateVideoEditing());
            _profiles.Add(Profile.CreateWebBrowsing());

            _activeProfile = _profiles[0];
            _activeProfile.IsActive = true;
        }

        public void SetActiveProfile(Profile profile)
        {
            if (profile == null) return;
            foreach (var p in _profiles)
            {
                p.IsActive = (p.Id == profile.Id);
            }
            _activeProfile = profile;

            // Apply profile's pointer speed, precision & scroll wheel sensitivity asynchronously
            int speed = profile.WindowsPointerSpeed;
            bool prec = profile.EnhancePointerPrecision;
            int sLines = profile.WheelScrollLines;
            bool onePage = profile.ScrollOneScreenAtATime;
            int sChars = profile.WheelScrollChars;

            System.Threading.ThreadPool.QueueUserWorkItem(s =>
            {
                PointerSpeedManager.SetWindowsPointerSpeed(speed);
                PointerSpeedManager.SetEnhancePointerPrecision(prec);
                PointerSpeedManager.SetWheelScrollLines(sLines, onePage);
                PointerSpeedManager.SetWheelScrollChars(sChars);
            });

            Log(string.Format("Active profile switched to: {0} ({1})", profile.Name, profile.AccentColorHex));

            if (OnActiveProfileChanged != null)
            {
                OnActiveProfileChanged(_activeProfile);
            }

            SaveToDisk();
        }

        public void SetActiveProfileById(string profileId)
        {
            var p = _profiles.Find(x => x.Id == profileId);
            if (p != null)
            {
                SetActiveProfile(p);
            }
        }

        public Profile CreateCustomProfile(string name, string colorHex = "#839D73")
        {
            var p = new Profile
            {
                Name = name,
                Description = "Custom user profile",
                AccentColorHex = colorHex,
                IsBuiltIn = false
            };
            _profiles.Add(p);
            SaveToDisk();
            return p;
        }

        public Profile DuplicateProfile(Profile source, string newName)
        {
            if (source == null) return null;
            var cloned = source.Clone(newName);
            _profiles.Add(cloned);
            SaveToDisk();
            return cloned;
        }

        public bool DeleteProfile(Profile profile)
        {
            if (profile == null || profile.IsBuiltIn || _profiles.Count <= 1) return false;

            bool wasActive = profile.IsActive;
            _profiles.Remove(profile);

            if (wasActive)
            {
                SetActiveProfile(_profiles[0]);
            }
            else
            {
                SaveToDisk();
            }
            return true;
        }

        public void ResetAllToDefaults()
        {
            InitializeDefaultProfiles();
            SetActiveProfile(_profiles[0]);
            SaveToDisk();
            Log("All profiles reset to factory defaults.");
        }

        public Profile FindProfileByProcessName(string processName)
        {
            if (string.IsNullOrEmpty(processName)) return null;
            string cleanName = processName.ToLowerInvariant();
            if (cleanName.EndsWith(".exe")) cleanName = cleanName.Substring(0, cleanName.Length - 4);

            foreach (var p in _profiles)
            {
                foreach (var assoc in p.AssociatedProcesses)
                {
                    string target = assoc.ToLowerInvariant();
                    if (target.EndsWith(".exe")) target = target.Substring(0, target.Length - 4);

                    if (target == cleanName)
                    {
                        return p;
                    }
                }
            }
            return null;
        }

        public void SaveToDisk()
        {
            try
            {
                if (!Directory.Exists(_storageDir)) Directory.CreateDirectory(_storageDir);

                // Simple robust text-serialized format for seamless zero-dependency reliability
                StringBuilder sb = new StringBuilder();
                sb.AppendLine("[SPINBOT_PROFILES_V1]");
                sb.AppendLine("ActiveProfileId=" + (_activeProfile != null ? _activeProfile.Id : ""));

                foreach (var p in _profiles)
                {
                    sb.AppendLine("<PROFILE>");
                    sb.AppendLine("Id=" + p.Id);
                    sb.AppendLine("Name=" + p.Name);
                    sb.AppendLine("Desc=" + p.Description);
                    sb.AppendLine("Color=" + p.AccentColorHex);
                    sb.AppendLine("BuiltIn=" + p.IsBuiltIn);
                    sb.AppendLine("Speed=" + p.WindowsPointerSpeed);
                    sb.AppendLine("Precision=" + p.EnhancePointerPrecision);
                    sb.AppendLine("SoftMult=" + p.SoftwareSensitivityMultiplier.ToString(System.Globalization.CultureInfo.InvariantCulture));
                    sb.AppendLine("HardwareDpi=" + p.HardwareDpiPreset);
                    sb.AppendLine("ScrollLines=" + p.WheelScrollLines);
                    sb.AppendLine("ScrollChars=" + p.WheelScrollChars);
                    sb.AppendLine("ScrollPage=" + p.ScrollOneScreenAtATime);
                    sb.AppendLine("RgbEffect=" + (int)p.RgbEffect);
                    sb.AppendLine("RgbPrimary=" + p.RgbPrimaryColorHex);
                    sb.AppendLine("RgbSecondary=" + p.RgbSecondaryColorHex);
                    sb.AppendLine("RgbSpeed=" + p.RgbSpeed);
                    sb.AppendLine("RgbBrightness=" + p.RgbBrightness);
                    sb.AppendLine("RgbDirection=" + p.RgbDirection);
                    sb.AppendLine("FloatingHud=" + p.EnableFloatingHud);
                    sb.AppendLine("SmartGestures=" + p.EnableSmartGestures);
                    sb.AppendLine("LongPressMs=" + p.LongPressDelayMs);
                    sb.AppendLine("Assoc=" + string.Join(";", p.AssociatedProcesses.ToArray()));

                    // Mappings
                    foreach (var kvp in p.ButtonMappings)
                    {
                        sb.AppendLine(FormatActionLine("Map", (int)kvp.Key, kvp.Value));
                    }
                    foreach (var kvp in p.DoubleClickMappings)
                    {
                        sb.AppendLine(FormatActionLine("DblMap", (int)kvp.Key, kvp.Value));
                    }
                    foreach (var kvp in p.LongPressMappings)
                    {
                        sb.AppendLine(FormatActionLine("LongMap", (int)kvp.Key, kvp.Value));
                    }
                    foreach (var kvp in p.ChordMappings)
                    {
                        sb.AppendLine(FormatActionLine("ChordMap", (int)kvp.Key, kvp.Value));
                    }
                    foreach (var kvp in p.ScrollGestures)
                    {
                        sb.AppendLine(string.Format("ScrollGest={0}|{1}", (int)kvp.Key, (int)kvp.Value));
                    }
                    sb.AppendLine("</PROFILE>");
                }

                File.WriteAllText(_storageFile, sb.ToString(), Encoding.UTF8);
            }
            catch (Exception ex)
            {
                Log("Failed to save profiles: " + ex.Message);
            }
        }

        public void LoadFromDisk()
        {
            try
            {
                if (!File.Exists(_storageFile)) return;

                string[] lines = File.ReadAllLines(_storageFile, Encoding.UTF8);
                if (lines.Length == 0 || !lines[0].StartsWith("[SPINBOT_PROFILES_V1]")) return;

                string activeId = "";
                List<Profile> loaded = new List<Profile>();
                Profile cur = null;

                foreach (var line in lines)
                {
                    string trimmed = line.Trim();
                    if (string.IsNullOrEmpty(trimmed)) continue;

                    if (trimmed.StartsWith("ActiveProfileId="))
                    {
                        activeId = trimmed.Substring("ActiveProfileId=".Length);
                    }
                    else if (trimmed == "<PROFILE>")
                    {
                        cur = new Profile();
                    }
                    else if (trimmed == "</PROFILE>")
                    {
                        if (cur != null)
                        {
                            loaded.Add(cur);
                            cur = null;
                        }
                    }
                    else if (cur != null)
                    {
                        int eq = trimmed.IndexOf('=');
                        if (eq > 0)
                        {
                            string key = trimmed.Substring(0, eq);
                            string val = trimmed.Substring(eq + 1);

                            switch (key)
                            {
                                case "Id": cur.Id = val; break;
                                case "Name": cur.Name = val; break;
                                case "Desc": cur.Description = val; break;
                                case "Color": cur.AccentColorHex = val; break;
                                case "BuiltIn": bool bi; if (bool.TryParse(val, out bi)) cur.IsBuiltIn = bi; break;
                                case "Speed": int sp; if (int.TryParse(val, out sp)) cur.WindowsPointerSpeed = sp; break;
                                case "Precision": bool pr; if (bool.TryParse(val, out pr)) cur.EnhancePointerPrecision = pr; break;
                                case "SoftMult": double sm; if (double.TryParse(val, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out sm)) cur.SoftwareSensitivityMultiplier = sm; break;
                                case "HardwareDpi": int dp; if (int.TryParse(val, out dp)) cur.HardwareDpiPreset = dp; break;
                                case "ScrollLines": int sl; if (int.TryParse(val, out sl)) cur.WheelScrollLines = Math.Max(1, Math.Min(20, sl)); break;
                                case "ScrollChars": int sc; if (int.TryParse(val, out sc)) cur.WheelScrollChars = Math.Max(1, Math.Min(20, sc)); break;
                                case "ScrollPage": bool spg; if (bool.TryParse(val, out spg)) cur.ScrollOneScreenAtATime = spg; break;
                                case "RgbEffect": int eff; if (int.TryParse(val, out eff)) cur.RgbEffect = (RgbLightingEffect)eff; break;
                                case "RgbPrimary": cur.RgbPrimaryColorHex = val; break;
                                case "RgbSecondary": cur.RgbSecondaryColorHex = val; break;
                                case "RgbSpeed": int spd; if (int.TryParse(val, out spd)) cur.RgbSpeed = spd; break;
                                case "RgbBrightness": int brt; if (int.TryParse(val, out brt)) cur.RgbBrightness = brt; break;
                                case "RgbDirection": int dir; if (int.TryParse(val, out dir)) cur.RgbDirection = dir; break;
                                case "FloatingHud": bool fh; if (bool.TryParse(val, out fh)) cur.EnableFloatingHud = fh; break;
                                case "SmartGestures": bool sg; if (bool.TryParse(val, out sg)) cur.EnableSmartGestures = sg; break;
                                case "LongPressMs": int lpm; if (int.TryParse(val, out lpm)) cur.LongPressDelayMs = Math.Max(200, Math.Min(1500, lpm)); break;
                                case "Assoc":
                                    cur.AssociatedProcesses.Clear();
                                    if (!string.IsNullOrEmpty(val))
                                    {
                                        cur.AssociatedProcesses.AddRange(val.Split(new char[] { ';' }, StringSplitOptions.RemoveEmptyEntries));
                                    }
                                    break;
                                case "Map":
                                    ParseMappingLine(cur.ButtonMappings, val);
                                    break;
                                case "DblMap":
                                    ParseMappingLine(cur.DoubleClickMappings, val);
                                    break;
                                case "LongMap":
                                    ParseMappingLine(cur.LongPressMappings, val);
                                    break;
                                case "ChordMap":
                                    ParseChordMappingLine(cur.ChordMappings, val);
                                    break;
                                case "ScrollGest":
                                    ParseScrollGestureLine(cur.ScrollGestures, val);
                                    break;
                            }
                        }
                    }
                }

                if (loaded.Count > 0)
                {
                    _profiles.Clear();
                    _profiles.AddRange(loaded);

                    var active = _profiles.Find(p => p.Id == activeId);
                    if (active == null) active = _profiles[0];
                    SetActiveProfile(active);
                    Log(string.Format("Loaded {0} profiles from disk.", _profiles.Count));
                }
            }
            catch (Exception ex)
            {
                Log("Failed to load profiles from disk: " + ex.Message);
            }
        }

        private static string EscapeField(string s)
        {
            return (s ?? "").Replace("|", "¦");
        }

        private static string UnescapeField(string s)
        {
            return (s ?? "").Replace("¦", "|");
        }

        private string FormatActionLine(string prefix, int keyInt, ActionDefinition a)
        {
            if (a == null) return "";
            return string.Format("{0}={1}|{2}|{3}|{4}|{5}|{6}|{7}|{8}|{9}|{10}",
                prefix, keyInt, (int)a.Category, EscapeField(a.ActionId), EscapeField(a.DisplayName),
                a.Ctrl, a.Alt, a.Shift, a.Win, a.VirtualKey, EscapeField(a.TargetParameter));
        }

        private bool TryParseActionParts(string data, out int keyInt, out ActionDefinition action)
        {
            keyInt = 0;
            action = null;
            string[] parts = data.Split('|');
            if (parts.Length < 10) return false;

            int catInt, vk;
            bool ctrl, alt, shift, win;

            if (int.TryParse(parts[0], out keyInt) &&
                int.TryParse(parts[1], out catInt) &&
                bool.TryParse(parts[4], out ctrl) &&
                bool.TryParse(parts[5], out alt) &&
                bool.TryParse(parts[6], out shift) &&
                bool.TryParse(parts[7], out win) &&
                int.TryParse(parts[8], out vk))
            {
                action = new ActionDefinition
                {
                    Category = (ActionCategory)catInt,
                    ActionId = UnescapeField(parts[2]),
                    DisplayName = UnescapeField(parts[3]),
                    Ctrl = ctrl,
                    Alt = alt,
                    Shift = shift,
                    Win = win,
                    VirtualKey = vk,
                    TargetParameter = UnescapeField(parts[9])
                };
                return true;
            }
            return false;
        }

        private void ParseMappingLine(Dictionary<PhysicalMouseButton, ActionDefinition> dict, string data)
        {
            int keyInt;
            ActionDefinition action;
            if (TryParseActionParts(data, out keyInt, out action))
            {
                dict[(PhysicalMouseButton)keyInt] = action;
            }
        }

        private void ParseChordMappingLine(Dictionary<ButtonChordType, ActionDefinition> dict, string data)
        {
            int keyInt;
            ActionDefinition action;
            if (TryParseActionParts(data, out keyInt, out action))
            {
                dict[(ButtonChordType)keyInt] = action;
            }
        }

        private void ParseScrollGestureLine(Dictionary<PhysicalMouseButton, ScrollGestureAction> dict, string data)
        {
            string[] parts = data.Split('|');
            if (parts.Length < 2) return;
            int btnInt, gestInt;
            if (int.TryParse(parts[0], out btnInt) && int.TryParse(parts[1], out gestInt))
            {
                dict[(PhysicalMouseButton)btnInt] = (ScrollGestureAction)gestInt;
            }
        }

        private void Log(string msg)
        {
            if (OnProfileManagerLog != null) OnProfileManagerLog(msg);
        }
    }
}
