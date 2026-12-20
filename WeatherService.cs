using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Threading;

namespace FrenchiePet
{
    internal sealed class WeatherSnapshot
    {
        public bool IsValid;
        public double TemperatureC;
        public int WeatherCode;
        public bool IsRaining;
        public bool IsSnowing;
        public bool IsHot;
        public double WindSpeedKmh;
        public bool IsDay = true;
        public string CityName;
        public DateTime FetchedUtc;
    }

    internal sealed class GeoCityResult
    {
        public string Name;
        public string Country;
        public string Admin1;
        public double Latitude;
        public double Longitude;

        public string DisplayName
        {
            get
            {
                string result = Name ?? "";
                if (!string.IsNullOrEmpty(Admin1) && !string.Equals(Admin1, Name, StringComparison.OrdinalIgnoreCase))
                {
                    result += ", " + Admin1;
                }
                if (!string.IsNullOrEmpty(Country))
                {
                    result += ", " + Country;
                }
                return result;
            }
        }
    }

#pragma warning disable 0649
    [DataContract]
    internal sealed class OpenMeteoGeocodingResponse
    {
        [DataMember(Name = "results")]
        public OpenMeteoGeocodingItem[] Results;
    }

    [DataContract]
    internal sealed class OpenMeteoGeocodingItem
    {
        [DataMember(Name = "name")]
        public string Name;

        [DataMember(Name = "country")]
        public string Country;

        [DataMember(Name = "admin1")]
        public string Admin1;

        [DataMember(Name = "latitude")]
        public double Latitude;

        [DataMember(Name = "longitude")]
        public double Longitude;
    }

    [DataContract]
    internal sealed class OpenMeteoResponse
    {
        [DataMember(Name = "current")]
        public OpenMeteoCurrent Current;
    }

    [DataContract]
    internal sealed class OpenMeteoCurrent
    {
        [DataMember(Name = "temperature_2m")]
        public double Temperature2m;

        [DataMember(Name = "weather_code")]
        public int WeatherCode;

        [DataMember(Name = "wind_speed_10m")]
        public double WindSpeedKmh;

        [DataMember(Name = "is_day")]
        public int? IsDay;
    }

    [DataContract]
    internal sealed class IpWhoIsResponse
    {
        [DataMember(Name = "success")]
        public bool Success;

        [DataMember(Name = "city")]
        public string City;

        [DataMember(Name = "latitude")]
        public double Latitude;

        [DataMember(Name = "longitude")]
        public double Longitude;
    }

    [DataContract]
    internal sealed class IpApiResponse
    {
        [DataMember(Name = "status")]
        public string Status;

        [DataMember(Name = "city")]
        public string City;

        [DataMember(Name = "lat")]
        public double Lat;

        [DataMember(Name = "lon")]
        public double Lon;
    }

    [DataContract]
    internal sealed class IpApiCoResponse
    {
        [DataMember(Name = "city")]
        public string City;

        [DataMember(Name = "latitude")]
        public double Latitude;

        [DataMember(Name = "longitude")]
        public double Longitude;
    }
#pragma warning restore 0649

    internal sealed class WeatherService
    {
        private readonly object _lock = new object();
        private bool _isFetching;
        private bool _lastFetchFailed;
        private DateTime _lastFetchAttemptUtc = DateTime.MinValue;
        private WeatherSnapshot _latestSnapshot;

        public bool HasResolvedCoords { get; private set; }
        public double ResolvedLat { get; private set; }
        public double ResolvedLon { get; private set; }
        public string ResolvedCity { get; private set; }

        public bool IsFetching
        {
            get
            {
                lock (_lock)
                {
                    return _isFetching;
                }
            }
        }

        public bool LastFetchFailed
        {
            get
            {
                lock (_lock)
                {
                    return _lastFetchFailed;
                }
            }
        }

        public DateTime LastFetchAttemptUtc
        {
            get
            {
                lock (_lock)
                {
                    return _lastFetchAttemptUtc;
                }
            }
        }

