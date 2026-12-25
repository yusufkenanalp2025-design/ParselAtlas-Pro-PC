using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace ParselAtlasPC
{
    public static class CoordinateEngine
    {
        private const double EarthRadiusM = 6378137.0;
        private const double Wgs84F = 1.0 / 298.257223563;
        private const double Wgs84E2 = 2 * Wgs84F - Wgs84F * Wgs84F;
        private const double Ed50A = 6378388.0;
        private const double Ed50F = 1.0 / 297.0;

        public static Tuple<double, double> Wgs84ToEd50(double lat, double lon)
        {
            return Molodensky(lat, lon, EarthRadiusM, Wgs84F, Ed50A - EarthRadiusM, Ed50F - Wgs84F, 87.0, 98.0, 121.0);
        }

        public static Tuple<double, double> Ed50ToWgs84(double lat, double lon)
        {
            return Molodensky(lat, lon, Ed50A, Ed50F, EarthRadiusM - Ed50A, Wgs84F - Ed50F, -87.0, -98.0, -121.0);
        }

        private static Tuple<double, double> Molodensky(double latDeg, double lonDeg, double fromA, double fromF, double da, double df, double dx, double dy, double dz)
        {
            double lat = latDeg * Math.PI / 180.0;
            double lon = lonDeg * Math.PI / 180.0;
            double sLat = Math.Sin(lat), cLat = Math.Cos(lat), sLon = Math.Sin(lon), cLon = Math.Cos(lon);
            double e2 = 2 * fromF - fromF * fromF;
            double rn = fromA / Math.Sqrt(1.0 - e2 * sLat * sLat);
            double rm = fromA * (1.0 - e2) / Math.Pow(1.0 - e2 * sLat * sLat, 1.5);
            double dLat = (-dx * sLat * cLon - dy * sLat * sLon + dz * cLat + (fromA * df + fromF * da) * Math.Sin(2 * lat)) / rm;
            double dLon = (-dx * sLon + dy * cLon) / (rn * cLat);
            return Tuple.Create(latDeg + dLat * 180.0 / Math.PI, lonDeg + dLon * 180.0 / Math.PI);
        }

        public static Tuple<double, double, int> Wgs84ToItrf95TM(double latDeg, double lonDeg, int? centralMeridian = null)
        {
            int cm = centralMeridian.HasValue ? centralMeridian.Value : Math.Max(27, Math.Min(45, (int)((lonDeg + 1.5) / 3.0) * 3));
            double lat = latDeg * Math.PI / 180.0;
            double lon = lonDeg * Math.PI / 180.0;
            double lon0 = cm * Math.PI / 180.0;
            double a = EarthRadiusM, e2 = Wgs84E2, ep2 = e2 / (1.0 - e2);

            double n = a / Math.Sqrt(1.0 - e2 * Math.Pow(Math.Sin(lat), 2));
            double t = Math.Pow(Math.Tan(lat), 2);
            double c = ep2 * Math.Pow(Math.Cos(lat), 2);
            double aa = Math.Cos(lat) * (lon - lon0);

            double m = a * ((1.0 - e2 / 4.0 - 3.0 * Math.Pow(e2, 2) / 64.0 - 5.0 * Math.Pow(e2, 3) / 256.0) * lat
                - (3.0 * e2 / 8.0 + 3.0 * Math.Pow(e2, 2) / 32.0 + 45.0 * Math.Pow(e2, 3) / 1024.0) * Math.Sin(2 * lat)
                + (15.0 * Math.Pow(e2, 2) / 256.0 + 45.0 * Math.Pow(e2, 3) / 1024.0) * Math.Sin(4 * lat)
                - (35.0 * Math.Pow(e2, 3) / 3072.0) * Math.Sin(6 * lat));

            double easting = 500000.0 + n * (aa + (1.0 - t + c) * Math.Pow(aa, 3) / 6.0
                + (5.0 - 18.0 * t + t * t + 72.0 * c - 58.0 * ep2) * Math.Pow(aa, 5) / 120.0);
            double northing = m + n * Math.Tan(lat) * (Math.Pow(aa, 2) / 2.0
                + (5.0 - t + 9.0 * c + 4.0 * c * c) * Math.Pow(aa, 4) / 24.0
                + (61.0 - 58.0 * t + t * t + 600.0 * c - 330.0 * ep2) * Math.Pow(aa, 6) / 720.0);

            return Tuple.Create(easting, northing, cm);
        }

        public static Tuple<double, double> Itrf95TMToWgs84(double eastingY, double northingX, int centralMeridian = 33)
        {
            double a = EarthRadiusM, e2 = Wgs84E2, ep2 = e2 / (1.0 - e2);
            double e1 = (1.0 - Math.Sqrt(1.0 - e2)) / (1.0 + Math.Sqrt(1.0 - e2));
            double x = eastingY - 500000.0;
            double mu = northingX / (a * (1.0 - e2 / 4.0 - 3.0 * Math.Pow(e2, 2) / 64.0 - 5.0 * Math.Pow(e2, 3) / 256.0));
            double phi1 = mu + (3.0 * e1 / 2.0 - 27.0 * Math.Pow(e1, 3) / 32.0) * Math.Sin(2 * mu)
                + (21.0 * Math.Pow(e1, 2) / 16.0 - 55.0 * Math.Pow(e1, 4) / 32.0) * Math.Sin(4 * mu)
                + (151.0 * Math.Pow(e1, 3) / 96.0) * Math.Sin(6 * mu);
            double c1 = ep2 * Math.Pow(Math.Cos(phi1), 2);
            double t1 = Math.Pow(Math.Tan(phi1), 2);
            double n1 = a / Math.Sqrt(1.0 - e2 * Math.Pow(Math.Sin(phi1), 2));
            double r1 = a * (1.0 - e2) / Math.Pow(1.0 - e2 * Math.Pow(Math.Sin(phi1), 2), 1.5);
            double d = x / n1;

            double lat = phi1 - (n1 * Math.Tan(phi1) / r1) * (Math.Pow(d, 2) / 2.0
                - (5.0 + 3.0 * t1 + 10.0 * c1 - 4.0 * c1 * c1 - 9.0 * ep2) * Math.Pow(d, 4) / 24.0
                + (61.0 + 90.0 * t1 + 298.0 * c1 + 45.0 * t1 * t1 - 252.0 * ep2 - 3.0 * c1 * c1) * Math.Pow(d, 6) / 720.0);
            double lon = centralMeridian * Math.PI / 180.0 + (d - (1.0 + 2.0 * t1 + c1) * Math.Pow(d, 3) / 6.0
                + (5.0 - 2.0 * c1 + 28.0 * t1 - 3.0 * c1 * c1 + 8.0 * ep2 + 24.0 * t1 * t1) * Math.Pow(d, 5) / 120.0) / Math.Cos(phi1);

            return Tuple.Create(lat * 180.0 / Math.PI, lon * 180.0 / Math.PI);
        }

        public static double DistanceMeters(GeoPoint p1, GeoPoint p2)
        {
            double dLat = (p2.Lat - p1.Lat) * Math.PI / 180.0;
            double dLon = (p2.Lon - p1.Lon) * Math.PI / 180.0;
            double a = Math.Pow(Math.Sin(dLat / 2.0), 2)
                + Math.Cos(p1.Lat * Math.PI / 180.0) * Math.Cos(p2.Lat * Math.PI / 180.0) * Math.Pow(Math.Sin(dLon / 2.0), 2);
            return EarthRadiusM * 2.0 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1.0 - a));
        }

        public static double PolylineMeters(List<GeoPoint> pts)
        {
            if (pts.Count < 2) return 0;
            double sum = 0;
            for (int i = 0; i < pts.Count - 1; i++) sum += DistanceMeters(pts[i], pts[i + 1]);
            return sum;
        }

        public static double PolygonAreaM2(List<GeoPoint> pts)
        {
            if (pts.Count < 3) return 0;
            double refLat = pts.Average(p => p.Lat);
            double mLat = 111132.92 - 559.82 * Math.Cos(2 * refLat * Math.PI / 180.0);
            double mLon = 111412.84 * Math.Cos(refLat * Math.PI / 180.0);
            double area = 0;
            for (int i = 0; i < pts.Count; i++)
            {
                int j = (i + 1) % pts.Count;
                area += (pts[i].Lon * mLon) * (pts[j].Lat * mLat) - (pts[j].Lon * mLon) * (pts[i].Lat * mLat);
            }
            return Math.Abs(area) / 2.0;
        }

        public static double BearingDegrees(GeoPoint from, GeoPoint to)
        {
            double lat1 = from.Lat * Math.PI / 180.0, lat2 = to.Lat * Math.PI / 180.0;
            double dLon = (to.Lon - from.Lon) * Math.PI / 180.0;
            double y = Math.Sin(dLon) * Math.Cos(lat2);
            double x = Math.Cos(lat1) * Math.Sin(lat2) - Math.Sin(lat1) * Math.Cos(lat2) * Math.Cos(dLon);
            return (Math.Atan2(y, x) * 180.0 / Math.PI + 360.0) % 360.0;
        }

        public static bool PointInPolygon(GeoPoint pt, List<GeoPoint> poly)
        {
            if (poly.Count < 3) return false;
            bool inside = false;
            for (int i = 0, j = poly.Count - 1; i < poly.Count; j = i++)
            {
                double xi = poly[i].Lon, yi = poly[i].Lat, xj = poly[j].Lon, yj = poly[j].Lat;
                double denom = Math.Abs(yj - yi) < 1e-12 ? 1e-12 : (yj - yi);
                if (((yi > pt.Lat) != (yj > pt.Lat)) && (pt.Lon < (xj - xi) * (pt.Lat - yi) / denom + xi))
                    inside = !inside;
            }
            return inside;
        }

        public static Tuple<double, double> LatLonToWorldPx(double lat, double lon, double zoom)
        {
            double scale = 256.0 * Math.Pow(2.0, zoom);
            double x = (lon + 180.0) / 360.0 * scale;
            double clamped = Math.Max(-85.0511, Math.Min(85.0511, lat)) * Math.PI / 180.0;
            double y = (1.0 - Math.Log(Math.Tan(clamped) + 1.0 / Math.Cos(clamped)) / Math.PI) / 2.0 * scale;
            return Tuple.Create(x, y);
        }

        public static Tuple<double, double> WorldPxToLatLon(double wx, double wy, double zoom)
        {
            double scale = 256.0 * Math.Pow(2.0, zoom);
            double lon = wx / scale * 360.0 - 180.0;
            double n = Math.PI - 2.0 * Math.PI * wy / scale;
            double lat = Math.Atan(Math.Sinh(n)) * 180.0 / Math.PI;
            return Tuple.Create(lat, lon);
        }

        public static string FormatCoord(GeoPoint pt, CoordDatum datum)
        {
            switch (datum)
            {
                case CoordDatum.ED50:
                    var ed = Wgs84ToEd50(pt.Lat, pt.Lon);
                    return string.Format(CultureInfo.InvariantCulture, "{0:F6}°, {1:F6}° (ED50)", ed.Item1, ed.Item2);
                case CoordDatum.ITRF95:
                    var tm = Wgs84ToItrf95TM(pt.Lat, pt.Lon);
                    return string.Format(CultureInfo.InvariantCulture, "Y:{0:F2} X:{1:F2} (TM{2})", tm.Item1, tm.Item2, tm.Item3);
                default:
                    return string.Format(CultureInfo.InvariantCulture, "{0:F6}°, {1:F6}°", pt.Lat, pt.Lon);
            }
        }
    }
}
