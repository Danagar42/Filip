import Foundation
import CoreGraphics

var passed = 0
var failed = 0

func assertTrue(_ condition: Bool, _ name: String) {
    if condition {
        passed += 1
    } else {
        failed += 1
        fputs("FAIL: \(name)\n", stderr)
    }
}

func makeEngine(screen: CGRect = CGRect(x: 0, y: 0, width: 1440, height: 900)) -> PetEngine {
    let atlas = SpriteAtlas(headlessForTesting: true)
    let engine = PetEngine(atlas: atlas, initialScreen: screen)
    engine.quietMode = false
    engine.settings.chaseCursor = false
    engine.settings.autonomousLife = true
    return engine
}

func testPomodoroAccuracyAt10Hz() {
    let screen = CGRect(x: 0, y: 0, width: 1440, height: 900)
    let engine = makeEngine(screen: screen)
    engine.pomodoro.start(workMinutes: 25, breakMinutes: 5, autoRepeat: false)
    engine.toggleQuietMode(screen: screen)

    // 15,000 ticks at 0.10s = exactly 1500s (25 minutes)
    var finishedTick = -1
    for i in 1...15010 {
        engine.update(dt: 0.10, screen: screen, mouse: CGPoint(x: 500, y: 100))
        if engine.pomodoro.phase == .onBreak {
            finishedTick = i
            break
        }
    }
    assertTrue(finishedTick >= 14998 && finishedTick <= 15002, "Pomodoro 25m completes at ~1500s even at 10Hz (dt=0.10s), got tick \(finishedTick)")
}

func testButterflyJumpNotCancelledOnSameTick() {
    let screen = CGRect(x: 0, y: 0, width: 1440, height: 900)
    let engine = makeEngine(screen: screen)
    engine.spawnBug(kind: .butterfly, screen: screen)
    engine.jumpUp(vx: 40)
    engine.update(dt: 0.033, screen: screen, mouse: CGPoint(x: 400, y: 100))
    assertTrue(engine.state == .jump && engine.position.y > screen.minY, "Jump during butterfly hunt is NOT cancelled on the same tick")
}

func testManualActionsDisableChaseCursor() {
    let screen = CGRect(x: 0, y: 0, width: 1440, height: 900)
    let engine = makeEngine(screen: screen)
    engine.settings.chaseCursor = true
    engine.feedNow(screen: screen)
    assertTrue(!engine.settings.chaseCursor, "feedNow disables chaseCursor")
    engine.update(dt: 0.033, screen: screen, mouse: CGPoint(x: 200, y: 100))
    assertTrue(engine.state == .eating, "feedNow stays in eating state after update")

    engine.settings.chaseCursor = true
    engine.triggerAction(.zoomies, screen: screen)
    assertTrue(!engine.settings.chaseCursor && engine.state == .zoomies, "triggerAction disables chaseCursor")
}

func testDoubleClickWakesFromQuietModeAndCallDoesNotBreakPomodoro() {
    let screen = CGRect(x: 0, y: 0, width: 1440, height: 900)
    let engine = makeEngine(screen: screen)
    engine.toggleQuietMode(screen: screen)
    assertTrue(engine.quietMode, "Quiet mode enabled")
    engine.petByUser(at: CGPoint(x: 60, y: 60), size: CGSize(width: 120, height: 124), isDoubleClick: true)
    assertTrue(!engine.quietMode && engine.state == .stretch, "Double-click wakes from quiet mode")

    // Call during active Pomodoro must NOT wake Filip when call ends
    engine.pomodoro.start(workMinutes: 25, breakMinutes: 5, autoRepeat: false)
    engine.handleCallStateChanged(isActive: true, screen: screen)
    assertTrue(engine.quietMode, "Call puts pet in quiet mode")
    engine.handleCallStateChanged(isActive: false, screen: screen)
    assertTrue(engine.quietMode, "Call ending does NOT wake pet during active Pomodoro")
}

func testEatingAndDrinkingOn2560ScreenWaitForArrival() {
    let wide = CGRect(x: 0, y: 0, width: 2560, height: 1440)
    let engine = makeEngine(screen: wide)
    engine.position = CGPoint(x: 80, y: wide.minY)
    engine.needs.hunger = 10.0
    engine.feedNow(screen: wide)

    // Walk for 8 seconds (1320px < 2265px distance) — must still be eating/approaching, NOT skipped
    for _ in 0..<240 {
        engine.update(dt: 0.033, screen: wide, mouse: CGPoint(x: 100, y: 100))
    }
    assertTrue(engine.state == .eating && engine.needs.hunger < 20.0, "On 2560px screen pet still approaches bowl without skipping eating animation")

    // Finish walking to bowl and eating
    var fed = false
    for _ in 0..<600 {
        engine.update(dt: 0.033, screen: wide, mouse: CGPoint(x: 100, y: 100))
        if engine.needs.hunger > 80.0 {
            fed = true
            break
        }
    }
    assertTrue(fed, "Pet reaches bowl on 2560px screen and finishes full meal")
}

