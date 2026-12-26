import Foundation

struct WeatherSnapshot {
    let temperatureC: Double
    let weatherCode: Int
    let isRaining: Bool
    let isSnowing: Bool
    let isHot: Bool
    let windSpeedKmh: Double
    let cityName: String
}

struct GeoCityResult {
    let name: String
    let country: String
    let admin1: String
    let latitude: Double
    let longitude: Double

    var displayName: String {
        var result = name
        if !admin1.isEmpty && admin1.lowercased() != name.lowercased() {
            result += ", " + admin1
        }
        if !country.isEmpty {
            result += ", " + country
        }
        return result
    }
}

private struct IpWhoIsResponse: Codable {
    let success: Bool?
    let city: String?
    let latitude: Double?
    let longitude: Double?
}

private struct IpApiCoResponse: Codable {
    let error: Bool?
    let city: String?
    let latitude: Double?
    let longitude: Double?
}

private struct OpenMeteoGeocodingResponse: Codable {
    let results: [OpenMeteoGeocodingItem]?
}

private struct OpenMeteoGeocodingItem: Codable {
    let name: String?
    let country: String?
    let admin1: String?
    let latitude: Double?
    let longitude: Double?
}

private struct OpenMeteoResponse: Codable {
    let current: OpenMeteoCurrent?
}

private struct OpenMeteoCurrent: Codable {
    let temperature_2m: Double?
    let weather_code: Int?
    let wind_speed_10m: Double?
}

final class WeatherService {
    private static let latKey = "MiniFilip.Weather.Lat"
    private static let lonKey = "MiniFilip.Weather.Lon"
    private static let cityKey = "MiniFilip.Weather.City"
    private static let resolvedAtKey = "MiniFilip.Weather.ResolvedAt"
    private static let manualCityKey = "MiniFilip.Weather.ManualCity"
    static let locationTtlSec: TimeInterval = 12 * 3600

    private var lastFetchDate: Date? = nil
    private var isFetching: Bool = false

    var isManualCity: Bool {
        UserDefaults.standard.bool(forKey: Self.manualCityKey)
    }

    var currentCityName: String {
        UserDefaults.standard.string(forKey: Self.cityKey) ?? ""
    }

    func setManualCity(_ city: GeoCityResult) {
        let d = UserDefaults.standard
        d.set(city.latitude, forKey: Self.latKey)
        d.set(city.longitude, forKey: Self.lonKey)
        d.set(city.name, forKey: Self.cityKey)
        d.set(true, forKey: Self.manualCityKey)
        d.set(Date().timeIntervalSince1970, forKey: Self.resolvedAtKey)
        lastFetchDate = nil
    }

    func clearManualCity() {
        let d = UserDefaults.standard
        d.set(false, forKey: Self.manualCityKey)
        resetCachedLocation()
    }

    func resetCachedLocation() {
        let d = UserDefaults.standard
        d.removeObject(forKey: Self.latKey)
        d.removeObject(forKey: Self.lonKey)
        d.removeObject(forKey: Self.cityKey)
        d.removeObject(forKey: Self.resolvedAtKey)
        lastFetchDate = nil
    }

    static func isValidCoords(lat: Double, lon: Double) -> Bool {
        guard lat.isFinite && lon.isFinite else { return false }
        guard lat >= -90.0 && lat <= 90.0 && lon >= -180.0 && lon <= 180.0 else { return false }
        return abs(lat) > 0.0001 || abs(lon) > 0.0001
    }

    static func isAutoCoordsExpired(manualCity: Bool, resolvedAt: TimeInterval, now: TimeInterval, ttlSec: TimeInterval) -> Bool {
        if manualCity { return false }
        if resolvedAt <= 0 { return true }
        return (now - resolvedAt) >= ttlSec
    }

    static func parseGeoLocation(data: Data) -> (lat: Double, lon: Double, city: String)? {
        if let who = try? JSONDecoder().decode(IpWhoIsResponse.self, from: data),
           who.success == true,
           let lat = who.latitude,
           let lon = who.longitude,
           isValidCoords(lat: lat, lon: lon) {
            return (lat, lon, who.city ?? "")
        }
        if let apiCo = try? JSONDecoder().decode(IpApiCoResponse.self, from: data),
           apiCo.error != true,
           let lat = apiCo.latitude,
           let lon = apiCo.longitude,
           isValidCoords(lat: lat, lon: lon) {
            return (lat, lon, apiCo.city ?? "")
        }
        return nil
    }

    static func parseGeocoding(data: Data) -> [GeoCityResult] {
        guard let resp = try? JSONDecoder().decode(OpenMeteoGeocodingResponse.self, from: data),
              let items = resp.results else {
            return []
        }
        var results: [GeoCityResult] = []
        for item in items {
            guard let name = item.name, !name.isEmpty,
                  let lat = item.latitude,
                  let lon = item.longitude,
                  isValidCoords(lat: lat, lon: lon) else {
                continue
            }
            results.append(GeoCityResult(
                name: name,
                country: item.country ?? "",
                admin1: item.admin1 ?? "",
                latitude: lat,
                longitude: lon
            ))
        }
        return results
    }

