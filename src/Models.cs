using System;
using System.Collections.Generic;

namespace ParselAtlasPC
{
    public class GeoPoint
    {
        public double Lat { get; set; }
        public double Lon { get; set; }
        public double ElevationM { get; set; }

        public GeoPoint() { ElevationM = 850.0; }
        public GeoPoint(double lat, double lon, double elev = 850.0)
        {
            Lat = lat;
            Lon = lon;
            ElevationM = elev;
        }
    }

    public enum CoordDatum { WGS84, ITRF95, ED50 }
    public enum MapLayerType { SATELLITE, HYBRID, STREET, TOPOGRAPHIC }
    public enum MeasureMode { NONE, DISTANCE, AREA, SLOPE }
    public enum HeatmapMetric { ALL_SALES, UNIT_SALES, MORTGAGE }

    public class ZoningInfo
    {
        public string ZoneType { get; set; }
        public double Taks { get; set; }
        public double Kaks { get; set; }
        public double HMaxMeters { get; set; }
        public int MaxFloors { get; set; }
        public string Nizam { get; set; }
        public double FrontSetbackM { get; set; }
        public double SideSetbackM { get; set; }
        public double RearSetbackM { get; set; }
        public double RoadDeductionPercent { get; set; }
        public string GreenAreaNote { get; set; }
        public string MunicipalityName { get; set; }
        public string EImarUrl { get; set; }

        public ZoningInfo()
        {
            ZoneType = "Konut Alanı";
            Taks = 0.30;
            Kaks = 1.50;
            HMaxMeters = 18.5;
            MaxFloors = 6;
            Nizam = "Ayrık Nizam";
            FrontSetbackM = 5.0;
            SideSetbackM = 3.5;
            RearSetbackM = 5.0;
            GreenAreaNote = "";
            MunicipalityName = "";
            EImarUrl = "";
        }
    }

    public class ComparableListing
    {
        public string Title { get; set; }
        public int DistanceM { get; set; }
        public double AreaM2 { get; set; }
        public long PriceTry { get; set; }
        public long UnitPriceTry { get; set; }
        public string Source { get; set; }
        public ComparableListing() { Title = ""; Source = "Bölge Emsal"; }
    }

    public class MarketMetrics
    {
        public long AvgUnitPriceTry { get; set; }
        public long MinUnitPriceTry { get; set; }
        public long MaxUnitPriceTry { get; set; }
        public double AnnualAppreciationPct { get; set; }
        public long AvgMonthlyRentPerUnitTry { get; set; }
        public List<ComparableListing> Comparables { get; set; }

        public MarketMetrics()
        {
            AvgUnitPriceTry = 35000;
            MinUnitPriceTry = 30000;
            MaxUnitPriceTry = 42000;
            AnnualAppreciationPct = 36.0;
            AvgMonthlyRentPerUnitTry = 35000;
            Comparables = new List<ComparableListing>();
        }
    }

    public class HeatmapPoint
    {
        public double Lat { get; set; }
        public double Lon { get; set; }
        public int Year { get; set; }
        public int MainSalesCount { get; set; }
        public int UnitSalesCount { get; set; }
        public int MortgageCount { get; set; }
    }

    public class TapuAttachment
    {
        public string Id { get; set; }
        public string Title { get; set; }
        public string Type { get; set; }
        public string FilePath { get; set; }
        public string NoteText { get; set; }
        public string CreatedAt { get; set; }

        public TapuAttachment()
        {
            Id = Guid.NewGuid().ToString("N");
            Title = "";
            Type = "NOT";
            FilePath = "";
            NoteText = "";
            CreatedAt = DateTime.Now.ToString("dd.MM.yyyy HH:mm");
        }
    }

    public class FieldNote
    {
        public string Id { get; set; }
        public string Type { get; set; }
        public string Title { get; set; }
        public string Content { get; set; }
        public string FilePath { get; set; }
        public string CreatedAt { get; set; }

        public FieldNote()
        {
            Id = Guid.NewGuid().ToString("N");
            Type = "YAZILI";
            Title = "";
            Content = "";
            FilePath = "";
            CreatedAt = DateTime.Now.ToString("dd.MM.yyyy HH:mm");
        }
    }

