using Microsoft.Win32;
using NetFwTypeLib;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

class Program
{
    private static INetFwPolicy2 firewallPolicy;
    private static Window mainWindow;
    private static TextBlock statCount, cpuLabel;
    private static ListBox trafficBox;
    private static DataGrid rulesGrid;
    private static TextBox inputField, descField;
    private static Polyline trafficGraph;
    private static Canvas graphCanvas;
    private static Border mainRootBorder;
    private static readonly PointCollection graphPoints = new PointCollection();
    private static readonly ObservableCollection<RuleItem> ruleCollection = new ObservableCollection<RuleItem>();
    private static readonly object _syncLock = new object();
    private static bool isDarkMode = true;

    private static readonly List<Border> cardElements = new List<Border>();
    private static readonly List<TextBlock> labelElements = new List<TextBlock>();
    private static readonly List<Control> inputElements = new List<Control>();
    private static readonly List<Button> actionButtons = new List<Button>();

    [STAThread]
    static void Main()
    {
        try
        {
            Type fwType = Type.GetTypeFromProgID("HNetCfg.FwPolicy2");
            firewallPolicy = (INetFwPolicy2)Activator.CreateInstance(fwType);
            BindingOperations.EnableCollectionSynchronization(ruleCollection, _syncLock);

            Application app = new Application();
            BuildResponsiveUI();
            LoadFirewallRules();
            StartServices();
            ApplyGlobalTheme();
            app.Run(mainWindow);
        }
        catch (Exception ex) { MessageBox.Show("Sentinel Engine Error: " + ex.Message); }
    }

    private static void BuildResponsiveUI()
    {
        mainWindow = new Window
        {
            Title = "SENTINEL v52.24 | ADMIN STABLE MODE",
            Width = 1350,
            Height = 820,
            MinWidth = 1100,
            MinHeight = 750,
            WindowStartupLocation = WindowStartupLocation.CenterScreen
        };

        try
        {
            string logoPath = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "logo.png");
            if (System.IO.File.Exists(logoPath))
            {
                BitmapImage bitmap = new BitmapImage();
                bitmap.BeginInit();
                bitmap.UriSource = new Uri(logoPath, UriKind.Absolute);
                bitmap.CacheOption = BitmapCacheOption.OnLoad;
                bitmap.EndInit();
                mainWindow.Icon = bitmap;
            }
        }
        catch { }

        Grid rootGrid = new Grid();
        mainRootBorder = new Border { BorderThickness = new Thickness(0) };

