using System;
using System.Collections.Generic;
using System.Threading;
using SpinBotControlCenter.Models;

namespace SpinBotControlCenter.Input
{
    public class MacroEngine
    {
        private readonly Dictionary<string, MacroDefinition> _macros;
        private CancellationTokenSource _cts;
        private bool _isRunning = false;

        public event Action<string, bool> OnMacroExecutionStateChanged;

        public bool IsRunning
        {
            get { return _isRunning; }
        }

        public MacroEngine()
        {
            _macros = new Dictionary<string, MacroDefinition>();
            LoadDefaultMacros();
        }

        private void LoadDefaultMacros()
        {
            AddOrUpdateMacro(MacroDefinition.CreateCopyPaste());
            AddOrUpdateMacro(MacroDefinition.CreateScreenshotSnip());
            AddOrUpdateMacro(MacroDefinition.CreateRapidFire());
            AddOrUpdateMacro(MacroDefinition.CreateAutoClicker());
            AddOrUpdateMacro(MacroDefinition.CreateSelectAllCopy());
            AddOrUpdateMacro(MacroDefinition.CreateShowDesktop());
        }

        public void AddOrUpdateMacro(MacroDefinition macro)
        {
            if (macro == null || string.IsNullOrEmpty(macro.Id)) return;
            _macros[macro.Id] = macro;
        }

        public void RemoveMacro(string macroId)
        {
            if (_macros.ContainsKey(macroId))
            {
                _macros.Remove(macroId);
            }
        }

        public MacroDefinition GetMacro(string macroId)
        {
            if (_macros.ContainsKey(macroId)) return _macros[macroId];
            return null;
        }

        public IEnumerable<MacroDefinition> GetAllMacros()
        {
            return _macros.Values;
        }

        public void ExecuteMacro(string macroId)
        {
            var macro = GetMacro(macroId);
            if (macro == null || macro.Steps.Count == 0) return;

            StopAllMacros();

            CancellationTokenSource localCts = new CancellationTokenSource();
            _cts = localCts;
            var token = localCts.Token;

            ThreadPool.QueueUserWorkItem(state =>
            {
                _isRunning = true;
                if (OnMacroExecutionStateChanged != null) OnMacroExecutionStateChanged(macro.Name, true);

                try
                {
                    int repeats = macro.PlaybackMode == MacroPlaybackMode.RepeatCount ? Math.Max(1, macro.RepeatCount) : 1;
                    for (int r = 0; r < repeats; r++)
                    {
                        if (token.IsCancellationRequested) break;

                        foreach (var step in macro.Steps)
                        {
                            if (token.IsCancellationRequested) break;

                            switch (step.ActionType)
                            {
                                case MacroActionType.Delay:
                                    token.WaitHandle.WaitOne(Math.Max(5, step.DelayMilliseconds));
                                    break;

                                case MacroActionType.KeyDown:
                                    InputSimulator.SendKey((ushort)step.KeyCode, true);
                                    break;

                                case MacroActionType.KeyUp:
                                    InputSimulator.SendKey((ushort)step.KeyCode, false);
                                    break;

                                case MacroActionType.KeyPress:
                                    InputSimulator.SendKeyTap((ushort)step.KeyCode, Math.Max(15, step.DelayMilliseconds));
                                    break;

                                case MacroActionType.MouseDown:
                                    if (step.MouseButton == 1) InputSimulator.SendMouseClick(0x0002, 0, 0);
                                    else if (step.MouseButton == 2) InputSimulator.SendMouseClick(0x0008, 0, 0);
                                    else if (step.MouseButton == 3) InputSimulator.SendMouseClick(0x0020, 0, 0);
                                    break;

                                case MacroActionType.MouseUp:
                                    if (step.MouseButton == 1) InputSimulator.SendMouseClick(0, 0x0004, 0);
                                    else if (step.MouseButton == 2) InputSimulator.SendMouseClick(0, 0x0010, 0);
                                    else if (step.MouseButton == 3) InputSimulator.SendMouseClick(0, 0x0040, 0);
                                    break;

                                case MacroActionType.MouseClick:
                                    if (step.MouseButton == 1)
                                        InputSimulator.SendMouseClick(0x0002, 0x0004);
                                    else if (step.MouseButton == 2)
                                        InputSimulator.SendMouseClick(0x0008, 0x0010);
                                    else if (step.MouseButton == 3)
                                        InputSimulator.SendMouseClick(0x0020, 0x0040);
                                    if (step.DelayMilliseconds > 0) token.WaitHandle.WaitOne(step.DelayMilliseconds);
                                    break;
                            }
                        }
                    }
                }
                catch { }
                finally
                {
                    _isRunning = false;
                    if (OnMacroExecutionStateChanged != null) OnMacroExecutionStateChanged(macro.Name, false);
                    localCts.Dispose();
                }
            });
        }

        public void StopAllMacros()
        {
            if (_cts != null)
            {
                try { _cts.Cancel(); } catch { }
                _cts = null;
            }
            _isRunning = false;
        }
    }
}