    static func searchCity(query: String, useEnglish: Bool, completion: @escaping ([GeoCityResult]) -> Void) {
        let trimmed = query.trimmingCharacters(in: .whitespacesAndNewlines)
        guard !trimmed.isEmpty,
              let encoded = trimmed.addingPercentEncoding(withAllowedCharacters: .urlQueryAllowed) else {
            DispatchQueue.main.async { completion([]) }
            return
        }
        let lang = useEnglish ? "en" : "uk"
        guard let url = URL(string: "https://geocoding-api.open-meteo.com/v1/search?name=\(encoded)&count=5&language=\(lang)&format=json") else {
            DispatchQueue.main.async { completion([]) }
            return
        }
        URLSession.shared.dataTask(with: url) { data, _, _ in
            let results = data.map { Self.parseGeocoding(data: $0) } ?? []
            DispatchQueue.main.async {
                completion(results)
            }
        }.resume()
    }

    func fetchIfNeeded(force: Bool, completion: @escaping (WeatherSnapshot?) -> Void) {
        if isFetching { return }
        if !force, let last = lastFetchDate, Date().timeIntervalSince(last) < 1800 {
            return
        }
        isFetching = true
        lastFetchDate = Date()

        let d = UserDefaults.standard
        let manual = d.bool(forKey: Self.manualCityKey)
        let resolvedAt = d.double(forKey: Self.resolvedAtKey)
        let expired = Self.isAutoCoordsExpired(
            manualCity: manual,
            resolvedAt: resolvedAt,
            now: Date().timeIntervalSince1970,
            ttlSec: Self.locationTtlSec
        )

        if !expired && d.object(forKey: Self.latKey) != nil && d.object(forKey: Self.lonKey) != nil {
            let lat = d.double(forKey: Self.latKey)
            let lon = d.double(forKey: Self.lonKey)
            let city = d.string(forKey: Self.cityKey) ?? ""
            if Self.isValidCoords(lat: lat, lon: lon) {
                fetchOpenMeteo(lat: lat, lon: lon, city: city, completion: completion)
                return
            }
        }

        if manual {
            finish(nil, completion: completion)
            return
        }

        fetchAutoGeoLocation(urls: ["https://ipwho.is/", "https://ipapi.co/json/"], index: 0, completion: completion)
    }

    private func fetchAutoGeoLocation(urls: [String], index: Int, completion: @escaping (WeatherSnapshot?) -> Void) {
        guard index < urls.count, let geoURL = URL(string: urls[index]) else {
            finish(nil, completion: completion)
            return
        }
        URLSession.shared.dataTask(with: geoURL) { [weak self] data, _, _ in
            guard let self = self else { return }
            if let data = data, let geo = Self.parseGeoLocation(data: data) {
                let d = UserDefaults.standard
                d.set(geo.lat, forKey: Self.latKey)
                d.set(geo.lon, forKey: Self.lonKey)
                d.set(geo.city, forKey: Self.cityKey)
                d.set(Date().timeIntervalSince1970, forKey: Self.resolvedAtKey)
                self.fetchOpenMeteo(lat: geo.lat, lon: geo.lon, city: geo.city, completion: completion)
            } else {
                self.fetchAutoGeoLocation(urls: urls, index: index + 1, completion: completion)
            }
        }.resume()
    }

    private func fetchOpenMeteo(lat: Double, lon: Double, city: String, completion: @escaping (WeatherSnapshot?) -> Void) {
        let urlStr = String(
            format: "https://api.open-meteo.com/v1/forecast?latitude=%.4f&longitude=%.4f&current=temperature_2m,weather_code,wind_speed_10m",
            lat, lon
        )
        guard let url = URL(string: urlStr) else {
            finish(nil, completion: completion)
            return
        }
        URLSession.shared.dataTask(with: url) { [weak self] data, _, _ in
            guard let self = self else { return }
            guard let data = data,
                  let resp = try? JSONDecoder().decode(OpenMeteoResponse.self, from: data),
                  let current = resp.current,
                  let tempC = current.temperature_2m,
                  let code = current.weather_code else {
                self.finish(nil, completion: completion)
                return
            }
            let snap = WeatherSnapshot(
                temperatureC: tempC,
                weatherCode: code,
                isRaining: Self.isRainWmoCode(code),
                isSnowing: Self.isSnowWmoCode(code),
                isHot: tempC >= 26.0,
                windSpeedKmh: max(0.0, current.wind_speed_10m ?? 0.0),
                cityName: city
            )
            self.finish(snap, completion: completion)
        }.resume()
    }

    private func finish(_ snapshot: WeatherSnapshot?, completion: @escaping (WeatherSnapshot?) -> Void) {
        DispatchQueue.main.async {
            self.isFetching = false
            completion(snapshot)
        }
    }

    static func isRainWmoCode(_ code: Int) -> Bool {
        (51...57).contains(code) || (61...67).contains(code) || (80...82).contains(code) || code == 95 || code == 96 || code == 99
    }

    static func isSnowWmoCode(_ code: Int) -> Bool {
        (71...77).contains(code) || code == 85 || code == 86
    }
}