    public class ParcelRecord
    {
        public string Id { get; set; }
        public string Il { get; set; }
        public string Ilce { get; set; }
        public string Mahalle { get; set; }
        public string TapuMahalle { get; set; }
        public string MunicipalMismatchNote { get; set; }
        public string Ada { get; set; }
        public string Parsel { get; set; }
        public string Pafta { get; set; }
        public string Mevki { get; set; }
        public string Nitelik { get; set; }
        public double AreaM2 { get; set; }
        public string KatMulkiyetiStatus { get; set; }
        public int IndependentUnitsCount { get; set; }
        public string AddressText { get; set; }
        public GeoPoint Centroid { get; set; }
        public List<GeoPoint> Corners { get; set; }
        public List<string> NeighborIds { get; set; }
        public ZoningInfo Zoning { get; set; }
        public MarketMetrics Market { get; set; }
        public string PortfolioFolder { get; set; }
        public string StatusTag { get; set; }
        public bool IsOfflineCached { get; set; }
        public List<TapuAttachment> TapuAttachments { get; set; }
        public List<FieldNote> FieldNotes { get; set; }

        public ParcelRecord()
        {
            Id = ""; Il = ""; Ilce = ""; Mahalle = ""; TapuMahalle = ""; MunicipalMismatchNote = "";
            Ada = ""; Parsel = ""; Pafta = ""; Mevki = ""; Nitelik = "Arsa"; KatMulkiyetiStatus = "";
            AddressText = ""; Centroid = new GeoPoint(); Corners = new List<GeoPoint>();
            NeighborIds = new List<string>(); Zoning = new ZoningInfo(); Market = new MarketMetrics();
            PortfolioFolder = "Takip Edilenler"; StatusTag = "İncelendi";
            TapuAttachments = new List<TapuAttachment>(); FieldNotes = new List<FieldNote>();
        }

        public string DisplayTitle { get { return string.Format("{0} / {1} • {2}", Il, Ilce, Mahalle); } }
        public string AdaParselLabel { get { return string.Format("Ada {0} / Parsel {1}", Ada, Parsel); } }
        public long EstimatedValueTry { get { return (long)(AreaM2 * Market.AvgUnitPriceTry); } }
        public long EstimatedMinValueTry { get { return (long)(AreaM2 * Market.MinUnitPriceTry); } }
        public long EstimatedMaxValueTry { get { return (long)(AreaM2 * Market.MaxUnitPriceTry); } }
    }

    public class SearchHistoryItem
    {
        public string QueryType { get; set; }
        public string Title { get; set; }
        public string Subtitle { get; set; }
        public string ParcelId { get; set; }
        public double Lat { get; set; }
        public double Lon { get; set; }
        public SearchHistoryItem() { QueryType = "İdari"; Title = ""; Subtitle = ""; ParcelId = ""; }
    }

    public class MunicipalEndpoint
    {
        public string Municipality { get; set; }
        public string ServiceType { get; set; }
        public string Url { get; set; }
        public MunicipalEndpoint() { Municipality = ""; ServiceType = "e-İmar"; Url = ""; }
    }

    public class HandoffPayload
    {
        public string parcelId { get; set; }
        public string il { get; set; }
        public string ilce { get; set; }
        public string ada { get; set; }
        public string parsel { get; set; }
        public double lat { get; set; }
        public double lon { get; set; }
        public double zoom { get; set; }
        public string layer { get; set; }
        public string activeTab { get; set; }
        public string deviceName { get; set; }
        public long timestamp { get; set; }

        public HandoffPayload()
        {
            parcelId = ""; il = ""; ilce = ""; ada = ""; parsel = "";
            zoom = 17.0; layer = "SATELLITE"; activeTab = "MAP"; deviceName = "Windows PC";
            timestamp = (long)(DateTime.UtcNow - new DateTime(1970, 1, 1)).TotalMilliseconds;
        }
    }

    public class PersistedPcState
    {
        public List<ParcelRecord> Parcels { get; set; }
        public List<SearchHistoryItem> SearchHistory { get; set; }
        public List<string> Folders { get; set; }
        public List<string> ComparedIds { get; set; }
        public List<MunicipalEndpoint> MunicipalEndpoints { get; set; }
        public bool LegalAccepted { get; set; }
        public string LastSelectedParcelId { get; set; }

