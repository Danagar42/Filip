import Foundation
import CoreGraphics

// MARK: - Animation Manifest (matches animations.json)

struct AnimationManifest: Codable {
    let cols: Int
    let rows: Int
    let spriteSheet: String
    let clips: [ClipEntry]
}

struct ClipEntry: Codable {
    let Key: String
    let Value: ClipData
}

struct ClipData: Codable {
    let row: Int
    let frames: Int
    let loop: Bool
    let durationsMs: [Int]
}

// MARK: - Pet State

enum PetState: String, CaseIterable {
    case idle = "Idle"
    case walk = "Walk"
    case run = "Run"
    case sit = "Sit"
    case sleep = "Sleep"
    case sleepFloor = "SleepFloor"
    case jump = "Jump"
    case dragging = "Dragging"
    case falling = "Falling"
    case play = "Play"
    case stretch = "Stretch"
    case dizzy = "Dizzy"
    case panting = "Panting"
    case goingToBed = "GoingToBedWalk"
    case eating = "EatingBite"
    case drinking = "LickGround"
    case fetching = "FetchingChase"
    case curiousCursor = "CuriousApproach"
    case laserChase = "LaserChase"
    case zoomies = "Zoomies"
    case butterflyHunt = "ButterflyHunt"
    case digging = "Digging"
    case sniffing = "Sniffing"
    case peeking = "Peeking"
    case rainShelter = "RainShelter"
    case cleaningCrumbs = "CleaningCrumbsBite"
    case tugOfWar = "TugOfWar"
    case carryingTreasure = "CarryingTreasure"
    case greeting = "Greeting"
    case waitingForFood = "WaitingForFood"
    case yawn = "Yawn"
    case earScratch = "EarScratch"
    case bellyRoll = "BellyRoll"
}

// MARK: - Shared Balance Config (matches balance.json)

struct PetBalanceConfig: Codable {
    var energyDefault: Double = 82.0
    var hungerDefault: Double = 22.0
    var lonelinessDefault: Double = 18.0
    var sleepEnergyPerSec: Double = 1.35
    var sleepHungerPerSec: Double = 0.008
    var activeEnergyDrainPerSec: Double = 0.45
    var activeHotDayDrainPerSec: Double = 0.72
    var zoomiesDrainMultiplier: Double = 1.55
    var activeHungerPerSec: Double = 0.042
    var walkEnergyDrainPerSec: Double = 0.14
    var playEnergyDrainPerSec: Double = 0.24
    var hotDayWalkMultiplier: Double = 1.35
    var walkHungerPerSec: Double = 0.025
    var idleEnergyRegenPerSec: Double = 0.08
    var idleHungerPerSec: Double = 0.015
    var lonelinessDecaySocialPerSec: Double = 0.60
    var lonelinessRisePerSec: Double = 0.022
    var offlineMaxHours: Double = 48.0
    var offlineEnergyPerHour: Double = 12.0
    var offlineHungerPerHour: Double = 8.5
    var offlineLonelinessPerHour: Double = 7.5
    var feedBiteHungerDelta: Double = 24.0
    var feedBiteEnergyDelta: Double = 6.0
    var mealFinishedHungerDelta: Double = 8.0
    var crumbHungerDelta: Double = 5.0
    var drinkEnergyDelta: Double = 10.0
    var bondDaysDivisor: Double = 14.0
    var bondInteractionsDivisor: Double = 60.0
    var bondDaysWeight: Double = 0.45
    var bondInteractionsWeight: Double = 0.55
    var pomodoroDefaultWorkMinutes: Int = 25
    var pomodoroDefaultBreakMinutes: Int = 5

    static let current: PetBalanceConfig = {
        if let url = Bundle.main.url(forResource: "balance", withExtension: "json"),
           let data = try? Data(contentsOf: url),
           let decoded = try? JSONDecoder().decode(PetBalanceConfig.self, from: data) {
            return decoded
        }
        return PetBalanceConfig()
    }()
}

