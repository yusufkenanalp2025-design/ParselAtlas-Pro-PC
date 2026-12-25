using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

namespace ParselAtlasPC
{
    public static class GeoAndReportService
    {
        private static readonly JavaScriptSerializer Json = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };

        public static string StateFilePath
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ParselAtlasPro", "pc_state_v1.json"); }
        }

        public static PersistedPcState LoadState()
        {
            try
            {
                if (File.Exists(StateFilePath))
                {
                    var loaded = Json.Deserialize<PersistedPcState>(File.ReadAllText(StateFilePath, Encoding.UTF8));
                    if (loaded != null && loaded.Parcels != null && loaded.Parcels.Count > 0)
                    {
                        // Auto-remove stale broken placeholder records created at hardcoded Ankara center (39.9255, 32.8662)
                        loaded.Parcels.RemoveAll(p =>
                            p != null && p.Id != null && p.Id.StartsWith("PC-") &&
                            p.Centroid != null &&
                            Math.Abs(p.Centroid.Lat - 39.9255) < 0.0005 &&
                            Math.Abs(p.Centroid.Lon - 32.8662) < 0.0005);
                        if (loaded.Parcels.Count > 0) return loaded;
                    }
                }
            }
            catch { }
            return SampleDataFactory.CreateDefaultState();
        }

        public static void SaveState(PersistedPcState state)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(StateFilePath));
                File.WriteAllText(StateFilePath, Json.Serialize(state), Encoding.UTF8);
            }
            catch { }
        }

        public static string EncodeHandoffToken(HandoffPayload payload)
        {
            var bytes = Encoding.UTF8.GetBytes(Json.Serialize(payload));
            return Convert.ToBase64String(bytes).Replace("+", "-").Replace("/", "_").TrimEnd('=');
        }

        public static HandoffPayload DecodeHandoffToken(string input)
        {
            try
            {
                string raw = (input ?? "").Trim();
                if (raw.StartsWith("parselatlas://"))
                {
                    var m = Regex.Match(raw, @"state=([^&]+)");
                    if (m.Success) raw = Uri.UnescapeDataString(m.Groups[1].Value);
                }
                string padded = raw.Replace("-", "+").Replace("_", "/");
                while (padded.Length % 4 != 0) padded += "=";
                var json = Encoding.UTF8.GetString(Convert.FromBase64String(padded));
                return Json.Deserialize<HandoffPayload>(json);
            }
            catch
            {
                try { return Json.Deserialize<HandoffPayload>(input); } catch { return null; }
            }
        }

        private static string HttpGetText(string url, int timeoutMs = 7000)
        {
            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12 | SecurityProtocolType.Tls11 | SecurityProtocolType.Tls;
            var req = (HttpWebRequest)WebRequest.Create(url);
            req.UserAgent = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) ParselAtlasPro/1.1";
            req.Accept = "application/json";
            req.Timeout = timeoutMs;
            req.ReadWriteTimeout = timeoutMs;
            using (var resp = req.GetResponse())
            using (var sr = new StreamReader(resp.GetResponseStream(), Encoding.UTF8))
            {
                return sr.ReadToEnd();
            }
        }

        public static List<Tuple<string, double, double>> SearchArcGis(string query)
        {
            var res = new List<Tuple<string, double, double>>();
            if (string.IsNullOrWhiteSpace(query)) return res;
            try
            {
                var url = "https://geocode.arcgis.com/arcgis/rest/services/World/GeocodeServer/findAddressCandidates?SingleLine="
                    + Uri.EscapeDataString(query + ", Türkiye") + "&countryCode=TUR&maxLocations=5&f=json";
                var body = HttpGetText(url, 6500);
                var root = Json.Deserialize<Dictionary<string, object>>(body);
                if (root != null && root.ContainsKey("candidates"))
                {
                    var cands = root["candidates"] as ArrayList;
                    if (cands != null)
                    {
                        foreach (Dictionary<string, object> c in cands)
                        {
                            var loc = c.ContainsKey("location") ? c["location"] as Dictionary<string, object> : null;
                            if (loc != null && loc.ContainsKey("x") && loc.ContainsKey("y"))
                            {
                                double lon = Convert.ToDouble(loc["x"], CultureInfo.InvariantCulture);
                                double lat = Convert.ToDouble(loc["y"], CultureInfo.InvariantCulture);
                                string addr = c.ContainsKey("address") ? Convert.ToString(c["address"]) : query;
                                if (lat > 35.0 && lat < 43.0 && lon > 25.0 && lon < 46.0)
                                    res.Add(Tuple.Create(addr, lat, lon));
                            }
                        }
                    }
                }
            }
            catch { }
            return res;
        }

        public static List<Tuple<string, double, double>> SearchPhoton(string query)
        {
            var res = new List<Tuple<string, double, double>>();
            if (string.IsNullOrWhiteSpace(query)) return res;
            try
            {
                var url = "https://photon.komoot.io/api/?q=" + Uri.EscapeDataString(query + " Turkey") + "&limit=5";
                var body = HttpGetText(url, 6500);
                var root = Json.Deserialize<Dictionary<string, object>>(body);
                if (root != null && root.ContainsKey("features"))
                {
                    var feats = root["features"] as ArrayList;
                    if (feats != null)
                    {
                        foreach (Dictionary<string, object> f in feats)
                        {
                            var geom = f.ContainsKey("geometry") ? f["geometry"] as Dictionary<string, object> : null;
                            var props = f.ContainsKey("properties") ? f["properties"] as Dictionary<string, object> : null;
                            var coords = geom != null && geom.ContainsKey("coordinates") ? geom["coordinates"] as ArrayList : null;
                            if (coords != null && coords.Count >= 2)
                            {
                                double lon = Convert.ToDouble(coords[0], CultureInfo.InvariantCulture);
                                double lat = Convert.ToDouble(coords[1], CultureInfo.InvariantCulture);
                                string name = props != null && props.ContainsKey("name") ? Convert.ToString(props["name"]) : query;
                                string city = props != null && props.ContainsKey("city") ? Convert.ToString(props["city"]) : "";
                                string state = props != null && props.ContainsKey("state") ? Convert.ToString(props["state"]) : "";
                                string label = string.Join(", ", new[] { name, city, state }.Where(s => !string.IsNullOrWhiteSpace(s)));
                                if (lat > 35.0 && lat < 43.0 && lon > 25.0 && lon < 46.0)
                                    res.Add(Tuple.Create(string.IsNullOrWhiteSpace(label) ? query : label, lat, lon));
                            }
                        }
                    }
                }
            }
            catch { }
            return res;
        }

        public static List<Tuple<string, double, double>> SearchNominatim(string query)
        {
            var res = new List<Tuple<string, double, double>>();
            if (string.IsNullOrWhiteSpace(query)) return res;
            try
            {
                var url = "https://nominatim.openstreetmap.org/search?q=" + Uri.EscapeDataString(query + ", Türkiye") + "&format=json&limit=5&countrycodes=tr&accept-language=tr";
                var body = HttpGetText(url, 7000);
                var arr = Json.Deserialize<List<Dictionary<string, object>>>(body);
                if (arr != null)
                {
                    foreach (var item in arr)
                    {
                        double la, lo;
                        if (double.TryParse(item["lat"].ToString(), NumberStyles.Float, CultureInfo.InvariantCulture, out la) &&
                            double.TryParse(item["lon"].ToString(), NumberStyles.Float, CultureInfo.InvariantCulture, out lo))
                        {
                            res.Add(Tuple.Create(item["display_name"].ToString(), la, lo));
                        }
                    }
                }
            }
            catch { }
            return res;
        }

        public static List<Tuple<string, double, double>> SearchAnyOpenGeocoder(string query)
        {
            var r = SearchArcGis(query);
            if (r.Count > 0) return r;
            r = SearchPhoton(query);
            if (r.Count > 0) return r;
            return SearchNominatim(query);
        }

        public static Tuple<string, double, double> GeocodeAdministrative(string il, string ilce, string mahalle)
        {
            var queries = new List<string>();
            if (!string.IsNullOrWhiteSpace(mahalle) && !string.IsNullOrWhiteSpace(ilce) && !string.IsNullOrWhiteSpace(il))
            {
                queries.Add(string.Format("{0}, {1}, {2}", mahalle.Trim(), ilce.Trim(), il.Trim()));
                queries.Add(string.Format("{0} Mahallesi, {1}, {2}", mahalle.Trim(), ilce.Trim(), il.Trim()));
                queries.Add(string.Format("{0} Köyü, {1}, {2}", mahalle.Trim(), ilce.Trim(), il.Trim()));
            }
            if (!string.IsNullOrWhiteSpace(ilce) && !string.IsNullOrWhiteSpace(il))
            {
                queries.Add(string.Format("{0}, {1}", ilce.Trim(), il.Trim()));
            }
            if (!string.IsNullOrWhiteSpace(il))
            {
                queries.Add(il.Trim());
            }

            foreach (var q in queries)
            {
                var matches = SearchAnyOpenGeocoder(q);
                if (matches.Count > 0) return matches[0];
            }
            return null;
        }

        public static void ExportKml(string path, ParcelRecord p)
        {
            File.WriteAllText(path, BuildKml(p), Encoding.UTF8);
        }

        public static void ExportKmz(string path, ParcelRecord p)
        {
            if (File.Exists(path)) File.Delete(path);
            using (var fs = new FileStream(path, FileMode.Create))
            using (var archive = new ZipArchive(fs, ZipArchiveMode.Create))
            {
                var entry = archive.CreateEntry("doc.kml");
                using (var sw = new StreamWriter(entry.Open(), Encoding.UTF8))
                    sw.Write(BuildKml(p));
            }
        }

        public static void ExportGeoJson(string path, ParcelRecord p)
        {
            var ring = new List<double[]>();
            foreach (var c in p.Corners) ring.Add(new[] { c.Lon, c.Lat, c.ElevationM });
            if (p.Corners.Count > 0) ring.Add(new[] { p.Corners[0].Lon, p.Corners[0].Lat, p.Corners[0].ElevationM });
            var obj = new
            {
                type = "FeatureCollection",
                features = new[] {
                    new {
                        type = "Feature",
                        properties = new { p.Id, p.Il, p.Ilce, p.Mahalle, p.Ada, p.Parsel, p.Pafta, p.Nitelik, p.AreaM2, p.Zoning.Taks, p.Zoning.Kaks, p.Zoning.HMaxMeters },
                        geometry = new { type = "Polygon", coordinates = new[] { ring } }
                    }
                }
            };
            File.WriteAllText(path, Json.Serialize(obj), Encoding.UTF8);
        }

        private static string BuildKml(ParcelRecord p)
        {
            var pts = new List<GeoPoint>(p.Corners);
            if (pts.Count > 0) pts.Add(pts[0]);
            var coords = string.Join(" ", pts.Select(c => string.Format(CultureInfo.InvariantCulture, "{0},{1},{2}", c.Lon, c.Lat, c.ElevationM)));
            return string.Format(
                "<?xml version=\"1.0\" encoding=\"UTF-8\"?>\n<kml xmlns=\"http://www.opengis.net/kml/2.2\"><Document><name>{0} ({1})</name><Placemark><name>{1} - {2:N0} m2</name><Polygon><outerBoundaryIs><LinearRing><coordinates>{3}</coordinates></LinearRing></outerBoundaryIs></Polygon></Placemark></Document></kml>",
                p.DisplayTitle, p.AdaParselLabel, p.AreaM2, coords);
        }

        public static ParcelRecord ImportGeoFile(string filePath)
        {
            string ext = Path.GetExtension(filePath).ToLowerInvariant();
            var pts = new List<GeoPoint>();
            if (ext == ".kmz")
            {
                using (var archive = ZipFile.OpenRead(filePath))
                {
                    var kmlEntry = archive.Entries.FirstOrDefault(e => e.Name.EndsWith(".kml", StringComparison.OrdinalIgnoreCase));
                    if (kmlEntry != null)
                        using (var sr = new StreamReader(kmlEntry.Open(), Encoding.UTF8))
                            pts = ParseKml(sr.ReadToEnd());
                }
            }
            else if (ext == ".kml") pts = ParseKml(File.ReadAllText(filePath, Encoding.UTF8));
            else if (ext == ".geojson" || ext == ".json") pts = ParseGeoJson(File.ReadAllText(filePath, Encoding.UTF8));
            else pts = ParseDxf(File.ReadAllText(filePath, Encoding.UTF8));

            if (pts.Count < 3) return null;
            if (pts.Count > 3 && Math.Abs(pts[0].Lat - pts[pts.Count - 1].Lat) < 1e-9 && Math.Abs(pts[0].Lon - pts[pts.Count - 1].Lon) < 1e-9)
                pts.RemoveAt(pts.Count - 1);

            string fileName = Path.GetFileName(filePath);
            string id = "IMP-" + Guid.NewGuid().ToString("N").Substring(0, 6).ToUpperInvariant();
            return new ParcelRecord
            {
                Id = id,
                Il = "İçe Aktarılan",
                Ilce = Path.GetFileNameWithoutExtension(fileName),
                Mahalle = "Kullanıcı Dosyası",
                TapuMahalle = "Kullanıcı Dosyası",
                Ada = "DOSYA",
                Parsel = id.Substring(id.Length - 4),
                Pafta = fileName.ToUpperInvariant(),
                Mevki = "KML/KMZ/GeoJSON/DXF",
                Nitelik = "İçe Aktarılan Poligon",
                AreaM2 = CoordinateEngine.PolygonAreaM2(pts),
                KatMulkiyetiStatus = "Belirtilmedi",
                AddressText = "Dosyadan yüklendi: " + fileName,
                Centroid = new GeoPoint(pts.Average(c => c.Lat), pts.Average(c => c.Lon), pts.Average(c => c.ElevationM)),
                Corners = pts,
                Zoning = new ZoningInfo { ZoneType = "Kullanıcı Verisi", MunicipalityName = "Kullanıcı Yüklemesi" },
                Market = new MarketMetrics { AvgUnitPriceTry = 28000, MinUnitPriceTry = 23000, MaxUnitPriceTry = 34000 },
                PortfolioFolder = "Takip Edilenler",
                StatusTag = "İncelendi"
            };
        }

        private static List<GeoPoint> ParseKml(string xml)
        {
            var res = new List<GeoPoint>();
            var m = Regex.Match(xml, @"<coordinates>([\s\S]*?)</coordinates>", RegexOptions.IgnoreCase);
            if (!m.Success) return res;
            foreach (var tok in Regex.Split(m.Groups[1].Value.Trim(), @"\s+"))
            {
                var p = tok.Split(',');
                double lon, lat;
                if (p.Length >= 2 &&
                    double.TryParse(p[0], NumberStyles.Float, CultureInfo.InvariantCulture, out lon) &&
                    double.TryParse(p[1], NumberStyles.Float, CultureInfo.InvariantCulture, out lat))
                    res.Add(new GeoPoint(lat, lon));
            }
            return res;
        }

        private static List<GeoPoint> ParseGeoJson(string jsonText)
        {
            var res = new List<GeoPoint>();
            try
            {
                var root = Json.Deserialize<Dictionary<string, object>>(jsonText);
                Dictionary<string, object> geom = root;
                if (root.ContainsKey("features"))
                {
                    var arr = (ArrayList)root["features"];
                    geom = (Dictionary<string, object>)((Dictionary<string, object>)arr[0])["geometry"];
                }
                else if (root.ContainsKey("geometry"))
                {
                    geom = (Dictionary<string, object>)root["geometry"];
                }
                var coords = (ArrayList)geom["coordinates"];
                var ring = (ArrayList)coords[0];
                if (geom["type"].ToString() == "MultiPolygon") ring = (ArrayList)ring[0];
                foreach (ArrayList pt in ring)
                    res.Add(new GeoPoint(Convert.ToDouble(pt[1], CultureInfo.InvariantCulture), Convert.ToDouble(pt[0], CultureInfo.InvariantCulture)));
            }
            catch { }
            return res;
        }

        private static List<GeoPoint> ParseDxf(string text)
        {
            var lines = text.Split(new[] { "\r\n", "\n" }, StringSplitOptions.None).Select(l => l.Trim()).ToArray();
            var raw = new List<Tuple<double, double>>();
            double? curX = null;
            for (int i = 0; i < lines.Length - 1; i += 2)
            {
                double val;
                if (lines[i] == "10" && double.TryParse(lines[i + 1], NumberStyles.Float, CultureInfo.InvariantCulture, out val)) curX = val;
                else if (lines[i] == "20" && curX.HasValue && double.TryParse(lines[i + 1], NumberStyles.Float, CultureInfo.InvariantCulture, out val))
                {
                    raw.Add(Tuple.Create(curX.Value, val));
                    curX = null;
                }
            }
            var res = new List<GeoPoint>();
            foreach (var xy in raw)
            {
                if (xy.Item1 > 180.0 || xy.Item2 > 90.0)
                {
                    var wgs = CoordinateEngine.Itrf95TMToWgs84(xy.Item1, xy.Item2, 33);
                    res.Add(new GeoPoint(wgs.Item1, wgs.Item2));
                }
                else res.Add(new GeoPoint(xy.Item2, xy.Item1));
            }
            return res;
        }

        private static string PdfAscii(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            return s.Replace("ğ", "g").Replace("Ğ", "G").Replace("ü", "u").Replace("Ü", "U")
                    .Replace("ş", "s").Replace("Ş", "S").Replace("ı", "i").Replace("İ", "I")
                    .Replace("ö", "o").Replace("Ö", "O").Replace("ç", "c").Replace("Ç", "C")
                    .Replace("₺", "TL ").Replace("•", "-").Replace("²", "2").Replace("°", " deg")
                    .Replace("(", "[").Replace(")", "]").Replace("\\", "/");
        }

        public static void ExportCorporatePdf(string outPath, ParcelRecord p)
        {
            var sb = new StringBuilder();
            sb.AppendLine("0.06 0.09 0.16 rg 0 755 595 87 re f");
            sb.AppendLine("BT /F1 16 Tf 1 1 1 rg 32 808 Td (PARSELATLAS PRO - KURUMSAL PARSEL SUNUM RAPORU) Tj ET");
            sb.AppendLine(string.Format("BT /F1 10 Tf 0.22 0.74 0.97 rg 32 786 Td ({0} | {1} | Tarih: {2}) Tj ET",
                PdfAscii(p.DisplayTitle), PdfAscii(p.AdaParselLabel), DateTime.Now.ToString("dd.MM.yyyy HH:mm")));
            sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "BT /F1 9 Tf 0.8 0.85 0.92 rg 32 768 Td (Konum: https://maps.google.com/?q={0:F6},{1:F6}) Tj ET", p.Centroid.Lat, p.Centroid.Lon));

            sb.AppendLine("0.05 0.08 0.17 rg 345 555 218 180 re f");
            if (p.Corners.Count >= 3)
            {
                double minLat = p.Corners.Min(c => c.Lat), maxLat = p.Corners.Max(c => c.Lat);
                double minLon = p.Corners.Min(c => c.Lon), maxLon = p.Corners.Max(c => c.Lon);
                double sLat = Math.Max(1e-6, maxLat - minLat), sLon = Math.Max(1e-6, maxLon - minLon);
                double scale = Math.Min(170.0 / sLon, 130.0 / sLat);
                sb.AppendLine("0.22 0.74 0.97 RG 2 w 0.12 0.35 0.55 rg");
                for (int i = 0; i < p.Corners.Count; i++)
                {
                    double px = 368 + (p.Corners[i].Lon - minLon) * scale;
                    double py = 578 + (p.Corners[i].Lat - minLat) * scale;
                    sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "{0:F1} {1:F1} {2}", px, py, i == 0 ? "m" : "l"));
                }
                sb.AppendLine("h B");
            }

            int y = 724;
            Action<string> heading = txt => { sb.AppendLine(string.Format("BT /F1 11 Tf 0.01 0.52 0.78 rg 32 {0} Td ({1}) Tj ET", y, PdfAscii(txt))); y -= 16; };
            Action<string> line = txt => { sb.AppendLine(string.Format("BT /F1 9 Tf 0.12 0.16 0.23 rg 32 {0} Td ({1}) Tj ET", y, PdfAscii(txt))); y -= 14; };

            heading("1. TEMEL KADASTRO VE MULKIYET");
            line(string.Format("Il / Ilce / Mahalle: {0} / {1} / {2}", p.Il, p.Ilce, p.Mahalle));
            line(string.Format("Tapu Birimi: {0}", p.TapuMahalle));
            line(string.Format("Ada / Parsel / Pafta: {0} / {1} - {2}", p.Ada, p.Parsel, p.Pafta));
            line(string.Format("Yuzolcumu: {0:N0} m2 ({1:F2} Donum)", p.AreaM2, p.AreaM2 / 1000.0));
            line(string.Format("Nitelik: {0}", p.Nitelik));
            line(string.Format("Kat Mulkiyeti: {0} ({1} B.B.)", p.KatMulkiyetiStatus, p.IndependentUnitsCount));
            line(string.Format("Adres: {0}", p.AddressText));

            y = 532;
            heading("2. IMAR DURUMU VE YAPILASMA KOSULLARI");
            double net = p.AreaM2 * (1.0 - p.Zoning.RoadDeductionPercent / 100.0);
            line(string.Format("Belediye / Fonksiyon: {0} - {1} ({2})", p.Zoning.MunicipalityName, p.Zoning.ZoneType, p.Zoning.Nizam));
            line(string.Format("TAKS: {0} | KAKS (Emsal): {1} | Hmax: {2}m ({3} Kat)", p.Zoning.Taks, p.Zoning.Kaks, p.Zoning.HMaxMeters, p.Zoning.MaxFloors));
            line(string.Format("Cekme: On {0}m - Yan {1}m - Arka {2}m | Terk: %{3}", p.Zoning.FrontSetbackM, p.Zoning.SideSetbackM, p.Zoning.RearSetbackM, p.Zoning.RoadDeductionPercent));
            line(string.Format("Taban Oturumu: {0:N0} m2 | Emsal Insaat Alani: {1:N0} m2", net * p.Zoning.Taks, net * p.Zoning.Kaks));

            y -= 8;
            heading("3. EMLAK DEGERLEME VE PIYASA ANALIZI");
            line(string.Format("Tahmini m2 Birim Fiyat: {0:N0} TL/m2 (Aralik: {1:N0} - {2:N0} TL)", p.Market.AvgUnitPriceTry, p.Market.MinUnitPriceTry, p.Market.MaxUnitPriceTry));
            line(string.Format("Tahmini Toplam Deger: {0:N0} TL | Yillik Artis: %{1}", p.EstimatedValueTry, p.Market.AnnualAppreciationPct));

            y -= 8;
            heading("4. KOSE KOORDINATLARI (WGS84 / ITRF95 / ED50)");
            for (int i = 0; i < Math.Min(8, p.Corners.Count); i++)
            {
                var c = p.Corners[i];
                line(string.Format("P{0}: {1} | {2}", i + 1, CoordinateEngine.FormatCoord(c, CoordDatum.WGS84), CoordinateEngine.FormatCoord(c, CoordDatum.ITRF95)));
            }

            y -= 8;
            heading("5. SAHA NOTLARI VE KULLANICI TAPU ARSIVI");
            foreach (var a in p.TapuAttachments.Take(3)) line(string.Format("[Tapu - {0}] {1}: {2}", a.Type, a.Title, a.NoteText));
            foreach (var n in p.FieldNotes.Take(4)) line(string.Format("[Saha - {0}] {1}: {2}", n.Type, n.Title, n.Content));

            sb.AppendLine("BT /F1 8 Tf 0.4 0.45 0.54 rg 32 28 Td (Yasal Uyari: Yalnizca yetkili acik veri ve kullanici dosyalari ile uretilmistir. Resmi islem oncesi TKGM/Belediye teyidi aliniz.) Tj ET");

            byte[] contentBytes = Encoding.ASCII.GetBytes(sb.ToString());
            var objects = new List<string>
            {
                "1 0 obj << /Type /Catalog /Pages 2 0 R >> endobj\n",
                "2 0 obj << /Type /Pages /Kids [3 0 R] /Count 1 >> endobj\n",
                "3 0 obj << /Type /Page /Parent 2 0 R /MediaBox [0 0 595 842] /Resources << /Font << /F1 4 0 R >> >> /Contents 5 0 R >> endobj\n",
                "4 0 obj << /Type /Font /Subtype /Type1 /BaseFont /Helvetica >> endobj\n",
                string.Format("5 0 obj << /Length {0} >> stream\n{1}endstream endobj\n", contentBytes.Length, sb.ToString())
            };

            using (var ms = new MemoryStream())
            using (var sw = new StreamWriter(ms, Encoding.ASCII))
            {
                sw.Write("%PDF-1.4\n");
                sw.Flush();
                var offsets = new List<long>();
                foreach (var obj in objects)
                {
                    offsets.Add(ms.Position);
                    sw.Write(obj);
                    sw.Flush();
                }
                long xrefPos = ms.Position;
                sw.Write(string.Format("xref\n0 {0}\n0000000000 65535 f \n", objects.Count + 1));
                foreach (var off in offsets) sw.Write(string.Format("{0:D10} 00000 n \n", off));
                sw.Write(string.Format("trailer << /Size {0} /Root 1 0 R >>\nstartxref\n{1}\n%%EOF", objects.Count + 1, xrefPos));
                sw.Flush();
                File.WriteAllBytes(outPath, ms.ToArray());
            }
        }
    }
}
