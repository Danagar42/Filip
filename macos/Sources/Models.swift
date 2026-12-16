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
}

// MARK: - Pet Needs & Bond

struct PetNeeds {
    var hunger: Double = 85.0   // 0 (starving) ... 100 (full)
    var energy: Double = 90.0   // 0 (exhausted) ... 100 (energetic)
    var social: Double = 80.0   // 0 (lonely) ... 100 (content)
    var bond: Double = 15.0     // 0 ... 100

    private static let hungerKey = "MiniFilip.Needs.Hunger"
    private static let energyKey = "MiniFilip.Needs.Energy"
    private static let socialKey = "MiniFilip.Needs.Social"
    private static let bondKey = "MiniFilip.Needs.Bond"

    mutating func load() {
        let d = UserDefaults.standard
        if d.object(forKey: Self.hungerKey) != nil {
            hunger = clamp(d.double(forKey: Self.hungerKey))
            energy = clamp(d.double(forKey: Self.energyKey))
            social = clamp(d.double(forKey: Self.socialKey))
            bond = clamp(d.double(forKey: Self.bondKey))
        }
    }

    func save() {
        let d = UserDefaults.standard
        d.set(hunger, forKey: Self.hungerKey)
        d.set(energy, forKey: Self.energyKey)
        d.set(social, forKey: Self.socialKey)
        d.set(bond, forKey: Self.bondKey)
    }

    mutating func tick(dt: Double, state: PetState, hotDayMode: Bool) {
        let hungerRate = (state == .run || state == .zoomies || state == .fetching || state == .laserChase) ? 0.35 : 0.14
        hunger = clamp(hunger - hungerRate * dt)

        let heatMult = hotDayMode ? 1.55 : 1.0
        switch state {
        case .sleep, .sleepFloor:
            energy = clamp(energy + 1.8 * dt)
        case .sit, .idle:
            energy = clamp(energy + 0.12 * dt)
        case .run, .zoomies, .fetching, .laserChase, .butterflyHunt:
            energy = clamp(energy - 0.55 * heatMult * dt)
        default:
            energy = clamp(energy - 0.12 * heatMult * dt)
        }

        switch state {
        case .play, .fetching, .laserChase, .curiousCursor:
            social = clamp(social + 0.5 * dt)
        case .sleep, .sleepFloor:
            social = clamp(social - 0.03 * dt)
        default:
            social = clamp(social - 0.10 * dt)
        }
    }

    mutating func onPetted() {
        social = clamp(social + 14.0)
        bond = clamp(bond + 1.5)
        save()
    }

    mutating func onFed() {
        hunger = clamp(hunger + 38.0)
        social = clamp(social + 6.0)
        bond = clamp(bond + 1.0)
        save()
    }

    mutating func onDrank() {
        energy = clamp(energy + 12.0)
        hunger = clamp(hunger + 5.0)
        save()
    }

    mutating func onFetchComplete() {
        social = clamp(social + 18.0)
        bond = clamp(bond + 2.0)
        save()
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

    private static let scaleKey = "MiniFilip.Scale"
    private static let chaseKey = "MiniFilip.ChaseCursor"
    private static let autoKey = "MiniFilip.AutonomousLife"
    private static let hotKey = "MiniFilip.HotDay"
    private static let weatherKey = "MiniFilip.AutoWeather"
    private static let thoughtKey = "MiniFilip.ThoughtBubbles"
    private static let bedKey = "MiniFilip.ShowBed"
    private static let foodKey = "MiniFilip.ShowFoodBowl"
    private static let waterKey = "MiniFilip.ShowWaterBowl"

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
