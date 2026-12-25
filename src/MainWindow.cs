using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Win32;

namespace ParselAtlasPC
{
    public class MainWindow : Window
    {
        private PersistedPcState _state;
        private readonly TileService _tileService = new TileService();
        private readonly List<HeatmapPoint> _heatmapPoints;
        private readonly InteractiveMapControl _map;

        private string _selectedParcelId;
        private string _inspectedNeighborId;
        private int _activePanelIndex = 0;

        // Preserve user search form values across panel re-renders
        private string _searchIl = "Ankara";
        private string _searchIlce = "Çankaya";
        private string _searchMah = "Oran";
        private string _searchAda = "28410";
        private string _searchParsel = "12";
        private string _searchAddr = "Turan Güneş Bulvarı Oran";

        // UI containers
        private readonly Border _sidePanelHost = new Border();
        private readonly TextBlock _statusText = new TextBlock();
        private readonly TextBlock _measureReadout = new TextBlock();
        private readonly TextBlock _neighborBanner = new TextBlock();
        private readonly Border _neighborBannerBox = new Border();

        // Dark palette brushes
        private static readonly Brush BgDeep = new SolidColorBrush(Color.FromRgb(11, 17, 32));
        private static readonly Brush SurfaceDark = new SolidColorBrush(Color.FromRgb(17, 24, 39));
        private static readonly Brush CardDark = new SolidColorBrush(Color.FromRgb(30, 41, 59));
        private static readonly Brush BorderCol = new SolidColorBrush(Color.FromRgb(51, 65, 85));
        private static readonly Brush Cyan = new SolidColorBrush(Color.FromRgb(56, 189, 248));
        private static readonly Brush Emerald = new SolidColorBrush(Color.FromRgb(16, 185, 129));
        private static readonly Brush Amber = new SolidColorBrush(Color.FromRgb(245, 158, 11));
        private static readonly Brush TextPrimary = new SolidColorBrush(Color.FromRgb(248, 250, 252));
        private static readonly Brush TextMuted = new SolidColorBrush(Color.FromRgb(148, 163, 184));

        public MainWindow()
        {
            Title = "ParselAtlas Pro PC — Parsel, İmar, Emlak Analizi ve Saha Navigasyon Sistemi";
            Width = 1440;
            Height = 880;
            MinWidth = 1120;
            MinHeight = 700;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            Background = BgDeep;
            Foreground = TextPrimary;

            _state = GeoAndReportService.LoadState();
            _heatmapPoints = SampleDataFactory.CreateHeatmapPoints();
            var first = _state.Parcels.FirstOrDefault(p => p.Id == _state.LastSelectedParcelId) ?? _state.Parcels.First();
            _selectedParcelId = first.Id;

            _map = new InteractiveMapControl
            {
                TileService = _tileService,
                CenterLat = first.Centroid.Lat,
                CenterLon = first.Centroid.Lon,
                Zoom = 17.0,
                Layer = MapLayerType.SATELLITE,
                ShowCadastral = true,
                HeatmapPoints = _heatmapPoints,
                Parcels = _state.Parcels,
                SelectedParcelId = _selectedParcelId
            };
            _tileService.TileLoaded += () => Dispatcher.BeginInvoke(new Action(() => _map.InvalidateVisual()));
            _map.MapClicked += OnMapClicked;

            Content = BuildRootLayout();
            RenderActivePanel();

            Loaded += (s, e) =>
            {
                if (!_state.LegalAccepted) ShowLegalDialog();
            };
        }

        private ParcelRecord SelectedParcel
        {
            get { return _state.Parcels.FirstOrDefault(p => p.Id == _selectedParcelId) ?? _state.Parcels.First(); }
        }

        private void Persist()
        {
            _state.LastSelectedParcelId = _selectedParcelId;
            GeoAndReportService.SaveState(_state);
        }

        private void SetStatus(string msg)
        {
            _statusText.Text = string.Format("[{0:HH:mm:ss}] {1}", DateTime.Now, msg);
        }

