using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using SpinBotControlCenter.Models;
using SpinBotControlCenter.Profiles;

namespace SpinBotControlCenter.UI.Views
{
    public class ProfilesView : UserControl
    {
        private readonly ProfileManager _profileManager;
        private readonly AppWatcher _appWatcher;

        private StackPanel _profilesListStack;
        private StackPanel _assocAppsStack;
        private TextBox _tbProfileName;
        private TextBox _tbProfileDesc;
        private TextBox _tbNewExeInput;
        private Profile _selectedProfile;

        public ProfilesView(ProfileManager profileManager, AppWatcher appWatcher)
        {
            _profileManager = profileManager;
            _appWatcher = appWatcher;

            BuildUI();

            _profileManager.OnActiveProfileChanged += p =>
            {
                Dispatcher.Invoke((Action)(() => RefreshProfileList()));
            };
        }

        private void BuildUI()
        {
            var scroll = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            var mainStack = new StackPanel { Margin = new Thickness(32, 28, 32, 32) };

            mainStack.Children.Add(UiHelper.CreateTitle("Profile & Application Management"));
            mainStack.Children.Add(UiHelper.CreateSubtitle("Create independent configurations, customize button mappings per task, and configure automatic application switching"));

            // 1. Top Controls Bar: Auto-Switching Toggle + Action Buttons
            var topBar = UiHelper.CreateCard(10, new Thickness(16, 12, 16, 12));
            var topGrid = new Grid();
            topGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            topGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var toggle = UiHelper.CreateToggle("Enable Automatic Application-Specific Profile Switching", _appWatcher.AutoSwitchEnabled, isChecked =>
            {
                _appWatcher.AutoSwitchEnabled = isChecked;
            });
            topGrid.Children.Add(toggle);

            var topBtns = new StackPanel { Orientation = Orientation.Horizontal };
            topBtns.Children.Add(UiHelper.CreatePrimaryButton("+ New Profile", CreateNewProfile, 120, 32));
            topBtns.Children.Add(new Border { Width = 8 });
            topBtns.Children.Add(UiHelper.CreateSecondaryButton("Reset All Defaults", ResetDefaults, 140, 32));
            Grid.SetColumn(topBtns, 1);
            topGrid.Children.Add(topBtns);

            topBar.Child = topGrid;
            mainStack.Children.Add(topBar);

            // 2. Main Two-Column Layout: Profiles List on Left (320px), Profile Detail & App Association on Right
            var contentGrid = new Grid();
            contentGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(320) });
            contentGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            // Left List
            var leftCard = UiHelper.CreateCard(12, new Thickness(16));
            var leftStack = new StackPanel();
            leftStack.Children.Add(new TextBlock { Text = "CONFIGURED PROFILES", FontSize = 11, FontWeight = FontWeights.Bold, Foreground = ThemeColors.TextMutedBrush, Margin = new Thickness(0, 0, 0, 12) });

            _profilesListStack = new StackPanel();
            leftStack.Children.Add(_profilesListStack);
            leftCard.Child = leftStack;
            contentGrid.Children.Add(leftCard);

            // Right Detail Card
            var rightCard = UiHelper.CreateCard(12, new Thickness(24));
            rightCard.Margin = new Thickness(20, 0, 0, 16);
            var rightStack = new StackPanel();

            rightStack.Children.Add(new TextBlock { Text = "PROFILE PROPERTIES", FontSize = 11, FontWeight = FontWeights.Bold, Foreground = ThemeColors.TextMutedBrush, Margin = new Thickness(0, 0, 0, 12) });

            // Profile Name Input
            var nameRow = new Grid { Margin = new Thickness(0, 0, 0, 14) };
            nameRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            nameRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            _tbProfileName = new TextBox
            {
                FontSize = 16,
                FontWeight = FontWeights.Bold,
                Padding = new Thickness(8, 6, 8, 6)
            };
            UiHelper.StyleInputControl(_tbProfileName);
            _tbProfileName.TextChanged += (s, e) =>
            {
                if (_selectedProfile != null && !string.IsNullOrEmpty(_tbProfileName.Text))
                {
                    _selectedProfile.Name = _tbProfileName.Text;
                    _profileManager.SaveToDisk();
                    RefreshProfileList();
                }
            };
            nameRow.Children.Add(_tbProfileName);