func testNeedsBalanceMatchesSharedConfig() {
    var needs = PetNeeds()
    needs.hunger = 0.0
    needs.onFed()
    assertTrue(needs.hunger >= 95.0, "onFed restores full meal hunger (4x bite + mealFinished)")

    needs.hunger = 40.0
    let petsBefore = needs.petsCount
    needs.onDrank()
    assertTrue(abs(needs.hunger - 40.0) < 0.01, "onDrank does NOT change hunger")

    needs.onCrumbEaten()
    assertTrue(needs.hunger > 40.0, "onCrumbEaten increases fullness")

    needs.onPlayed()
    assertTrue(needs.petsCount == petsBefore, "onPlayed does NOT inflate petsCount")
}

func testWeatherParsingAndManualCityTtl() {
    let ipWho = #"{"success":true,"city":"Kyiv","latitude":50.45,"longitude":30.52}"#.data(using: .utf8)!
    let whoRes = WeatherService.parseGeoLocation(data: ipWho)
    assertTrue(whoRes != nil && whoRes!.city == "Kyiv", "parseGeoLocation parses ipwho.is")

    let ipApiCo = #"{"city":"Lviv","latitude":49.84,"longitude":24.03}"#.data(using: .utf8)!
    let apiRes = WeatherService.parseGeoLocation(data: ipApiCo)
    assertTrue(apiRes != nil && apiRes!.city == "Lviv", "parseGeoLocation parses ipapi.co fallback")

    let zeroCoords = #"{"city":"Nowhere","latitude":0.0,"longitude":0.0}"#.data(using: .utf8)!
    assertTrue(WeatherService.parseGeoLocation(data: zeroCoords) == nil, "parseGeoLocation rejects (0,0)")

    let geoJson = #"{"results":[{"name":"Львів","admin1":"Львівська область","country":"Україна","latitude":49.84,"longitude":24.03}]}"#.data(using: .utf8)!
    let cities = WeatherService.parseGeocoding(data: geoJson)
    assertTrue(cities.count == 1 && cities[0].displayName == "Львів, Львівська область, Україна", "parseGeocoding parses displayName")

    let now: TimeInterval = 200_000
    assertTrue(!WeatherService.isAutoCoordsExpired(manualCity: true, resolvedAt: now - 72 * 3600, now: now, ttlSec: 12 * 3600), "Manual city never expires")
    assertTrue(WeatherService.isAutoCoordsExpired(manualCity: false, resolvedAt: now - 13 * 3600, now: now, ttlSec: 12 * 3600), "Auto coords expire after 12h")
}

func testUpdateCheckerSafetyAndSectionIsolation() {
    let safeJson: [String: Any] = [
        "version": "1.6.0.0",
        "windows": ["version": "1.6.0.0", "url": "https://github.com/Danagar42/Filip/releases/download/latest/FrenchiePet.exe"],
        "macos": ["version": "1.5.0", "url": "https://github.com/Danagar42/Filip/releases/download/latest/MiniFilip.dmg"]
    ]
    assertTrue(UpdateChecker.resolveMacOSUpdate(from: safeJson, localVersion: "1.5.0") == nil, "Windows-only bump does NOT trigger macOS update")
    let macUpdate = UpdateChecker.resolveMacOSUpdate(from: safeJson, localVersion: "1.4.0")
    assertTrue(macUpdate != nil && macUpdate!.remoteVersion == "1.5.0", "Reads macos.version section")

    let evilJson: [String: Any] = [
        "macos": ["version": "2.0.0", "url": "file:///etc/passwd"]
    ]
    let safeFallback = UpdateChecker.resolveMacOSUpdate(from: evilJson, localVersion: "1.5.0")
    assertTrue(safeFallback != nil && safeFallback!.downloadUrl == UpdateChecker.fallbackDmgUrl, "Rejects file:// URL and falls back to official DMG URL")

    let httpEvil: [String: Any] = [
        "macos": ["version": "2.0.0", "url": "http://evil.example/MiniFilip.dmg"]
    ]
    let safeHttp = UpdateChecker.resolveMacOSUpdate(from: httpEvil, localVersion: "1.5.0")
    assertTrue(safeHttp != nil && safeHttp!.downloadUrl == UpdateChecker.fallbackDmgUrl, "Rejects http:// untrusted host")
}

@main
enum PetEngineTestRunner {
    static func main() {
        testPomodoroAccuracyAt10Hz()
        testButterflyJumpNotCancelledOnSameTick()
        testManualActionsDisableChaseCursor()
        testDoubleClickWakesFromQuietModeAndCallDoesNotBreakPomodoro()
        testEatingAndDrinkingOn2560ScreenWaitForArrival()
        testNeedsBalanceMatchesSharedConfig()
        testWeatherParsingAndManualCityTtl()
        testUpdateCheckerSafetyAndSectionIsolation()

        print("macOS tests passed: \(passed), failed: \(failed)")
        exit(failed == 0 ? 0 : 1)
    }
}