        public PersistedPcState()
        {
            Parcels = new List<ParcelRecord>();
            SearchHistory = new List<SearchHistoryItem>();
            Folders = new List<string> { "Müşteriler", "Yatırımlık", "Takip Edilenler" };
            ComparedIds = new List<string>();
            MunicipalEndpoints = new List<MunicipalEndpoint>();
            LastSelectedParcelId = "";
        }
    }

    public static class SampleDataFactory
    {
        private static List<GeoPoint> Rect(double cLat, double cLon, double wM, double hM, double angleDeg, double elev)
        {
            double mLat = 111132.0;
            double mLon = 111320.0 * Math.Cos(cLat * Math.PI / 180.0);
            double rad = angleDeg * Math.PI / 180.0;
            double hw = wM / 2.0, hh = hM / 2.0;
            double[,] pts = new double[,] { { -hw, hh }, { hw, hh }, { hw, -hh }, { -hw, -hh } };
            var res = new List<GeoPoint>();
            for (int i = 0; i < 4; i++)
            {
                double rx = pts[i, 0] * Math.Cos(rad) - pts[i, 1] * Math.Sin(rad);
                double ry = pts[i, 0] * Math.Sin(rad) + pts[i, 1] * Math.Cos(rad);
                res.Add(new GeoPoint(cLat + ry / mLat, cLon + rx / mLon, elev + i * 1.4));
            }
            return res;
        }