// MARK: - Pet Needs & Bond

struct PetNeeds {
    // Windows-aligned semantics:
    // energy: 0 (exhausted) ... 100 (rested)
    // hunger: 0 (full) ... 100 (starving)  [kept in internal storage, converted cleanly]
    // Note: legacy macOS keys used 100=full for hunger and 100=content for social;
    // we keep the public property names `hunger` (0=starving..100=full) and `social` (0=lonely..100=content)
    // so existing PetEngine/UI checks remain intact while using shared balance.json rates.
    var hunger: Double = 100.0 - PetBalanceConfig.current.hungerDefault
    var energy: Double = PetBalanceConfig.current.energyDefault
    var social: Double = 100.0 - PetBalanceConfig.current.lonelinessDefault
    var bond: Double = 15.0
    var petsCount: Int = 0
    var mealsFed: Int = 0
    var toysPlayed: Int = 0
    var firstMetTimestamp: TimeInterval = Date().timeIntervalSince1970
    var lastSeenTimestamp: TimeInterval = Date().timeIntervalSince1970

    private static let hungerKey = "MiniFilip.Needs.Hunger"
    private static let energyKey = "MiniFilip.Needs.Energy"
    private static let socialKey = "MiniFilip.Needs.Social"
    private static let bondKey = "MiniFilip.Needs.Bond"
    private static let petsCountKey = "MiniFilip.Needs.PetsCount"
    private static let mealsFedKey = "MiniFilip.Needs.MealsFed"
    private static let toysPlayedKey = "MiniFilip.Needs.ToysPlayed"
    private static let firstMetKey = "MiniFilip.Needs.FirstMetUtc"
    private static let lastSeenKey = "MiniFilip.Needs.LastSeenUtc"

    mutating func load() {
        let d = UserDefaults.standard
        if d.object(forKey: Self.hungerKey) != nil {
            hunger = clamp(d.double(forKey: Self.hungerKey))
            energy = clamp(d.double(forKey: Self.energyKey))
            social = clamp(d.double(forKey: Self.socialKey))
            bond = clamp(d.double(forKey: Self.bondKey))
        }
        if d.object(forKey: Self.petsCountKey) != nil { petsCount = max(0, d.integer(forKey: Self.petsCountKey)) }
        if d.object(forKey: Self.mealsFedKey) != nil { mealsFed = max(0, d.integer(forKey: Self.mealsFedKey)) }
        if d.object(forKey: Self.toysPlayedKey) != nil { toysPlayed = max(0, d.integer(forKey: Self.toysPlayedKey)) }
        if d.object(forKey: Self.firstMetKey) != nil {
            firstMetTimestamp = d.double(forKey: Self.firstMetKey)
        } else {
            firstMetTimestamp = Date().timeIntervalSince1970
            d.set(firstMetTimestamp, forKey: Self.firstMetKey)
        }
        if d.object(forKey: Self.lastSeenKey) != nil {
            let lastSeen = d.double(forKey: Self.lastSeenKey)
            let elapsed = Date().timeIntervalSince1970 - lastSeen
            applyOfflineTime(elapsedSeconds: elapsed)
        }
        recomputeBond()
    }

    func save() {
        let d = UserDefaults.standard
        d.set(hunger, forKey: Self.hungerKey)
        d.set(energy, forKey: Self.energyKey)
        d.set(social, forKey: Self.socialKey)
        d.set(bond, forKey: Self.bondKey)
        d.set(petsCount, forKey: Self.petsCountKey)
        d.set(mealsFed, forKey: Self.mealsFedKey)
        d.set(toysPlayed, forKey: Self.toysPlayedKey)
        d.set(firstMetTimestamp, forKey: Self.firstMetKey)
        d.set(Date().timeIntervalSince1970, forKey: Self.lastSeenKey)
    }

