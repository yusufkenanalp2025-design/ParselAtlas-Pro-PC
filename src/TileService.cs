using System;
using System.Collections.Concurrent;
using System.IO;
using System.Net;
using System.Threading.Tasks;
using System.Windows.Media.Imaging;

namespace ParselAtlasPC
{
    public class TileService
    {
        private readonly ConcurrentDictionary<string, BitmapImage> _mem = new ConcurrentDictionary<string, BitmapImage>();
        private readonly ConcurrentDictionary<string, bool> _inFlight = new ConcurrentDictionary<string, bool>();
        private readonly string _cacheRoot;

        public event Action TileLoaded;

        public TileService()
        {
            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
            ServicePointManager.DefaultConnectionLimit = 12;
            _cacheRoot = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ParselAtlasPro", "tile_cache");
            Directory.CreateDirectory(_cacheRoot);
        }

        public BitmapImage GetOrFetchTile(MapLayerType layer, int z, int x, int y)
        {
            int max = 1 << z;
            if (x < 0 || y < 0 || x >= max || y >= max) return null;
            string key = string.Format("{0}_{1}_{2}_{3}", layer, z, x, y);
            BitmapImage bmp;
            if (_mem.TryGetValue(key, out bmp)) return bmp;

            if (_inFlight.TryAdd(key, true))
            {
                Task.Run(() => FetchTileWorker(layer, z, x, y, key));
            }
            return null;
        }

        private void FetchTileWorker(MapLayerType layer, int z, int x, int y, string key)
        {
            try
            {
                string file = Path.Combine(_cacheRoot, layer.ToString(), z.ToString(), x.ToString(), y + ".png");
                byte[] bytes = null;
                if (File.Exists(file) && new FileInfo(file).Length > 100)
                {
                    bytes = File.ReadAllBytes(file);
                }
                else
                {
                    var req = (HttpWebRequest)WebRequest.Create(TileUrl(layer, z, x, y));
                    req.UserAgent = "ParselAtlasPro-PC/1.0";
                    req.Timeout = 5000;
                    using (var resp = req.GetResponse())
                    using (var ms = new MemoryStream())
                    {
                        resp.GetResponseStream().CopyTo(ms);
                        bytes = ms.ToArray();
                    }
                    if (bytes.Length > 100)
                    {
                        Directory.CreateDirectory(Path.GetDirectoryName(file));
                        File.WriteAllBytes(file, bytes);
                    }
                }
                if (bytes != null && bytes.Length > 100)
                {
                    var img = new BitmapImage();
                    img.BeginInit();
                    img.CacheOption = BitmapCacheOption.OnLoad;
                    img.StreamSource = new MemoryStream(bytes);
                    img.EndInit();
                    img.Freeze();
                    _mem[key] = img;
                    var handler = TileLoaded;
                    if (handler != null) handler();
                }
            }
            catch { }
            finally
            {
                bool dummy;
                _inFlight.TryRemove(key, out dummy);
            }
        }

        public Task<int> PrefetchOfflineAreaAsync(double lat, double lon)
        {
            return Task.Run(() =>
            {
                int count = 0;
                var layers = new[] { MapLayerType.SATELLITE, MapLayerType.STREET };
                var zooms = new[] { 15, 16, 17 };
                foreach (var l in layers)
                {
                    foreach (var z in zooms)
                    {
                        var w = CoordinateEngine.LatLonToWorldPx(lat, lon, z);
                        int cx = (int)Math.Floor(w.Item1 / 256.0);
                        int cy = (int)Math.Floor(w.Item2 / 256.0);
                        for (int dx = -1; dx <= 1; dx++)
                        {
                            for (int dy = -1; dy <= 1; dy++)
                            {
                                string key = string.Format("{0}_{1}_{2}_{3}", l, z, cx + dx, cy + dy);
                                FetchTileWorker(l, z, cx + dx, cy + dy, key);
                                if (_mem.ContainsKey(key)) count++;
                            }
                        }
                    }
                }
                return count;
            });
        }

        public double GetCacheSizeMb()
        {
            try
            {
                long bytes = 0;
                foreach (var f in Directory.EnumerateFiles(_cacheRoot, "*", SearchOption.AllDirectories))
                    bytes += new FileInfo(f).Length;
                return bytes / (1024.0 * 1024.0);
            }
            catch { return 0; }
        }

        public void ClearCache()
        {
            _mem.Clear();
            try
            {
                if (Directory.Exists(_cacheRoot)) Directory.Delete(_cacheRoot, true);
                Directory.CreateDirectory(_cacheRoot);
            }
            catch { }
        }

        private string TileUrl(MapLayerType layer, int z, int x, int y)
        {
            switch (layer)
            {
                case MapLayerType.STREET: return string.Format("https://tile.openstreetmap.org/{0}/{1}/{2}.png", z, x, y);
                case MapLayerType.TOPOGRAPHIC: return string.Format("https://tile.opentopomap.org/{0}/{1}/{2}.png", z, x, y);
                default: return string.Format("https://server.arcgisonline.com/ArcGIS/rest/services/World_Imagery/MapServer/tile/{0}/{1}/{2}", z, y, x);
            }
        }
    }
}