        public static PersistedPcState CreateDefaultState()
        {
            double ankLat = 39.847500, ankLon = 32.826200;
            double istLat = 40.971800, istLon = 29.048600;
            double izmLat = 38.322400, izmLon = 26.764200;
            double antLat = 36.854200, antLon = 30.761500;
            double brsLat = 40.219400, brsLon = 28.943200;

            var parcels = new List<ParcelRecord>
            {
                new ParcelRecord
                {
                    Id = "ANK-28410-12", Il = "Ankara", Ilce = "Çankaya", Mahalle = "Oran",
                    TapuMahalle = "Yukarı Dikmen (Tapu Kaydı)",
                    MunicipalMismatchNote = "Belediyede 'Oran Mah.' görünmektedir; tapu kadastro kaydında 'Yukarı Dikmen Mah.' olarak geçebilir.",
                    Ada = "28410", Parsel = "12", Pafta = "İ29-c-18-b-2", Mevki = "Oran Diplomasi Sitesi Yakını",
                    Nitelik = "Arsa", AreaM2 = 1450.0, KatMulkiyetiStatus = "Müstakil İmarlı Arsa", IndependentUnitsCount = 0,
                    AddressText = "Turan Güneş Bulvarı No: 142, Oran, Çankaya / Ankara",
                    Centroid = new GeoPoint(ankLat, ankLon, 1062),
                    Corners = Rect(ankLat, ankLon, 42.0, 34.5, 8.0, 1060),
                    NeighborIds = new List<string> { "ANK-28410-11", "ANK-28410-13" },
                    Zoning = new ZoningInfo {
                        ZoneType = "Konut Alanı", Taks = 0.30, Kaks = 1.80, HMaxMeters = 24.5, MaxFloors = 8,
                        Nizam = "Ayrık Nizam (A-8)", FrontSetbackM = 5, SideSetbackM = 4, RearSetbackM = 5,
                        RoadDeductionPercent = 4, GreenAreaNote = "Kuzey cepheden 3m imar yolu terki bulunmaktadır.",
                        MunicipalityName = "Çankaya Belediyesi", EImarUrl = "https://keos.cankaya.bel.tr/imardurumu"
                    },
                    Market = new MarketMetrics {
                        AvgUnitPriceTry = 47250, MinUnitPriceTry = 42000, MaxUnitPriceTry = 54000, AnnualAppreciationPct = 38.5, AvgMonthlyRentPerUnitTry = 42000,
                        Comparables = new List<ComparableListing> {
                            new ComparableListing { Title = "Oran 1.280 m² Emsal 1.80 Arsa", DistanceM = 180, AreaM2 = 1280, PriceTry = 61500000, UnitPriceTry = 48046, Source = "Bölge Emsal" },
                            new ComparableListing { Title = "Turan Güneş Cepheli 1.600 m²", DistanceM = 320, AreaM2 = 1600, PriceTry = 79000000, UnitPriceTry = 49375, Source = "Piyasa Verisi" }
                        }
                    },
                    PortfolioFolder = "Yatırımlık", StatusTag = "Satılık", IsOfflineCached = true,
                    TapuAttachments = new List<TapuAttachment> {
                        new TapuAttachment { Title = "Web-Tapu Takyidat Kontrol Notu", Type = "NOT", NoteText = "Tam mülkiyet, ipotek/haciz kontrol edildi." }
                    },
                    FieldNotes = new List<FieldNote> {
                        new FieldNote { Title = "Saha Keşif Özeti", Type = "YAZILI", Content = "Güney cephe açık, %4 hafif eğimli, altyapı hazır." }
                    }
                },
                new ParcelRecord
                {
                    Id = "ANK-28410-11", Il = "Ankara", Ilce = "Çankaya", Mahalle = "Oran", TapuMahalle = "Yukarı Dikmen",
                    Ada = "28410", Parsel = "11", Pafta = "İ29-c-18-b-2", Mevki = "Oran Batı Cephe",
                    Nitelik = "Bina (Konut)", AreaM2 = 1220.0, KatMulkiyetiStatus = "Kat Mülkiyeti Kurulu", IndependentUnitsCount = 16,
                    AddressText = "Turan Güneş Bulvarı No: 140, Oran, Çankaya / Ankara",
                    Centroid = new GeoPoint(ankLat + 0.00005, ankLon - 0.00052, 1058),
                    Corners = Rect(ankLat + 0.00005, ankLon - 0.00052, 38.0, 32.0, 8.0, 1057),
                    NeighborIds = new List<string> { "ANK-28410-12" },
                    Zoning = new ZoningInfo { ZoneType = "Konut Alanı", Taks = 0.30, Kaks = 1.60, HMaxMeters = 21.5, MaxFloors = 7, Nizam = "Ayrık Nizam (A-7)", MunicipalityName = "Çankaya Belediyesi" },
                    Market = new MarketMetrics { AvgUnitPriceTry = 44500, MinUnitPriceTry = 40000, MaxUnitPriceTry = 49000, AnnualAppreciationPct = 35.0, AvgMonthlyRentPerUnitTry = 38000 },
                    PortfolioFolder = "Takip Edilenler", StatusTag = "İncelendi"
                },
                new ParcelRecord
                {
                    Id = "ANK-28410-13", Il = "Ankara", Ilce = "Çankaya", Mahalle = "Oran", TapuMahalle = "Yukarı Dikmen",
                    Ada = "28410", Parsel = "13", Pafta = "İ29-c-18-b-2", Mevki = "Oran Doğu Köşe",
                    Nitelik = "Ticari Arsa", AreaM2 = 1860.0, KatMulkiyetiStatus = "Kat İrtifakı Aşamasında", IndependentUnitsCount = 8,
                    AddressText = "Turan Güneş Bulvarı No: 144, Oran, Çankaya / Ankara",
                    Centroid = new GeoPoint(ankLat - 0.00004, ankLon + 0.00054, 1065),
                    Corners = Rect(ankLat - 0.00004, ankLon + 0.00054, 46.0, 40.5, 8.0, 1064),
                    NeighborIds = new List<string> { "ANK-28410-12" },
                    Zoning = new ZoningInfo { ZoneType = "Ticari + Konut", Taks = 0.35, Kaks = 2.10, HMaxMeters = 30.5, MaxFloors = 10, Nizam = "Blok Nizam", RoadDeductionPercent = 6, MunicipalityName = "Çankaya Belediyesi" },
                    Market = new MarketMetrics { AvgUnitPriceTry = 53800, MinUnitPriceTry = 48500, MaxUnitPriceTry = 61000, AnnualAppreciationPct = 42.0, AvgMonthlyRentPerUnitTry = 55000 },
                    PortfolioFolder = "Müşteriler", StatusTag = "Teklif Verildi"
                },
                new ParcelRecord
                {
                    Id = "IST-1342-7", Il = "İstanbul", Ilce = "Kadıköy", Mahalle = "Fenerbahçe", TapuMahalle = "Zühtüpaşa (Eski Tapu)",
                    MunicipalMismatchNote = "Belediyede Fenerbahçe Mah., eski tapu kayıtlarında Zühtüpaşa sınırında listelenebilir.",
                    Ada = "1342", Parsel = "7", Pafta = "F22-d-23-c-1", Mevki = "Bağdat Caddesi Paraleli",
                    Nitelik = "Arsa (Kentsel Dönüşüm)", AreaM2 = 980.0, KatMulkiyetiStatus = "Kat Mülkiyeti", IndependentUnitsCount = 20,
                    AddressText = "Fener Kalamış Caddesi No: 58, Fenerbahçe, Kadıköy / İstanbul",
                    Centroid = new GeoPoint(istLat, istLon, 18),
                    Corners = Rect(istLat, istLon, 35.0, 28.0, -14.0, 17),
                    Zoning = new ZoningInfo { ZoneType = "Konut + Zemin Ticaret", Taks = 0.35, Kaks = 2.07, HMaxMeters = 36.5, MaxFloors = 12, Nizam = "Ayrık Nizam", RoadDeductionPercent = 2, MunicipalityName = "Kadıköy Belediyesi", EImarUrl = "https://imardurumu.kadikoy.bel.tr" },
                    Market = new MarketMetrics { AvgUnitPriceTry = 185000, MinUnitPriceTry = 165000, MaxUnitPriceTry = 215000, AnnualAppreciationPct = 44.0, AvgMonthlyRentPerUnitTry = 85000 },
                    PortfolioFolder = "Müşteriler", StatusTag = "Satılık"
                },
                new ParcelRecord
                {
                    Id = "IZM-412-24", Il = "İzmir", Ilce = "Urla", Mahalle = "Zeytinalanı", TapuMahalle = "Zeytinalanı",
                    Ada = "412", Parsel = "24", Pafta = "L17-b-14-a-3", Mevki = "Çamlıçay Sahil Yakını",
                    Nitelik = "Tarla / Zeytinlik", AreaM2 = 3450.0, KatMulkiyetiStatus = "Müstakil Parsel", IndependentUnitsCount = 0,
                    AddressText = "4150 Sokak, Zeytinalanı, Urla / İzmir",
                    Centroid = new GeoPoint(izmLat, izmLon, 64),
                    Corners = Rect(izmLat, izmLon, 69.0, 50.0, 22.0, 62),
                    Zoning = new ZoningInfo { ZoneType = "Tarım / Gelişme Konut", Taks = 0.15, Kaks = 0.30, HMaxMeters = 6.5, MaxFloors = 2, Nizam = "Ayrık Nizam (Villa)", RoadDeductionPercent = 12, MunicipalityName = "Urla Belediyesi" },
                    Market = new MarketMetrics { AvgUnitPriceTry = 28500, MinUnitPriceTry = 24000, MaxUnitPriceTry = 33500, AnnualAppreciationPct = 51.0, AvgMonthlyRentPerUnitTry = 65000 },
                    PortfolioFolder = "Yatırımlık", StatusTag = "İmar Bekliyor"
                },
                new ParcelRecord
                {
                    Id = "ANT-7520-3", Il = "Antalya", Ilce = "Muratpaşa", Mahalle = "Çağlayan", TapuMahalle = "Lara / Çağlayan",
                    Ada = "7520", Parsel = "3", Pafta = "O25-a-12-d-1", Mevki = "Lara Barınaklar Bulvarı",
                    Nitelik = "Ticari + Turizm Arsası", AreaM2 = 2100.0, KatMulkiyetiStatus = "Müstakil İmarlı", IndependentUnitsCount = 0,
                    AddressText = "Barınaklar Bulvarı No: 88, Çağlayan, Muratpaşa / Antalya",
                    Centroid = new GeoPoint(antLat, antLon, 38),
                    Corners = Rect(antLat, antLon, 50.0, 42.0, 5.0, 37),
                    Zoning = new ZoningInfo { ZoneType = "Ticari / Turizm Konut", Taks = 0.30, Kaks = 1.20, HMaxMeters = 18.5, MaxFloors = 6, Nizam = "Ayrık Nizam", RoadDeductionPercent = 3, MunicipalityName = "Muratpaşa Belediyesi" },
                    Market = new MarketMetrics { AvgUnitPriceTry = 62000, MinUnitPriceTry = 56000, MaxUnitPriceTry = 71000, AnnualAppreciationPct = 46.5, AvgMonthlyRentPerUnitTry = 52000 },
                    PortfolioFolder = "Yatırımlık", StatusTag = "Satılık"
                },
                new ParcelRecord
                {
                    Id = "BRS-3210-9", Il = "Bursa", Ilce = "Nilüfer", Mahalle = "29 Ekim", TapuMahalle = "Özlüce (Kadastro)",
                    MunicipalMismatchNote = "Belediyede '29 Ekim Mah.', kadastro tapu kayıtlarında 'Özlüce' olarak yer almaktadır.",
                    Ada = "3210", Parsel = "9", Pafta = "H21-c-09-b-4", Mevki = "Ahmet Taner Kışlalı Bulvarı",
                    Nitelik = "Arsa", AreaM2 = 1650.0, KatMulkiyetiStatus = "Müstakil Arsa", IndependentUnitsCount = 0,
                    AddressText = "Ahmet Taner Kışlalı Bulvarı No: 24, 29 Ekim, Nilüfer / Bursa",
                    Centroid = new GeoPoint(brsLat, brsLon, 134),
                    Corners = Rect(brsLat, brsLon, 44.0, 37.5, -5.0, 133),
                    Zoning = new ZoningInfo { ZoneType = "Konut Alanı", Taks = 0.30, Kaks = 1.50, HMaxMeters = 18.5, MaxFloors = 6, Nizam = "Ayrık Nizam", MunicipalityName = "Nilüfer Belediyesi" },
                    Market = new MarketMetrics { AvgUnitPriceTry = 36500, MinUnitPriceTry = 32000, MaxUnitPriceTry = 41000, AnnualAppreciationPct = 39.0, AvgMonthlyRentPerUnitTry = 32000 },
                    PortfolioFolder = "Takip Edilenler", StatusTag = "İncelendi"
                }
            };

            return new PersistedPcState
            {
                Parcels = parcels,
                ComparedIds = new List<string> { "ANK-28410-12", "IST-1342-7" },
                LastSelectedParcelId = "ANK-28410-12",
                MunicipalEndpoints = new List<MunicipalEndpoint>
                {
                    new MunicipalEndpoint { Municipality = "Ankara Çankaya e-İmar", ServiceType = "e-İmar / WFS", Url = "https://keos.cankaya.bel.tr/imardurumu" },
                    new MunicipalEndpoint { Municipality = "İstanbul Kadıköy e-İmar", ServiceType = "Mekansal Planlama", Url = "https://imardurumu.kadikoy.bel.tr" },
                    new MunicipalEndpoint { Municipality = "İzmir Açık Veri", ServiceType = "GeoJSON / WMS", Url = "https://acikveri.bizizmir.com" },
                    new MunicipalEndpoint { Municipality = "Antalya Muratpaşa e-İmar", ServiceType = "e-İmar", Url = "https://ebelediye.muratpasa-bld.gov.tr/imar" }
                }
            };
        }