    mutating func applyOfflineTime(elapsedSeconds: Double) {
        guard elapsedSeconds > 10.0 else { return }
        let cfg = PetBalanceConfig.current
        let hours = min(cfg.offlineMaxHours, elapsedSeconds / 3600.0)
        energy = min(94.0, clamp(energy + cfg.offlineEnergyPerHour * hours))
        hunger = max(12.0, clamp(hunger - cfg.offlineHungerPerHour * hours))
        social = max(5.0, clamp(social - cfg.offlineLonelinessPerHour * hours))
    }

    mutating func tick(dt: Double, state: PetState, hotDayMode: Bool) {
        let cfg = PetBalanceConfig.current
        switch state {
        case .sleep, .sleepFloor:
            energy = clamp(energy + cfg.sleepEnergyPerSec * dt)
            hunger = clamp(hunger - cfg.sleepHungerPerSec * dt)
        case .run, .zoomies, .fetching, .laserChase, .butterflyHunt, .jump:
            let zoomMult = (state == .zoomies) ? cfg.zoomiesDrainMultiplier : 1.0
            let drain = (hotDayMode ? cfg.activeHotDayDrainPerSec : cfg.activeEnergyDrainPerSec) * zoomMult
            energy = clamp(energy - drain * dt)
            hunger = clamp(hunger - cfg.activeHungerPerSec * dt)
        case .walk, .play, .goingToBed, .cleaningCrumbs, .curiousCursor, .greeting, .carryingTreasure, .digging:
            let baseDrain = (state == .play) ? cfg.playEnergyDrainPerSec : cfg.walkEnergyDrainPerSec
            let drain = baseDrain * (hotDayMode ? cfg.hotDayWalkMultiplier : 1.0)
            energy = clamp(energy - drain * dt)
            hunger = clamp(hunger - cfg.walkHungerPerSec * dt)
        case .tugOfWar:
            hunger = clamp(hunger - cfg.walkHungerPerSec * dt)
        default:
            energy = clamp(energy + cfg.idleEnergyRegenPerSec * dt)
            hunger = clamp(hunger - cfg.idleHungerPerSec * dt)
        }

        switch state {
        case .play, .fetching, .laserChase, .curiousCursor, .greeting, .butterflyHunt, .zoomies:
            social = clamp(social + cfg.lonelinessDecaySocialPerSec * dt)
        case .sleep, .sleepFloor:
            break
        default:
            social = clamp(social - cfg.lonelinessRisePerSec * dt)
        }
    }

    mutating func onPetted() {
        petsCount += 1
        social = clamp(social + 14.0)
        recomputeBond()
        save()
    }

    mutating func onFed() {
        let cfg = PetBalanceConfig.current
        mealsFed += 1
        hunger = clamp(hunger + cfg.feedBiteHungerDelta * 4.0 + cfg.mealFinishedHungerDelta)
        energy = clamp(energy + cfg.feedBiteEnergyDelta)
        social = clamp(social + 6.0)
        recomputeBond()
        save()
    }

    mutating func onCrumbEaten() {
        let cfg = PetBalanceConfig.current
        hunger = clamp(hunger + cfg.crumbHungerDelta)
    }

    mutating func onDrank() {
        let cfg = PetBalanceConfig.current
        energy = clamp(energy + cfg.drinkEnergyDelta)
        save()
    }

    mutating func onPlayed() {
        social = clamp(social + 10.0)
        recomputeBond()
        save()
    }

    mutating func onFetchComplete() {
        toysPlayed += 1
        social = clamp(social + 18.0)
        recomputeBond()
        save()
    }

    mutating func recomputeBond() {
        let cfg = PetBalanceConfig.current
        let days = max(1, Int(floor((Date().timeIntervalSince1970 - firstMetTimestamp) / 86400.0)) + 1)
        let dayScore = min(1.0, Double(days - 1) / max(1.0, cfg.bondDaysDivisor))
        let interactionScore = min(1.0, Double(petsCount + mealsFed * 2 + toysPlayed * 2) / max(1.0, cfg.bondInteractionsDivisor))
        bond = clamp((dayScore * cfg.bondDaysWeight + interactionScore * cfg.bondInteractionsWeight) * 100.0)
    }