        private void ShowLegalDialog()
        {
            var res = MessageBox.Show(
                "ParselAtlas Pro PC, resmi kapalı kadastro web servislerine izinsiz doğrudan/dolaylı erişim yapmaz.\n\n" +
                "Uygulama yalnızca yetkili açık harita API'lerini (OpenStreetMap, Esri, OpenTopoMap, Nominatim), " +
                "belediyelerin açık e-İmar bağlantılarını ve kullanıcının kendi yüklediği KML/KMZ/GeoJSON/DXF/PDF dosyalarını işler.\n\n" +
                "Resmi işlem öncesinde ilgili Tapu Müdürlüğü ve Belediyeden teyit alınız.",
                "Yasal Uyumluluk ve Veri Kaynağı Bildirimi",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
            if (res == MessageBoxResult.OK)
            {
                _state.LegalAccepted = true;
                Persist();
            }
        }

        private UIElement BuildRootLayout()
        {
            var root = new Grid();
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(52) });
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(30) });

            // Top Command Header
            var topBar = new Border { Background = SurfaceDark, BorderBrush = BorderCol, BorderThickness = new Thickness(0, 0, 0, 1), Padding = new Thickness(14, 6, 14, 6) };
            var topStack = new DockPanel { LastChildFill = false };

            var brand = new TextBlock
            {
                Text = "PARSELATLAS PRO PC",
                FontSize = 16,
                FontWeight = FontWeights.ExtraBold,
                Foreground = Cyan,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 20, 0)
            };
            DockPanel.SetDock(brand, Dock.Left);
            topStack.Children.Add(brand);

            // Map Layer Buttons
            var layerWrap = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            layerWrap.Children.Add(MakeTopBtn("Uydu", () => { _map.Layer = MapLayerType.SATELLITE; _map.InvalidateVisual(); SetStatus("Katman: Uydu"); }));
            layerWrap.Children.Add(MakeTopBtn("Hibrit", () => { _map.Layer = MapLayerType.HYBRID; _map.InvalidateVisual(); SetStatus("Katman: Hibrit"); }));
            layerWrap.Children.Add(MakeTopBtn("Sokak", () => { _map.Layer = MapLayerType.STREET; _map.InvalidateVisual(); SetStatus("Katman: Sokak (OSM)"); }));
            layerWrap.Children.Add(MakeTopBtn("Topografik", () => { _map.Layer = MapLayerType.TOPOGRAPHIC; _map.InvalidateVisual(); SetStatus("Katman: Topografik"); }));
            layerWrap.Children.Add(MakeTopBtn("Kadastro Aç/Kapa", () => { _map.ShowCadastral = !_map.ShowCadastral; _map.InvalidateVisual(); }));
            layerWrap.Children.Add(MakeTopBtn("Isı Haritası", () => { _map.ShowHeatmap = !_map.ShowHeatmap; _map.InvalidateVisual(); SetStatus(_map.ShowHeatmap ? "Isı haritası aktif" : "Isı haritası kapalı"); }));
            DockPanel.SetDock(layerWrap, Dock.Left);
            topStack.Children.Add(layerWrap);

            // Right Export & Import Toolbar
            var ioWrap = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            ioWrap.Children.Add(MakeTopBtn("İçe Aktar (KML/DXF/GeoJSON)", ImportGeoFileDialog, Emerald));
            ioWrap.Children.Add(MakeTopBtn("PDF Sunum", () => ExportFile("PDF"), Cyan));
            ioWrap.Children.Add(MakeTopBtn("KML", () => ExportFile("KML")));
            ioWrap.Children.Add(MakeTopBtn("KMZ", () => ExportFile("KMZ")));
            ioWrap.Children.Add(MakeTopBtn("GeoJSON", () => ExportFile("GEOJSON")));
            DockPanel.SetDock(ioWrap, Dock.Right);
            topStack.Children.Add(ioWrap);

            topBar.Child = topStack;
            Grid.SetRow(topBar, 0);
            root.Children.Add(topBar);

            // Main Split Area: Left Nav Rail | Center Tool/Detail Drawer | Right Interactive Map
            var body = new Grid();
            body.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(168) });
            body.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(460) });
            body.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            // Column 0: Left Navigation Menu
            var navBorder = new Border { Background = SurfaceDark, BorderBrush = BorderCol, BorderThickness = new Thickness(0, 0, 1, 0), Padding = new Thickness(8, 12, 8, 12) };
            var navStack = new StackPanel();
            string[] navLabels = {
                "1. Sorgula & Geçmiş",
                "2. Parsel & Tapu Kartı",
                "3. İmar & İnşaat",
                "4. Piyasa & Fizibilite",
                "5. Saha & Offline",
                "6. Portföy & Karşılaştır",
                "7. Handoff & Yasal"
            };
            for (int i = 0; i < navLabels.Length; i++)
            {
                int idx = i;
                var btn = new Button
                {
                    Content = navLabels[i],
                    Height = 40,
                    Margin = new Thickness(0, 3, 0, 3),
                    HorizontalContentAlignment = HorizontalAlignment.Left,
                    Padding = new Thickness(12, 0, 8, 0),
                    Background = CardDark,
                    Foreground = TextPrimary,
                    BorderBrush = BorderCol,
                    FontWeight = FontWeights.SemiBold,
                    FontSize = 12.5
                };
                btn.Click += (s, e) => { _activePanelIndex = idx; RenderActivePanel(); };
                navStack.Children.Add(btn);
            }
            navBorder.Child = navStack;
            Grid.SetColumn(navBorder, 0);
            body.Children.Add(navBorder);

            // Column 1: Active Module Panel
            _sidePanelHost.Background = BgDeep;
            _sidePanelHost.BorderBrush = BorderCol;
            _sidePanelHost.BorderThickness = new Thickness(0, 0, 1, 0);
            Grid.SetColumn(_sidePanelHost, 1);
            body.Children.Add(_sidePanelHost);

            // Column 2: Interactive Map + Overlay Controls
            var mapHost = new Grid();
            mapHost.Children.Add(_map);

            // Measurement Floating Bar (Top-Left of Map)
            var mBar = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(225, 17, 24, 39)),
                BorderBrush = BorderCol,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(8, 6, 8, 6),
                Margin = new Thickness(12),
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Top
            };
            var mStack = new StackPanel();
            var mBtns = new StackPanel { Orientation = Orientation.Horizontal };
            mBtns.Children.Add(MakeTopBtn("Seçim Modu", () => SetMeasureMode(MeasureMode.NONE)));
            mBtns.Children.Add(MakeTopBtn("Mesafe/Cephe", () => SetMeasureMode(MeasureMode.DISTANCE)));
            mBtns.Children.Add(MakeTopBtn("Poligon Alan", () => SetMeasureMode(MeasureMode.AREA)));
            mBtns.Children.Add(MakeTopBtn("Eğim/Kot", () => SetMeasureMode(MeasureMode.SLOPE)));
            mBtns.Children.Add(MakeTopBtn("Temizle", () => { _map.MeasurePoints.Clear(); UpdateMeasureText(); _map.InvalidateVisual(); }));
            mStack.Children.Add(mBtns);
            _measureReadout.Foreground = Cyan;
            _measureReadout.FontSize = 11.5;
            _measureReadout.Margin = new Thickness(4, 4, 4, 0);
            _measureReadout.Text = "Haritada herhangi bir noktaya tıklayarak parsel seçebilir, fare tekerleği ile yakınlaşabilirsiniz.";
            mStack.Children.Add(_measureReadout);
            mBar.Child = mStack;
            mapHost.Children.Add(mBar);

            // Zoom Controls (Bottom-Right of Map)
            var zStack = new StackPanel
            {
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Bottom,
                Margin = new Thickness(14)
            };
            zStack.Children.Add(MakeTopBtn("  +  ", () => { _map.Zoom = Math.Min(19.0, _map.Zoom + 1.0); _map.InvalidateVisual(); }));
            zStack.Children.Add(MakeTopBtn("  -  ", () => { _map.Zoom = Math.Max(5.0, _map.Zoom - 1.0); _map.InvalidateVisual(); }));
            zStack.Children.Add(MakeTopBtn("Parsele Odaklan", () => FocusOnParcel(SelectedParcel), Cyan));
            mapHost.Children.Add(zStack);

            // Neighbor Quick Inspect Banner (Bottom-Left of Map)
            _neighborBannerBox.Background = new SolidColorBrush(Color.FromArgb(240, 17, 24, 39));
            _neighborBannerBox.BorderBrush = Amber;
            _neighborBannerBox.BorderThickness = new Thickness(1.5);
            _neighborBannerBox.CornerRadius = new CornerRadius(10);
            _neighborBannerBox.Padding = new Thickness(12, 8, 12, 8);
            _neighborBannerBox.Margin = new Thickness(12);
            _neighborBannerBox.HorizontalAlignment = HorizontalAlignment.Left;
            _neighborBannerBox.VerticalAlignment = VerticalAlignment.Bottom;
            _neighborBannerBox.Visibility = Visibility.Collapsed;
            _neighborBanner.Foreground = TextPrimary;
            _neighborBanner.FontSize = 12;
            _neighborBannerBox.Child = _neighborBanner;
            mapHost.Children.Add(_neighborBannerBox);

            Grid.SetColumn(mapHost, 2);
            body.Children.Add(mapHost);

            Grid.SetRow(body, 1);
            root.Children.Add(body);

            // Status Bar
            var statusBorder = new Border { Background = SurfaceDark, BorderBrush = BorderCol, BorderThickness = new Thickness(0, 1, 0, 0), Padding = new Thickness(12, 4, 12, 4) };
            _statusText.Foreground = TextMuted;
            _statusText.FontSize = 11.5;
            _statusText.Text = "ParselAtlas Pro PC Hazır — Android 17 Handoff Uyumlu • Yalnızca Yetkili Açık Veri & Kullanıcı Dosyaları";
            statusBorder.Child = _statusText;
            Grid.SetRow(statusBorder, 2);
            root.Children.Add(statusBorder);

            return root;
        }

        private void SetMeasureMode(MeasureMode mode)
        {
            _map.MeasureMode = mode;
            if (mode == MeasureMode.NONE) _map.MeasurePoints.Clear();
            UpdateMeasureText();
            _map.InvalidateVisual();
        }

        private void UpdateMeasureText()
        {
            if (_map.MeasureMode == MeasureMode.NONE)
            {
                _measureReadout.Text = string.Format("Seçili: {0} ({1}) • {2:N0} m²", SelectedParcel.DisplayTitle, SelectedParcel.AdaParselLabel, SelectedParcel.AreaM2);
            }
            else if (_map.MeasureMode == MeasureMode.DISTANCE)
            {
                double d = CoordinateEngine.PolylineMeters(_map.MeasurePoints);
                _measureReadout.Text = string.Format("Mesafe Ölçümü ({0} nokta): {1:F2} m — Haritaya tıklayarak nokta ekleyin", _map.MeasurePoints.Count, d);
            }
            else if (_map.MeasureMode == MeasureMode.AREA)
            {
                double a = CoordinateEngine.PolygonAreaM2(_map.MeasurePoints);
                _measureReadout.Text = string.Format("Poligon Alanı ({0} nokta): {1:N0} m² ({2:F3} Dönüm)", _map.MeasurePoints.Count, a, a / 1000.0);
            }
            else if (_map.MeasureMode == MeasureMode.SLOPE)
            {
                if (_map.MeasurePoints.Count >= 2)
                {
                    var p1 = _map.MeasurePoints[_map.MeasurePoints.Count - 2];
                    var p2 = _map.MeasurePoints[_map.MeasurePoints.Count - 1];
                    double d = Math.Max(0.1, CoordinateEngine.DistanceMeters(p1, p2));
                    double de = p2.ElevationM - p1.ElevationM;
                    _measureReadout.Text = string.Format("Mesafe: {0:F1}m | Kot Farkı: {1:F1}m | Eğim: %{2:F2}", d, de, (de / d) * 100.0);
                }
                else _measureReadout.Text = "Eğim / kot farkı için haritada 2 nokta işaretleyin.";
            }
        }

        private void OnMapClicked(GeoPoint pt)
        {
            if (_map.MeasureMode != MeasureMode.NONE)
            {
                _map.MeasurePoints.Add(pt);
                UpdateMeasureText();
                _map.InvalidateVisual();
                return;
            }

            var hit = _state.Parcels.FirstOrDefault(p => CoordinateEngine.PointInPolygon(pt, p.Corners));
            if (hit != null)
            {
                if (SelectedParcel.NeighborIds != null && SelectedParcel.NeighborIds.Contains(hit.Id))
                {
                    _inspectedNeighborId = hit.Id;
                    _map.InspectedNeighborId = hit.Id;
                    double diff = hit.AreaM2 - SelectedParcel.AreaM2;
                    _neighborBanner.Text = string.Format("Komşu Parsel: {0} | {1:N0} m² ({2:+0;-0} m²) | {3} | KAKS: {4} | {5:N0} ₺/m²",
                        hit.AdaParselLabel, hit.AreaM2, diff, hit.Nitelik, hit.Zoning.Kaks, hit.Market.AvgUnitPriceTry);
                    _neighborBannerBox.Visibility = Visibility.Visible;
                    _map.InvalidateVisual();
                    return;
                }
                SelectParcel(hit, false, "Harita");
            }
            else
            {
                var created = CreatePointParcel(pt.Lat, pt.Lon, "Harita Seçimi");
                _state.Parcels.Insert(0, created);
                SelectParcel(created, false, "Harita");
            }
        }

        private void SelectParcel(ParcelRecord p, bool focus, string queryType)
        {
            _selectedParcelId = p.Id;
            _inspectedNeighborId = null;
            _neighborBannerBox.Visibility = Visibility.Collapsed;
            _map.SelectedParcelId = p.Id;
            _map.InspectedNeighborId = null;
            if (focus) FocusOnParcel(p);
            _state.SearchHistory.Insert(0, new SearchHistoryItem
            {
                QueryType = queryType,
                Title = string.Format("{0} ({1})", p.DisplayTitle, p.AdaParselLabel),
                Subtitle = string.Format("{0:N0} m² • {1}", p.AreaM2, p.Nitelik),
                ParcelId = p.Id,
                Lat = p.Centroid.Lat,
                Lon = p.Centroid.Lon
            });
            if (_state.SearchHistory.Count > 30) _state.SearchHistory.RemoveAt(_state.SearchHistory.Count - 1);
            Persist();
            UpdateMeasureText();
            _map.InvalidateVisual();
            RenderActivePanel();
            SetStatus(string.Format("Seçildi: {0} ({1})", p.DisplayTitle, p.AdaParselLabel));
        }

        private void FocusOnParcel(ParcelRecord p)
        {
            _map.CenterLat = p.Centroid.Lat;
            _map.CenterLon = p.Centroid.Lon;
            _map.Zoom = 17.4;
            _map.InvalidateVisual();
        }

        private ParcelRecord CreatePointParcel(double lat, double lon, string label)
        {
            double mLat = 111132.0, mLon = 111320.0 * Math.Max(0.2, Math.Cos(lat * Math.PI / 180.0));
            double hw = 18.0 / mLon, hh = 15.0 / mLat;
            var corners = new List<GeoPoint>
            {
                new GeoPoint(lat + hh, lon - hw, 850),
                new GeoPoint(lat + hh, lon + hw, 851),
                new GeoPoint(lat - hh, lon + hw, 852),
                new GeoPoint(lat - hh, lon - hw, 850.5)
            };
            string id = "PC-" + Guid.NewGuid().ToString("N").Substring(0, 6).ToUpperInvariant();
            return new ParcelRecord
            {
                Id = id, Il = label, Ilce = "Harita Seçimi", Mahalle = "Konum Poligonu", TapuMahalle = "Konum Poligonu",
                Ada = "100", Parsel = id.Substring(id.Length - 3), Pafta = "AÇIK-VERİ",
                Mevki = string.Format(CultureInfo.InvariantCulture, "{0:F4}°, {1:F4}°", lat, lon),
                Nitelik = "Arsa / İnceleme", AreaM2 = CoordinateEngine.PolygonAreaM2(corners),
                KatMulkiyetiStatus = "Belirtilmedi",
                AddressText = string.Format(CultureInfo.InvariantCulture, "Konum: {0:F6}°, {1:F6}°", lat, lon),
                Centroid = new GeoPoint(lat, lon, 850), Corners = corners
            };
        }

        private void RenderActivePanel()
        {
            var scroll = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Padding = new Thickness(14) };
            var stack = new StackPanel();
            switch (_activePanelIndex)
            {
                case 0: BuildSearchPanel(stack); break;
                case 1: BuildParcelDetailPanel(stack); break;
                case 2: BuildZoningPanel(stack); break;
                case 3: BuildMarketPanel(stack); break;
                case 4: BuildFieldOfflinePanel(stack); break;
                case 5: BuildPortfolioComparePanel(stack); break;
                case 6: BuildHandoffLegalPanel(stack); break;
            }
            scroll.Content = stack;
            _sidePanelHost.Child = scroll;
        }

        private static readonly string[] TurkishProvinces = new[] {
            "Adana","Adıyaman","Afyonkarahisar","Ağrı","Aksaray","Amasya","Ankara","Antalya","Ardahan","Artvin",
            "Aydın","Balıkesir","Bartın","Batman","Bayburt","Bilecik","Bingöl","Bitlis","Bolu","Burdur",
            "Bursa","Çanakkale","Çankırı","Çorum","Denizli","Diyarbakır","Düzce","Edirne","Elazığ","Erzincan",
            "Erzurum","Eskişehir","Gaziantep","Giresun","Gümüşhane","Hakkari","Hatay","Iğdır","Isparta","İstanbul",
            "İzmir","Kahramanmaraş","Karabük","Karaman","Kars","Kastamonu","Kayseri","Kırıkkale","Kırklareli","Kırşehir",
            "Kilis","Kocaeli","Konya","Kütahya","Malatya","Manisa","Mardin","Mersin","Muğla","Muş",
            "Nevşehir","Niğde","Ordu","Osmaniye","Rize","Sakarya","Samsun","Şanlıurfa","Siirt","Sinop",
            "Şırnak","Sivas","Tekirdağ","Tokat","Trabzon","Tunceli","Uşak","Van","Yalova","Yozgat","Zonguldak"
        };

        // PANEL 1: SEARCH & HISTORY
        private void BuildSearchPanel(StackPanel root)
        {
            root.Children.Add(MakeTitle("Gelişmiş Arama ve Konum Sorgulama"));

            // Administrative Card
            var adminCard = MakeCard("İdari Sorgu (81 İl / İlçe / Mahalle / Ada / Parsel)");
            var cbIl = new ComboBox { ItemsSource = TurkishProvinces, IsEditable = true, Text = _searchIl, Margin = new Thickness(0, 2, 0, 6), Height = 28 };
            var tbIlce = MakeInput(_searchIlce); var tbMah = MakeInput(_searchMah);
            var tbAda = MakeInput(_searchAda); var tbParsel = MakeInput(_searchParsel);
            adminCard.Children.Add(MakeRow2("İl (81 İl)", cbIl, "İlçe", tbIlce));
            adminCard.Children.Add(MakeLabeled("Mahalle / Köy", tbMah));
            adminCard.Children.Add(MakeRow2("Ada No", tbAda, "Parsel No", tbParsel));
            adminCard.Children.Add(MakeActionBtn("İdari Sorgu Çalıştır", Cyan, () =>
            {
                _searchIl = (cbIl.Text ?? "").Trim();
                _searchIlce = tbIlce.Text.Trim();
                _searchMah = tbMah.Text.Trim();
                _searchAda = tbAda.Text.Trim();
                _searchParsel = tbParsel.Text.Trim();

                // Match only verified / user-imported parcels (never stale auto-generated placeholders)
                var found = _state.Parcels.FirstOrDefault(x =>
                    !x.Id.StartsWith("PC-") &&
                    x.Il.Equals(_searchIl, StringComparison.OrdinalIgnoreCase) &&
                    (string.IsNullOrWhiteSpace(_searchIlce) || x.Ilce.Equals(_searchIlce, StringComparison.OrdinalIgnoreCase)) &&
                    (string.IsNullOrWhiteSpace(_searchMah) || x.Mahalle.Equals(_searchMah, StringComparison.OrdinalIgnoreCase) || x.TapuMahalle.IndexOf(_searchMah, StringComparison.OrdinalIgnoreCase) >= 0) &&
                    (string.IsNullOrWhiteSpace(_searchAda) || x.Ada.Equals(_searchAda, StringComparison.OrdinalIgnoreCase)) &&
                    (string.IsNullOrWhiteSpace(_searchParsel) || x.Parsel.Equals(_searchParsel, StringComparison.OrdinalIgnoreCase)));
                if (found != null)
                {
                    SelectParcel(found, true, "İdari");
                    return;
                }

                SetStatus(string.Format("Konum aranıyor: {0} / {1} / {2}...", _searchIl, _searchIlce, _searchMah));
                string qIl = _searchIl, qIlce = _searchIlce, qMah = _searchMah, qAda = _searchAda, qParsel = _searchParsel;
                Task.Run(() => GeoAndReportService.GeocodeAdministrative(qIl, qIlce, qMah)).ContinueWith(t =>
                {
                    Dispatcher.Invoke(() =>
                    {
                        var geo = t.Result;
                        if (geo == null)
                        {
                            SetStatus("Konum bulunamadı. İnternet bağlantısını veya il/ilçe/mahalle yazımını kontrol edin.");
                            MessageBox.Show("Girilen İl / İlçe / Mahalle için açık harita konumu çözümlenemedi. İnternet bağlantınızı ve yazımı kontrol ediniz.", "Konum Bulunamadı", MessageBoxButton.OK, MessageBoxImage.Warning);
                            return;
                        }
                        var p = CreatePointParcel(geo.Item2, geo.Item3, string.IsNullOrWhiteSpace(qIl) ? "Türkiye" : qIl);
                        p.Il = qIl;
                        p.Ilce = qIlce;
                        p.Mahalle = qMah;
                        p.TapuMahalle = qMah;
                        p.Ada = string.IsNullOrWhiteSpace(qAda) ? "-" : qAda;
                        p.Parsel = string.IsNullOrWhiteSpace(qParsel) ? "-" : qParsel;
                        p.AddressText = geo.Item1;
                        p.Mevki = string.Format("{0} / {1}", qMah, qIlce);
                        p.Zoning.MunicipalityName = qIlce + " Belediyesi";
                        p.MunicipalMismatchNote = "Mahalle/köy merkezine konumlandı (" + geo.Item1 + "). Kesin TKGM parsel sınırını KML/KMZ/GeoJSON/DXF yükleyerek haritaya oturtabilirsiniz.";
                        _state.Parcels.Insert(0, p);
                        SelectParcel(p, false, "İdari");
                        _map.CenterLat = geo.Item2;
                        _map.CenterLon = geo.Item3;
                        _map.Zoom = 15.5;
                        _map.InvalidateVisual();
                        SetStatus(string.Format("Konum bulundu: {0} ({1:F5}°, {2:F5}°)", geo.Item1, geo.Item2, geo.Item3));
                    });
                });
            }));
            adminCard.Children.Add(MakeActionBtn("Resmi TKGM Parsel Sorgu Sitesini Aç (KML İndirmek İçin)", CardDark, () =>
            {
                try { Process.Start("https://parselsorgu.tkgm.gov.tr/"); } catch { }
            }));
            root.Children.Add(WrapCard(adminCard));

            // Open Address Search Card
            var addrCard = MakeCard("Açık Adres – Parsel Otomatik Eşleştirme");
            var tbAddr = MakeInput(_searchAddr);
            var addrResults = new StackPanel();
            addrCard.Children.Add(MakeLabeled("Sokak / Cadde / Bina Adresi", tbAddr));
            addrCard.Children.Add(MakeActionBtn("Adresi Çözümle ve Parsel Eşleştir", Emerald, () =>
            {
                _searchAddr = tbAddr.Text.Trim();
                addrResults.Children.Clear();
                string q = _searchAddr.ToLowerInvariant();
                var local = _state.Parcels.Where(p => !p.Id.StartsWith("PC-") && (p.AddressText.ToLowerInvariant().Contains(q) || p.Mahalle.ToLowerInvariant().Contains(q) || p.Ilce.ToLowerInvariant().Contains(q))).ToList();
                foreach (var lp in local)
                {
                    var itemBtn = MakeActionBtn(string.Format("{0} ({1})", lp.AddressText, lp.AdaParselLabel), CardDark, () =>
                    {
                        SelectParcel(lp, true, "Adres");
                        if (!string.IsNullOrWhiteSpace(lp.MunicipalMismatchNote)) MessageBox.Show(lp.MunicipalMismatchNote, "Belediye - Tapu Birim Farkı Uyarısı", MessageBoxButton.OK, MessageBoxImage.Warning);
                    });
                    addrResults.Children.Add(itemBtn);
                }
                Task.Run(() => GeoAndReportService.SearchAnyOpenGeocoder(_searchAddr)).ContinueWith(t =>
                {
                    Dispatcher.Invoke(() =>
                    {
                        foreach (var m in t.Result)
                        {
                            var match = m;
                            var b = MakeActionBtn(string.Format("Konum: {0} ({1:F5}, {2:F5})", match.Item1.Length > 55 ? match.Item1.Substring(0, 55) + "..." : match.Item1, match.Item2, match.Item3), CardDark, () =>
                            {
                                var cp = CreatePointParcel(match.Item2, match.Item3, "Adres");
                                cp.AddressText = match.Item1;
                                cp.MunicipalMismatchNote = "Açık adres koordinatı çözümlendi; belediye–tapu mahalle adı farklılık gösterebilir.";
                                _state.Parcels.Insert(0, cp);
                                SelectParcel(cp, true, "Adres");
                            });
                            addrResults.Children.Add(b);
                        }
                    });
                });
            }));
            addrCard.Children.Add(addrResults);
            root.Children.Add(WrapCard(addrCard));

            // Coordinate Search & Multi-Datum Converter (WGS84 / ITRF95 / ED50)
            var coordCard = MakeCard("Koordinat Sorgulama (WGS84 / ITRF95 TM / ED50)");
            var cbDatum = new ComboBox { ItemsSource = new[] { "WGS84", "ITRF95 (TM33)", "ED50" }, SelectedIndex = 0, Margin = new Thickness(0, 4, 0, 6) };
            var tbC1 = MakeInput("39.847500"); var tbC2 = MakeInput("32.826200");
            var lblConv = new TextBlock { Foreground = Emerald, FontSize = 11.5, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 6) };
            cbDatum.SelectionChanged += (s, e) =>
            {
                if (cbDatum.SelectedIndex == 0) { tbC1.Text = "39.847500"; tbC2.Text = "32.826200"; }
                else if (cbDatum.SelectedIndex == 1) { tbC1.Text = "485124.50"; tbC2.Text = "4411205.80"; }
                else { tbC1.Text = "39.848310"; tbC2.Text = "32.826890"; }
            };
            coordCard.Children.Add(cbDatum);
            coordCard.Children.Add(MakeRow2("Enlem / Y (Sağa)", tbC1, "Boylam / X (Yukarı)", tbC2));
            coordCard.Children.Add(lblConv);
            coordCard.Children.Add(MakeActionBtn("Dönüştür ve Haritada Odakla", Cyan, () =>
            {
                double v1, v2;
                if (!double.TryParse(tbC1.Text.Replace(",", "."), NumberStyles.Float, CultureInfo.InvariantCulture, out v1) ||
                    !double.TryParse(tbC2.Text.Replace(",", "."), NumberStyles.Float, CultureInfo.InvariantCulture, out v2))
                { SetStatus("Geçersiz sayısal koordinat."); return; }
                double lat = v1, lon = v2;
                if (cbDatum.SelectedIndex == 1) { var r = CoordinateEngine.Itrf95TMToWgs84(v1, v2, 33); lat = r.Item1; lon = r.Item2; }
                else if (cbDatum.SelectedIndex == 2) { var r = CoordinateEngine.Ed50ToWgs84(v1, v2); lat = r.Item1; lon = r.Item2; }
                var pt = new GeoPoint(lat, lon);
                lblConv.Text = string.Format("WGS84: {0}\nITRF95: {1}\nED50: {2}",
                    CoordinateEngine.FormatCoord(pt, CoordDatum.WGS84),
                    CoordinateEngine.FormatCoord(pt, CoordDatum.ITRF95),
                    CoordinateEngine.FormatCoord(pt, CoordDatum.ED50));
                var cp = CreatePointParcel(lat, lon, "Koordinat");
                _state.Parcels.Insert(0, cp);
                SelectParcel(cp, true, "Koordinat");
            }));
            root.Children.Add(WrapCard(coordCard));

            // Search History
            var histCard = MakeCard(string.Format("Akıllı Arama Geçmişi ({0})", _state.SearchHistory.Count));
            foreach (var h in _state.SearchHistory.Take(8))
            {
                var target = _state.Parcels.FirstOrDefault(p => p.Id == h.ParcelId);
                histCard.Children.Add(MakeActionBtn(string.Format("[{0}] {1}", h.QueryType, h.Title), CardDark, () => { if (target != null) SelectParcel(target, true, h.QueryType); }));
            }
            root.Children.Add(WrapCard(histCard));
        }

        // PANEL 2: PARCEL ATTRIBUTES & TAPU ARCHIVE
        private void BuildParcelDetailPanel(StackPanel root)
        {
            var p = SelectedParcel;
            root.Children.Add(MakeTitle("Parsel Öznitelik, Tapu ve Mülkiyet Kartı"));

            var card = MakeCard(string.Format("{0} — {1}", p.DisplayTitle, p.AdaParselLabel));
            if (!string.IsNullOrWhiteSpace(p.MunicipalMismatchNote))
            {
                card.Children.Add(new TextBlock { Text = "UYARI: " + p.MunicipalMismatchNote, Foreground = Amber, TextWrapping = TextWrapping.Wrap, FontSize = 11.5, Margin = new Thickness(0, 0, 0, 6) });
            }
            card.Children.Add(MakeInfo("Yüzölçümü", string.Format("{0:N0} m² ({1:F2} Dönüm)", p.AreaM2, p.AreaM2 / 1000.0)));
            card.Children.Add(MakeInfo("Taşınmaz Niteliği", p.Nitelik));
            card.Children.Add(MakeInfo("Pafta / Mevki", string.Format("{0} • {1}", p.Pafta, p.Mevki)));
            card.Children.Add(MakeInfo("Tapu Birimi", p.TapuMahalle));
            card.Children.Add(MakeInfo("Kat Mülkiyeti / B.B.", string.Format("{0} ({1} Bağımsız Bölüm)", p.KatMulkiyetiStatus, p.IndependentUnitsCount)));
            card.Children.Add(MakeInfo("Adres", p.AddressText));
            card.Children.Add(MakeInfo("Tahmini Piyasa Değeri", string.Format("₺{0:N0} (₺{1:N0}/m²)", p.EstimatedValueTry, p.Market.AvgUnitPriceTry)));
            root.Children.Add(WrapCard(card));

            // Corner Coordinates (WGS84 / ITRF95 / ED50)
            var cCard = MakeCard(string.Format("Köşe Koordinatları ({0} Nokta)", p.Corners.Count));
            for (int i = 0; i < p.Corners.Count; i++)
            {
                var c = p.Corners[i];
                var nxt = p.Corners[(i + 1) % p.Corners.Count];
                double edge = CoordinateEngine.DistanceMeters(c, nxt);
                cCard.Children.Add(new TextBlock
                {
                    Text = string.Format("P{0}: {1}  |  {2}  (Cephe: {3:F1}m)", i + 1,
                        CoordinateEngine.FormatCoord(c, CoordDatum.WGS84),
                        CoordinateEngine.FormatCoord(c, CoordDatum.ITRF95), edge),
                    Foreground = TextPrimary, FontSize = 11, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 2, 0, 2)
                });
            }
            root.Children.Add(WrapCard(cCard));

            // Tapu & Şerh Archive (User-based)
            var tCard = MakeCard("Tapu, Hisse & Şerh Takip Arşivi (Kullanıcı Bazlı)");
            tCard.Children.Add(new TextBlock
            {
                Text = "Halka açık servislerde malik, hisse, ipotek ve haciz yer almaz. e-Devlet/Web-Tapu belgelerinizi ve notlarınızı buraya ekleyebilirsiniz.",
                Foreground = TextMuted, FontSize = 11, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 6)
            });
            var tbTTitle = MakeInput(""); var tbTNote = MakeInput("");
            tCard.Children.Add(MakeLabeled("Belge / Şerh Başlığı", tbTTitle));
            tCard.Children.Add(MakeLabeled("Tapu / İpotek / Hisse Notu", tbTNote));
            var btnRow = new StackPanel { Orientation = Orientation.Horizontal };
            btnRow.Children.Add(MakeActionBtn("Not Kaydet", Cyan, () =>
            {
                if (string.IsNullOrWhiteSpace(tbTTitle.Text) && string.IsNullOrWhiteSpace(tbTNote.Text)) return;
                p.TapuAttachments.Insert(0, new TapuAttachment { Title = tbTTitle.Text.Trim(), Type = "NOT", NoteText = tbTNote.Text.Trim() });
                Persist(); RenderActivePanel(); SetStatus("Tapu notu kaydedildi.");
            }));
            btnRow.Children.Add(MakeActionBtn("PDF/Görsel Ekle", Emerald, () =>
            {
                var dlg = new OpenFileDialog { Filter = "Tapu Belgeleri|*.pdf;*.png;*.jpg;*.jpeg" };
                if (dlg.ShowDialog() == true)
                {
                    p.TapuAttachments.Insert(0, new TapuAttachment { Title = Path.GetFileName(dlg.FileName), Type = dlg.FileName.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase) ? "PDF" : "GÖRSEL", FilePath = dlg.FileName, NoteText = "Kullanıcı tarafından arşivlendi." });
                    Persist(); RenderActivePanel(); SetStatus("Tapu belgesi eklendi.");
                }
            }));
            tCard.Children.Add(btnRow);
            foreach (var a in p.TapuAttachments)
            {
                tCard.Children.Add(new TextBlock { Text = string.Format("• [{0}] {1}: {2}", a.Type, a.Title, a.NoteText), Foreground = TextPrimary, FontSize = 11.5, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 3, 0, 2) });
            }
            root.Children.Add(WrapCard(tCard));
        }

        // PANEL 3: ZONING & CONSTRUCTION CALCULATOR
        private void BuildZoningPanel(StackPanel root)
        {
            var p = SelectedParcel;
            root.Children.Add(MakeTitle("İmar Durumu ve İnşaat Alanı Hesaplayıcı"));

            var zCard = MakeCard("Belediye İmar Katmanı: " + p.Zoning.MunicipalityName);
            zCard.Children.Add(MakeInfo("Fonksiyon & Nizam", string.Format("{0} ({1})", p.Zoning.ZoneType, p.Zoning.Nizam)));
            zCard.Children.Add(MakeInfo("Bahçe Çekme", string.Format("Ön {0}m • Yan {1}m • Arka {2}m", p.Zoning.FrontSetbackM, p.Zoning.SideSetbackM, p.Zoning.RearSetbackM)));
            zCard.Children.Add(MakeInfo("Yola Terk / Yeşil Alan", p.Zoning.GreenAreaNote));
            if (!string.IsNullOrWhiteSpace(p.Zoning.EImarUrl))
            {
                zCard.Children.Add(MakeActionBtn("Belediye Resmi e-İmar Sayfasını Aç", Cyan, () => { try { Process.Start(p.Zoning.EImarUrl); } catch { } }));
            }
            root.Children.Add(WrapCard(zCard));

            var calc = MakeCard("Otomatik İnşaat Alanı Hesaplayıcı");
            var tbArea = MakeInput(p.AreaM2.ToString("F0", CultureInfo.InvariantCulture));
            var tbDeduct = MakeInput(p.Zoning.RoadDeductionPercent.ToString(CultureInfo.InvariantCulture));
            var tbTaks = MakeInput(p.Zoning.Taks.ToString(CultureInfo.InvariantCulture));
            var tbKaks = MakeInput(p.Zoning.Kaks.ToString(CultureInfo.InvariantCulture));
            var tbHmax = MakeInput(p.Zoning.HMaxMeters.ToString(CultureInfo.InvariantCulture));
            var tbUnit = MakeInput("120");
            var lblRes = new TextBlock { Foreground = Emerald, FontSize = 12, FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 6, 0, 6) };

            Action recalc = () =>
            {
                double a = ParseD(tbArea.Text, p.AreaM2), ded = ParseD(tbDeduct.Text, 0), taks = ParseD(tbTaks.Text, 0.3), kaks = ParseD(tbKaks.Text, 1.5), unit = Math.Max(30, ParseD(tbUnit.Text, 120));
                double net = a * (1.0 - ded / 100.0);
                double baseF = net * taks, emsal = net * kaks, gross = emsal * 1.25;
                int units = Math.Max(1, (int)Math.Floor(emsal / unit));
                lblRes.Text = string.Format("Net İmar Parseli: {0:N0} m²\nTaban Oturumu (TAKS): {1:N0} m²\nEmsal İnşaat Alanı (KAKS): {2:N0} m²\nToplam Brüt İnşaat (~1.25x): {3:N0} m²\nTahmini Bağımsız Bölüm: {4} Adet (~{5:F0} m²)", net, baseF, emsal, gross, units, unit);
            };

            calc.Children.Add(MakeRow2("Parsel Alanı (m²)", tbArea, "Terk Oranı (%)", tbDeduct));
            calc.Children.Add(MakeRow2("TAKS", tbTaks, "KAKS (Emsal)", tbKaks));
            calc.Children.Add(MakeRow2("Hmax (m)", tbHmax, "Ort. Daire (m²)", tbUnit));
            calc.Children.Add(lblRes);
            var bRow = new StackPanel { Orientation = Orientation.Horizontal };
            bRow.Children.Add(MakeActionBtn("Hesapla", Emerald, recalc));
            bRow.Children.Add(MakeActionBtn("Parsele Kaydet", Cyan, () =>
            {
                p.Zoning.Taks = ParseD(tbTaks.Text, p.Zoning.Taks);
                p.Zoning.Kaks = ParseD(tbKaks.Text, p.Zoning.Kaks);
                p.Zoning.HMaxMeters = ParseD(tbHmax.Text, p.Zoning.HMaxMeters);
                p.Zoning.RoadDeductionPercent = ParseD(tbDeduct.Text, p.Zoning.RoadDeductionPercent);
                recalc(); Persist(); SetStatus("İmar değerleri güncellendi.");
            }));
            calc.Children.Add(bRow);
            recalc();
            root.Children.Add(WrapCard(calc));
        }

        // PANEL 4: MARKET HEATMAP, VALUATION & FEASIBILITY
        private void BuildMarketPanel(StackPanel root)
        {
            var p = SelectedParcel;
            root.Children.Add(MakeTitle("Emlak Değeri, Isı Haritası ve Fizibilite"));

            var hmCard = MakeCard("Alım-Satım Yoğunluk (Isı) Haritası (2020 - 2026)");
            var slYear = new Slider { Minimum = 2020, Maximum = 2026, Value = _map.HeatmapYear, TickFrequency = 1, IsSnapToTickEnabled = true, Margin = new Thickness(0, 4, 0, 4) };
            var lblYear = new TextBlock { Text = "Seçili Yıl: " + _map.HeatmapYear, Foreground = Amber, FontWeight = FontWeights.Bold };
            slYear.ValueChanged += (s, e) => { _map.HeatmapYear = (int)slYear.Value; lblYear.Text = "Seçili Yıl: " + _map.HeatmapYear; _map.ShowHeatmap = true; _map.InvalidateVisual(); };
            var cbMetric = new ComboBox { ItemsSource = new[] { "Ana Taşınmaz Satışları", "Bağımsız Bölüm Satışları", "İpotekli İşlemler" }, SelectedIndex = (int)_map.HeatmapMetric, Margin = new Thickness(0, 4, 0, 6) };
            cbMetric.SelectionChanged += (s, e) => { _map.HeatmapMetric = (HeatmapMetric)cbMetric.SelectedIndex; _map.ShowHeatmap = true; _map.InvalidateVisual(); };
            hmCard.Children.Add(lblYear); hmCard.Children.Add(slYear); hmCard.Children.Add(cbMetric);
            hmCard.Children.Add(MakeActionBtn("Isı Haritasını Haritada Aç/Kapa", Amber, () => { _map.ShowHeatmap = !_map.ShowHeatmap; _map.InvalidateVisual(); }));
            root.Children.Add(WrapCard(hmCard));

            var valCard = MakeCard("Rayiç ve Piyasa Değerlemesi");
            valCard.Children.Add(MakeInfo("Tahmini Toplam Değer", string.Format("₺{0:N0}", p.EstimatedValueTry)));
            valCard.Children.Add(MakeInfo("Tahmini Değer Bandı", string.Format("₺{0:N0}  —  ₺{1:N0}", p.EstimatedMinValueTry, p.EstimatedMaxValueTry)));
            valCard.Children.Add(MakeInfo("m² Birim Fiyat & Artış", string.Format("₺{0:N0}/m²  •  Yıllık +%{1}", p.Market.AvgUnitPriceTry, p.Market.AnnualAppreciationPct)));
            foreach (var c in p.Market.Comparables)
                valCard.Children.Add(new TextBlock { Text = string.Format("• {0} ({1}m) — ₺{2:N0}/m²", c.Title, c.DistanceM, c.UnitPriceTry), Foreground = TextMuted, FontSize = 11.5, Margin = new Thickness(0, 2, 0, 2) });
            root.Children.Add(WrapCard(valCard));

            var fCard = MakeCard("Yatırım, Kat Karşılığı ve Fizibilite Hesaplayıcı");
            var tbShare = MakeInput("45"); var tbCost = MakeInput("28500");
            var tbSale = MakeInput(((long)(p.Market.AvgUnitPriceTry * 1.45)).ToString()); var tbRent = MakeInput(p.Market.AvgMonthlyRentPerUnitTry.ToString());
            var lblFeas = new TextBlock { Foreground = Emerald, FontSize = 12, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 6, 0, 6) };
            Action calcFeas = () =>
            {
                double net = p.AreaM2 * (1.0 - p.Zoning.RoadDeductionPercent / 100.0);
                double buildM2 = net * p.Zoning.Kaks * 1.22;
                double share = Math.Max(10, Math.Min(80, ParseD(tbShare.Text, 45))) / 100.0;
                double cost = ParseD(tbCost.Text, 28500), sale = ParseD(tbSale.Text, 65000), rent = ParseD(tbRent.Text, 40000);
                double ownerM2 = buildM2 * share, contrM2 = buildM2 * (1.0 - share);
                double totalCost = buildM2 * cost, contrProfit = contrM2 * sale - totalCost;
                double annualRent = (ownerM2 / 115.0) * rent * 12.0;
                double payback = annualRent > 0 ? p.EstimatedValueTry / annualRent : 0;
                lblFeas.Text = string.Format("Toplam Proje: {0:N0} m²\nArsa Sahibi Payı: {1:N0} m² (₺{2:N0})\nİnşaat Maliyeti: ₺{3:N0}\nMüteahhit Net Karı: ₺{4:N0}\nYıllık Kira Getirisi: ₺{5:N0} | Amortisman: {6:F1} Yıl",
                    buildM2, ownerM2, ownerM2 * sale, totalCost, contrProfit, annualRent, payback);
            };
            fCard.Children.Add(MakeRow2("Kat Karşılığı (%)", tbShare, "İnşaat Maliyeti (₺/m²)", tbCost));
            fCard.Children.Add(MakeRow2("Satış Birim (₺/m²)", tbSale, "Aylık Daire Kirası (₺)", tbRent));
            fCard.Children.Add(lblFeas);
            fCard.Children.Add(MakeActionBtn("Fizibiliteyi Hesapla", Emerald, calcFeas));
            calcFeas();
            root.Children.Add(WrapCard(fCard));
        }

        // PANEL 5: FIELD, ROUTE, CORNER BEARINGS & OFFLINE CACHE
        private void BuildFieldOfflinePanel(StackPanel root)
        {
            var p = SelectedParcel;
            root.Children.Add(MakeTitle("Navigasyon, Köşe Rehberi, Offline & Saha"));

            var navCard = MakeCard("Parsele Rota ve Yol Tarifi");
            navCard.Children.Add(MakeActionBtn("Google Haritalar'da Yol Tarifi Başlat", Cyan, () =>
            {
                try { Process.Start(string.Format(CultureInfo.InvariantCulture, "https://www.google.com/maps/dir/?api=1&destination={0:F6},{1:F6}", p.Centroid.Lat, p.Centroid.Lon)); } catch { }
            }));
            for (int i = 0; i < p.Corners.Count; i++)
            {
                double d = CoordinateEngine.DistanceMeters(p.Centroid, p.Corners[i]);
                double brg = CoordinateEngine.BearingDegrees(p.Centroid, p.Corners[i]);
                navCard.Children.Add(new TextBlock { Text = string.Format("Merkez → Köşe P{0}: {1:F1}m • Azimut {2:F0}°", i + 1, d, brg), Foreground = TextMuted, FontSize = 11.5 });
            }
            root.Children.Add(WrapCard(navCard));

            var offCard = MakeCard("Çevrimdışı Harita Önbelleği (Offline Cache)");
            var lblCache = new TextBlock { Text = string.Format("Toplam PC Önbellek: {0:F2} MB • Parsel Durumu: {1}", _tileService.GetCacheSizeMb(), p.IsOfflineCached ? "Hazır ✓" : "Önbellekte Değil"), Foreground = Cyan, FontSize = 12, Margin = new Thickness(0, 0, 0, 6) };
            offCard.Children.Add(lblCache);
            var oRow = new StackPanel { Orientation = Orientation.Horizontal };
            oRow.Children.Add(MakeActionBtn("Bölgeyi Önbelleğe Al", Emerald, () =>
            {
                SetStatus("Çevrimdışı harita karoları indiriliyor...");
                _tileService.PrefetchOfflineAreaAsync(p.Centroid.Lat, p.Centroid.Lon).ContinueWith(t =>
                {
                    Dispatcher.Invoke(() =>
                    {
                        p.IsOfflineCached = true;
                        Persist();
                        lblCache.Text = string.Format("Toplam PC Önbellek: {0:F2} MB • {1} karo kaydedildi ✓", _tileService.GetCacheSizeMb(), t.Result);
                        SetStatus("Çevrimdışı paket hazırlandı.");
                    });
                });
            }));
            oRow.Children.Add(MakeActionBtn("Önbelleği Temizle", CardDark, () => { _tileService.ClearCache(); lblCache.Text = "Önbellek temizlendi (0.00 MB)"; }));
            offCard.Children.Add(oRow);
            root.Children.Add(WrapCard(offCard));

            var nCard = MakeCard("Saha Notu ve Arazi Medyası");
            var tbNT = MakeInput(""); var tbNC = MakeInput("");
            nCard.Children.Add(MakeLabeled("Saha Notu Başlığı", tbNT));
            nCard.Children.Add(MakeLabeled("Arazi Gözlemi / Not", tbNC));
            var nRow = new StackPanel { Orientation = Orientation.Horizontal };
            nRow.Children.Add(MakeActionBtn("Notu Kaydet", Cyan, () =>
            {
                if (string.IsNullOrWhiteSpace(tbNT.Text) && string.IsNullOrWhiteSpace(tbNC.Text)) return;
                p.FieldNotes.Insert(0, new FieldNote { Title = tbNT.Text.Trim(), Content = tbNC.Text.Trim(), Type = "YAZILI" });
                Persist(); RenderActivePanel();
            }));
            nRow.Children.Add(MakeActionBtn("Foto/Video/Ses Ekle", Emerald, () =>
            {
                var dlg = new OpenFileDialog { Filter = "Medya Dosyaları|*.jpg;*.jpeg;*.png;*.mp4;*.m4a;*.wav;*.mp3" };
                if (dlg.ShowDialog() == true)
                {
                    p.FieldNotes.Insert(0, new FieldNote { Title = Path.GetFileName(dlg.FileName), Type = "MEDYA", Content = dlg.FileName, FilePath = dlg.FileName });
                    Persist(); RenderActivePanel();
                }
            }));
            nCard.Children.Add(nRow);
            foreach (var n in p.FieldNotes)
                nCard.Children.Add(new TextBlock { Text = string.Format("• [{0}] {1}: {2}", n.Type, n.Title, n.Content), Foreground = TextPrimary, FontSize = 11.5, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 3, 0, 2) });
            root.Children.Add(WrapCard(nCard));
        }

        // PANEL 6: PORTFOLIO FOLDERS & 2-4 PARCEL SIDE-BY-SIDE COMPARISON
        private void BuildPortfolioComparePanel(StackPanel root)
        {
            root.Children.Add(MakeTitle("Portföy Yönetimi & Yan Yana Karşılaştırma"));

            var p = SelectedParcel;
            var tagCard = MakeCard("Aktif Parsel Klasör ve Durum Etiketi: " + p.AdaParselLabel);
            var cbFolder = new ComboBox { ItemsSource = _state.Folders, SelectedItem = p.PortfolioFolder, Margin = new Thickness(0, 4, 0, 4) };
            var cbStatus = new ComboBox { ItemsSource = new[] { "Satılık", "İmar Bekliyor", "İncelendi", "Teklif Verildi", "Arşiv" }, SelectedItem = p.StatusTag, Margin = new Thickness(0, 4, 0, 6) };
            tagCard.Children.Add(cbFolder); tagCard.Children.Add(cbStatus);
            tagCard.Children.Add(MakeActionBtn("Etiketi Güncelle", Cyan, () =>
            {
                if (cbFolder.SelectedItem != null) p.PortfolioFolder = cbFolder.SelectedItem.ToString();
                if (cbStatus.SelectedItem != null) p.StatusTag = cbStatus.SelectedItem.ToString();
                Persist(); RenderActivePanel(); SetStatus("Portföy etiketi güncellendi.");
            }));
            root.Children.Add(WrapCard(tagCard));

            var listCard = MakeCard("Kayıtlı Portföyüm (" + _state.Parcels.Count + ")");
            foreach (var item in _state.Parcels)
            {
                var cur = item;
                bool isCmp = _state.ComparedIds.Contains(cur.Id);
                var row = new DockPanel { Margin = new Thickness(0, 3, 0, 3) };
                var cmpBtn = MakeTopBtn(isCmp ? "Karşılaştır ✓" : "Karşılaştır", () =>
                {
                    if (_state.ComparedIds.Contains(cur.Id)) _state.ComparedIds.Remove(cur.Id);
                    else if (_state.ComparedIds.Count < 4) _state.ComparedIds.Add(cur.Id);
                    Persist(); RenderActivePanel();
                }, isCmp ? Emerald : CardDark);
                DockPanel.SetDock(cmpBtn, Dock.Right);
                row.Children.Add(cmpBtn);

                var selBtn = MakeActionBtn(string.Format("{0} • {1} [{2} | {3}]", cur.DisplayTitle, cur.AdaParselLabel, cur.PortfolioFolder, cur.StatusTag), CardDark, () => SelectParcel(cur, true, "Portföy"));
                row.Children.Add(selBtn);
                listCard.Children.Add(row);
            }
            root.Children.Add(WrapCard(listCard));

            var cmpCard = MakeCard(string.Format("Yan Yana Parsel Karşılaştırma ({0}/4)", _state.ComparedIds.Count));
            var compared = _state.ComparedIds.Select(id => _state.Parcels.FirstOrDefault(x => x.Id == id)).Where(x => x != null).ToList();
            if (compared.Count < 2)
            {
                cmpCard.Children.Add(new TextBlock { Text = "En az 2 parsel seçiniz.", Foreground = TextMuted, FontSize = 12 });
            }
            else
            {
                var grid = new Grid();
                for (int i = 0; i < compared.Count; i++) grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                for (int i = 0; i < compared.Count; i++)
                {
                    var cp = compared[i];
                    var col = new Border { Background = SurfaceDark, BorderBrush = BorderCol, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(8), Padding = new Thickness(8), Margin = new Thickness(2) };
                    var cs = new StackPanel();
                    cs.Children.Add(new TextBlock { Text = cp.Il + "/" + cp.Ilce, FontWeight = FontWeights.Bold, Foreground = Cyan, FontSize = 11.5 });
                    cs.Children.Add(new TextBlock { Text = cp.AdaParselLabel, FontWeight = FontWeights.SemiBold, FontSize = 11 });
                    cs.Children.Add(new TextBlock { Text = string.Format("{0:N0} m²\nTAKS:{1} KAKS:{2}\nHmax:{3}m\n₺{4:N0}/m²\n₺{5:F1}M", cp.AreaM2, cp.Zoning.Taks, cp.Zoning.Kaks, cp.Zoning.HMaxMeters, cp.Market.AvgUnitPriceTry, cp.EstimatedValueTry / 1e6), Foreground = TextPrimary, FontSize = 10.5, Margin = new Thickness(0, 4, 0, 0) });
                    col.Child = cs;
                    Grid.SetColumn(col, i);
                    grid.Children.Add(col);
                }
                cmpCard.Children.Add(grid);
            }
            root.Children.Add(WrapCard(cmpCard));
        }

        // PANEL 7: CROSS-DEVICE HANDOFF & LEGAL COMPLIANCE
        private void BuildHandoffLegalPanel(StackPanel root)
        {
            root.Children.Add(MakeTitle("Cross-Device Handoff (Telefon ↔ PC) & Yasal"));

            var hCard = MakeCard("Android Telefon ↔ PC Oturum Aktarımı (Handoff)");
            hCard.Children.Add(new TextBlock
            {
                Text = "Android 17 ParselAtlas Pro APK ile %100 uyumlu oturum kodu. Telefonda incelediğiniz parseli PC'de veya PC'dekini telefonda kaldığınız yerden açın.",
                Foreground = TextMuted, FontSize = 11.5, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 6)
            });
            var tbOut = MakeInput(""); tbOut.IsReadOnly = true;
            hCard.Children.Add(MakeActionBtn("PC Oturumu İçin Handoff Kodu Üret & Kopyala", Cyan, () =>
            {
                var p = SelectedParcel;
                var payload = new HandoffPayload
                {
                    parcelId = p.Id, il = p.Il, ilce = p.Ilce, ada = p.Ada, parsel = p.Parsel,
                    lat = _map.CenterLat, lon = _map.CenterLon, zoom = _map.Zoom,
                    layer = _map.Layer.ToString(), activeTab = "MAP", deviceName = Environment.MachineName + " (Windows PC)"
                };
                string token = GeoAndReportService.EncodeHandoffToken(payload);
                tbOut.Text = token;
                Clipboard.SetText(token);
                SetStatus("Handoff kodu üretildi ve panoya kopyalandı!");
            }));
            hCard.Children.Add(tbOut);

            var tbIn = MakeInput("");
            hCard.Children.Add(MakeLabeled("Android Telefondan Gelen Handoff Kodu", tbIn));
            hCard.Children.Add(MakeActionBtn("Telefondaki Oturumu PC'de Devam Ettir", Emerald, () =>
            {
                var payload = GeoAndReportService.DecodeHandoffToken(tbIn.Text);
                if (payload == null) { SetStatus("Geçersiz Handoff kodu."); return; }
                MapLayerType lyr;
                if (Enum.TryParse(payload.layer, out lyr)) _map.Layer = lyr;
                var existing = _state.Parcels.FirstOrDefault(x => x.Id == payload.parcelId);
                if (existing != null)
                {
                    _selectedParcelId = existing.Id;
                }
                else
                {
                    var cp = CreatePointParcel(payload.lat, payload.lon, payload.il);
                    cp.Id = payload.parcelId; cp.Ilce = payload.ilce; cp.Ada = payload.ada; cp.Parsel = payload.parsel;
                    _state.Parcels.Insert(0, cp);
                    _selectedParcelId = cp.Id;
                }
                _map.SelectedParcelId = _selectedParcelId;
                _map.CenterLat = payload.lat; _map.CenterLon = payload.lon; _map.Zoom = payload.zoom;
                _map.InvalidateVisual();
                Persist();
                SetStatus("Handoff başarıyla aktarıldı (" + payload.deviceName + " → PC)");
            }));
            root.Children.Add(WrapCard(hCard));

            var lCard = MakeCard("Yetkili Veri Kaynakları ve Yasal Uyumluluk");
            lCard.Children.Add(new TextBlock
            {
                Text = "• Resmi kapalı kadastro servislerine izinsiz erişim yapılmaz.\n• Yalnızca açık harita API'leri (OSM/Esri/OpenTopoMap/Nominatim), belediye e-İmar bağlantıları ve kullanıcı KML/KMZ/GeoJSON/DXF/PDF dosyaları işlenir.",
                Foreground = TextPrimary, FontSize = 11.5, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 6)
            });
            foreach (var ep in _state.MunicipalEndpoints)
                lCard.Children.Add(new TextBlock { Text = string.Format("• {0} [{1}] — {2}", ep.Municipality, ep.ServiceType, ep.Url), Foreground = Cyan, FontSize = 11, TextWrapping = TextWrapping.Wrap });
            root.Children.Add(WrapCard(lCard));
        }

        private void ImportGeoFileDialog()
        {
            var dlg = new OpenFileDialog { Filter = "CBS / Kadastro Dosyaları|*.kml;*.kmz;*.geojson;*.json;*.dxf" };
            if (dlg.ShowDialog() == true)
            {
                var imported = GeoAndReportService.ImportGeoFile(dlg.FileName);
                if (imported != null)
                {
                    _state.Parcels.Insert(0, imported);
                    SelectParcel(imported, true, "Dosya");
                    SetStatus(string.Format("Dosya içe aktarıldı: {0} ({1:N0} m²)", Path.GetFileName(dlg.FileName), imported.AreaM2));
                }
                else MessageBox.Show("Dosyada geçerli poligon koordinatı bulunamadı.", "İçe Aktarma", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void ExportFile(string fmt)
        {
            var p = SelectedParcel;
            string ext = fmt == "PDF" ? ".pdf" : fmt == "KML" ? ".kml" : fmt == "KMZ" ? ".kmz" : ".geojson";
            var dlg = new SaveFileDialog
            {
                FileName = string.Format("ParselAtlas_{0}_{1}_{2}{3}", p.Il, p.Ada, p.Parsel, ext),
                Filter = fmt + " Dosyası|*" + ext
            };
            if (dlg.ShowDialog() == true)
            {
                if (fmt == "PDF") GeoAndReportService.ExportCorporatePdf(dlg.FileName, p);
                else if (fmt == "KML") GeoAndReportService.ExportKml(dlg.FileName, p);
                else if (fmt == "KMZ") GeoAndReportService.ExportKmz(dlg.FileName, p);
                else GeoAndReportService.ExportGeoJson(dlg.FileName, p);
                SetStatus("Dışa aktarıldı: " + dlg.FileName);
                if (fmt == "PDF") { try { Process.Start(dlg.FileName); } catch { } }
            }
        }

        // UI Helpers
        private static double ParseD(string s, double fallback)
        {
            double v;
            return double.TryParse((s ?? "").Replace(",", "."), NumberStyles.Float, CultureInfo.InvariantCulture, out v) ? v : fallback;
        }

        private TextBlock MakeTitle(string txt)
        {
            return new TextBlock { Text = txt, FontSize = 16, FontWeight = FontWeights.Bold, Foreground = TextPrimary, Margin = new Thickness(0, 0, 0, 10) };
        }

        private StackPanel MakeCard(string header)
        {
            var sp = new StackPanel();
            sp.Children.Add(new TextBlock { Text = header, FontSize = 13, FontWeight = FontWeights.Bold, Foreground = Cyan, Margin = new Thickness(0, 0, 0, 8) });
            return sp;
        }

        private Border WrapCard(StackPanel content)
        {
            return new Border { Background = CardDark, BorderBrush = BorderCol, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(12), Padding = new Thickness(12), Margin = new Thickness(0, 0, 0, 12), Child = content };
        }

        private TextBox MakeInput(string initial)
        {
            return new TextBox { Text = initial, Background = SurfaceDark, Foreground = TextPrimary, BorderBrush = BorderCol, Padding = new Thickness(6, 4, 6, 4), Margin = new Thickness(0, 2, 0, 6), FontSize = 12 };
        }

        private StackPanel MakeLabeled(string label, UIElement ctrl)
        {
            var sp = new StackPanel();
            sp.Children.Add(new TextBlock { Text = label, Foreground = TextMuted, FontSize = 11 });
            sp.Children.Add(ctrl);
            return sp;
        }

        private Grid MakeRow2(string l1, UIElement c1, string l2, UIElement c2)
        {
            var g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            var p1 = MakeLabeled(l1, c1); var p2 = MakeLabeled(l2, c2);
            Grid.SetColumn(p1, 0); Grid.SetColumn(p2, 2);
            g.Children.Add(p1); g.Children.Add(p2);
            return g;
        }

        private StackPanel MakeInfo(string label, string val)
        {
            var sp = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 2, 0, 2) };
            sp.Children.Add(new TextBlock { Text = label + ": ", Foreground = TextMuted, FontSize = 12, FontWeight = FontWeights.SemiBold });
            sp.Children.Add(new TextBlock { Text = val, Foreground = TextPrimary, FontSize = 12, TextWrapping = TextWrapping.Wrap });
            return sp;
        }

        private Button MakeTopBtn(string text, Action onClick, Brush bg = null)
        {
            var b = new Button
            {
                Content = text,
                Padding = new Thickness(10, 4, 10, 4),
                Margin = new Thickness(3, 0, 3, 0),
                Background = bg ?? CardDark,
                Foreground = (bg == Cyan || bg == Emerald || bg == Amber) ? Brushes.Black : TextPrimary,
                BorderBrush = BorderCol,
                FontWeight = FontWeights.SemiBold,
                FontSize = 11.5
            };
            b.Click += (s, e) => onClick();
            return b;
        }

        private Button MakeActionBtn(string text, Brush bg, Action onClick)
        {
            var b = new Button
            {
                Content = text,
                Padding = new Thickness(10, 7, 10, 7),
                Margin = new Thickness(0, 4, 6, 4),
                Background = bg,
                Foreground = (bg == Cyan || bg == Emerald || bg == Amber) ? Brushes.Black : TextPrimary,
                BorderBrush = BorderCol,
                FontWeight = FontWeights.Bold,
                FontSize = 12
            };
            b.Click += (s, e) => onClick();
            return b;
        }
    }
}
