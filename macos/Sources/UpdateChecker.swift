import AppKit
import Foundation

final class UpdateChecker {
    private static let versionUrl = URL(string: "https://github.com/Danagar42/Filip/releases/download/latest/version.json")!
    private static let fallbackDmgUrl = URL(string: "https://github.com/Danagar42/Filip/releases/download/latest/MiniFilip.dmg")!

    private var isChecking = false

    func checkForUpdates(manual: Bool) {
        if isChecking { return }
        isChecking = true

        var request = URLRequest(url: Self.versionUrl, cachePolicy: .reloadIgnoringLocalCacheData, timeoutInterval: 10)
        request.setValue("MiniFilip-macOS", forHTTPHeaderField: "User-Agent")

        URLSession.shared.dataTask(with: request) { [weak self] data, response, error in
            defer { self?.isChecking = false }

            guard error == nil,
                  let http = response as? HTTPURLResponse,
                  (200...299).contains(http.statusCode),
                  let data = data,
                  let json = try? JSONSerialization.jsonObject(with: data) as? [String: Any],
                  let remoteVersion = json["version"] as? String else {
                if manual {
                    DispatchQueue.main.async {
                        Self.showInfoAlert(title: Strings.updateTitle, message: Strings.updateCheckFailed)
                    }
                }
                return
            }

            let localVersion = (Bundle.main.infoDictionary?["CFBundleShortVersionString"] as? String) ?? "1.0.0"
            if Self.compareVersions(remoteVersion, localVersion) > 0 {
                let rawUrl = (json["macos_url"] as? String) ?? (json["dmg_url"] as? String)
                let downloadUrl = rawUrl.flatMap { URL(string: $0) } ?? Self.fallbackDmgUrl
                DispatchQueue.main.async {
                    Self.showUpdateAvailableAlert(remoteVersion: remoteVersion, localVersion: localVersion, downloadUrl: downloadUrl)
                }
            } else if manual {
                DispatchQueue.main.async {
                    Self.showInfoAlert(
                        title: Strings.updateTitle,
                        message: Strings.formatUpToDate(localVersion)
                    )
                }
            }
        }.resume()
    }

    static func compareVersions(_ a: String, _ b: String) -> Int {
        let pa = a.trimmingCharacters(in: CharacterSet(charactersIn: "vV ")).split(separator: ".").map { Int($0) ?? 0 }
        let pb = b.trimmingCharacters(in: CharacterSet(charactersIn: "vV ")).split(separator: ".").map { Int($0) ?? 0 }
        let count = max(pa.count, pb.count)
        for i in 0..<count {
            let va = i < pa.count ? pa[i] : 0
            let vb = i < pb.count ? pb[i] : 0
            if va != vb {
                return va > vb ? 1 : -1
            }
        }
        return 0
    }

    private static func showUpdateAvailableAlert(remoteVersion: String, localVersion: String, downloadUrl: URL) {
        let alert = NSAlert()
        alert.alertStyle = .informational
        alert.messageText = Strings.updateTitle
        alert.informativeText = Strings.formatUpdateAvailable(remote: remoteVersion, local: localVersion)
        alert.addButton(withTitle: Strings.updateDownloadButton)
        alert.addButton(withTitle: Strings.updateLaterButton)
        NSApp.activate(ignoringOtherApps: true)
        if alert.runModal() == .alertFirstButtonReturn {
            NSWorkspace.shared.open(downloadUrl)
        }
    }

    private static func showInfoAlert(title: String, message: String) {
        let alert = NSAlert()
        alert.alertStyle = .informational
        alert.messageText = title
        alert.informativeText = message
        alert.addButton(withTitle: "OK")
        NSApp.activate(ignoringOtherApps: true)
        alert.runModal()
    }
}