    var hungerTag: String {
        if hunger < 32 { return Strings.tagHungry }
        if hunger < 62 { return Strings.tagPeckish }
        return Strings.tagFull
    }

    var energyTag: String {
        if energy < 28 { return Strings.tagSleepy }
        if energy < 65 { return Strings.tagCalm }
        return Strings.tagEnergetic
    }

    var socialTag: String {
        if social < 35 { return Strings.tagLonely }
        return Strings.tagContent
    }

    var bondLabel: String {
        if bond >= 70 { return Strings.bondBest }
        if bond >= 30 { return Strings.bondFriend }
        return Strings.bondNew
    }

    private func clamp(_ v: Double) -> Double {
        max(0.0, min(100.0, v))
    }
}

// MARK: - Pet Settings

struct PetSettings {
    var scale: CGFloat = 1.0
    var chaseCursor: Bool = false
    var autonomousLife: Bool = true
    var hotDayMode: Bool = false
    var autoWeather: Bool = true
    var thoughtBubbles: Bool = true
    var showBed: Bool = true
    var showFoodBowl: Bool = true
    var showWaterBowl: Bool = true
    var pauseInCalls: Bool = true
    var pomodoroAutoRepeat: Bool = false

    private static let scaleKey = "MiniFilip.Scale"
    private static let chaseKey = "MiniFilip.ChaseCursor"
    private static let autoKey = "MiniFilip.AutonomousLife"
    private static let hotKey = "MiniFilip.HotDay"
    private static let weatherKey = "MiniFilip.AutoWeather"
    private static let thoughtKey = "MiniFilip.ThoughtBubbles"
    private static let bedKey = "MiniFilip.ShowBed"
    private static let foodKey = "MiniFilip.ShowFoodBowl"
    private static let waterKey = "MiniFilip.ShowWaterBowl"
    private static let pauseCallsKey = "MiniFilip.PauseInCalls"
    private static let pomodoroRepeatKey = "MiniFilip.PomodoroAutoRepeat"

    mutating func load() {
        let d = UserDefaults.standard
        if d.object(forKey: Self.scaleKey) != nil {
            let s = d.double(forKey: Self.scaleKey)
            if s >= 0.5 && s <= 2.0 { scale = CGFloat(s) }
        }
        if d.object(forKey: Self.chaseKey) != nil { chaseCursor = d.bool(forKey: Self.chaseKey) }
        if d.object(forKey: Self.autoKey) != nil { autonomousLife = d.bool(forKey: Self.autoKey) }
        if d.object(forKey: Self.hotKey) != nil { hotDayMode = d.bool(forKey: Self.hotKey) }
        if d.object(forKey: Self.weatherKey) != nil { autoWeather = d.bool(forKey: Self.weatherKey) }
        if d.object(forKey: Self.thoughtKey) != nil { thoughtBubbles = d.bool(forKey: Self.thoughtKey) }
        if d.object(forKey: Self.bedKey) != nil { showBed = d.bool(forKey: Self.bedKey) }
        if d.object(forKey: Self.foodKey) != nil { showFoodBowl = d.bool(forKey: Self.foodKey) }
        if d.object(forKey: Self.waterKey) != nil { showWaterBowl = d.bool(forKey: Self.waterKey) }
        if d.object(forKey: Self.pauseCallsKey) != nil { pauseInCalls = d.bool(forKey: Self.pauseCallsKey) }
        if d.object(forKey: Self.pomodoroRepeatKey) != nil { pomodoroAutoRepeat = d.bool(forKey: Self.pomodoroRepeatKey) }
    }

