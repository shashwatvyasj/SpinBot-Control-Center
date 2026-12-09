using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using SpinBotControlCenter.Hardware;
using SpinBotControlCenter.Models;

namespace SpinBotControlCenter.UI.Views
{
    public class DiagnosticsView : UserControl
    {
        private readonly HardwareDetector _detector;
        private TextBox _tbReport;
        private TextBlock _tbStatus;

        public DiagnosticsView(HardwareDetector detector)
        {
            _detector = detector;

            BuildUI();

            _detector.OnDeviceStateUpdated += state =>
            {
                Dispatcher.BeginInvoke((Action)(() =>
                {
                    if (this.IsVisible) RefreshReport();
                }));
            };

            this.IsVisibleChanged += (s, e) =>
            {
                if (this.IsVisible) RefreshReport();
            };
        }

        private void BuildUI()
        {
            var grid = new Grid { Margin = new Thickness(32, 28, 32, 32) };
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            // Title
            var titleStack = new StackPanel();
            titleStack.Children.Add(UiHelper.CreateTitle("Hardware Diagnostics & Protocol Inspector"));
            titleStack.Children.Add(UiHelper.CreateSubtitle("Detailed USB/HID report descriptor analysis, Bluetooth LE GATT services, and hardware verification matrix"));
            grid.Children.Add(titleStack);

            // Action Bar
            var actionBar = UiHelper.CreateCard(10, new Thickness(16, 12, 16, 12));
            actionBar.Margin = new Thickness(0, 0, 0, 16);
            var aGrid = new Grid();
            aGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            aGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            _tbStatus = new TextBlock
            {
                Text = "Hardware Scan Status: Active (Auto-refresh every 2.5s)",
                FontSize = 13,
                Foreground = ThemeColors.AccentGreenBrush,
                FontWeight = FontWeights.SemiBold,
                VerticalAlignment = VerticalAlignment.Center
            };
            aGrid.Children.Add(_tbStatus);

            var btns = new StackPanel { Orientation = Orientation.Horizontal };
            btns.Children.Add(UiHelper.CreatePrimaryButton("Re-Scan Hardware", () =>
            {
                _detector.PerformFullScan();
                RefreshReport();
            }, 150, 32));
            btns.Children.Add(new Border { Width = 10 });
            btns.Children.Add(UiHelper.CreateSecondaryButton("Export Report (.txt)", ExportReport, 160, 32));
            Grid.SetColumn(btns, 1);
            aGrid.Children.Add(btns);

            actionBar.Child = aGrid;
            Grid.SetRow(actionBar, 1);
            grid.Children.Add(actionBar);

            // Report Text Box
            var reportCard = UiHelper.CreateCard(12, new Thickness(16));
            reportCard.Margin = new Thickness(0);

            _tbReport = new TextBox
            {
                IsReadOnly = true,
                Background = ThemeColors.SubtlePanelGlassBrush,
                Foreground = ThemeColors.AccentCyanBrush,
                FontFamily = new FontFamily("Consolas, Courier New, monospace"),
                FontSize = 12,
                BorderThickness = new Thickness(0),
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
                Padding = new Thickness(12)
            };

            reportCard.Child = _tbReport;
            Grid.SetRow(reportCard, 2);
            grid.Children.Add(reportCard);

            this.Content = grid;

            RefreshReport();
        }

        private void RefreshReport()
        {
            if (_tbReport != null)
            {
                _tbReport.Text = DiagnosticReporter.GenerateFullReport(_detector.CurrentState);
            }
        }

        private void ExportReport()
        {
            try
            {
                string targetDir = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
                string path = DiagnosticReporter.SaveReportToFile(_detector.CurrentState, targetDir);
                MessageBox.Show(
                    "Hardware Diagnostic Report exported successfully to Desktop:\n\n" + path,
                    "Report Exported",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Failed to export report: " + ex.Message, "Export Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}
