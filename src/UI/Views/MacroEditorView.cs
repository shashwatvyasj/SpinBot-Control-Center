using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using SpinBotControlCenter.Input;
using SpinBotControlCenter.Models;

namespace SpinBotControlCenter.UI.Views
{
    public class MacroEditorView : UserControl
    {
        private readonly MacroEngine _macroEngine;
        private readonly Action<string> _navCallback;

        private StackPanel _macroListStack;
        private StackPanel _timelineStack;
        private TextBox _tbMacroName;
        private ComboBox _cbPlaybackMode;
        private TextBox _tbRepeatCount;
        private MacroDefinition _selectedMacro;
        private TextBlock _tbExecutionStatus;

        // Action Builder Controls
        private ComboBox _cbKeySelector;
        private ComboBox _cbKeyType;
        private ComboBox _cbMouseButtonSelector;
        private TextBox _tbDelayInput;

        public MacroEditorView(MacroEngine macroEngine, Action<string> navCallback)
        {
            _macroEngine = macroEngine;
            _navCallback = navCallback;

            BuildUI();

            _macroEngine.OnMacroExecutionStateChanged += (name, isRunning) =>
            {
                Dispatcher.Invoke((Action)(() =>
                {
                    if (_tbExecutionStatus != null)
                    {
                        if (isRunning)
                        {
                            _tbExecutionStatus.Text = "Status: Executing '" + name + "'...";
                            _tbExecutionStatus.Foreground = ThemeColors.AccentGreenBrush;
                        }
                        else
                        {
                            _tbExecutionStatus.Text = "Status: Ready";
                            _tbExecutionStatus.Foreground = ThemeColors.TextMutedBrush;
                        }
                    }
                }));
            };
        }

        private void BuildUI()
        {
            var grid = new Grid { Margin = new Thickness(32, 24, 32, 28) };
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            // Title
            var titleStack = new StackPanel();
            titleStack.Children.Add(UiHelper.CreateTitle("Macro Studio"));
            titleStack.Children.Add(UiHelper.CreateSubtitle("Beginner-friendly visual sequence builder for automated combos, rapid-fire clicks, and productivity shortcuts"));
            grid.Children.Add(titleStack);

            // Two-column layout: Macro list on Left (260px), Timeline & Action Builder on Right
            var contentGrid = new Grid { Margin = new Thickness(0, 6, 0, 0) };
            contentGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(270) });
            contentGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            Grid.SetRow(contentGrid, 1);

            // 1. Left List Card
            var leftCard = UiHelper.CreateCard(12, new Thickness(16));
            var leftStack = new StackPanel();

            var newBtn = UiHelper.CreatePrimaryButton("+ New Blank Macro", CreateNewMacro, double.NaN, 36);
            newBtn.Margin = new Thickness(0, 0, 0, 14);
            leftStack.Children.Add(newBtn);

            leftStack.Children.Add(new TextBlock
            {
                Text = "SAVED MACROS",
                FontSize = 10,
                FontWeight = FontWeights.Bold,
                Foreground = ThemeColors.TextMutedBrush,
                Margin = new Thickness(2, 0, 0, 8)
            });