    func save() {
        let d = UserDefaults.standard
        d.set(Double(scale), forKey: Self.scaleKey)
        d.set(chaseCursor, forKey: Self.chaseKey)
        d.set(autonomousLife, forKey: Self.autoKey)
        d.set(hotDayMode, forKey: Self.hotKey)
        d.set(autoWeather, forKey: Self.weatherKey)
        d.set(thoughtBubbles, forKey: Self.thoughtKey)
        d.set(showBed, forKey: Self.bedKey)
        d.set(showFoodBowl, forKey: Self.foodKey)
        d.set(showWaterBowl, forKey: Self.waterKey)
        d.set(pauseInCalls, forKey: Self.pauseCallsKey)
        d.set(pomodoroAutoRepeat, forKey: Self.pomodoroRepeatKey)
    }
}

// MARK: - Pomodoro Timer

enum PomodoroPhase {
    case inactive
    case working
    case onBreak
}

enum PomodoroEvent {
    case none
    case workFinished
    case breakFinished
    case breakFinishedRestarting
}

struct PomodoroTimer {
    private(set) var phase: PomodoroPhase = .inactive
    private(set) var remainingSeconds: Double = 0
    private(set) var workMinutes: Int = 25
    private(set) var breakMinutes: Int = 5
    private(set) var completedSessions: Int = 0
    var autoRepeat: Bool = false

    var isActive: Bool { phase != .inactive }

    mutating func start(workMinutes: Int, breakMinutes: Int, autoRepeat: Bool) {
        self.workMinutes = max(1, workMinutes)
        self.breakMinutes = max(1, breakMinutes)
        self.autoRepeat = autoRepeat
        self.phase = .working
        self.remainingSeconds = Double(self.workMinutes) * 60.0
    }

    mutating func stop() {
        phase = .inactive
        remainingSeconds = 0
    }

    mutating func update(dt: Double) -> PomodoroEvent {
        guard phase != .inactive, dt > 0 else { return .none }
        remainingSeconds -= dt
        guard remainingSeconds <= 0 else { return .none }

        if phase == .working {
            phase = .onBreak
            remainingSeconds = Double(breakMinutes) * 60.0
            return .workFinished
        }

        completedSessions += 1
        if autoRepeat {
            phase = .working
            remainingSeconds = Double(workMinutes) * 60.0
            return .breakFinishedRestarting
        }

        phase = .inactive
        remainingSeconds = 0
        return .breakFinished
    }

    func formatRemaining() -> String {
        guard phase != .inactive, remainingSeconds > 0 else { return "00:00" }
        let total = max(0, Int(ceil(remainingSeconds)))
        return String(format: "%02d:%02d", total / 60, total % 60)
    }
}

// MARK: - World Props & Particles

enum ToyKind {
    case ball
    case bone
}

struct ThrowableToy {
    var kind: ToyKind
    var position: CGPoint
    var velocity: CGVector
    var onGround: Bool = false
    var carriedByPet: Bool = false
    var returningToCenter: Bool = false
}

enum BugKind {
    case butterfly
    case firefly
}

struct FlyingBug {
    var kind: BugKind
    var position: CGPoint
    var velocity: CGVector
    var phase: Double = 0
    var lifeRemaining: Double = 18.0
}

enum ParticleKind {
    case heart
    case zzz
    case star
    case sweat
    case dust
    case rainDrop
    case snowflake
}

struct FloatingParticle {
    var kind: ParticleKind
    var position: CGPoint
    var velocity: CGVector
    var age: Double = 0
    var lifetime: Double = 1.4
    var scale: CGFloat = 1.0
}

struct BalloonProp {
    var position: CGPoint
    var velocity: CGVector
    var colorIndex: Int
    var phase: Double = 0
    var lifeRemaining: Double = 35.0
}

struct CrumbProp {
    var position: CGPoint
}

enum TreasureKind: CaseIterable {
    case coin
    case gem
    case clover
}

struct TreasureProp {
    var kind: TreasureKind
    var position: CGPoint
    var carriedByPet: Bool = false
    var lifeRemaining: Double = 25.0
}

struct TugRopeProp {
    var timer: Double = 7.0
    var tensionPhase: Double = 0
    var userEnd: CGPoint
}
