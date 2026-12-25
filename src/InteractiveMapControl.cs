using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace ParselAtlasPC
{
    public class InteractiveMapControl : FrameworkElement
    {
        public TileService TileService { get; set; }
        public double CenterLat { get; set; }
        public double CenterLon { get; set; }
        public double Zoom { get; set; }
        public MapLayerType Layer { get; set; }
        public bool ShowCadastral { get; set; }
        public bool ShowHeatmap { get; set; }
        public int HeatmapYear { get; set; }
        public HeatmapMetric HeatmapMetric { get; set; }
        public List<HeatmapPoint> HeatmapPoints { get; set; }
        public List<ParcelRecord> Parcels { get; set; }
        public string SelectedParcelId { get; set; }
        public string InspectedNeighborId { get; set; }
        public MeasureMode MeasureMode { get; set; }
        public List<GeoPoint> MeasurePoints { get; set; }

        public event Action<GeoPoint> MapClicked;
        public event Action CameraChanged;

        private bool _dragging;
        private Point _dragStart;
        private bool _moved;

        public InteractiveMapControl()
        {
            CenterLat = 39.8475;
            CenterLon = 32.8262;
            Zoom = 17.0;
            Layer = MapLayerType.SATELLITE;
            ShowCadastral = true;
            HeatmapYear = 2026;
            HeatmapPoints = new List<HeatmapPoint>();
            Parcels = new List<ParcelRecord>();
            MeasurePoints = new List<GeoPoint>();
            ClipToBounds = true;
            Cursor = Cursors.Hand;

            MouseLeftButtonDown += OnMouseDownHandler;
            MouseMove += OnMouseMoveHandler;
            MouseLeftButtonUp += OnMouseUpHandler;
            MouseWheel += OnMouseWheelHandler;
        }

        private void OnMouseDownHandler(object sender, MouseButtonEventArgs e)
        {
            _dragging = true;
            _moved = false;
            _dragStart = e.GetPosition(this);
            CaptureMouse();
        }

        private void OnMouseMoveHandler(object sender, MouseEventArgs e)
        {
            if (!_dragging) return;
            Point cur = e.GetPosition(this);
            double dx = cur.X - _dragStart.X;
            double dy = cur.Y - _dragStart.Y;
            if (Math.Abs(dx) > 3 || Math.Abs(dy) > 3) _moved = true;
            if (_moved)
            {
                var c = CoordinateEngine.LatLonToWorldPx(CenterLat, CenterLon, Zoom);
                var next = CoordinateEngine.WorldPxToLatLon(c.Item1 - dx, c.Item2 - dy, Zoom);
                CenterLat = Math.Max(-82.0, Math.Min(82.0, next.Item1));
                CenterLon = Math.Max(-179.9, Math.Min(179.9, next.Item2));
                _dragStart = cur;
                InvalidateVisual();
                var cam = CameraChanged;
                if (cam != null) cam();
            }
        }

        private void OnMouseUpHandler(object sender, MouseButtonEventArgs e)
        {
            if (!_dragging) return;
            _dragging = false;
            ReleaseMouseCapture();
            if (!_moved)
            {
                Point p = e.GetPosition(this);
                var c = CoordinateEngine.LatLonToWorldPx(CenterLat, CenterLon, Zoom);
                var ll = CoordinateEngine.WorldPxToLatLon(c.Item1 + (p.X - ActualWidth / 2.0), c.Item2 + (p.Y - ActualHeight / 2.0), Zoom);
                var click = MapClicked;
                if (click != null) click(new GeoPoint(ll.Item1, ll.Item2));
            }
        }

        private void OnMouseWheelHandler(object sender, MouseWheelEventArgs e)
        {
            double delta = e.Delta > 0 ? 0.65 : -0.65;
            Zoom = Math.Max(5.0, Math.Min(19.0, Zoom + delta));
            InvalidateVisual();
            var cam = CameraChanged;
            if (cam != null) cam();
        }

        private Point ToScreen(GeoPoint pt, double centerWx, double centerWy)
        {
            var w = CoordinateEngine.LatLonToWorldPx(pt.Lat, pt.Lon, Zoom);
            return new Point(ActualWidth / 2.0 + (w.Item1 - centerWx), ActualHeight / 2.0 + (w.Item2 - centerWy));
        }

        protected override void OnRender(DrawingContext dc)
        {
            base.OnRender(dc);
            double w = ActualWidth, h = ActualHeight;
            if (w < 10 || h < 10) return;

            // 1. Background & offline grid
            var bgColor = Layer == MapLayerType.TOPOGRAPHIC ? Color.FromRgb(28, 42, 38)
                        : Layer == MapLayerType.STREET ? Color.FromRgb(24, 34, 48)
                        : Color.FromRgb(12, 20, 36);
            dc.DrawRectangle(new SolidColorBrush(bgColor), null, new Rect(0, 0, w, h));

            var gridPen = new Pen(new SolidColorBrush(Color.FromArgb(18, 255, 255, 255)), 1.0);
            for (double gx = 0; gx < w; gx += 72) dc.DrawLine(gridPen, new Point(gx, 0), new Point(gx, h));
            for (double gy = 0; gy < h; gy += 72) dc.DrawLine(gridPen, new Point(0, gy), new Point(w, gy));

            // 2. Slippy Map Tiles
            int tz = Math.Max(5, Math.Min(18, (int)Math.Round(Zoom)));
            double scale = Math.Pow(2.0, Zoom - tz);
            double tilePx = 256.0 * scale;
            var centerTileW = CoordinateEngine.LatLonToWorldPx(CenterLat, CenterLon, tz);
            int minTx = (int)Math.Floor((centerTileW.Item1 - (w / 2.0) / scale) / 256.0);
            int maxTx = (int)Math.Floor((centerTileW.Item1 + (w / 2.0) / scale) / 256.0);
            int minTy = (int)Math.Floor((centerTileW.Item2 - (h / 2.0) / scale) / 256.0);
            int maxTy = (int)Math.Floor((centerTileW.Item2 + (h / 2.0) / scale) / 256.0);

            if (TileService != null)
            {
                for (int tx = minTx; tx <= maxTx; tx++)
                {
                    for (int ty = minTy; ty <= maxTy; ty++)
                    {
                        var img = TileService.GetOrFetchTile(Layer, tz, tx, ty);
                        if (img != null)
                        {
                            double dx = (tx * 256.0 - centerTileW.Item1) * scale + w / 2.0;
                            double dy = (ty * 256.0 - centerTileW.Item2) * scale + h / 2.0;
                            dc.DrawImage(img, new Rect(dx, dy, Math.Ceiling(tilePx) + 1, Math.Ceiling(tilePx) + 1));
                        }
                    }
                }
            }

            if (Layer == MapLayerType.HYBRID)
                dc.DrawRectangle(new SolidColorBrush(Color.FromArgb(16, 14, 165, 233)), null, new Rect(0, 0, w, h));

            var centerW = CoordinateEngine.LatLonToWorldPx(CenterLat, CenterLon, Zoom);

            // 3. Transaction Heatmap Overlay
            if (ShowHeatmap && HeatmapPoints != null)
            {
                foreach (var hp in HeatmapPoints.Where(x => x.Year == HeatmapYear))
                {
                    var pt = ToScreen(new GeoPoint(hp.Lat, hp.Lon), centerW.Item1, centerW.Item2);
                    if (pt.X < -120 || pt.X > w + 120 || pt.Y < -120 || pt.Y > h + 120) continue;
                    double norm = HeatmapMetric == HeatmapMetric.ALL_SALES ? hp.MainSalesCount / 45.0
                                : HeatmapMetric == HeatmapMetric.UNIT_SALES ? hp.UnitSalesCount / 120.0
                                : hp.MortgageCount / 35.0;
                    norm = Math.Max(0.2, Math.Min(1.0, norm));
                    double rad = 45.0 + norm * 80.0;
                    Color hc = norm > 0.72 ? Color.FromRgb(239, 68, 68)
                             : norm > 0.45 ? Color.FromRgb(245, 158, 11)
                             : Color.FromRgb(16, 185, 129);
                    var brush = new RadialGradientBrush(Color.FromArgb(145, hc.R, hc.G, hc.B), Color.FromArgb(0, hc.R, hc.G, hc.B));
                    dc.DrawEllipse(brush, null, pt, rad, rad);
                }
            }

            var typeface = new Typeface(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.Bold, FontStretches.Normal);

            // 4. Cadastral Parcel Polygons
            if (ShowCadastral && Parcels != null)
            {
                var selected = Parcels.FirstOrDefault(p => p.Id == SelectedParcelId);
                foreach (var parcel in Parcels)
                {
                    if (parcel.Corners == null || parcel.Corners.Count < 3) continue;
                    bool isSel = parcel.Id == SelectedParcelId;
                    bool isInsp = parcel.Id == InspectedNeighborId;
                    bool isNeigh = selected != null && selected.NeighborIds != null && selected.NeighborIds.Contains(parcel.Id);

                    var pts = parcel.Corners.Select(c => ToScreen(c, centerW.Item1, centerW.Item2)).ToList();
                    var geo = new StreamGeometry();
                    using (var ctx = geo.Open())
                    {
                        ctx.BeginFigure(pts[0], true, true);
                        for (int i = 1; i < pts.Count; i++) ctx.LineTo(pts[i], true, false);
                    }
                    geo.Freeze();

                    Brush fill = isSel ? new SolidColorBrush(Color.FromArgb(80, 56, 189, 248))
                               : isInsp ? new SolidColorBrush(Color.FromArgb(85, 245, 158, 11))
                               : isNeigh ? new SolidColorBrush(Color.FromArgb(65, 16, 185, 129))
                               : new SolidColorBrush(Color.FromArgb(45, 148, 163, 184));
                    Pen stroke = new Pen(new SolidColorBrush(
                        isSel ? Color.FromRgb(56, 189, 248)
                      : isInsp ? Color.FromRgb(245, 158, 11)
                      : isNeigh ? Color.FromRgb(52, 211, 153)
                      : Color.FromRgb(203, 213, 225)), isSel || isInsp ? 3.0 : 1.6);

                    dc.DrawGeometry(fill, stroke, geo);

                    var cp = ToScreen(parcel.Centroid, centerW.Item1, centerW.Item2);
                    if (cp.X > -60 && cp.X < w + 60 && cp.Y > -40 && cp.Y < h + 40)
                    {
                        var ft = new FormattedText(string.Format("{0}/{1}", parcel.Ada, parcel.Parsel),
                            CultureInfo.InvariantCulture, FlowDirection.LeftToRight, typeface, 12, Brushes.White);
                        dc.DrawText(ft, new Point(cp.X - ft.Width / 2, cp.Y - ft.Height / 2));
                    }

                    if (isSel)
                    {
                        for (int i = 0; i < pts.Count; i++)
                        {
                            dc.DrawEllipse(new SolidColorBrush(Color.FromRgb(245, 158, 11)), new Pen(Brushes.White, 1.5), pts[i], 5, 5);
                            var vLabel = new FormattedText("P" + (i + 1), CultureInfo.InvariantCulture, FlowDirection.LeftToRight, typeface, 11, Brushes.White);
                            dc.DrawText(vLabel, new Point(pts[i].X + 7, pts[i].Y - 14));

                            int nxt = (i + 1) % pts.Count;
                            double dM = CoordinateEngine.DistanceMeters(parcel.Corners[i], parcel.Corners[nxt]);
                            var eLabel = new FormattedText(string.Format(CultureInfo.InvariantCulture, "{0:F1}m", dM),
                                CultureInfo.InvariantCulture, FlowDirection.LeftToRight, typeface, 10, new SolidColorBrush(Color.FromRgb(52, 211, 153)));
                            dc.DrawText(eLabel, new Point((pts[i].X + pts[nxt].X) / 2, (pts[i].Y + pts[nxt].Y) / 2));
                        }
                    }
                }
            }

            // 5. Measurement Overlay
            if (MeasurePoints != null && MeasurePoints.Count > 0)
            {
                var mPts = MeasurePoints.Select(c => ToScreen(c, centerW.Item1, centerW.Item2)).ToList();
                var mPen = new Pen(new SolidColorBrush(Color.FromRgb(244, 63, 94)), 3.0);
                if (MeasureMode == MeasureMode.AREA && mPts.Count >= 3)
                {
                    var geo = new StreamGeometry();
                    using (var ctx = geo.Open())
                    {
                        ctx.BeginFigure(mPts[0], true, true);
                        for (int i = 1; i < mPts.Count; i++) ctx.LineTo(mPts[i], true, false);
                    }
                    geo.Freeze();
                    dc.DrawGeometry(new SolidColorBrush(Color.FromArgb(75, 168, 85, 247)), new Pen(new SolidColorBrush(Color.FromRgb(217, 70, 239)), 2.5), geo);
                }
                else
                {
                    for (int i = 0; i < mPts.Count - 1; i++)
                    {
                        dc.DrawLine(mPen, mPts[i], mPts[i + 1]);
                        double dM = CoordinateEngine.DistanceMeters(MeasurePoints[i], MeasurePoints[i + 1]);
                        var ft = new FormattedText(string.Format(CultureInfo.InvariantCulture, "{0:F1}m", dM),
                            CultureInfo.InvariantCulture, FlowDirection.LeftToRight, typeface, 11, Brushes.White);
                        dc.DrawText(ft, new Point((mPts[i].X + mPts[i + 1].X) / 2, (mPts[i].Y + mPts[i + 1].Y) / 2 - 14));
                    }
                }
                for (int i = 0; i < mPts.Count; i++)
                    dc.DrawEllipse(new SolidColorBrush(Color.FromRgb(244, 63, 94)), new Pen(Brushes.White, 1.5), mPts[i], 5, 5);
            }
        }
    }
}