        public bool TryGetResolvedCoords(out double lat, out double lon, out string city)
        {
            lock (_lock)
            {
                if (!HasResolvedCoords)
                {
                    lat = 0.0;
                    lon = 0.0;
                    city = "";
                    return false;
                }
                lat = ResolvedLat;
                lon = ResolvedLon;
                city = ResolvedCity ?? "";
                return true;
            }
        }

        public WeatherSnapshot LatestSnapshot
        {
            get
            {
                lock (_lock)
                {
                    return _latestSnapshot;
                }
            }
        }

        public static bool IsRainWmoCode(int code)
        {
            return (code >= 51 && code <= 57)
                || (code >= 61 && code <= 67)
                || (code >= 80 && code <= 82)
                || code == 95
                || code == 96
                || code == 99;
        }

        public static bool IsSnowWmoCode(int code)
        {
            return (code >= 71 && code <= 77)
                || code == 85
                || code == 86;
        }

        public static bool IsHotTemperature(double tempC)
        {
            return tempC >= 26.0;
        }

        public static WeatherSnapshot ParseOpenMeteoJson(string json, string cityName)
        {
            if (string.IsNullOrEmpty(json)) return null;
            try
            {
                byte[] bytes = Encoding.UTF8.GetBytes(json);
                using (MemoryStream ms = new MemoryStream(bytes))
                {
                    DataContractJsonSerializer ser = new DataContractJsonSerializer(typeof(OpenMeteoResponse));
                    OpenMeteoResponse resp = ser.ReadObject(ms) as OpenMeteoResponse;
                    if (resp == null || resp.Current == null) return null;

                    WeatherSnapshot snap = new WeatherSnapshot();
                    snap.IsValid = true;
                    snap.TemperatureC = resp.Current.Temperature2m;
                    snap.WeatherCode = resp.Current.WeatherCode;
                    snap.IsRaining = IsRainWmoCode(snap.WeatherCode);
                    snap.IsSnowing = IsSnowWmoCode(snap.WeatherCode);
                    snap.IsHot = IsHotTemperature(snap.TemperatureC);
                    snap.WindSpeedKmh = (double.IsNaN(resp.Current.WindSpeedKmh) || double.IsInfinity(resp.Current.WindSpeedKmh) || resp.Current.WindSpeedKmh < 0.0)
                        ? 0.0
                        : resp.Current.WindSpeedKmh;
                    snap.IsDay = !resp.Current.IsDay.HasValue || resp.Current.IsDay.Value != 0;
                    snap.CityName = cityName ?? "";
                    snap.FetchedUtc = DateTime.UtcNow;
                    return snap;
                }
            }
            catch (Exception ex)
            {
                AppLogger.Warn("Weather", "Failed to parse Open-Meteo JSON: " + ex.Message);
                return null;
            }
        }

        public static bool TryParseGeoJson(string json, out double lat, out double lon, out string city)
        {
            lat = 0.0;
            lon = 0.0;
            city = "";
            if (string.IsNullOrEmpty(json)) return false;

            try
            {
                byte[] bytes = Encoding.UTF8.GetBytes(json);
                using (MemoryStream ms = new MemoryStream(bytes))
                {
                    DataContractJsonSerializer ser = new DataContractJsonSerializer(typeof(IpWhoIsResponse));
                    IpWhoIsResponse who = ser.ReadObject(ms) as IpWhoIsResponse;
                    if (who != null && who.Success && IsValidCoords(who.Latitude, who.Longitude))
                    {
                        lat = who.Latitude;
                        lon = who.Longitude;
                        city = who.City ?? "";
                        return true;
                    }
                }
            }
            catch
            {
            }

            try
            {
                byte[] bytes = Encoding.UTF8.GetBytes(json);
                using (MemoryStream ms = new MemoryStream(bytes))
                {
                    DataContractJsonSerializer ser = new DataContractJsonSerializer(typeof(IpApiResponse));
                    IpApiResponse ipApi = ser.ReadObject(ms) as IpApiResponse;
                    if (ipApi != null && string.Equals(ipApi.Status, "success", StringComparison.OrdinalIgnoreCase) && IsValidCoords(ipApi.Lat, ipApi.Lon))
                    {
                        lat = ipApi.Lat;
                        lon = ipApi.Lon;
                        city = ipApi.City ?? "";
                        return true;
                    }
                }
            }
            catch
            {
            }

            try
            {
                byte[] bytes = Encoding.UTF8.GetBytes(json);
                using (MemoryStream ms = new MemoryStream(bytes))
                {
                    DataContractJsonSerializer ser = new DataContractJsonSerializer(typeof(IpApiCoResponse));
                    IpApiCoResponse ipApiCo = ser.ReadObject(ms) as IpApiCoResponse;
                    if (ipApiCo != null && IsValidCoords(ipApiCo.Latitude, ipApiCo.Longitude))
                    {
                        lat = ipApiCo.Latitude;
                        lon = ipApiCo.Longitude;
                        city = ipApiCo.City ?? "";
                        return true;
                    }
                }
            }
            catch
            {
            }

            return false;
        }