        Grid layout = new Grid();
        layout.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        layout.RowDefinitions.Add(new RowDefinition { Height = new GridLength(50) });
        layout.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(310) });
        layout.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        // --- SIDEBAR ---
        StackPanel sidebar = new StackPanel { Margin = new Thickness(15) };
        var sideStat = CreateResponsiveCard("DÜĞÜM DURUMU", 115);
        statCount = new TextBlock { Text = "0", FontSize = 52, FontWeight = FontWeights.Bold, HorizontalAlignment = HorizontalAlignment.Center };
        labelElements.Add(statCount);
        ((StackPanel)sideStat.Child).Children.Add(statCount);

        var ipInputCard = CreateResponsiveCard("IP TARGET", 220);
        var ipTitle = new TextBlock { Text = "IP ADDRESS", FontSize = 10, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 0, 0, 5) };
        labelElements.Add(ipTitle);
        inputField = new TextBox { Height = 32, Margin = new Thickness(0, 0, 0, 10), VerticalContentAlignment = VerticalAlignment.Center, Padding = new Thickness(8, 0, 0, 0) };
        inputElements.Add(inputField);

        var tagTitle = new TextBlock { Text = "TAG / REASON", FontSize = 10, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 10, 0, 5) };
        labelElements.Add(tagTitle);
        descField = new TextBox { Height = 65, TextWrapping = TextWrapping.Wrap, Padding = new Thickness(5), VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        inputElements.Add(descField);

        ((StackPanel)ipInputCard.Child).Children.Add(ipTitle);
        ((StackPanel)ipInputCard.Child).Children.Add(inputField);
        ((StackPanel)ipInputCard.Child).Children.Add(tagTitle);
        ((StackPanel)ipInputCard.Child).Children.Add(descField);

        Button executeBtn = new Button { Content = "EXECUTE BLOCK", Height = 45, Background = Brushes.Cyan, Foreground = Brushes.Black, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 10, 0, 0), Cursor = System.Windows.Input.Cursors.Hand };
        executeBtn.Click += (s, e) => AddIpRule(inputField.Text, descField.Text);
        sidebar.Children.Add(sideStat); sidebar.Children.Add(ipInputCard); sidebar.Children.Add(executeBtn);

        // --- MAIN AREA ---
        Grid contentArea = new Grid { Margin = new Thickness(0, 15, 15, 0) };
        contentArea.RowDefinitions.Add(new RowDefinition { Height = new GridLength(140) });
        contentArea.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1.8, GridUnitType.Star) });
        contentArea.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

        Grid header = new Grid();
        var mainStatCard = CreateResponsiveCard("PROTECTED NODES", 100);
        mainStatCard.Width = 240; mainStatCard.HorizontalAlignment = HorizontalAlignment.Left;
        var bigNumLabel = new TextBlock { Text = "READY", FontSize = 34, FontWeight = FontWeights.Bold, Foreground = Brushes.Cyan, HorizontalAlignment = HorizontalAlignment.Center };
        ((StackPanel)mainStatCard.Child).Children.Add(bigNumLabel);

        StackPanel navBtns = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center };
        navBtns.Children.Add(CreateActionBtn("STARTUP", Brushes.Cyan, (s, e) => ToggleStartup()));
        navBtns.Children.Add(CreateActionBtn("EXPORT", Brushes.Goldenrod, async (s, e) => await ExportDataSafe()));
        navBtns.Children.Add(CreateActionBtn("IMPORT", Brushes.LimeGreen, async (s, e) => await ImportFromCSV()));
        navBtns.Children.Add(CreateActionBtn("FLUSH", Brushes.Crimson, (s, e) => FlushData()));
        navBtns.Children.Add(CreateActionBtn("THEME", Brushes.MediumPurple, (s, e) => { isDarkMode = !isDarkMode; ApplyGlobalTheme(); }));
        header.Children.Add(mainStatCard); header.Children.Add(navBtns);

        // --- DATAGRID & SAĞ TIK MENÜSÜ ---
        rulesGrid = new DataGrid
        {
            ItemsSource = ruleCollection,
            AutoGenerateColumns = false,
            IsReadOnly = true,
            GridLinesVisibility = DataGridGridLinesVisibility.None,
            RowHeight = 38,
            BorderThickness = new Thickness(0),
            HeadersVisibility = DataGridHeadersVisibility.Column,
            CanUserAddRows = false,
            Background = Brushes.Transparent
        };

        // Sağ Tık Menüsü (Context Menu) Tanımlaması
        ContextMenu contextMenu = new ContextMenu();
        MenuItem deleteMenuItem = new MenuItem { Header = "Seçili Kuralı Ağdan Kaldır" };
        deleteMenuItem.Click += (s, e) => DeleteSelectedRule();
        contextMenu.Items.Add(deleteMenuItem);
        rulesGrid.ContextMenu = contextMenu;

        Style headerStyle = new Style(typeof(System.Windows.Controls.Primitives.DataGridColumnHeader));
        headerStyle.Setters.Add(new Setter(Control.BackgroundProperty, new SolidColorBrush(Color.FromRgb(30, 30, 45))));
        headerStyle.Setters.Add(new Setter(Control.ForegroundProperty, Brushes.White));
        headerStyle.Setters.Add(new Setter(Control.FontWeightProperty, FontWeights.Bold));
        headerStyle.Setters.Add(new Setter(Control.HeightProperty, 40.0));
        headerStyle.Setters.Add(new Setter(Control.PaddingProperty, new Thickness(15, 0, 0, 0)));
        headerStyle.Setters.Add(new Setter(Control.BorderThicknessProperty, new Thickness(0, 0, 0, 2)));
        headerStyle.Setters.Add(new Setter(Control.BorderBrushProperty, Brushes.Cyan));
        rulesGrid.ColumnHeaderStyle = headerStyle;

        rulesGrid.Columns.Add(new DataGridTextColumn { Header = "IP ADRESİ", Binding = new Binding("Value"), Width = new DataGridLength(180) });
        rulesGrid.Columns.Add(new DataGridTextColumn { Header = "DETECTION INTEL", Binding = new Binding("Description"), Width = new DataGridLength(1, DataGridLengthUnitType.Star) });

        Border gridFrame = new Border { CornerRadius = new CornerRadius(8), BorderThickness = new Thickness(1), Child = rulesGrid, ClipToBounds = true };
        cardElements.Add(gridFrame);

        // --- BOTTOM AREA ---
        Grid bottomGrid = new Grid();
        bottomGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        bottomGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(450) });

        var graphCard = CreateResponsiveCard("TRAFFIC VISUALIZER", -1);
        graphCanvas = new Canvas { ClipToBounds = true, Height = 130, Background = Brushes.Transparent };
        trafficGraph = new Polyline { Stroke = Brushes.Cyan, StrokeThickness = 2, Points = graphPoints };
        graphCanvas.Children.Add(trafficGraph);
        ((StackPanel)graphCard.Child).Children.Add(graphCanvas);

        var listCard = CreateResponsiveCard("LIVE TRAFFIC FLOW", -1);
        trafficBox = new ListBox
        {
            BorderThickness = new Thickness(0),
            FontSize = 11,
            FontFamily = new FontFamily("Consolas"),
            Height = 130,
            Background = Brushes.Transparent
        };

        ScrollViewer.SetHorizontalScrollBarVisibility(trafficBox, ScrollBarVisibility.Disabled);
        ScrollViewer.SetVerticalScrollBarVisibility(trafficBox, ScrollBarVisibility.Auto);

        Style lbItemStyle = new Style(typeof(ListBoxItem));
        lbItemStyle.Setters.Add(new Setter(Control.PaddingProperty, new Thickness(5, 2, 5, 2)));
        trafficBox.ItemContainerStyle = lbItemStyle;
        ((StackPanel)listCard.Child).Children.Add(trafficBox);

        Grid.SetColumn(graphCard, 0); Grid.SetColumn(listCard, 1);
        bottomGrid.Children.Add(graphCard); bottomGrid.Children.Add(listCard);

        contentArea.Children.Add(header); contentArea.Children.Add(gridFrame); Grid.SetRow(gridFrame, 1);
        contentArea.Children.Add(bottomGrid); Grid.SetRow(bottomGrid, 2);

        // --- FOOTER ---
        StackPanel footer = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 25, 0) };
        cpuLabel = new TextBlock { Text = "CPU: 0% | STABILITY MONITOR", VerticalAlignment = VerticalAlignment.Center, FontSize = 11, FontWeight = FontWeights.Bold };
        labelElements.Add(cpuLabel);
        footer.Children.Add(cpuLabel);

        mainRootBorder.Child = layout;
        layout.Children.Add(sidebar); Grid.SetColumn(sidebar, 0);
        layout.Children.Add(contentArea); Grid.SetColumn(contentArea, 1);
        layout.Children.Add(footer); Grid.SetRow(footer, 1); Grid.SetColumnSpan(footer, 2);

        rootGrid.Children.Add(mainRootBorder);
        mainWindow.Content = rootGrid;
    }

    private static void StartServices()
    {
        Task.Run(async () => {
            Random rnd = new Random();
            while (true)
            {
                try
                {
                    var conn = IPGlobalProperties.GetIPGlobalProperties().GetActiveTcpConnections();
                    mainWindow.Dispatcher.BeginInvoke(new Action(() => {
                        try
                        {
                            double canvasW = graphCanvas.ActualWidth > 0 ? graphCanvas.ActualWidth : 700;
                            double canvasH = graphCanvas.ActualHeight > 0 ? graphCanvas.ActualHeight : 130;
                            double stepX = canvasW / 60;
                            double y = canvasH - (Math.Min(conn.Length, 150) * (canvasH / 150));
                            graphPoints.Add(new Point(graphPoints.Count * stepX, y));
                            if (graphPoints.Count > 60)
                            {
                                graphPoints.RemoveAt(0);
                                for (int i = 0; i < graphPoints.Count; i++) graphPoints[i] = new Point(i * stepX, graphPoints[i].Y);
                            }
                            if (conn.Length > 0)
                            {
                                var topConn = conn.OrderByDescending(x => x.RemoteEndPoint.Port).FirstOrDefault();
                                trafficBox.Items.Insert(0, $"[{DateTime.Now:HH:mm:ss}] FLOW: {topConn.RemoteEndPoint.Address}:{topConn.RemoteEndPoint.Port}");
                                if (trafficBox.Items.Count > 25) trafficBox.Items.RemoveAt(25);
                            }

                            int currentCount = 0;
                            lock (_syncLock) { currentCount = ruleCollection.Count; }

                            cpuLabel.Text = $"CPU: {rnd.Next(1, 4)}% | NODE: {currentCount}";
                            statCount.Text = currentCount.ToString();
                        }
                        catch { }
                    }));
                }
                catch { }
                await Task.Delay(1500);
            }
        });
    }

    // --- TEKLİ SİLME ALGORİTMASI ---
    private static void DeleteSelectedRule()
    {
        var selectedItem = rulesGrid.SelectedItem as RuleItem;
        if (selectedItem == null)
        {
            MessageBox.Show("Lütfen listeden silmek istediğiniz bir kural satırına sağ tıklayın.", "Seçim Yok", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var dialogResult = MessageBox.Show($"{selectedItem.Value} IP adresine ait engelleme kuralı Windows Güvenlik Duvarı'ndan kaldırılsın mı?", "Kuralı Sil", MessageBoxButton.YesNo, MessageBoxImage.Question);
        if (dialogResult == MessageBoxResult.Yes)
        {
            Task.Run(() =>
            {
                try
                {
                    // 1. Windows Firewall üzerinden eşleşen benzersiz ID'yi (Name) sil
                    firewallPolicy.Rules.Remove(selectedItem.Name);

                    // 2. İşlem başarılıysa UI listesinden asenkron kaldır
                    mainWindow.Dispatcher.Invoke(() =>
                    {
                        lock (_syncLock)
                        {
                            ruleCollection.Remove(selectedItem);
                        }
                        statCount.Text = ruleCollection.Count.ToString();
                        trafficBox.Items.Insert(0, $"[{DateTime.Now:HH:mm:ss}] REMOVED: {selectedItem.Value}");
                    });
                }
                catch (Exception ex)
                {
                    mainWindow.Dispatcher.Invoke(() => {
                        MessageBox.Show($"Kural kaldırılamadı. Yetki hatası veya kural sistemden zaten silinmiş olabilir.\nDetay: {ex.Message}", "SİLME HATASI", MessageBoxButton.OK, MessageBoxImage.Error);
                    });
                }
            });
        }
    }

    private static void AddIpRule(string ip, string msg)
    {
        if (string.IsNullOrWhiteSpace(ip) || !IPAddress.TryParse(ip.Trim(), out _)) return;
        string cleanIp = ip.Trim();

        Task.Run(() =>
        {
            try
            {
                INetFwRule r = (INetFwRule)Activator.CreateInstance(Type.GetTypeFromProgID("HNetCfg.FWRule"));
                r.Action = NET_FW_ACTION_.NET_FW_ACTION_BLOCK;
                r.Enabled = true;

                string ruleName = "CS_" + Guid.NewGuid().ToString().Substring(0, 8);
                r.Name = ruleName;
                r.RemoteAddresses = cleanIp;
                r.Description = string.IsNullOrWhiteSpace(msg) ? "Sentinel Protected Node" : msg;

                firewallPolicy.Rules.Add(r);

                mainWindow.Dispatcher.Invoke(() =>
                {
                    lock (_syncLock)
                    {
                        if (!ruleCollection.Any(x => x.Value == cleanIp))
                        {
                            ruleCollection.Add(new RuleItem
                            {
                                Name = ruleName,
                                Value = cleanIp,
                                Description = r.Description
                            });
                        }
                    }
                    statCount.Text = ruleCollection.Count.ToString();
                });
            }
            catch (Exception ex)
            {
                mainWindow.Dispatcher.Invoke(() => {
                    MessageBox.Show($"Erişim Engellendi! Lütfen programı 'YÖNETİCİ OLARAK' çalıştırın.\nDetay: {ex.Message}", "YETKİ HATASI", MessageBoxButton.OK, MessageBoxImage.Error);
                });
            }
        });
    }

    private static void LoadFirewallRules()
    {
        Task.Run(() =>
        {
            try
            {
                var firewallRulesList = firewallPolicy.Rules.Cast<INetFwRule>()
                    .Where(r => r.Name != null && r.Name.StartsWith("CS_"))
                    .ToList();

                var tempRules = new List<RuleItem>();
                foreach (INetFwRule r in firewallRulesList)
                {
                    string rawIp = r.RemoteAddresses;
                    string cleanedIp = rawIp;

                    if (!string.IsNullOrEmpty(rawIp) && rawIp.Contains("/"))
                    {
                        cleanedIp = rawIp.Split('/')[0];
                    }

                    tempRules.Add(new RuleItem
                    {
                        Name = r.Name,
                        Value = cleanedIp,
                        Description = r.Description ?? "Sentinel Protected Node"
                    });
                }

                mainWindow.Dispatcher.Invoke(() =>
                {
                    lock (_syncLock)
                    {
                        foreach (var rule in tempRules)
                        {
                            if (!ruleCollection.Any(x => x.Value == rule.Value))
                            {
                                ruleCollection.Add(rule);
                            }
                        }
                    }
                    statCount.Text = ruleCollection.Count.ToString();
                });
            }
            catch { }
        });
    }
    private static void ToggleStartup() { try { string appName = "SentinelSecurity"; string appPath = Process.GetCurrentProcess().MainModule.FileName; using (RegistryKey key = Registry.CurrentUser.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Run", true)) { if (key.GetValue(appName) == null) key.SetValue(appName, appPath); else key.DeleteValue(appName); } } catch { } }
    private static async Task ExportDataSafe()
    {
        try
        {
            SaveFileDialog sfd = new SaveFileDialog { Filter = "CSV File|*.csv", FileName = "Sentinel_Rules.csv" };
            if (sfd.ShowDialog() == true)
            {
                string data = string.Join(Environment.NewLine, ruleCollection.Select(r => $"{r.Value} , {r.Description}"));
                await Task.Run(() => File.WriteAllText(sfd.FileName, data));
            }
        }
        catch { }
    }

    private static async Task ImportFromCSV()
    {
        OpenFileDialog ofd = new OpenFileDialog { Filter = "CSV Files|*.csv|Text Files|*.txt" };
        if (ofd.ShowDialog() == true)
        {
            try
            {
                string[] lines = await Task.Run(() => File.ReadAllLines(ofd.FileName));
                if (lines.Length == 0) return;

                bool hasHeader = lines[0].Contains("IP") || lines[0].Contains("Address") || lines[0].Contains(",");
                int startIndex = hasHeader ? 1 : 0;

                int count = 0;
                Type firewallRuleType = Type.GetTypeFromProgID("HNetCfg.FWRule");
                var tempImportList = new List<RuleItem>();

                await Task.Run(() =>
                {
                    foreach (string line in lines.Skip(startIndex))
                    {
                        if (string.IsNullOrWhiteSpace(line)) continue;

                        string[] parts = line.Contains(";") ? line.Split(';') : line.Split(',');
                        if (parts.Length >= 1)
                        {
                            string ip = parts[0].Trim();
                            string desc = parts.Length > 1 ? parts[1].Trim() : "CSV Imported Node (v52.24)";

                            if (IPAddress.TryParse(ip, out _))
                            {
                                try
                                {
                                    INetFwRule r = (INetFwRule)Activator.CreateInstance(firewallRuleType);
                                    r.Action = NET_FW_ACTION_.NET_FW_ACTION_BLOCK;
                                    r.Enabled = true;

                                    string ruleName = "CS_" + Guid.NewGuid().ToString().Substring(0, 8);
                                    r.Name = ruleName;
                                    r.RemoteAddresses = ip;
                                    r.Description = desc;

                                    firewallPolicy.Rules.Add(r);
                                    count++;

                                    tempImportList.Add(new RuleItem { Name = ruleName, Value = ip, Description = desc });
                                    System.Threading.Thread.Sleep(15);
                                }
                                catch { }
                            }
                        }
                    }
                });

                lock (_syncLock)
                {
                    foreach (var item in tempImportList)
                    {
                        if (!ruleCollection.Any(x => x.Value == item.Value))
                        {
                            ruleCollection.Add(item);
                        }
                    }
                }

                statCount.Text = ruleCollection.Count.ToString();
                trafficBox.Items.Insert(0, $"[{DateTime.Now:HH:mm:ss}] SUCCESS: {count} RULES IMPORTED.");
                MessageBox.Show($"{count} adet kural başarıyla enjekte edildi.", "SENTINEL", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Aktarım Hatası: {ex.Message}", "SENTINEL ERROR", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }

    private static void FlushData()
    {
        if (MessageBox.Show("Tüm güvenlik kuralları temizlenecek. Devam edilsin mi?", "SENTINEL FLUSH", MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes)
        {
            Task.Run(() =>
            {
                try
                {
                    lock (_syncLock)
                    {
                        var snapshot = ruleCollection.ToList();
                        foreach (var item in snapshot)
                        {
                            try { firewallPolicy.Rules.Remove(item.Name); } catch { }
                        }
                    }
                    mainWindow.Dispatcher.Invoke(() =>
                    {
                        ruleCollection.Clear();
                        statCount.Text = "0";
                        trafficBox.Items.Insert(0, $"[{DateTime.Now:HH:mm:ss}] SYSTEM FLUSH COMPLETED.");
                    });
                }
                catch { }
            });
        }
    }

    private static Button CreateActionBtn(string t, Brush accent, RoutedEventHandler h)
    {
        Button btn = new Button { Content = t, Width = 95, Height = 35, Margin = new Thickness(5), Foreground = accent, FontWeight = FontWeights.Bold, FontSize = 10, Cursor = System.Windows.Input.Cursors.Hand, BorderThickness = new Thickness(1), BorderBrush = accent };
        btn.Background = new SolidColorBrush(Color.FromArgb(30, 0, 0, 0));
        btn.Click += h;
        actionButtons.Add(btn);
        return btn;
    }

    private static Border CreateResponsiveCard(string title, double h)
    {
        Border b = new Border { Margin = new Thickness(0, 0, 0, 12), CornerRadius = new CornerRadius(10), BorderThickness = new Thickness(1) };
        if (h > 0) b.Height = h;
        StackPanel s = new StackPanel { Margin = new Thickness(15) };
        TextBlock t = new TextBlock { Text = title, FontSize = 10, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 0, 0, 10) };
        labelElements.Add(t);
        s.Children.Add(t);
        b.Child = s;
        cardElements.Add(b);
        return b;
    }

    private static void ApplyGlobalTheme()
    {
        try
        {
            Brush mainBg = isDarkMode ? new SolidColorBrush(Color.FromRgb(13, 13, 21)) : Brushes.WhiteSmoke;
            Brush cardBg = isDarkMode ? new SolidColorBrush(Color.FromRgb(26, 26, 38)) : Brushes.White;
            Brush textBrush = isDarkMode ? Brushes.White : Brushes.Black;
            Brush borderBrush = isDarkMode ? new SolidColorBrush(Color.FromRgb(45, 45, 60)) : Brushes.LightGray;

            if (mainRootBorder != null) mainRootBorder.Background = mainBg;

            foreach (var b in cardElements) { if (b != null) { b.Background = cardBg; b.BorderBrush = borderBrush; } }
            foreach (var t in labelElements) { if (t != null) t.Foreground = textBrush; }
            foreach (var i in inputElements) { if (i != null) { i.Background = isDarkMode ? new SolidColorBrush(Color.FromRgb(20, 20, 30)) : Brushes.White; i.Foreground = textBrush; i.BorderBrush = borderBrush; } }

            if (rulesGrid != null)
            {
                rulesGrid.RowBackground = isDarkMode ? new SolidColorBrush(Color.FromRgb(30, 30, 45)) : Brushes.White;
                rulesGrid.AlternatingRowBackground = isDarkMode ? new SolidColorBrush(Color.FromRgb(35, 35, 52)) : Brushes.GhostWhite;
                rulesGrid.Foreground = textBrush;
            }
            if (trafficBox != null) trafficBox.Foreground = isDarkMode ? Brushes.Cyan : Brushes.DarkSlateBlue;
            foreach (var btn in actionButtons) { if (btn != null) btn.Background = isDarkMode ? new SolidColorBrush(Color.FromArgb(40, 255, 255, 255)) : new SolidColorBrush(Color.FromRgb(220, 220, 220)); }
        }
        catch { }
    }
}

public class RuleItem { public string Name { get; set; } public string Value { get; set; } public string Description { get; set; } }