            var listScroll = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Height = 480 };
            _macroListStack = new StackPanel();
            listScroll.Content = _macroListStack;
            leftStack.Children.Add(listScroll);

            leftCard.Child = leftStack;
            contentGrid.Children.Add(leftCard);

            // 2. Right Editor Card
            var rightCard = UiHelper.CreateCard(12, new Thickness(22));
            rightCard.Margin = new Thickness(18, 0, 0, 0);
            var rightScroll = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            var rightStack = new StackPanel();

            // Quick Templates Bar (1-Click Creation for Beginners)
            var tplCard = new Border
            {
                Background = ThemeColors.SubtlePanelGlassBrush,
                BorderBrush = ThemeColors.DefaultGlassBorderBrush,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(14, 10, 14, 10),
                Margin = new Thickness(0, 0, 0, 16)
            };
            var tplStack = new StackPanel();
            tplStack.Children.Add(new TextBlock
            {
                Text = "QUICK TEMPLATES (CLICK TO INSTANTLY ADD PRE-BUILT MACRO):",
                FontSize = 10,
                FontWeight = FontWeights.Bold,
                Foreground = ThemeColors.AccentCyanBrush,
                Margin = new Thickness(0, 0, 0, 8)
            });
            var tplBtns = new WrapPanel();
            tplBtns.Children.Add(CreateTemplateChip("Rapid Fire (3x)", () => AddTemplate(MacroDefinition.CreateRapidFire())));
            tplBtns.Children.Add(CreateTemplateChip("Auto Clicker (10x)", () => AddTemplate(MacroDefinition.CreateAutoClicker())));
            tplBtns.Children.Add(CreateTemplateChip("Copy & Paste", () => AddTemplate(MacroDefinition.CreateCopyPaste())));
            tplBtns.Children.Add(CreateTemplateChip("Select All + Copy", () => AddTemplate(MacroDefinition.CreateSelectAllCopy())));
            tplBtns.Children.Add(CreateTemplateChip("Screen Snip (Win+Shift+S)", () => AddTemplate(MacroDefinition.CreateScreenshotSnip())));
            tplBtns.Children.Add(CreateTemplateChip("Show Desktop (Win+D)", () => AddTemplate(MacroDefinition.CreateShowDesktop())));
            tplStack.Children.Add(tplBtns);
            tplCard.Child = tplStack;
            rightStack.Children.Add(tplCard);

            // Macro Header Row (Name, Execution Status, Test, Delete)
            var headerRow = new Grid { Margin = new Thickness(0, 0, 0, 14) };
            headerRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            headerRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var nameStack = new StackPanel();
            nameStack.Children.Add(new TextBlock { Text = "Macro Name:", FontSize = 11, Foreground = ThemeColors.TextMutedBrush, Margin = new Thickness(0, 0, 0, 4) });

            _tbMacroName = new TextBox
            {
                FontSize = 15,
                FontWeight = FontWeights.Bold,
                Padding = new Thickness(8, 6, 8, 6)
            };
            UiHelper.StyleInputControl(_tbMacroName);
            _tbMacroName.TextChanged += (s, e) =>
            {
                if (_selectedMacro != null)
                {
                    _selectedMacro.Name = _tbMacroName.Text;
                    RefreshMacroList();
                }
            };
            nameStack.Children.Add(_tbMacroName);
            headerRow.Children.Add(nameStack);

            // Test & Action Buttons
            var actionBtns = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(16, 0, 0, 0) };
            actionBtns.Children.Add(UiHelper.CreatePrimaryButton("Test Run", RunTestMacro, 105, 34));
            actionBtns.Children.Add(new Border { Width = 8 });
            actionBtns.Children.Add(UiHelper.CreateSecondaryButton("Stop", () => _macroEngine.StopAllMacros(), 70, 34));
            actionBtns.Children.Add(new Border { Width = 8 });
            actionBtns.Children.Add(UiHelper.CreateSecondaryButton("Delete", DeleteCurrentMacro, 75, 34));
            Grid.SetColumn(actionBtns, 1);
            headerRow.Children.Add(actionBtns);
            rightStack.Children.Add(headerRow);

            // Status Text
            _tbExecutionStatus = new TextBlock
            {
                Text = "Status: Ready",
                FontSize = 11,
                Foreground = ThemeColors.TextMutedBrush,
                Margin = new Thickness(2, 0, 0, 12)
            };
            rightStack.Children.Add(_tbExecutionStatus);

            // Playback Options Row
            var optRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 16) };
            optRow.Children.Add(new TextBlock { Text = "Playback Mode:", FontSize = 12, Foreground = ThemeColors.TextSecondaryBrush, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) });

            _cbPlaybackMode = new ComboBox
            {
                Width = 140,
                Height = 28,
                Background = ThemeColors.CardHoverBrush,
                Foreground = ThemeColors.TextPrimaryBrush
            };
            _cbPlaybackMode.Items.Add("Play Once");
            _cbPlaybackMode.Items.Add("Repeat Count");
            _cbPlaybackMode.Items.Add("Loop While Held");
            _cbPlaybackMode.SelectedIndex = 0;
            _cbPlaybackMode.SelectionChanged += (s, e) =>
            {
                if (_selectedMacro != null)
                {
                    _selectedMacro.PlaybackMode = (MacroPlaybackMode)(_cbPlaybackMode.SelectedIndex + 1);
                }
            };
            optRow.Children.Add(_cbPlaybackMode);

            optRow.Children.Add(new TextBlock { Text = "Repeat Count:", FontSize = 12, Foreground = ThemeColors.TextSecondaryBrush, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(16, 0, 8, 0) });
            _tbRepeatCount = new TextBox { Text = "1", Width = 48, Height = 28, VerticalContentAlignment = VerticalAlignment.Center, Background = ThemeColors.CardHoverBrush, Foreground = ThemeColors.TextPrimaryBrush, BorderBrush = ThemeColors.BorderBrush, TextAlignment = TextAlignment.Center };
            _tbRepeatCount.TextChanged += (s, e) =>
            {
                int c;
                if (_selectedMacro != null && int.TryParse(_tbRepeatCount.Text, out c))
                {
                    _selectedMacro.RepeatCount = Math.Max(1, Math.Min(100, c));
                }
            };
            optRow.Children.Add(_tbRepeatCount);
            rightStack.Children.Add(optRow);

            // 3. Interactive Action Creator Box (Beginner-Friendly Dropdowns & Add Buttons)
            var addBox = new Border
            {
                Background = ThemeColors.SubtlePanelGlassBrush,
                BorderBrush = ThemeColors.DefaultGlassBorderBrush,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(14, 12, 14, 12),
                Margin = new Thickness(0, 0, 0, 16)
            };
            var addBoxStack = new StackPanel();
            addBoxStack.Children.Add(new TextBlock
            {
                Text = "ADD NEW ACTION TO TIMELINE:",
                FontSize = 10,
                FontWeight = FontWeights.Bold,
                Foreground = ThemeColors.AccentCyanBrush,
                Margin = new Thickness(0, 0, 0, 10)
            });

            // Action Creators in 3 Columns
            var creatorGrid = new Grid();
            creatorGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            creatorGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            creatorGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            // Column 1: Add Key
            var keyStack = new StackPanel { Margin = new Thickness(0, 0, 8, 0) };
            keyStack.Children.Add(new TextBlock { Text = "Keyboard Key:", FontSize = 11, Foreground = ThemeColors.TextMutedBrush, Margin = new Thickness(0, 0, 0, 4) });

            _cbKeySelector = new ComboBox { Height = 28, Margin = new Thickness(0, 0, 0, 6) };
            PopulateKeySelector(_cbKeySelector);
            keyStack.Children.Add(_cbKeySelector);

            _cbKeyType = new ComboBox { Height = 28, Margin = new Thickness(0, 0, 0, 8) };
            _cbKeyType.Items.Add("Key Tap (Press & Release)");
            _cbKeyType.Items.Add("Key Down (Hold)");
            _cbKeyType.Items.Add("Key Up (Release)");
            _cbKeyType.SelectedIndex = 0;
            keyStack.Children.Add(_cbKeyType);

            keyStack.Children.Add(UiHelper.CreateSecondaryButton("+ Add Key Action", AddSelectedKeyAction, double.NaN, 28));
            creatorGrid.Children.Add(keyStack);

            // Column 2: Add Mouse Click
            var mouseStack = new StackPanel { Margin = new Thickness(8, 0, 8, 0) };
            mouseStack.Children.Add(new TextBlock { Text = "Mouse Button:", FontSize = 11, Foreground = ThemeColors.TextMutedBrush, Margin = new Thickness(0, 0, 0, 4) });

            _cbMouseButtonSelector = new ComboBox { Height = 28, Margin = new Thickness(0, 0, 0, 6) };
            _cbMouseButtonSelector.Items.Add("Left Click (Button 1)");
            _cbMouseButtonSelector.Items.Add("Right Click (Button 2)");
            _cbMouseButtonSelector.Items.Add("Middle Click (Button 3)");
            _cbMouseButtonSelector.SelectedIndex = 0;
            mouseStack.Children.Add(_cbMouseButtonSelector);

            mouseStack.Children.Add(new Border { Height = 28, Margin = new Thickness(0, 0, 0, 8) }); // spacer

            mouseStack.Children.Add(UiHelper.CreateSecondaryButton("+ Add Mouse Click", AddSelectedMouseAction, double.NaN, 28));
            Grid.SetColumn(mouseStack, 1);
            creatorGrid.Children.Add(mouseStack);

            // Column 3: Add Delay
            var delayStack = new StackPanel { Margin = new Thickness(8, 0, 0, 0) };
            delayStack.Children.Add(new TextBlock { Text = "Pause / Delay (ms):", FontSize = 11, Foreground = ThemeColors.TextMutedBrush, Margin = new Thickness(0, 0, 0, 4) });

            _tbDelayInput = new TextBox { Text = "100", Height = 28, VerticalContentAlignment = VerticalAlignment.Center, Background = ThemeColors.CardHoverBrush, Foreground = ThemeColors.TextPrimaryBrush, BorderBrush = ThemeColors.BorderBrush, Margin = new Thickness(0, 0, 0, 6) };
            delayStack.Children.Add(_tbDelayInput);

            // Quick delay presets
            var presetRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 8) };
            presetRow.Children.Add(CreateMiniChip("25ms", () => _tbDelayInput.Text = "25"));
            presetRow.Children.Add(CreateMiniChip("50ms", () => _tbDelayInput.Text = "50"));
            presetRow.Children.Add(CreateMiniChip("100ms", () => _tbDelayInput.Text = "100"));
            presetRow.Children.Add(CreateMiniChip("500ms", () => _tbDelayInput.Text = "500"));
            delayStack.Children.Add(presetRow);

            delayStack.Children.Add(UiHelper.CreateSecondaryButton("+ Add Delay", AddDelayAction, double.NaN, 28));
            Grid.SetColumn(delayStack, 2);
            creatorGrid.Children.Add(delayStack);

            addBoxStack.Children.Add(creatorGrid);
            addBox.Child = addBoxStack;
            rightStack.Children.Add(addBox);

            // 4. Timeline Steps Header
            rightStack.Children.Add(new TextBlock
            {
                Text = "ACTION SEQUENCE TIMELINE:",
                FontSize = 10,
                FontWeight = FontWeights.Bold,
                Foreground = ThemeColors.TextMutedBrush,
                Margin = new Thickness(2, 0, 0, 8)
            });

            _timelineStack = new StackPanel();
            rightStack.Children.Add(_timelineStack);

            rightScroll.Content = rightStack;
            rightCard.Child = rightScroll;
            Grid.SetColumn(rightCard, 1);
            contentGrid.Children.Add(rightCard);

            grid.Children.Add(contentGrid);
            this.Content = grid;

            RefreshMacroList();
            SelectFirstMacro();
        }

        private Button CreateTemplateChip(string title, Action onClick)
        {
            var btn = new Button
            {
                Content = "+ " + title,
                Background = ThemeColors.CardHoverBrush,
                Foreground = ThemeColors.AccentCyanBrush,
                FontSize = 11,
                FontWeight = FontWeights.SemiBold,
                BorderBrush = ThemeColors.BorderBrush,
                BorderThickness = new Thickness(1),
                Padding = new Thickness(10, 4, 10, 4),
                Margin = new Thickness(0, 0, 8, 6),
                Cursor = System.Windows.Input.Cursors.Hand
            };
            btn.Click += (s, e) => onClick();
            return btn;
        }

        private TextBlock CreateMiniChip(string label, Action onClick)
        {
            var tb = new TextBlock
            {
                Text = label,
                FontSize = 10,
                Foreground = ThemeColors.AccentCyanBrush,
                Cursor = System.Windows.Input.Cursors.Hand,
                Margin = new Thickness(0, 0, 8, 0)
            };
            tb.MouseLeftButtonDown += (s, e) => onClick();
            return tb;
        }

        private void PopulateKeySelector(ComboBox cb)
        {
            // Letters A-Z
            for (char c = 'A'; c <= 'Z'; c++)
            {
                cb.Items.Add(new KeyItem { Name = "Key " + c, Vk = (ushort)c });
            }
            // Numbers 0-9
            for (char c = '0'; c <= '9'; c++)
            {
                cb.Items.Add(new KeyItem { Name = "Number " + c, Vk = (ushort)c });
            }
            // Function Keys F1-F12
            for (int f = 1; f <= 12; f++)
            {
                cb.Items.Add(new KeyItem { Name = "F" + f, Vk = (ushort)(0x70 + (f - 1)) });
            }
            // Essential Keys
            cb.Items.Add(new KeyItem { Name = "Spacebar", Vk = 0x20 });
            cb.Items.Add(new KeyItem { Name = "Enter / Return", Vk = 0x0D });
            cb.Items.Add(new KeyItem { Name = "Escape", Vk = 0x1B });
            cb.Items.Add(new KeyItem { Name = "Tab", Vk = 0x09 });
            cb.Items.Add(new KeyItem { Name = "Backspace", Vk = 0x08 });
            cb.Items.Add(new KeyItem { Name = "Delete", Vk = 0x2E });
            cb.Items.Add(new KeyItem { Name = "Left Ctrl", Vk = 0x11 });
            cb.Items.Add(new KeyItem { Name = "Left Shift", Vk = 0x10 });
            cb.Items.Add(new KeyItem { Name = "Left Alt", Vk = 0x12 });
            cb.Items.Add(new KeyItem { Name = "Windows Key", Vk = 0x5B });
            cb.Items.Add(new KeyItem { Name = "Arrow Up", Vk = 0x26 });
            cb.Items.Add(new KeyItem { Name = "Arrow Down", Vk = 0x28 });
            cb.Items.Add(new KeyItem { Name = "Arrow Left", Vk = 0x25 });
            cb.Items.Add(new KeyItem { Name = "Arrow Right", Vk = 0x27 });

            cb.SelectedIndex = 0;
        }

        private class KeyItem
        {
            public string Name { get; set; }
            public ushort Vk { get; set; }
            public override string ToString() { return Name; }
        }

        private void AddSelectedKeyAction()
        {
            if (_selectedMacro == null) return;
            var item = _cbKeySelector.SelectedItem as KeyItem;
            if (item == null) return;

            int typeIdx = _cbKeyType.SelectedIndex;
            if (typeIdx == 0) // Tap
            {
                _selectedMacro.Steps.Add(MacroItem.CreateKeyPress(item.Vk, item.Name, 25));
            }
            else if (typeIdx == 1) // Down
            {
                _selectedMacro.Steps.Add(MacroItem.CreateKeyDown(item.Vk, item.Name));
            }
            else // Up
            {
                _selectedMacro.Steps.Add(MacroItem.CreateKeyUp(item.Vk, item.Name));
            }

            RefreshTimelineSteps();
            RefreshMacroList();
        }

        private void AddSelectedMouseAction()
        {
            if (_selectedMacro == null) return;
            int btn = _cbMouseButtonSelector.SelectedIndex + 1;
            _selectedMacro.Steps.Add(MacroItem.CreateMouseClick(btn, 25));
            RefreshTimelineSteps();
            RefreshMacroList();
        }

        private void AddDelayAction()
        {
            if (_selectedMacro == null) return;
            int ms;
            if (!int.TryParse(_tbDelayInput.Text, out ms) || ms <= 0) ms = 100;
            _selectedMacro.Steps.Add(MacroItem.CreateDelay(ms));
            RefreshTimelineSteps();
            RefreshMacroList();
        }

        private void AddTemplate(MacroDefinition tpl)
        {
            tpl.Id = Guid.NewGuid().ToString("N");
            _macroEngine.AddOrUpdateMacro(tpl);
            SelectMacro(tpl);
        }

        private void RefreshMacroList()
        {
            _macroListStack.Children.Clear();
            foreach (var m in _macroEngine.GetAllMacros())
            {
                _macroListStack.Children.Add(CreateMacroListItem(m));
            }
        }

        private Border CreateMacroListItem(MacroDefinition macro)
        {
            bool isSel = (_selectedMacro != null && _selectedMacro.Id == macro.Id);
            var card = UiHelper.CreateInteractiveCard(6, new Thickness(12, 10, 12, 10), () =>
            {
                SelectMacro(macro);
            });
            card.Margin = new Thickness(0, 0, 0, 8);

            if (isSel)
            {
                card.BorderBrush = ThemeColors.AccentCyanBrush;
                card.Background = ThemeColors.CardActiveBrush;
            }

            var stack = new StackPanel();
            stack.Children.Add(new TextBlock
            {
                Text = macro.Name,
                FontSize = 13,
                FontWeight = FontWeights.Bold,
                Foreground = ThemeColors.TextPrimaryBrush,
                Margin = new Thickness(0, 0, 0, 2)
            });

            stack.Children.Add(new TextBlock
            {
                Text = string.Format("{0} steps | {1}", macro.Steps.Count, macro.PlaybackMode),
                FontSize = 11,
                Foreground = ThemeColors.TextMutedBrush
            });

            card.Child = stack;
            return card;
        }

        private void SelectMacro(MacroDefinition macro)
        {
            _selectedMacro = macro;
            if (macro != null)
            {
                _tbMacroName.Text = macro.Name;
                _cbPlaybackMode.SelectedIndex = (int)macro.PlaybackMode - 1;
                _tbRepeatCount.Text = macro.RepeatCount.ToString();
                RefreshTimelineSteps();
            }
            RefreshMacroList();
        }

        private void SelectFirstMacro()
        {
            foreach (var m in _macroEngine.GetAllMacros())
            {
                SelectMacro(m);
                break;
            }
        }

        private void RefreshTimelineSteps()
        {
            _timelineStack.Children.Clear();
            if (_selectedMacro == null) return;

            if (_selectedMacro.Steps.Count == 0)
            {
                _timelineStack.Children.Add(new TextBlock
                {
                    Text = "No steps in this macro yet. Use the 'Add New Action' box above to add keystrokes, mouse clicks, or delays.",
                    FontSize = 12,
                    Foreground = ThemeColors.TextMutedBrush,
                    Margin = new Thickness(4, 10, 0, 10)
                });
                return;
            }

            for (int i = 0; i < _selectedMacro.Steps.Count; i++)
            {
                int index = i;
                var step = _selectedMacro.Steps[i];
                _timelineStack.Children.Add(CreateTimelineStepRow(index, step));
            }
        }

        private Border CreateTimelineStepRow(int index, MacroItem step)
        {
            var rowCard = UiHelper.CreateCard(6, new Thickness(12, 8, 12, 8));
            rowCard.Margin = new Thickness(0, 0, 0, 6);

            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(40) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(90) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            // Step Number
            var numTb = new TextBlock
            {
                Text = "#" + (index + 1),
                FontSize = 11,
                FontWeight = FontWeights.Bold,
                Foreground = ThemeColors.TextMutedBrush,
                VerticalAlignment = VerticalAlignment.Center
            };
            grid.Children.Add(numTb);

            // Step Type Pill
            string typeLabel;
            SolidColorBrush badgeBg;
            SolidColorBrush badgeFg;

            if (step.ActionType == MacroActionType.Delay)
            {
                typeLabel = "WAIT";
                badgeBg = new SolidColorBrush(Color.FromArgb(40, 245, 158, 11));
                badgeFg = ThemeColors.AccentAmberBrush;
            }
            else if (step.ActionType == MacroActionType.MouseClick || step.ActionType == MacroActionType.MouseDown || step.ActionType == MacroActionType.MouseUp)
            {
                typeLabel = "MOUSE";
                badgeBg = new SolidColorBrush(Color.FromArgb(40, 0, 229, 255));
                badgeFg = ThemeColors.AccentCyanBrush;
            }
            else
            {
                typeLabel = "KEY";
                badgeBg = new SolidColorBrush(Color.FromArgb(40, 16, 185, 129));
                badgeFg = ThemeColors.AccentGreenBrush;
            }

            var typeBadge = UiHelper.CreateBadge(typeLabel, badgeBg, badgeFg, 10);
            Grid.SetColumn(typeBadge, 1);
            grid.Children.Add(typeBadge);

            // Step Description
            var descTb = new TextBlock
            {
                Text = step.ToString(),
                FontSize = 13,
                FontWeight = FontWeights.SemiBold,
                Foreground = ThemeColors.TextPrimaryBrush,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(10, 0, 0, 0)
            };
            Grid.SetColumn(descTb, 2);
            grid.Children.Add(descTb);

            // Reorder & Delete Buttons
            var btns = new StackPanel { Orientation = Orientation.Horizontal };
            if (index > 0)
            {
                var upBtn = UiHelper.CreateSecondaryButton("↑", () => MoveStep(index, -1), 28, 24);
                upBtn.Margin = new Thickness(0, 0, 4, 0);
                btns.Children.Add(upBtn);
            }
            if (index < _selectedMacro.Steps.Count - 1)
            {
                var downBtn = UiHelper.CreateSecondaryButton("↓", () => MoveStep(index, 1), 28, 24);
                downBtn.Margin = new Thickness(0, 0, 4, 0);
                btns.Children.Add(downBtn);
            }
            var delBtn = UiHelper.CreateSecondaryButton("✕", () => DeleteStep(index), 28, 24);
            btns.Children.Add(delBtn);

            Grid.SetColumn(btns, 3);
            grid.Children.Add(btns);

            rowCard.Child = grid;
            return rowCard;
        }

        private void MoveStep(int index, int delta)
        {
            if (_selectedMacro == null) return;
            int newIdx = index + delta;
            if (newIdx >= 0 && newIdx < _selectedMacro.Steps.Count)
            {
                var temp = _selectedMacro.Steps[index];
                _selectedMacro.Steps[index] = _selectedMacro.Steps[newIdx];
                _selectedMacro.Steps[newIdx] = temp;
                RefreshTimelineSteps();
            }
        }

        private void DeleteStep(int index)
        {
            if (_selectedMacro != null && index >= 0 && index < _selectedMacro.Steps.Count)
            {
                _selectedMacro.Steps.RemoveAt(index);
                RefreshTimelineSteps();
                RefreshMacroList();
            }
        }

        private void CreateNewMacro()
        {
            var m = new MacroDefinition { Name = "New Custom Macro" };
            m.Steps.Add(MacroItem.CreateKeyPress(0x45, "Key E", 25));
            m.Steps.Add(MacroItem.CreateDelay(50));
            m.Steps.Add(MacroItem.CreateKeyPress(0x51, "Key Q", 25));
            _macroEngine.AddOrUpdateMacro(m);
            SelectMacro(m);
        }

        private void DeleteCurrentMacro()
        {
            if (_selectedMacro != null)
            {
                _macroEngine.RemoveMacro(_selectedMacro.Id);
                _selectedMacro = null;
                RefreshMacroList();
                SelectFirstMacro();
            }
        }

        private void RunTestMacro()
        {
            if (_selectedMacro != null)
            {
                _macroEngine.ExecuteMacro(_selectedMacro.Id);
            }
        }
    }
}