        public static List<HeatmapPoint> CreateHeatmapPoints()
        {
            double[,] centers = new double[,] { { 39.8475, 32.8262 }, { 40.9718, 29.0486 }, { 38.3224, 26.7642 }, { 36.8542, 30.7615 }, { 40.2194, 28.9432 } };
            double[,] offsets = new double[,] { { 0.0, 0.0 }, { 0.0007, 0.0008 }, { -0.0006, 0.0009 }, { 0.0008, -0.0007 }, { -0.0008, -0.0006 } };
            var res = new List<HeatmapPoint>();
            for (int c = 0; c < 5; c++)
            {
                for (int y = 2020; y <= 2026; y++)
                {
                    for (int o = 0; o < 5; o++)
                    {
                        int g = y - 2019;
                        res.Add(new HeatmapPoint
                        {
                            Lat = centers[c, 0] + offsets[o, 0],
                            Lon = centers[c, 1] + offsets[o, 1],
                            Year = y,
                            MainSalesCount = 12 + (c * 7 + o * 5 + g * 6) % 45,
                            UnitSalesCount = 35 + (c * 19 + o * 11 + g * 14) % 120,
                            MortgageCount = 8 + (c * 5 + o * 4 + (2027 - y) * 4) % 35
                        });
                    }
                }
            }
            return res;
        }
    }
}
