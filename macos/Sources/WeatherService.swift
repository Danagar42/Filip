import Foundation

struct WeatherSnapshot {
    let temperatureC: Double
    let weatherCode: Int
    let isRaining: Bool
    let isSnowing: Bool
    let isHot: Bool
    let cityName: String
}

private struct IpWhoIsResponse: Codable {
    let success: Bool?
    let city: String?
    let latitude: Double?
    let longitude: Double?
}

private struct OpenMeteoResponse: Codable {
    let current: OpenMeteoCurrent?
}

private struct OpenMeteoCurrent: Codable {
    let temperature_2m: Double?
    let weather_code: Int?
}

final class WeatherService {
    private static let latKey = "MiniFilip.Weather.Lat"
    private static let lonKey = "MiniFilip.Weather.Lon"
    private static let cityKey = "MiniFilip.Weather.City"

    private var lastFetchDate: Date? = nil
    private var isFetching: Bool = false

    func fetchIfNeeded(force: Bool, completion: @escaping (WeatherSnapshot?) -> Void) {
        if isFetching { return }
        if !force, let last = lastFetchDate, Date().timeIntervalSince(last) < 1800 {
            return
        }
        isFetching = true
        lastFetchDate = Date()

        let d = UserDefaults.standard
        if d.object(forKey: Self.latKey) != nil && d.object(forKey: Self.lonKey) != nil {
            let lat = d.double(forKey: Self.latKey)
            let lon = d.double(forKey: Self.lonKey)
            let city = d.string(forKey: Self.cityKey) ?? ""
            if abs(lat) > 0.001 || abs(lon) > 0.001 {
                fetchOpenMeteo(lat: lat, lon: lon, city: city, completion: completion)
                return
            }
        }

        guard let geoURL = URL(string: "https://ipwho.is/") else {
            finish(nil, completion: completion)
            return
        }
        URLSession.shared.dataTask(with: geoURL) { [weak self] data, _, _ in
            guard let self = self else { return }
            guard let data = data,
                  let who = try? JSONDecoder().decode(IpWhoIsResponse.self, from: data),
                  who.success == true,
                  let lat = who.latitude,
                  let lon = who.longitude else {
                self.finish(nil, completion: completion)
                return
            }
            let city = who.city ?? ""
            UserDefaults.standard.set(lat, forKey: Self.latKey)
            UserDefaults.standard.set(lon, forKey: Self.lonKey)
            UserDefaults.standard.set(city, forKey: Self.cityKey)
            self.fetchOpenMeteo(lat: lat, lon: lon, city: city, completion: completion)
        }.resume()
    }

    private func fetchOpenMeteo(lat: Double, lon: Double, city: String, completion: @escaping (WeatherSnapshot?) -> Void) {
        let urlStr = String(
            format: "https://api.open-meteo.com/v1/forecast?latitude=%.4f&longitude=%.4f&current=temperature_2m,weather_code",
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