            var actionBtns = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(12, 0, 0, 0) };
            actionBtns.Children.Add(UiHelper.CreateSecondaryButton("Duplicate", DuplicateCurrentProfile, 90, 34));
            actionBtns.Children.Add(new Border { Width = 8 });
            actionBtns.Children.Add(UiHelper.CreateSecondaryButton("Delete", DeleteCurrentProfile, 80, 34));
            Grid.SetColumn(actionBtns, 1);
            nameRow.Children.Add(actionBtns);
            rightStack.Children.Add(nameRow);

            // Description Input
            _tbProfileDesc = new TextBox
            {
                FontSize = 12,
                Padding = new Thickness(8, 6, 8, 6),
                Margin = new Thickness(0, 0, 0, 20)
            };
            UiHelper.StyleInputControl(_tbProfileDesc);
            _tbProfileDesc.Foreground = ThemeColors.TextSecondaryBrush;
            _tbProfileDesc.TextChanged += (s, e) =>
            {
                if (_selectedProfile != null)
                {
                    _selectedProfile.Description = _tbProfileDesc.Text;
                    _profileManager.SaveToDisk();
                }
            };
            rightStack.Children.Add(_tbProfileDesc);

            // Associated Applications Section
            rightStack.Children.Add(new TextBlock { Text = "ASSOCIATED APPLICATIONS (AUTOMATIC PROFILE SWITCHING)", FontSize = 12, FontWeight = FontWeights.Bold, Foreground = ThemeColors.AccentCyanBrush, Margin = new Thickness(0, 10, 0, 6) });
            rightStack.Children.Add(new TextBlock { Text = "When any of these executable processes gain window focus, SpinBot Control Center immediately activates this profile:", FontSize = 11, Foreground = ThemeColors.TextSecondaryBrush, Margin = new Thickness(0, 0, 0, 12) });

            // Add App Input Row
            var addAppGrid = new Grid { Margin = new Thickness(0, 0, 0, 14) };
            addAppGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            addAppGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            _tbNewExeInput = new TextBox
            {
                FontSize = 13,
                Padding = new Thickness(8, 6, 8, 6),
                Text = "chrome.exe"
            };
            UiHelper.StyleInputControl(_tbNewExeInput);
            addAppGrid.Children.Add(_tbNewExeInput);

            var addBtn = UiHelper.CreatePrimaryButton("+ Link Process", AddAssociatedApp, 120, 32);
            addBtn.Margin = new Thickness(10, 0, 0, 0);
            Grid.SetColumn(addBtn, 1);
            addAppGrid.Children.Add(addBtn);
            rightStack.Children.Add(addAppGrid);

            // Quick Suggestions Row
            var suggStack = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 16) };
            suggStack.Children.Add(new TextBlock { Text = "Quick Add: ", FontSize = 11, Foreground = ThemeColors.TextMutedBrush, VerticalAlignment = VerticalAlignment.Center });
            var suggs = new[] { "code.exe", "chrome.exe", "premiere.exe", "valorant.exe", "discord.exe", "excel.exe" };
            foreach (var s in suggs)
            {
                string target = s;
                var sBtn = new TextBlock
                {
                    Text = target,
                    FontSize = 11,
                    Foreground = ThemeColors.AccentCyanBrush,
                    Cursor = System.Windows.Input.Cursors.Hand,
                    Margin = new Thickness(0, 0, 10, 0)
                };
                sBtn.MouseLeftButtonDown += (ev, args) =>
                {
                    _tbNewExeInput.Text = target;
                    AddAssociatedApp();
                };
                suggStack.Children.Add(sBtn);
            }
            rightStack.Children.Add(suggStack);

            // List of currently associated apps
            _assocAppsStack = new StackPanel();
            rightStack.Children.Add(_assocAppsStack);

            rightCard.Child = rightStack;
            Grid.SetColumn(rightCard, 1);
            contentGrid.Children.Add(rightCard);

            mainStack.Children.Add(contentGrid);
            scroll.Content = mainStack;
            this.Content = scroll;

            SelectInitialProfile();
        }

        private void SelectInitialProfile()
        {
            if (_profileManager.Profiles.Count > 0)
            {
                SelectProfile(_profileManager.ActiveProfile ?? _profileManager.Profiles[0]);
            }
        }

        private void RefreshProfileList()
        {
            _profilesListStack.Children.Clear();
            foreach (var p in _profileManager.Profiles)
            {
                _profilesListStack.Children.Add(CreateProfileListItem(p));
            }
        }

        private Border CreateProfileListItem(Profile profile)
        {
            bool isSel = (_selectedProfile != null && _selectedProfile.Id == profile.Id);
            bool isActive = (profile.Id == _profileManager.ActiveProfile.Id);

            var card = UiHelper.CreateInteractiveCard(8, new Thickness(12, 10, 12, 10), () =>
            {
                SelectProfile(profile);
            });
            card.Margin = new Thickness(0, 0, 0, 8);

            if (isSel)
            {
                card.BorderBrush = ThemeColors.HexToBrush(profile.AccentColorHex);
                card.Background = ThemeColors.CardActiveBrush;
            }

            var row = new Grid();
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var stack = new StackPanel();
            var titleRow = new StackPanel { Orientation = Orientation.Horizontal };

            var pill = new Border
            {
                Width = 8,
                Height = 8,
                CornerRadius = new CornerRadius(4),
                Background = ThemeColors.HexToBrush(profile.AccentColorHex),
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 8, 0)
            };
            titleRow.Children.Add(pill);

            titleRow.Children.Add(new TextBlock
            {
                Text = profile.Name,
                FontSize = 13,
                FontWeight = FontWeights.Bold,
                Foreground = ThemeColors.TextPrimaryBrush
            });
            stack.Children.Add(titleRow);

            stack.Children.Add(new TextBlock
            {
                Text = string.Format("{0} linked apps", profile.AssociatedProcesses.Count),
                FontSize = 11,
                Foreground = ThemeColors.TextMutedBrush,
                Margin = new Thickness(16, 2, 0, 0)
            });
            row.Children.Add(stack);

            if (isActive)
            {
                var activeBadge = UiHelper.CreateBadge("ACTIVE", ThemeColors.AccentGreenBrush, ThemeColors.BadgeInverseTextBrush, 9);
                Grid.SetColumn(activeBadge, 1);
                row.Children.Add(activeBadge);
            }

            card.Child = row;
            return card;
        }

        private void SelectProfile(Profile profile)
        {
            _selectedProfile = profile;
            _profileManager.SetActiveProfile(profile);

            _tbProfileName.Text = profile.Name;
            _tbProfileDesc.Text = profile.Description;
            RefreshAssociatedAppsList();
            RefreshProfileList();
        }

        private void RefreshAssociatedAppsList()
        {
            _assocAppsStack.Children.Clear();
            if (_selectedProfile == null) return;

            if (_selectedProfile.AssociatedProcesses.Count == 0)
            {
                _assocAppsStack.Children.Add(new TextBlock
                {
                    Text = "No executables linked yet. Add a process above to enable auto-switching.",
                    FontSize = 12,
                    Foreground = ThemeColors.TextMutedBrush,
                    Margin = new Thickness(0, 4, 0, 0)
                });
                return;
            }

            foreach (var proc in _selectedProfile.AssociatedProcesses)
            {
                string pName = proc;
                var row = UiHelper.CreateCard(6, new Thickness(12, 6, 12, 6));
                row.Margin = new Thickness(0, 0, 0, 6);

                var rGrid = new Grid();
                rGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                rGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                var pText = new TextBlock
                {
                    Text = pName,
                    FontSize = 12,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = ThemeColors.TextPrimaryBrush,
                    VerticalAlignment = VerticalAlignment.Center
                };
                rGrid.Children.Add(pText);

                var delBtn = UiHelper.CreateSecondaryButton("✕", () => RemoveAssociatedApp(pName), 26, 24);
                Grid.SetColumn(delBtn, 1);
                rGrid.Children.Add(delBtn);

                row.Child = rGrid;
                _assocAppsStack.Children.Add(row);
            }
        }

        private void AddAssociatedApp()
        {
            string exe = _tbNewExeInput.Text.Trim();
            if (string.IsNullOrEmpty(exe) || _selectedProfile == null) return;

            if (!exe.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) exe += ".exe";

            if (!_selectedProfile.AssociatedProcesses.Contains(exe))
            {
                _selectedProfile.AssociatedProcesses.Add(exe);
                _profileManager.SaveToDisk();
                RefreshAssociatedAppsList();
                RefreshProfileList();
            }
        }

        private void RemoveAssociatedApp(string exe)
        {
            if (_selectedProfile != null && _selectedProfile.AssociatedProcesses.Contains(exe))
            {
                _selectedProfile.AssociatedProcesses.Remove(exe);
                _profileManager.SaveToDisk();
                RefreshAssociatedAppsList();
                RefreshProfileList();
            }
        }

        private void CreateNewProfile()
        {
            var p = _profileManager.CreateCustomProfile("New Profile " + (_profileManager.Profiles.Count + 1));
            SelectProfile(p);
        }

        private void DuplicateCurrentProfile()
        {
            if (_selectedProfile != null)
            {
                var copy = _profileManager.DuplicateProfile(_selectedProfile, _selectedProfile.Name + " (Copy)");
                SelectProfile(copy);
            }
        }

        private void DeleteCurrentProfile()
        {
            if (_selectedProfile != null)
            {
                _profileManager.DeleteProfile(_selectedProfile);
                SelectInitialProfile();
            }
        }

        private void ResetDefaults()
        {
            _profileManager.ResetAllToDefaults();
            SelectInitialProfile();
        }
    }
}
