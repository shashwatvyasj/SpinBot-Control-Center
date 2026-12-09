using System;
using System.Collections.Generic;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Microsoft.Win32;
using SpinBotControlCenter.Input;
using SpinBotControlCenter.Models;
using SpinBotControlCenter.Profiles;
using SpinBotControlCenter.UI.Controls;

namespace SpinBotControlCenter.UI.Views
{
    public class ButtonCustomizationView : UserControl
    {
        private enum StudioTab
        {
            SingleClick = 0,
            DoubleClick = 1,
            LongPress = 2,
            HoldScroll = 3,
            Chords = 4
        }

        private readonly ProfileManager _profileManager;
        private readonly MacroEngine _macroEngine;
        private readonly FloatingHudWindow _floatingHud;
        private readonly Action<string> _navCallback;

        private MouseDiagram _mouseDiagram;
        private TextBlock _tbSelectedButtonTitle;
        private TextBlock _tbCurrentActionDesc;
        private TextBlock _tbDiagramFooter;
        private WrapPanel _triggerBar;
        private WrapPanel _chordSelectorPanel;
        private WrapPanel _categoryTabsRow;
        private StackPanel _actionContentStack;
        private CheckBox _cbQuickHud;

        private readonly Dictionary<StudioTab, Button> _studioTabButtons = new Dictionary<StudioTab, Button>();
        private readonly Dictionary<ButtonChordType, Button> _chordButtons = new Dictionary<ButtonChordType, Button>();

        private StudioTab _activeStudioTab = StudioTab.SingleClick;
        private PhysicalMouseButton _currentButton = PhysicalMouseButton.SideButton1;
        private ButtonChordType _currentChord = ButtonChordType.BackPlusRight;
        private string _activeActionCategory = "shortcuts";

        public ButtonCustomizationView(
            ProfileManager profileManager,
            MacroEngine macroEngine,
            FloatingHudWindow floatingHud,
            Action<string> navCallback)
        {
            _profileManager = profileManager;
            _macroEngine = macroEngine;
            _floatingHud = floatingHud;
            _navCallback = navCallback;

            BuildUI();

            _profileManager.OnActiveProfileChanged += p =>
            {
                Dispatcher.BeginInvoke((Action)(() =>
                {
                    if (_mouseDiagram != null) _mouseDiagram.UpdateMappingLabels(p);
                    if (_cbQuickHud != null && p != null) _cbQuickHud.IsChecked = p.EnableFloatingHud;
                    RefreshView();
                }));
            };
        }

        private void BuildUI()
        {
            var grid = new Grid { Margin = new Thickness(32, 24, 32, 28) };
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            // Header Row: Title + Quick Floating HUD Toggle
            var headerGrid = new Grid();
            headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var titleStack = new StackPanel();
            titleStack.Children.Add(UiHelper.CreateTitle("Button & Gesture Studio"));
            titleStack.Children.Add(UiHelper.CreateSubtitle("Customize Single-Click, Double-Click, Long-Press, Hold+Scroll (Brightness/Volume), and 2-Button Chords"));
            headerGrid.Children.Add(titleStack);

            var hudPillCard = UiHelper.CreateCard(12, new Thickness(12, 8, 12, 8), new Thickness(12, 0, 0, 12));
            hudPillCard.VerticalAlignment = VerticalAlignment.Top;
            bool hudState = _profileManager.ActiveProfile != null ? _profileManager.ActiveProfile.EnableFloatingHud : true;
            _cbQuickHud = UiHelper.CreateToggle("Floating Glass HUD", hudState, isChecked =>
            {
                if (_floatingHud != null) _floatingHud.IsHudEnabled = isChecked;
                var p = _profileManager.ActiveProfile;
                if (p != null)
                {
                    p.EnableFloatingHud = isChecked;
                    _profileManager.SaveToDisk();
                }
            });
            hudPillCard.Child = _cbQuickHud;
            Grid.SetColumn(hudPillCard, 1);
            headerGrid.Children.Add(hudPillCard);

            grid.Children.Add(headerGrid);

            // Two-column layout: Diagram on Left, Multi-Trigger Config on Right
            var contentGrid = new Grid { Margin = new Thickness(0, 6, 0, 0) };
            contentGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(482) });
            contentGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            Grid.SetRow(contentGrid, 1);

            // 1. Left: Mouse Diagram Card
            var diagramCard = UiHelper.CreateCard(14, new Thickness(10));
            var diagContainer = new Grid();
            _mouseDiagram = new MouseDiagram();
            _mouseDiagram.HorizontalAlignment = HorizontalAlignment.Center;
            _mouseDiagram.VerticalAlignment = VerticalAlignment.Center;
            _mouseDiagram.UpdateMappingLabels(_profileManager.ActiveProfile);
            _mouseDiagram.OnButtonSelected += btn =>
            {
                _currentButton = btn;
                if (_activeStudioTab == StudioTab.Chords)
                {
                    SwitchStudioTab(StudioTab.SingleClick);
                }
                else
                {
                    RefreshView();
                }
            };
            diagContainer.Children.Add(_mouseDiagram);

            _tbDiagramFooter = new TextBlock
            {
                Text = "Back + Scroll = Volume  •  Forward + Scroll = Brightness",
                FontSize = 11,
                FontWeight = FontWeights.SemiBold,
                Foreground = ThemeColors.AccentCyanBrush,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Bottom,
                Margin = new Thickness(0, 0, 0, 10)
            };
            diagContainer.Children.Add(_tbDiagramFooter);