        public static List<GeoCityResult> ParseGeocodingJson(string json)
        {
            List<GeoCityResult> results = new List<GeoCityResult>();
            if (string.IsNullOrEmpty(json)) return results;

            try
            {
                byte[] bytes = Encoding.UTF8.GetBytes(json);
                using (MemoryStream ms = new MemoryStream(bytes))
                {
                    DataContractJsonSerializer ser = new DataContractJsonSerializer(typeof(OpenMeteoGeocodingResponse));
                    OpenMeteoGeocodingResponse parsed = ser.ReadObject(ms) as OpenMeteoGeocodingResponse;
                    if (parsed != null && parsed.Results != null)
                    {
                        for (int i = 0; i < parsed.Results.Length; i++)
                        {
                            OpenMeteoGeocodingItem item = parsed.Results[i];
                            if (item == null || string.IsNullOrEmpty(item.Name) || !IsValidCoords(item.Latitude, item.Longitude))
                            {
                                continue;
                            }
                            GeoCityResult city = new GeoCityResult();
                            city.Name = item.Name;
                            city.Country = item.Country ?? "";
                            city.Admin1 = item.Admin1 ?? "";
                            city.Latitude = item.Latitude;
                            city.Longitude = item.Longitude;
                            results.Add(city);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.Warn("Weather", "Failed to parse geocoding JSON: " + ex.Message);
            }

            return results;
        }

        public static bool IsAutoCoordsExpired(bool manualCity, string resolvedUtc, DateTime nowUtc, double ttlHours)
        {
            if (manualCity) return false;
            if (string.IsNullOrEmpty(resolvedUtc)) return true;
            DateTime parsed;
            if (!DateTime.TryParse(resolvedUtc, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out parsed))
            {
                return true;
            }
            return (nowUtc.ToUniversalTime() - parsed.ToUniversalTime()).TotalHours >= ttlHours;
        }

        public static void SearchCityAsync(string query, Action<List<GeoCityResult>> onComplete)
        {
            SearchCityAsync(query, Strings.UseEnglish, onComplete);
        }

        public static void SearchCityAsync(string query, bool useEnglish, Action<List<GeoCityResult>> onComplete)
        {
            if (string.IsNullOrEmpty(query) || string.IsNullOrEmpty(query.Trim()))
            {
                if (onComplete != null) onComplete(new List<GeoCityResult>());
                return;
            }

            string trimmed = query.Trim();
            string lang = useEnglish ? "en" : "uk";
            ThreadPool.QueueUserWorkItem(delegate
            {
                List<GeoCityResult> list = new List<GeoCityResult>();
                try
                {
                    try
                    {
                        ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072;
                    }
                    catch
                    {
                    }

                    string url = "https://geocoding-api.open-meteo.com/v1/search?name="
                        + Uri.EscapeDataString(trimmed)
                        + "&count=5&language=" + lang + "&format=json";
                    string json = HttpGetString(url);
                    list = ParseGeocodingJson(json);
                }
                catch (Exception ex)
                {
                    AppLogger.Warn("Weather", "City search failed: " + ex.Message);
                }

                if (onComplete != null)
                {
                    onComplete(list);
                }
            });
        }

        public void ResetCache()
        {
            lock (_lock)
            {
                _latestSnapshot = null;
                _lastFetchFailed = false;
                _lastFetchAttemptUtc = DateTime.MinValue;
                HasResolvedCoords = false;
                ResolvedLat = 0.0;
                ResolvedLon = 0.0;
                ResolvedCity = "";
            }
        }

        private static bool IsValidCoords(double lat, double lon)
        {
            return !double.IsNaN(lat) && !double.IsInfinity(lat) && lat >= -90.0 && lat <= 90.0
                && !double.IsNaN(lon) && !double.IsInfinity(lon) && lon >= -180.0 && lon <= 180.0
                && (Math.Abs(lat) > 0.0001 || Math.Abs(lon) > 0.0001);
        }

        public void RequestRefreshAsync(bool hasCachedCoords, double cachedLat, double cachedLon, string cachedCity)
        {
            lock (_lock)
            {
                if (_isFetching) return;
                _isFetching = true;
                _lastFetchAttemptUtc = DateTime.UtcNow;
            }

            ThreadPool.QueueUserWorkItem(delegate
            {
                bool succeeded = false;
                try
                {
                    try
                    {
                        ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072;
                    }
                    catch
                    {
                    }

                    double lat = cachedLat;
                    double lon = cachedLon;
                    string city = cachedCity ?? "";
                    bool haveCoords = hasCachedCoords && IsValidCoords(lat, lon);

                    if (!haveCoords)
                    {
                        string geoJson = HttpGetString("https://ipwho.is/");
                        if (!TryParseGeoJson(geoJson, out lat, out lon, out city))
                        {
                            geoJson = HttpGetString("https://ipapi.co/json/");
                            haveCoords = TryParseGeoJson(geoJson, out lat, out lon, out city);
                        }
                        else
                        {
                            haveCoords = true;
                        }

                        if (haveCoords)
                        {
                            lock (_lock)
                            {
                                ResolvedLat = lat;
                                ResolvedLon = lon;
                                ResolvedCity = city;
                                HasResolvedCoords = true;
                            }
                        }
                    }

                    else
                    {
                        lock (_lock)
                        {
                            HasResolvedCoords = false;
                        }
                    }

                    if (!haveCoords) return;

                    string url = string.Format(
                        CultureInfo.InvariantCulture,
                        "https://api.open-meteo.com/v1/forecast?latitude={0:F4}&longitude={1:F4}&current=temperature_2m,weather_code,wind_speed_10m,is_day&timezone=auto",
                        lat,
                        lon);

                    string weatherJson = HttpGetString(url);
                    WeatherSnapshot snap = ParseOpenMeteoJson(weatherJson, city);
                    if (snap != null && snap.IsValid)
                    {
                        lock (_lock)
                        {
                            _latestSnapshot = snap;
                            _lastFetchFailed = false;
                        }
                        succeeded = true;
                    }
                }
                catch (Exception ex)
                {
                    AppLogger.Warn("Weather", "Weather refresh failed: " + ex.Message);
                }
                finally
                {
                    lock (_lock)
                    {
                        if (!succeeded) _lastFetchFailed = true;
                        _isFetching = false;
                    }
                }
            });
        }

        private static string HttpGetString(string url)
        {
            try
            {
                HttpWebRequest req = (HttpWebRequest)WebRequest.Create(url);
                req.Method = "GET";
                req.Timeout = 8000;
                req.ReadWriteTimeout = 8000;
                req.UserAgent = "FrenchiePet/1.0";
                using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
                using (Stream stream = resp.GetResponseStream())
                {
                    if (stream == null) return null;
                    using (StreamReader reader = new StreamReader(stream, Encoding.UTF8))
                    {
                        return reader.ReadToEnd();
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.Warn("Weather", "HTTP GET failed for " + url + ": " + ex.Message);
                return null;
            }
        }
    }
}