            diagramCard.Child = diagContainer;
            contentGrid.Children.Add(diagramCard);

            // 2. Right: Multi-Trigger Customization Panel
            var rightCard = UiHelper.CreateCard(14, new Thickness(22));
            rightCard.Margin = new Thickness(18, 0, 0, 16);
            var rightGrid = new Grid();
            rightGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Trigger tabs
            rightGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Title + Desc
            rightGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Chord selector (optional)
            rightGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Category tabs (optional)
            rightGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) }); // Scroll content

            // Trigger Mode Segmented Pills
            _triggerBar = new WrapPanel { Margin = new Thickness(0, 0, 0, 8) };
            AddStudioTabButton(StudioTab.SingleClick, "Single Click");
            AddStudioTabButton(StudioTab.DoubleClick, "Double Click");
            AddStudioTabButton(StudioTab.LongPress, "Long Press");
            AddStudioTabButton(StudioTab.HoldScroll, "Hold + Scroll");
            AddStudioTabButton(StudioTab.Chords, "2-Button Chords");
            rightGrid.Children.Add(_triggerBar);

            // Target Header + Current Assignment
            var targetStack = new StackPanel { Margin = new Thickness(0, 0, 0, 12) };
            _tbSelectedButtonTitle = new TextBlock
            {
                Text = "Side Button 1 (Back)",
                FontSize = 18,
                FontWeight = FontWeights.Bold,
                Foreground = ThemeColors.TextPrimaryBrush,
                Margin = new Thickness(0, 0, 0, 3)
            };
            targetStack.Children.Add(_tbSelectedButtonTitle);

            _tbCurrentActionDesc = new TextBlock
            {
                Text = "Current Assignment: Default",
                FontSize = 12,
                Foreground = ThemeColors.AccentCyanBrush,
                FontWeight = FontWeights.SemiBold,
                TextWrapping = TextWrapping.Wrap
            };
            targetStack.Children.Add(_tbCurrentActionDesc);
            Grid.SetRow(targetStack, 1);
            rightGrid.Children.Add(targetStack);

            // 2-Button Chord Selector Strip (shown only in Chords tab)
            _chordSelectorPanel = new WrapPanel { Margin = new Thickness(0, 0, 0, 12), Visibility = Visibility.Collapsed };
            AddChordSelector(ButtonChordType.BackPlusRight, "Back + Right");
            AddChordSelector(ButtonChordType.ForwardPlusRight, "Forward + Right");
            AddChordSelector(ButtonChordType.BackPlusForward, "Back + Forward");
            AddChordSelector(ButtonChordType.MiddlePlusRight, "Middle + Right");
            AddChordSelector(ButtonChordType.BackPlusMiddle, "Back + Middle");
            AddChordSelector(ButtonChordType.ForwardPlusMiddle, "Forward + Middle");
            Grid.SetRow(_chordSelectorPanel, 2);
            rightGrid.Children.Add(_chordSelectorPanel);

            // Category Tabs Row
            _categoryTabsRow = new WrapPanel { Margin = new Thickness(0, 0, 0, 8) };
            _categoryTabsRow.Children.Add(CreateCategoryTab("Shortcuts", () => SwitchActionCategory("shortcuts")));
            _categoryTabsRow.Children.Add(CreateCategoryTab("Productivity", () => SwitchActionCategory("productivity")));
            _categoryTabsRow.Children.Add(CreateCategoryTab("Mouse", () => SwitchActionCategory("mouse")));
            _categoryTabsRow.Children.Add(CreateCategoryTab("Macros", () => SwitchActionCategory("macros")));
            _categoryTabsRow.Children.Add(CreateCategoryTab("Launch App", () => SwitchActionCategory("launch")));
            _categoryTabsRow.Children.Add(CreateCategoryTab("Reset / Disable", () => SwitchActionCategory("default")));
            Grid.SetRow(_categoryTabsRow, 3);
            rightGrid.Children.Add(_categoryTabsRow);

            // Dynamic Content Area
            var actionScroll = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            _actionContentStack = new StackPanel();
            actionScroll.Content = _actionContentStack;
            Grid.SetRow(actionScroll, 4);
            rightGrid.Children.Add(actionScroll);

            rightCard.Child = rightGrid;
            Grid.SetColumn(rightCard, 1);
            contentGrid.Children.Add(rightCard);

            grid.Children.Add(contentGrid);
            this.Content = grid;

            SwitchStudioTab(StudioTab.SingleClick);
        }

        private void AddStudioTabButton(StudioTab tab, string title)
        {
            var btn = new Button
            {
                Content = title,
                Background = ThemeColors.DefaultGlassCardBrush,
                Foreground = ThemeColors.TextSecondaryBrush,
                FontSize = 11,
                FontWeight = FontWeights.SemiBold,
                BorderThickness = new Thickness(1),
                BorderBrush = ThemeColors.DefaultGlassBorderBrush,
                Padding = new Thickness(12, 6, 12, 6),
                Margin = new Thickness(0, 0, 6, 6),
                Cursor = Cursors.Hand
            };

            ControlTemplate tpl = new ControlTemplate(typeof(Button));
            FrameworkElementFactory b = new FrameworkElementFactory(typeof(Border));
            b.SetValue(Border.CornerRadiusProperty, new CornerRadius(14));
            b.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Button.BackgroundProperty));
            b.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Button.BorderBrushProperty));
            b.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Button.BorderThicknessProperty));
            b.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Button.PaddingProperty));
            FrameworkElementFactory p = new FrameworkElementFactory(typeof(ContentPresenter));
            p.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            p.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
            b.AppendChild(p);
            tpl.VisualTree = b;
            btn.Template = tpl;

            btn.Click += (s, e) => SwitchStudioTab(tab);
            _studioTabButtons[tab] = btn;
            _triggerBar.Children.Add(btn);
        }

        private void AddChordSelector(ButtonChordType chord, string label)
        {
            var btn = CreatePillToggleButton(label, () =>
            {
                _currentChord = chord;
                RefreshView();
            });
            btn.Margin = new Thickness(0, 0, 6, 6);
            _chordButtons[chord] = btn;
            _chordSelectorPanel.Children.Add(btn);
        }

        private Button CreatePillToggleButton(string text, Action onClick)
        {
            var btn = new Button
            {
                Content = text,
                Background = ThemeColors.DefaultGlassCardBrush,
                Foreground = ThemeColors.TextPrimaryBrush,
                FontSize = 11,
                FontWeight = FontWeights.SemiBold,
                BorderThickness = new Thickness(1),
                BorderBrush = ThemeColors.DefaultGlassBorderBrush,
                Padding = new Thickness(11, 5, 11, 5),
                Cursor = Cursors.Hand
            };

            ControlTemplate tpl = new ControlTemplate(typeof(Button));
            FrameworkElementFactory b = new FrameworkElementFactory(typeof(Border));
            b.SetValue(Border.CornerRadiusProperty, new CornerRadius(8));
            b.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Button.BackgroundProperty));
            b.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Button.BorderBrushProperty));
            b.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Button.BorderThicknessProperty));
            b.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Button.PaddingProperty));
            FrameworkElementFactory p = new FrameworkElementFactory(typeof(ContentPresenter));
            p.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            p.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
            b.AppendChild(p);
            tpl.VisualTree = b;
            btn.Template = tpl;

            btn.Click += (s, e) => { if (onClick != null) onClick(); };
            return btn;
        }

        private Button CreateCategoryTab(string title, Action onClick)
        {
            var btn = CreatePillToggleButton(title, onClick);
            btn.Margin = new Thickness(0, 0, 6, 6);
            return btn;
        }

        private void SwitchStudioTab(StudioTab tab)
        {
            _activeStudioTab = tab;

            foreach (var kvp in _studioTabButtons)
            {
                bool active = (kvp.Key == tab);
                kvp.Value.Background = active ? ThemeColors.CreateGlassCardBrush(Color.FromRgb(0x12, 0x45, 0x23), true) : ThemeColors.DefaultGlassCardBrush;
                kvp.Value.BorderBrush = active ? ThemeColors.HoverCyanBorderBrush : ThemeColors.DefaultGlassBorderBrush;
                kvp.Value.Foreground = active ? ThemeColors.AccentCyanBrush : ThemeColors.TextSecondaryBrush;
            }

            _chordSelectorPanel.Visibility = (tab == StudioTab.Chords) ? Visibility.Visible : Visibility.Collapsed;
            _categoryTabsRow.Visibility = (tab == StudioTab.HoldScroll) ? Visibility.Collapsed : Visibility.Visible;

            RefreshView();
        }

        private void SwitchActionCategory(string cat)
        {
            _activeActionCategory = cat;
            ShowCategoryActions(cat);
        }

        private void RefreshView()
        {
            var profile = _profileManager.ActiveProfile;
            UpdateDiagramFooter(profile);

            if (_activeStudioTab == StudioTab.HoldScroll)
            {
                _tbSelectedButtonTitle.Text = "Hold + Scroll Wheel Gestures";
                _tbCurrentActionDesc.Text = "Hold any thumb/middle button and roll the scroll wheel for instant Brightness, Volume, Zoom & more";
                RenderHoldScrollGestures();
                return;
            }

            if (_activeStudioTab == StudioTab.Chords)
            {
                foreach (var kvp in _chordButtons)
                {
                    bool sel = (kvp.Key == _currentChord);
                    kvp.Value.Background = sel ? ThemeColors.CreateGlassCardBrush(Color.FromRgb(0x12, 0x45, 0x23), true) : ThemeColors.DefaultGlassCardBrush;
                    kvp.Value.BorderBrush = sel ? ThemeColors.HoverCyanBorderBrush : ThemeColors.DefaultGlassBorderBrush;
                    kvp.Value.Foreground = sel ? ThemeColors.AccentCyanBrush : ThemeColors.TextSecondaryBrush;
                }

                _tbSelectedButtonTitle.Text = "2-Button Chord: " + GetChordFriendlyName(_currentChord);
                ActionDefinition chordAct = null;
                if (profile != null && profile.ChordMappings != null)
                {
                    profile.ChordMappings.TryGetValue(_currentChord, out chordAct);
                }
                _tbCurrentActionDesc.Text = chordAct != null && chordAct.Category != ActionCategory.Default
                    ? "Current Chord Action: " + chordAct.DisplayName + " (" + chordAct.Description + ")"
                    : "Current Chord Action: Not Assigned (Buttons act normally)";

                ShowCategoryActions(_activeActionCategory);
                return;
            }

            // SingleClick / DoubleClick / LongPress
            string modeLabel = _activeStudioTab == StudioTab.DoubleClick ? "Double-Click" :
                               (_activeStudioTab == StudioTab.LongPress ? "Long-Press" : "Single-Click");
            _tbSelectedButtonTitle.Text = GetButtonFriendlyName(_currentButton) + " • " + modeLabel;

            ActionDefinition current = GetCurrentModeAction(profile);
            if (current != null && current.Category != ActionCategory.Default)
            {
                _tbCurrentActionDesc.Text = "Assigned (" + modeLabel + "): " + current.DisplayName + " (" + current.Description + ")";
            }
            else if (_activeStudioTab == StudioTab.SingleClick)
            {
                _tbCurrentActionDesc.Text = "Assigned (Single-Click): Hardware Default";
            }
            else
            {
                _tbCurrentActionDesc.Text = "Assigned (" + modeLabel + "): Not Configured (Select an action below)";
            }

            ShowCategoryActions(_activeActionCategory);
        }

        private ActionDefinition GetCurrentModeAction(Profile profile)
        {
            if (profile == null) return null;
            ActionDefinition act = null;

            if (_activeStudioTab == StudioTab.SingleClick && profile.ButtonMappings != null)
                profile.ButtonMappings.TryGetValue(_currentButton, out act);
            else if (_activeStudioTab == StudioTab.DoubleClick && profile.DoubleClickMappings != null)
                profile.DoubleClickMappings.TryGetValue(_currentButton, out act);
            else if (_activeStudioTab == StudioTab.LongPress && profile.LongPressMappings != null)
                profile.LongPressMappings.TryGetValue(_currentButton, out act);

            return act;
        }

        private void UpdateDiagramFooter(Profile profile)
        {
            if (_tbDiagramFooter == null || profile == null || profile.ScrollGestures == null) return;
            ScrollGestureAction backG = profile.ScrollGestures.ContainsKey(PhysicalMouseButton.SideButton1)
                ? profile.ScrollGestures[PhysicalMouseButton.SideButton1] : ScrollGestureAction.None;
            ScrollGestureAction fwdG = profile.ScrollGestures.ContainsKey(PhysicalMouseButton.SideButton2)
                ? profile.ScrollGestures[PhysicalMouseButton.SideButton2] : ScrollGestureAction.None;

            _tbDiagramFooter.Text = string.Format("Back + Scroll: {0}   •   Forward + Scroll: {1}",
                GetScrollGestureName(backG), GetScrollGestureName(fwdG));
        }

        private void RenderHoldScrollGestures()
        {
            _actionContentStack.Children.Clear();
            var profile = _profileManager.ActiveProfile;
            if (profile == null) return;

            var holdButtons = new[]
            {
                new { Btn = PhysicalMouseButton.SideButton1, Title = "Hold Backward (Side 1) + Scroll Wheel" },
                new { Btn = PhysicalMouseButton.SideButton2, Title = "Hold Forward (Side 2) + Scroll Wheel" },
                new { Btn = PhysicalMouseButton.MiddleClick, Title = "Hold Middle Click + Scroll Wheel" }
            };

            var gestureOptions = new[]
            {
                new { Act = ScrollGestureAction.Volume, Label = "🔊 Volume" },
                new { Act = ScrollGestureAction.Brightness, Label = "☀ Brightness" },
                new { Act = ScrollGestureAction.HorizontalScroll, Label = "↔ H-Scroll" },
                new { Act = ScrollGestureAction.Zoom, Label = "🔍 Zoom" },
                new { Act = ScrollGestureAction.SwitchTabs, Label = "📑 Tabs" },
                new { Act = ScrollGestureAction.SwitchDesktops, Label = "🖥 Desktops" },
                new { Act = ScrollGestureAction.UndoRedo, Label = "↺ Undo/Redo" },
                new { Act = ScrollGestureAction.None, Label = "Off" }
            };

            foreach (var hb in holdButtons)
            {
                var card = UiHelper.CreateCard(12, new Thickness(16), new Thickness(0, 0, 0, 12));
                var stack = new StackPanel();

                ScrollGestureAction activeGest = ScrollGestureAction.None;
                if (profile.ScrollGestures != null && profile.ScrollGestures.ContainsKey(hb.Btn))
                {
                    activeGest = profile.ScrollGestures[hb.Btn];
                }

                var rowHeader = new Grid { Margin = new Thickness(0, 0, 0, 10) };
                rowHeader.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                rowHeader.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                rowHeader.Children.Add(new TextBlock
                {
                    Text = hb.Title,
                    FontSize = 13,
                    FontWeight = FontWeights.Bold,
                    Foreground = ThemeColors.TextPrimaryBrush
                });

                var badge = UiHelper.CreateBadge(GetScrollGestureName(activeGest), ThemeColors.CardActiveBrush, ThemeColors.AccentCyanBrush, 10);
                Grid.SetColumn(badge, 1);
                rowHeader.Children.Add(badge);
                stack.Children.Add(rowHeader);

                var wrap = new WrapPanel();
                foreach (var opt in gestureOptions)
                {
                    bool isSel = (opt.Act == activeGest);
                    var targetBtn = hb.Btn;
                    var targetAct = opt.Act;
                    var chip = CreatePillToggleButton(opt.Label, () =>
                    {
                        profile.ScrollGestures[targetBtn] = targetAct;
                        _profileManager.SaveToDisk();
                        RefreshView();
                    });
                    chip.Margin = new Thickness(0, 0, 6, 6);
                    if (isSel)
                    {
                        chip.Background = ThemeColors.CreateGlassCardBrush(Color.FromRgb(0x12, 0x45, 0x23), true);
                        chip.BorderBrush = ThemeColors.HoverCyanBorderBrush;
                        chip.Foreground = ThemeColors.AccentCyanBrush;
                    }
                    wrap.Children.Add(chip);
                }

                stack.Children.Add(wrap);
                card.Child = stack;
                _actionContentStack.Children.Add(card);
            }
        }

        private void ShowCategoryActions(string cat)
        {
            _actionContentStack.Children.Clear();

            switch (cat)
            {
                case "shortcuts":
                    RenderKeyboardShortcuts();
                    break;
                case "productivity":
                    RenderProductivityActions();
                    break;
                case "mouse":
                    RenderMouseActions();
                    break;
                case "macros":
                    RenderMacroActions();
                    break;
                case "launch":
                    RenderLaunchAppActions();
                    break;
                case "default":
                    RenderDefaultAndDisable();
                    break;
            }
        }

        private void RenderKeyboardShortcuts()
        {
            // Custom Shortcut Builder Card
            var builderCard = UiHelper.CreateCard(10, new Thickness(12), new Thickness(0, 0, 0, 12));
            var bStack = new StackPanel();
            bStack.Children.Add(new TextBlock
            {
                Text = "CUSTOM KEYBOARD SHORTCUT BUILDER",
                FontSize = 10,
                FontWeight = FontWeights.Bold,
                Foreground = ThemeColors.AccentCyanBrush,
                Margin = new Thickness(0, 0, 0, 8)
            });

            var modRow = new WrapPanel { Margin = new Thickness(0, 0, 0, 8) };
            var cbCtrl = new CheckBox { Content = "Ctrl", Foreground = ThemeColors.TextPrimaryBrush, Margin = new Thickness(0, 0, 12, 0), VerticalAlignment = VerticalAlignment.Center };
            var cbAlt = new CheckBox { Content = "Alt", Foreground = ThemeColors.TextPrimaryBrush, Margin = new Thickness(0, 0, 12, 0), VerticalAlignment = VerticalAlignment.Center };
            var cbShift = new CheckBox { Content = "Shift", Foreground = ThemeColors.TextPrimaryBrush, Margin = new Thickness(0, 0, 12, 0), VerticalAlignment = VerticalAlignment.Center };
            var cbWin = new CheckBox { Content = "Win", Foreground = ThemeColors.TextPrimaryBrush, Margin = new Thickness(0, 0, 12, 0), VerticalAlignment = VerticalAlignment.Center };

            var cbKey = new ComboBox { Width = 120, Height = 26 };
            var keyMap = new Dictionary<string, int>
            {
                { "A", 0x41 }, { "C", 0x43 }, { "D", 0x44 }, { "E", 0x45 }, { "F", 0x46 },
                { "K", 0x4B }, { "L", 0x4C }, { "M", 0x4D }, { "N", 0x4E }, { "R", 0x52 },
                { "S", 0x53 }, { "T", 0x54 }, { "V", 0x56 }, { "W", 0x57 }, { "X", 0x58 },
                { "Y", 0x59 }, { "Z", 0x5A }, { "Tab", 0x09 }, { "Enter", 0x0D },
                { "Esc", 0x1B }, { "Space", 0x20 }, { "Delete", 0x2E },
                { "F4", 0x73 }, { "F5", 0x74 }, { "F11", 0x7A }, { "F12", 0x7B },
                { "Left", 0x25 }, { "Right", 0x27 }, { "Up", 0x26 }, { "Down", 0x28 }
            };
            foreach (var k in keyMap.Keys) cbKey.Items.Add(k);
            cbKey.SelectedItem = "S";

            modRow.Children.Add(cbCtrl);
            modRow.Children.Add(cbAlt);
            modRow.Children.Add(cbShift);
            modRow.Children.Add(cbWin);
            modRow.Children.Add(cbKey);

            var applyCustomBtn = UiHelper.CreatePrimaryButton("Assign Shortcut", () =>
            {
                string keyName = cbKey.SelectedItem != null ? cbKey.SelectedItem.ToString() : "S";
                int vk = keyMap.ContainsKey(keyName) ? keyMap[keyName] : 0x53;
                bool c = cbCtrl.IsChecked == true;
                bool a = cbAlt.IsChecked == true;
                bool sh = cbShift.IsChecked == true;
                bool w = cbWin.IsChecked == true;

                List<string> parts = new List<string>();
                if (c) parts.Add("Ctrl");
                if (a) parts.Add("Alt");
                if (sh) parts.Add("Shift");
                if (w) parts.Add("Win");
                parts.Add(keyName);
                string combo = string.Join(" + ", parts.ToArray());

                var action = ActionDefinition.CreateShortcut("custom_" + combo.Replace(" ", ""), combo, c, a, sh, w, vk, "Custom shortcut " + combo);
                ApplyActionToActiveTarget(action);
            }, 130, 28);
            applyCustomBtn.Margin = new Thickness(10, 0, 0, 0);
            modRow.Children.Add(applyCustomBtn);

            bStack.Children.Add(modRow);
            builderCard.Child = bStack;
            _actionContentStack.Children.Add(builderCard);

            _actionContentStack.Children.Add(UiHelper.CreateSubtitle("Popular Windows & Browser Shortcuts:", 12));

            var shortcuts = new[]
            {
                new { Id = "key_copy", Name = "Copy", Ctrl = true, Alt = false, Shift = false, Win = false, Key = 0x43, KeyName = "Ctrl + C", Desc = "Copy selected text or files" },
                new { Id = "key_paste", Name = "Paste", Ctrl = true, Alt = false, Shift = false, Win = false, Key = 0x56, KeyName = "Ctrl + V", Desc = "Paste clipboard contents" },
                new { Id = "key_cut", Name = "Cut", Ctrl = true, Alt = false, Shift = false, Win = false, Key = 0x58, KeyName = "Ctrl + X", Desc = "Cut selected text or files" },
                new { Id = "key_undo", Name = "Undo", Ctrl = true, Alt = false, Shift = false, Win = false, Key = 0x5A, KeyName = "Ctrl + Z", Desc = "Undo last action" },
                new { Id = "key_redo", Name = "Redo", Ctrl = true, Alt = false, Shift = false, Win = false, Key = 0x59, KeyName = "Ctrl + Y", Desc = "Redo last undone action" },
                new { Id = "key_alttab", Name = "Switch Window", Ctrl = false, Alt = true, Shift = false, Win = false, Key = 0x09, KeyName = "Alt + Tab", Desc = "Switch between open windows" },
                new { Id = "key_snip", Name = "Screen Snip", Ctrl = false, Alt = false, Shift = true, Win = true, Key = 0x53, KeyName = "Win + Shift + S", Desc = "Windows Snipping Tool" },
                new { Id = "key_desktop", Name = "Show Desktop", Ctrl = false, Alt = false, Shift = false, Win = true, Key = 0x44, KeyName = "Win + D", Desc = "Minimize all windows and show desktop" },
                new { Id = "key_newtab", Name = "New Tab", Ctrl = true, Alt = false, Shift = false, Win = false, Key = 0x54, KeyName = "Ctrl + T", Desc = "Open a new tab in browser/editor" },
                new { Id = "key_closetab", Name = "Close Tab", Ctrl = true, Alt = false, Shift = false, Win = false, Key = 0x57, KeyName = "Ctrl + W", Desc = "Close active browser/editor tab" },
                new { Id = "key_reopentab", Name = "Reopen Closed Tab", Ctrl = true, Alt = false, Shift = true, Win = false, Key = 0x54, KeyName = "Ctrl + Shift + T", Desc = "Restore last closed tab" },
                new { Id = "key_closeapp", Name = "Close Active App", Ctrl = false, Alt = true, Shift = false, Win = false, Key = 0x73, KeyName = "Alt + F4", Desc = "Close the current window" }
            };

            foreach (var sc in shortcuts)
            {
                var card = CreateActionItemCard(sc.Name, sc.KeyName, sc.Desc, () =>
                {
                    var action = ActionDefinition.CreateShortcut(sc.Id, sc.Name + " (" + sc.KeyName + ")", sc.Ctrl, sc.Alt, sc.Shift, sc.Win, sc.Key, sc.Desc);
                    ApplyActionToActiveTarget(action);
                });
                _actionContentStack.Children.Add(card);
            }
        }

        private void RenderProductivityActions()
        {
            _actionContentStack.Children.Add(UiHelper.CreateSubtitle("Productivity & Media Controls:", 12));

            var actions = new[]
            {
                new { Id = "prod_explorer", Name = "Open File Explorer", Desc = "Opens Windows Explorer" },
                new { Id = "prod_browser", Name = "Open Web Browser", Desc = "Launches default internet browser" },
                new { Id = "prod_taskview", Name = "Task View", Desc = "Shows all virtual desktops and open windows" },
                new { Id = "prod_volup", Name = "Volume Up", Desc = "Increases master system volume" },
                new { Id = "prod_voldown", Name = "Volume Down", Desc = "Decreases master system volume" },
                new { Id = "prod_volmute", Name = "Mute Volume", Desc = "Toggles audio mute" },
                new { Id = "prod_playpause", Name = "Play / Pause Media", Desc = "Controls music and video playback" },
                new { Id = "prod_nexttrack", Name = "Next Track", Desc = "Skips to the next music track" },
                new { Id = "prod_prevtrack", Name = "Previous Track", Desc = "Goes to the previous music track" }
            };

            foreach (var a in actions)
            {
                var card = CreateActionItemCard(a.Name, "Action", a.Desc, () =>
                {
                    var action = ActionDefinition.CreateProductivity(a.Id, a.Name, a.Desc);
                    ApplyActionToActiveTarget(action);
                });
                _actionContentStack.Children.Add(card);
            }
        }

        private void RenderMouseActions()
        {
            _actionContentStack.Children.Add(UiHelper.CreateSubtitle("Mouse Clicks & Scroll Controls:", 12));

            var mouseActions = new[]
            {
                new { Id = "mouse_doubleclick", Name = "Double Click", Desc = "Sends two fast left clicks with one press" },
                new { Id = "mouse_middle", Name = "Middle Click", Desc = "Scroll wheel click / Auto-scroll" },
                new { Id = "mouse_scrollup", Name = "Scroll Up", Desc = "Scrolls mouse wheel up" },
                new { Id = "mouse_scrolldown", Name = "Scroll Down", Desc = "Scrolls mouse wheel down" }
            };

            foreach (var ma in mouseActions)
            {
                var card = CreateActionItemCard(ma.Name, "Mouse", ma.Desc, () =>
                {
                    var action = new ActionDefinition { Category = ActionCategory.MouseAction, ActionId = ma.Id, DisplayName = ma.Name, Description = ma.Desc };
                    ApplyActionToActiveTarget(action);
                });
                _actionContentStack.Children.Add(card);
            }
        }

        private void RenderMacroActions()
        {
            _actionContentStack.Children.Add(UiHelper.CreateSubtitle("Custom Recorded Macros:", 12));

            foreach (var m in _macroEngine.GetAllMacros())
            {
                var card = CreateActionItemCard(m.Name, "Macro (" + m.Steps.Count + " steps)", m.Description, () =>
                {
                    var action = ActionDefinition.CreateMacroRef(m.Id, m.Name);
                    ApplyActionToActiveTarget(action);
                });
                _actionContentStack.Children.Add(card);
            }

            var createBtn = UiHelper.CreatePrimaryButton("+ Open Macro Editor", () => _navCallback("macros"), 170);
            createBtn.Margin = new Thickness(0, 10, 0, 0);
            _actionContentStack.Children.Add(createBtn);
        }

        private void RenderLaunchAppActions()
        {
            // Custom App / URL Picker Card
            var customCard = UiHelper.CreateCard(10, new Thickness(12), new Thickness(0, 0, 0, 12));
            var cStack = new StackPanel();
            cStack.Children.Add(new TextBlock
            {
                Text = "LAUNCH ANY CUSTOM APP, SCRIPT OR WEBSITE",
                FontSize = 10,
                FontWeight = FontWeights.Bold,
                Foreground = ThemeColors.AccentCyanBrush,
                Margin = new Thickness(0, 0, 0, 8)
            });

            var row = new Grid();
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var tbPath = new TextBox
            {
                Text = "",
                Height = 30,
                VerticalContentAlignment = VerticalAlignment.Center,
                BorderThickness = new Thickness(1),
                Padding = new Thickness(8, 0, 8, 0)
            };
            UiHelper.StyleInputControl(tbPath);
            row.Children.Add(tbPath);

            var browseBtn = UiHelper.CreateSecondaryButton("Browse .exe", () =>
            {
                OpenFileDialog dlg = new OpenFileDialog
                {
                    Filter = "Programs & Scripts (*.exe;*.bat;*.cmd;*.lnk)|*.exe;*.bat;*.cmd;*.lnk|All Files (*.*)|*.*",
                    Title = "Select Application to Launch"
                };
                if (dlg.ShowDialog() == true)
                {
                    tbPath.Text = dlg.FileName;
                }
            }, 105, 30);
            browseBtn.Margin = new Thickness(8, 0, 8, 0);
            Grid.SetColumn(browseBtn, 1);
            row.Children.Add(browseBtn);

            var assignBtn = UiHelper.CreatePrimaryButton("Assign App", () =>
            {
                string path = (tbPath.Text ?? "").Trim();
                if (string.IsNullOrEmpty(path)) return;
                string friendly = Path.GetFileNameWithoutExtension(path);
                if (string.IsNullOrEmpty(friendly)) friendly = path;
                ApplyActionToActiveTarget(ActionDefinition.CreateAppLaunch(path, friendly));
            }, 105, 30);
            Grid.SetColumn(assignBtn, 2);
            row.Children.Add(assignBtn);

            cStack.Children.Add(row);
            customCard.Child = cStack;
            _actionContentStack.Children.Add(customCard);

            _actionContentStack.Children.Add(UiHelper.CreateSubtitle("Quick App Launchers:", 12));

            var apps = new[]
            {
                new { Name = "Notepad", Path = "notepad.exe", Desc = "Quick text editor" },
                new { Name = "Calculator", Path = "calc.exe", Desc = "Windows Calculator" },
                new { Name = "Task Manager", Path = "taskmgr.exe", Desc = "Windows Task Manager" },
                new { Name = "Windows Terminal", Path = "wt.exe", Desc = "Modern Windows Terminal" },
                new { Name = "Microsoft Edge", Path = "msedge.exe", Desc = "Launch Edge Browser" },
                new { Name = "Visual Studio Code", Path = "code", Desc = "Code Editor (if in PATH)" }
            };

            foreach (var app in apps)
            {
                var card = CreateActionItemCard("Launch " + app.Name, app.Path, app.Desc, () =>
                {
                    var action = ActionDefinition.CreateAppLaunch(app.Path, app.Name);
                    ApplyActionToActiveTarget(action);
                });
                _actionContentStack.Children.Add(card);
            }
        }

        private void RenderDefaultAndDisable()
        {
            _actionContentStack.Children.Add(UiHelper.CreateSubtitle("Reset or Disable Trigger:", 12));

            if (_activeStudioTab == StudioTab.SingleClick)
            {
                var defCard = CreateActionItemCard("Restore Default Button Action", "Hardware Default", "Restores standard mouse button functionality", () =>
                {
                    ApplyActionToActiveTarget(ActionDefinition.CreateDefault(_currentButton));
                });
                _actionContentStack.Children.Add(defCard);

                var disCard = CreateActionItemCard("Disable This Button", "Disabled", "Suppresses input events for this physical button", () =>
                {
                    ApplyActionToActiveTarget(ActionDefinition.CreateDisabled());
                });
                _actionContentStack.Children.Add(disCard);
            }
            else
            {
                var clearCard = CreateActionItemCard("Clear This Gesture / Chord Assignment", "Clear", "Removes custom Double-Click, Long-Press, or Chord mapping", () =>
                {
                    ApplyActionToActiveTarget(ActionDefinition.CreateDefault(_currentButton));
                });
                _actionContentStack.Children.Add(clearCard);
            }
        }

        private Border CreateActionItemCard(string title, string tag, string desc, Action onSelect)
        {
            var card = UiHelper.CreateInteractiveCard(10, new Thickness(12, 10, 12, 10), onSelect);
            card.Margin = new Thickness(0, 0, 0, 8);

            var row = new Grid();
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var stack = new StackPanel();
            stack.Children.Add(new TextBlock
            {
                Text = title,
                FontSize = 13,
                FontWeight = FontWeights.Bold,
                Foreground = ThemeColors.TextPrimaryBrush,
                Margin = new Thickness(0, 0, 0, 2)
            });

            stack.Children.Add(new TextBlock
            {
                Text = desc,
                FontSize = 11,
                Foreground = ThemeColors.TextSecondaryBrush
            });
            row.Children.Add(stack);

            var tagBadge = UiHelper.CreateBadge(tag, ThemeColors.CardHoverBrush, ThemeColors.AccentCyanBrush, 10);
            Grid.SetColumn(tagBadge, 1);
            row.Children.Add(tagBadge);

            card.Child = row;
            return card;
        }

        private void ApplyActionToActiveTarget(ActionDefinition action)
        {
            var profile = _profileManager.ActiveProfile;
            if (profile == null || action == null) return;

            if (_activeStudioTab == StudioTab.Chords)
            {
                if (action.Category == ActionCategory.Default)
                    profile.ChordMappings.Remove(_currentChord);
                else
                    profile.ChordMappings[_currentChord] = action;
            }
            else if (_activeStudioTab == StudioTab.DoubleClick)
            {
                if (action.Category == ActionCategory.Default)
                    profile.DoubleClickMappings.Remove(_currentButton);
                else
                    profile.DoubleClickMappings[_currentButton] = action;
            }
            else if (_activeStudioTab == StudioTab.LongPress)
            {
                if (action.Category == ActionCategory.Default)
                    profile.LongPressMappings.Remove(_currentButton);
                else
                    profile.LongPressMappings[_currentButton] = action;
            }
            else
            {
                profile.ButtonMappings[_currentButton] = action;
                _mouseDiagram.UpdateMappingLabels(profile);
            }

            _profileManager.SaveToDisk();
            RefreshView();
        }

        public void FlashButton(PhysicalMouseButton btn)
        {
            Dispatcher.BeginInvoke((Action)(() =>
            {
                if (_mouseDiagram != null && this.IsVisible) _mouseDiagram.FlashButtonPress(btn);
            }));
        }

        private string GetButtonFriendlyName(PhysicalMouseButton btn)
        {
            switch (btn)
            {
                case PhysicalMouseButton.LeftClick: return "Left Click (Button 1)";
                case PhysicalMouseButton.RightClick: return "Right Click (Button 2)";
                case PhysicalMouseButton.MiddleClick: return "Middle Click / Wheel (Button 3)";
                case PhysicalMouseButton.SideButton1: return "Backward / Side 1 (Button 4)";
                case PhysicalMouseButton.SideButton2: return "Forward / Side 2 (Button 5)";
                case PhysicalMouseButton.DpiCycle: return "DPI Cycle Button (Button 6)";
                default: return btn.ToString();
            }
        }

        private string GetChordFriendlyName(ButtonChordType chord)
        {
            switch (chord)
            {
                case ButtonChordType.BackPlusRight: return "Backward + Right Click";
                case ButtonChordType.ForwardPlusRight: return "Forward + Right Click";
                case ButtonChordType.BackPlusForward: return "Backward + Forward";
                case ButtonChordType.MiddlePlusRight: return "Middle + Right Click";
                case ButtonChordType.BackPlusMiddle: return "Backward + Middle Click";
                case ButtonChordType.ForwardPlusMiddle: return "Forward + Middle Click";
                default: return chord.ToString();
            }
        }

        private string GetScrollGestureName(ScrollGestureAction action)
        {
            switch (action)
            {
                case ScrollGestureAction.Volume: return "Volume";
                case ScrollGestureAction.Brightness: return "Brightness";
                case ScrollGestureAction.HorizontalScroll: return "H-Scroll";
                case ScrollGestureAction.Zoom: return "Zoom";
                case ScrollGestureAction.SwitchTabs: return "Switch Tabs";
                case ScrollGestureAction.SwitchDesktops: return "Desktops";
                case ScrollGestureAction.UndoRedo: return "Undo / Redo";
                default: return "Off";
            }
        }
    }
}
