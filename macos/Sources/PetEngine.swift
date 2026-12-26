import Foundation
import CoreGraphics

final class PetEngine {
    let atlas: SpriteAtlas

    var settings = PetSettings()
    var needs = PetNeeds()

    // Position is bottom-center of the pet sprite in global screen coordinates (y=0 is bottom)
    var position: CGPoint = CGPoint(x: 400, y: 100)
    var velocity: CGVector = .zero
    var facingRight: Bool = true

    private(set) var state: PetState = .idle
    private(set) var currentClipKey: String = "Idle"
    private(set) var frameIndex: Int = 0
    private var frameTimerMs: Double = 0
    private var stateTimer: Double = 2.5
    private var walkTargetX: CGFloat? = nil

    var quietMode: Bool = false
    var sleepingFromCall: Bool = false
    var pomodoro = PomodoroTimer()
    var laserActive: Bool = false
    var laserPoint: CGPoint = .zero

    var bedOffsetFromRight: CGFloat = 110
    var foodBowlOffsetFromRight: CGFloat = 215
    var waterBowlOffsetFromRight: CGFloat = 275
    var umbrellaOffsetFromRight: CGFloat = 365

    var showUmbrella: Bool = false
    private var autoUmbrellaActive: Bool = false
    var isDarkAppearance: Bool = false
    var weather: WeatherSnapshot? = nil

    var isRaining: Bool { settings.autoWeather && (weather?.isRaining ?? false) }
    var isSnowing: Bool { settings.autoWeather && (weather?.isSnowing ?? false) }
    var effectiveHotDay: Bool { settings.hotDayMode || (settings.autoWeather && (weather?.isHot ?? false)) }

    var activeToy: ThrowableToy? = nil
    var activeBug: FlyingBug? = nil
    var balloon: BalloonProp? = nil
    var crumbs: [CrumbProp] = []
    var treasure: TreasureProp? = nil
    var tugRope: TugRopeProp? = nil
    var particles: [FloatingParticle] = []

    // Drag & shake tracking
    private var dragShakeReversals: Int = 0
    private var lastPetRubX: CGFloat = 0
    private var lastPetRubDir: Int = 0
    private var petRubCount: Int = 0
    private var petRubTravel: CGFloat = 0
    private var lastPetRewardTime: TimeInterval = 0
    private var hoverOutsideAccum: Double = 0
    private var lastDragDeltaSign: Int = 0
    private var dragShakeTimer: Double = 0
    private var needsSaveAccum: Double = 0
    private var zzzAccum: Double = 0
    private var sweatAccum: Double = 0
    private var weatherParticleAccum: Double = 0
    private var crumbBiteTimer: Double = 0
    private var eatingArrived: Bool = false
    private var drinkingArrived: Bool = false
    private var greetingArrived: Bool = false
    private var greetingTargetX: CGFloat = 400

    enum DigThroughPhase { case none, preDig, sinking, underground }
    private(set) var digThroughScreen: Bool = false
    private(set) var digThroughPhase: DigThroughPhase = .none
    private(set) var digBurrowProgress: CGFloat = 0
    private var digThroughPhaseTotal: Double = 1.0
    private var digThroughPendingManual: Bool = false

    var digThroughHoleAlpha: CGFloat {
        guard state == .digging && digThroughScreen else { return 0 }
        switch digThroughPhase {
        case .sinking: return 1.0
        case .underground: return max(0, min(1, CGFloat(stateTimer / max(0.01, digThroughPhaseTotal))))
        default: return 0
        }
    }

    var displaySize: CGSize {
        CGSize(
            width: round(atlas.frameSize.width * settings.scale),
            height: round(atlas.frameSize.height * settings.scale)
        )
    }

    init(atlas: SpriteAtlas, initialScreen: CGRect) {
        self.atlas = atlas
        self.settings.load()
        self.needs.load()
        let hour = Calendar.current.component(.hour, from: Date())
        if hour >= 6 && hour < 23 {
            self.position = CGPoint(x: initialScreen.minX + 40, y: initialScreen.minY)
            self.greetingTargetX = initialScreen.midX
            self.greetingArrived = false
            enterState(.greeting, duration: 8.0)
        } else {
            self.position = CGPoint(x: initialScreen.midX, y: initialScreen.minY)
            enterState(.idle, duration: 2.2)
        }
    }

    func bedPosition(in screen: CGRect) -> CGPoint {
        CGPoint(x: screen.maxX - bedOffsetFromRight, y: screen.minY)
    }

    func foodBowlPosition(in screen: CGRect) -> CGPoint {
        CGPoint(x: screen.maxX - foodBowlOffsetFromRight, y: screen.minY)
    }

    func waterBowlPosition(in screen: CGRect) -> CGPoint {
        CGPoint(x: screen.maxX - waterBowlOffsetFromRight, y: screen.minY)
    }

    func umbrellaPosition(in screen: CGRect) -> CGPoint {
        CGPoint(x: screen.maxX - umbrellaOffsetFromRight, y: screen.minY)
    }

    // MARK: - Main Update Loop

    func update(dt: Double, screen: CGRect, mouse: CGPoint) {
        let clampedDt = min(max(dt, 0.0), 0.25)
        let pomoDt = min(max(dt, 0.0), 5.0)
        let floorY = screen.minY
        let halfW = displaySize.width * 0.42
        let minX = screen.minX + halfW
        let maxX = max(minX, screen.maxX - halfW)

        // Needs & persistence
        needs.tick(dt: clampedDt, state: state, hotDayMode: effectiveHotDay)
        needsSaveAccum += clampedDt
        if needsSaveAccum >= 10.0 {
            needsSaveAccum = 0
            needs.save()
        }

        // Pomodoro timer uses real elapsed time (not capped at 50ms) so 10Hz idle mode stays accurate.
        let pomoEvent = pomodoro.update(dt: pomoDt)
        if pomoEvent == .workFinished {
            if quietMode {
                toggleQuietMode(screen: screen)
            }
            velocity.dy = 260
            enterState(.jump, duration: 0.7)
            spawnBurst(kind: .heart, count: 4, at: CGPoint(x: position.x, y: position.y + 40))
        } else if pomoEvent == .breakFinishedRestarting {
            if !quietMode {
                toggleQuietMode(screen: screen)
            }
        }

        // Laser point tracks cursor
        if laserActive {
            laserPoint = mouse
            if state != .laserChase && state != .dragging && state != .falling {
                enterState(.laserChase, duration: 999)
            }
        }

        // Hover petting (without clicking)
        handleHover(at: mouse, dt: clampedDt)

        // Update world props & weather
        updateWeatherParticles(dt: clampedDt, screen: screen, floorY: floorY)
        updateToy(dt: clampedDt, screen: screen, floorY: floorY)
        updateBug(dt: clampedDt, screen: screen, floorY: floorY)
        updateBalloon(dt: clampedDt, screen: screen, floorY: floorY, mouse: mouse)
        updateTreasure(dt: clampedDt, floorY: floorY)
        updateParticles(dt: clampedDt)

        // Advance sprite animation
        advanceAnimation(dtMs: clampedDt * 1000.0)

        // Dragging state is driven by mouse events
        if state == .dragging {
            dragShakeTimer += clampedDt
            if dragShakeTimer > 0.7 {
                dragShakeReversals = 0
                dragShakeTimer = 0
            }
            return
        }

        // Clamp X inside visible screen
        position.x = max(minX, min(maxX, position.x))

        // State machine
        stateTimer -= clampedDt

        switch state {
        case .falling:
            velocity.dy -= 1650.0 * CGFloat(clampedDt)
            position.x += velocity.dx * CGFloat(clampedDt)
            position.y += velocity.dy * CGFloat(clampedDt)
            velocity.dx *= 0.98
            if position.y <= floorY {
                let impact = abs(velocity.dy)
                position.y = floorY
                velocity = .zero
                spawnBurst(kind: .dust, count: impact > 700 ? 6 : 4, at: CGPoint(x: position.x, y: floorY + 8))
                if impact > 700 {
                    enterState(.dizzy, duration: 2.2)
                } else {
                    enterState(.sit, duration: 1.0)
                }
            }

        case .jump:
            velocity.dy -= 1400.0 * CGFloat(clampedDt)
            position.x += velocity.dx * CGFloat(clampedDt)
            position.y += velocity.dy * CGFloat(clampedDt)
            if position.y <= floorY {
                position.y = floorY
                velocity = .zero
                enterState(.idle, duration: 1.5)
            }

        case .walk, .zoomies:
            let speed: CGFloat = (state == .zoomies) ? 360.0 : 105.0
            let target = walkTargetX ?? position.x
            let dx = target - position.x
            if abs(dx) < 8 || stateTimer <= 0 {
                if state == .zoomies && stateTimer > 0.3 {
                    walkTargetX = CGFloat.random(in: minX...maxX)
                } else {
                    enterState(.idle, duration: Double.random(in: 1.8...3.8))
                }
            } else {
                facingRight = dx > 0
                position.x += (dx > 0 ? 1 : -1) * speed * CGFloat(clampedDt)
                if state == .zoomies && Double.random(in: 0...1) < 0.2 {
                    spawnParticle(kind: .dust, at: CGPoint(x: position.x, y: floorY + 6), vx: (facingRight ? -30 : 30), vy: 20)
                }
            }

        case .goingToBed:
            let targetX = settings.showBed ? bedPosition(in: screen).x : position.x
            let dx = targetX - position.x
            if abs(dx) < 10 {
                position.x = targetX
                enterState(settings.showBed ? .sleep : .sleepFloor, duration: quietMode ? 9999 : Double.random(in: 10...18))
            } else {
                facingRight = dx > 0
                position.x += (dx > 0 ? 1 : -1) * 125.0 * CGFloat(clampedDt)
            }

        case .sleep, .sleepFloor:
            position.y = floorY
            zzzAccum += clampedDt
            if zzzAccum >= 1.4 {
                zzzAccum = 0
                spawnParticle(kind: .zzz, at: CGPoint(x: position.x + (facingRight ? 18 : -18), y: position.y + displaySize.height * 0.65), vx: 8, vy: 28, lifetime: 1.65)
            }
            if !quietMode && (stateTimer <= 0 || needs.energy > 95) {
                enterState(.stretch, duration: 1.6)
            }

        case .eating:
            let targetX = foodBowlPosition(in: screen).x
            let dx = targetX - position.x
            if !eatingArrived && abs(dx) > 18 {
                currentClipKey = "EatingApproach"
                facingRight = dx > 0
                position.x += (dx > 0 ? 1 : -1) * 165.0 * CGFloat(clampedDt)
                // Do not let the eating animation timer expire while still walking across a wide screen.
                stateTimer += clampedDt
            } else {
                if !eatingArrived {
                    eatingArrived = true
                    stateTimer = 4.5
                }
                currentClipKey = "EatingBite"
                facingRight = targetX >= position.x
                if stateTimer <= 0 {
                    let hungerBefore = needs.hunger
                    needs.onFed()
                    spawnBurst(kind: .heart, count: 3, at: CGPoint(x: position.x, y: position.y + displaySize.height * 0.7))
                    let bowlX = foodBowlPosition(in: screen).x
                    if hungerBefore < 25 {
                        crumbs = [
                            CrumbProp(position: CGPoint(x: bowlX - 52, y: floorY + 3)),
                            CrumbProp(position: CGPoint(x: bowlX - 34, y: floorY + 2)),
                            CrumbProp(position: CGPoint(x: bowlX - 16, y: floorY + 4)),
                            CrumbProp(position: CGPoint(x: bowlX + 4, y: floorY + 2)),
                            CrumbProp(position: CGPoint(x: bowlX + 24, y: floorY + 3)),
                            CrumbProp(position: CGPoint(x: bowlX + 42, y: floorY + 2)),
                            CrumbProp(position: CGPoint(x: bowlX + 56, y: floorY + 4))
                        ]
                    } else if hungerBefore < 50 {
                        crumbs = [
                            CrumbProp(position: CGPoint(x: bowlX - 38, y: floorY + 3)),
                            CrumbProp(position: CGPoint(x: bowlX - 18, y: floorY + 2)),
                            CrumbProp(position: CGPoint(x: bowlX + 2, y: floorY + 3)),
                            CrumbProp(position: CGPoint(x: bowlX + 22, y: floorY + 2)),
                            CrumbProp(position: CGPoint(x: bowlX + 40, y: floorY + 3))
                        ]
                    } else {
                        crumbs = [
                            CrumbProp(position: CGPoint(x: bowlX - 28, y: floorY + 3)),
                            CrumbProp(position: CGPoint(x: bowlX + 26, y: floorY + 3)),
                            CrumbProp(position: CGPoint(x: bowlX - 10, y: floorY + 2))
                        ]
                    }
                    crumbBiteTimer = 0
                    enterState(.cleaningCrumbs, duration: 8.0)
                }
            }

        case .drinking:
            let targetX = waterBowlPosition(in: screen).x
            let dx = targetX - position.x
            if !drinkingArrived && abs(dx) > 18 {
                currentClipKey = "Walk"
                facingRight = dx > 0
                position.x += (dx > 0 ? 1 : -1) * 130.0 * CGFloat(clampedDt)
                stateTimer += clampedDt
            } else {
                if !drinkingArrived {
                    drinkingArrived = true
                    stateTimer = 3.2
                }
                currentClipKey = "LickGround"
                if stateTimer <= 0 {
                    needs.onDrank()
                    enterState(.idle, duration: 1.8)
                }
            }

        case .fetching:
            guard var toy = activeToy else {
                enterState(.idle, duration: 1.5)
                break
            }
            if !toy.carriedByPet {
                currentClipKey = "FetchingChase"
                let dx = toy.position.x - position.x
                facingRight = dx >= 0
                if abs(dx) < 22 && toy.position.y <= floorY + 38 {
                    toy.carriedByPet = true
                    toy.returningToCenter = true
                    activeToy = toy
                } else {
                    position.x += (dx >= 0 ? 1 : -1) * 280.0 * CGFloat(clampedDt)
                }
            } else {
                currentClipKey = "FetchingReturn"
                let returnX = screen.midX
                let dx = returnX - position.x
                facingRight = dx >= 0
                if abs(dx) < 20 {
                    toy.carriedByPet = false
                    toy.returningToCenter = false
                    toy.position = CGPoint(x: position.x + (facingRight ? 26 : -26), y: floorY + 10)
                    toy.velocity = .zero
                    activeToy = nil // Delivered!
                    needs.onFetchComplete()
                    spawnBurst(kind: .star, count: 4, at: CGPoint(x: position.x, y: position.y + displaySize.height * 0.75))
                    enterState(.play, duration: 2.0)
                } else {
                    position.x += (dx >= 0 ? 1 : -1) * 240.0 * CGFloat(clampedDt)
                    toy.position = CGPoint(x: position.x + (facingRight ? 24 : -24), y: position.y + 28)
                    activeToy = toy
                }
            }

        case .laserChase:
            if !laserActive {
                enterState(.idle, duration: 1.5)
                break
            }
            let dx = laserPoint.x - position.x
            if abs(dx) > 16 {
                currentClipKey = "LaserChase"
                facingRight = dx > 0
                position.x += (dx > 0 ? 1 : -1) * 310.0 * CGFloat(clampedDt)
            } else {
                currentClipKey = "Play"
            }

        case .butterflyHunt:
            guard let bug = activeBug else {
                enterState(.idle, duration: 1.5)
                break
            }
            let dx = bug.position.x - position.x
            facingRight = dx >= 0
            if abs(dx) > 18 {
                position.x += (dx > 0 ? 1 : -1) * 230.0 * CGFloat(clampedDt)
            }
            if abs(dx) < 35 && bug.position.y < floorY + 150 && Double.random(in: 0...1) < 0.04 {
                jumpUp(vx: dx * 1.2)
            }

        case .curiousCursor:
            let dx = mouse.x - position.x
            if abs(dx) > 55 {
                currentClipKey = "CuriousApproach"
                facingRight = dx > 0
                position.x += (dx > 0 ? 1 : -1) * 135.0 * CGFloat(clampedDt)
            } else {
                currentClipKey = "CuriousArrived"
                facingRight = dx >= 0
            }
            if !settings.chaseCursor && stateTimer <= 0 {
                enterState(.idle, duration: 2.0)
            } else if settings.chaseCursor {
                stateTimer = 2.0
            }

        case .panting:
            sweatAccum += clampedDt
            if sweatAccum >= 1.1 {
                sweatAccum = 0
                spawnParticle(kind: .sweat, at: CGPoint(x: position.x + (facingRight ? 16 : -16), y: position.y + displaySize.height * 0.72), vx: 12, vy: 20)
            }
            if stateTimer <= 0 {
                enterState(.idle, duration: 2.0)
            }

        case .digging:
            position.y = floorY
            if digThroughScreen {
                if digThroughPhase == .preDig {
                    if Double.random(in: 0...1) < 0.22 {
                        spawnParticle(kind: .dust, at: CGPoint(x: position.x + (facingRight ? 16 : -16), y: floorY + 6), vx: facingRight ? -28 : 28, vy: 28)
                    }
                    if stateTimer <= 0 {
                        digThroughPhase = .sinking
                        digThroughPhaseTotal = 1.45
                        stateTimer = 1.45
                        digBurrowProgress = 0
                        spawnBurst(kind: .star, count: 3, at: CGPoint(x: position.x, y: floorY + 26))
                        spawnBurst(kind: .dust, count: 4, at: CGPoint(x: position.x, y: floorY + 8))
                    }
                } else if digThroughPhase == .sinking {
                    let linearT = max(0, min(1, CGFloat(1.0 - stateTimer / max(0.01, digThroughPhaseTotal))))
                    digBurrowProgress = linearT * linearT * (3 - 2 * linearT)
                    if Double.random(in: 0...1) < 0.24 {
                        spawnParticle(kind: .dust, at: CGPoint(x: position.x + CGFloat.random(in: -14...14), y: floorY + 6), vx: CGFloat.random(in: -26...26), vy: 34)
                    }
                    if stateTimer <= 0 {
                        digThroughPhase = .underground
                        digThroughPhaseTotal = 0.34
                        stateTimer = 0.34
                        digBurrowProgress = 1.0
                        spawnBurst(kind: .dust, count: 3, at: CGPoint(x: position.x, y: floorY + 6))
                    }
                } else if digThroughPhase == .underground {
                    if stateTimer <= 0 {
                        let jitter = CGFloat.random(in: -22...22)
                        position.x = max(minX, min(maxX, position.x + jitter))
                        position.y = screen.maxY - displaySize.height * 0.48
                        velocity = CGVector(dx: facingRight ? 34 : -34, dy: -110)
                        enterState(.falling, duration: 10.0)
                        spawnBurst(kind: .star, count: 4, at: CGPoint(x: position.x, y: position.y + displaySize.height * 0.4))
                    }
                }
                break
            }
            if Double.random(in: 0...1) < 0.14 {
                spawnParticle(kind: .dust, at: CGPoint(x: position.x + (facingRight ? 16 : -16), y: floorY + 6), vx: facingRight ? -24 : 24, vy: 22)
            }
            if stateTimer <= 0 {
                if Double.random(in: 0...1) < 0.65, let kind = TreasureKind.allCases.randomElement() {
                    treasure = TreasureProp(kind: kind, position: CGPoint(x: position.x, y: position.y + 24), carriedByPet: true, lifeRemaining: 25.0)
                    spawnBurst(kind: .star, count: 3, at: CGPoint(x: position.x, y: position.y + displaySize.height * 0.7))
                    enterState(.carryingTreasure, duration: 10.0)
                } else {
                    chooseNextAutonomousState(screen: screen)
                }
            }

        case .rainShelter:
            position.y = floorY
            if !showUmbrella || (!isRaining && stateTimer <= 0) {
                enterState(.idle, duration: 1.8)
                break
            }
            let targetX = umbrellaPosition(in: screen).x
            let dx = targetX - position.x
            if abs(dx) > 12 {
                currentClipKey = "Walk"
                facingRight = dx > 0
                position.x += (dx > 0 ? 1 : -1) * 125.0 * CGFloat(clampedDt)
            } else {
                currentClipKey = "Sit"
            }

        case .cleaningCrumbs:
            position.y = floorY
            guard let crumb = crumbs.first else {
                enterState(.sit, duration: 1.6)
                break
            }
            let dx = crumb.position.x - position.x
            if abs(dx) > 14 {
                currentClipKey = "CleaningCrumbsWalk"
                facingRight = dx > 0
                position.x += (dx > 0 ? 1 : -1) * 125.0 * CGFloat(clampedDt)
                crumbBiteTimer = 0
            } else {
                currentClipKey = "CleaningCrumbsBite"
                crumbBiteTimer += clampedDt
                if crumbBiteTimer >= 0.65 {
                    crumbBiteTimer = 0
                    crumbs.removeFirst()
                    needs.onCrumbEaten()
                }
            }

        case .tugOfWar:
            position.y = floorY
            guard var rope = tugRope else {
                enterState(.idle, duration: 1.5)
                break
            }
            rope.timer -= clampedDt
            rope.tensionPhase += clampedDt * 8.0
            let anchor = CGPoint(x: position.x + (facingRight ? 26 : -26), y: position.y + 34)
            let dx = mouse.x - anchor.x
            let dy = mouse.y - anchor.y
            let dist = max(1.0, hypot(dx, dy))
            let maxLen: CGFloat = 155.0
            let clampedLen = min(dist, maxLen)
            rope.userEnd = CGPoint(x: anchor.x + (dx / dist) * clampedLen, y: max(floorY + 12, anchor.y + (dy / dist) * clampedLen))
            tugRope = rope

            facingRight = mouse.x >= position.x
            currentClipKey = "Play"
            if abs(dx) > 45 {
                position.x += (dx > 0 ? 1 : -1) * 26.0 * CGFloat(clampedDt)
            }
            if Double.random(in: 0...1) < 0.12 {
                spawnParticle(kind: .dust, at: CGPoint(x: position.x, y: floorY + 5), vx: facingRight ? -20 : 20, vy: 18)
            }
            if rope.timer <= 0 {
                tugRope = nil
                needs.onFetchComplete()
                spawnBurst(kind: .heart, count: 4, at: CGPoint(x: position.x, y: position.y + displaySize.height * 0.75))
                jumpUp(vx: 0)
            }

        case .carryingTreasure:
            position.y = floorY
            guard var tr = treasure else {
                enterState(.idle, duration: 1.5)
                break
            }
            currentClipKey = "Walk"
            let targetX = settings.showBed ? bedPosition(in: screen).x : screen.midX
            let dx = targetX - position.x
            if abs(dx) > 16 && stateTimer > 0 {
                facingRight = dx > 0
                position.x += (dx > 0 ? 1 : -1) * 115.0 * CGFloat(clampedDt)
                tr.position = CGPoint(x: position.x + (facingRight ? 22 : -22), y: position.y + 28)
                treasure = tr
            } else {
                tr.carriedByPet = false
                tr.position = CGPoint(x: position.x + (facingRight ? 26 : -26), y: floorY + 10)
                treasure = tr
                needs.onPlayed()
                spawnBurst(kind: .star, count: 4, at: CGPoint(x: position.x, y: position.y + displaySize.height * 0.75))
                enterState(.play, duration: 2.2)
            }

        case .greeting:
            position.y = floorY
            if !greetingArrived {
                currentClipKey = "Walk"
                let dx = greetingTargetX - position.x
                if abs(dx) > 12 && stateTimer > 2.5 {
                    facingRight = dx > 0
                    position.x += (dx > 0 ? 1 : -1) * 110.0 * CGFloat(clampedDt)
                } else {
                    greetingArrived = true
                    currentClipKey = "Play"
                    stateTimer = 2.2
                    spawnBurst(kind: .heart, count: 3, at: CGPoint(x: position.x, y: position.y + displaySize.height * 0.78))
                }
            } else {
                currentClipKey = "Play"
                if stateTimer <= 0 {
                    enterState(.idle, duration: 2.2)
                }
            }

        case .waitingForFood:
            position.y = floorY
            let bowlX = foodBowlPosition(in: screen).x
            let dx = bowlX - position.x
            if abs(dx) > 36 {
                currentClipKey = "Walk"
                facingRight = dx > 0
                position.x += (dx > 0 ? 1 : -1) * 85.0 * CGFloat(clampedDt)
            } else {
                currentClipKey = "Sit"
                facingRight = true
                if stateTimer <= 0 {
                    enterState(.eating, duration: 4.5)
                }
            }

        case .idle, .sit, .play, .stretch, .dizzy, .sniffing, .peeking, .run, .yawn, .earScratch, .bellyRoll:
            position.y = floorY
            if stateTimer <= 0 {
                chooseNextAutonomousState(screen: screen)
            }

        case .dragging:
            break
        }

        // Priority interrupts
        if quietMode && state != .goingToBed && state != .sleep && state != .sleepFloor && state != .dragging && state != .falling {
            enterState(.goingToBed, duration: 20)
        } else if !quietMode && state != .dragging && state != .falling && state != .laserChase && state != .jump {
            if activeToy != nil && state != .fetching {
                enterState(.fetching, duration: 25)
            } else if activeBug != nil && state != .butterflyHunt && activeToy == nil {
                enterState(.butterflyHunt, duration: 20)
            } else if settings.chaseCursor && state != .curiousCursor && activeToy == nil && activeBug == nil {
                enterState(.curiousCursor, duration: 3)
            }
        }
    }

    private func chooseNextAutonomousState(screen: CGRect) {
        if quietMode {
            enterState(.goingToBed, duration: 20)
            return
        }
        if !settings.autonomousLife {
            enterState(.idle, duration: 4.0)
            return
        }

        // Need-driven choices
        if needs.hunger < 30 && settings.showFoodBowl {
            if Double.random(in: 0...1) < 0.35 {
                enterState(.waitingForFood, duration: 2.8)
            } else {
                enterState(.eating, duration: 4.5)
            }
            return
        }
        if needs.energy < 24 {
            enterState(settings.showBed ? .goingToBed : .sleepFloor, duration: 14.0)
            return
        }
        if isRaining && showUmbrella {
            enterState(.rainShelter, duration: 8.0)
            return
        }
        if let bal = balloon {
            let dx = bal.position.x - position.x
            if abs(dx) > 40 {
                walkTargetX = bal.position.x
                enterState(.walk, duration: 2.5)
            } else {
                jumpUp(vx: dx * 0.8)
            }
            return
        }
        if effectiveHotDay && Double.random(in: 0...1) < 0.25 {
            if settings.showWaterBowl && Double.random(in: 0...1) < 0.5 {
                enterState(.drinking, duration: 3.5)
            } else {
                enterState(.panting, duration: 4.0)
            }
            return
        }

        let halfW = displaySize.width * 0.45
        let minX = screen.minX + halfW
        let maxX = max(minX, screen.maxX - halfW)

        let roll = Double.random(in: 0...1)
        switch roll {
        case 0..<0.30:
            walkTargetX = CGFloat.random(in: minX...maxX)
            enterState(.walk, duration: Double.random(in: 3.0...6.5))
        case 0.30..<0.48:
            enterState(.sit, duration: Double.random(in: 3.0...5.5))
        case 0.48..<0.60:
            enterState(.idle, duration: Double.random(in: 2.5...4.5))
        case 0.60..<0.69:
            enterState(.sniffing, duration: Double.random(in: 2.5...4.0))
        case 0.69..<0.77:
            enterState(.digging, duration: Double.random(in: 2.2...3.5))
        case 0.77..<0.84:
            enterState(.stretch, duration: 1.6)
        case 0.84..<0.91:
            enterState(.play, duration: Double.random(in: 2.2...3.5))
        case 0.91..<0.96:
            walkTargetX = CGFloat.random(in: minX...maxX)
            enterState(.zoomies, duration: Double.random(in: 2.5...4.0))
        default:
            if settings.showWaterBowl {
                enterState(.drinking, duration: 3.2)
            } else {
                enterState(.sit, duration: 3.0)
            }
        }
    }

    // MARK: - Animation

    func enterState(_ newState: PetState, duration: Double) {
        if state == .digging && newState != .digging {
            digThroughScreen = false
            digThroughPhase = .none
            digBurrowProgress = 0
            digThroughPendingManual = false
        }
        state = newState
        switch newState {
        case .rainShelter: currentClipKey = "Sit"
        case .tugOfWar: currentClipKey = "Play"
        case .carryingTreasure: currentClipKey = "Walk"
        case .greeting: currentClipKey = greetingArrived ? "Play" : "Walk"
        case .waitingForFood: currentClipKey = "Sit"
        default: currentClipKey = newState.rawValue
        }
        frameIndex = 0
        frameTimerMs = 0
        stateTimer = duration
        eatingArrived = false
        drinkingArrived = false
        if newState == .digging {
            let startThrough = digThroughPendingManual || Double.random(in: 0...1) < 0.12
            digThroughPendingManual = false
            if startThrough {
                digThroughScreen = true
                digThroughPhase = .preDig
                digBurrowProgress = 0
                digThroughPhaseTotal = 1.1
                stateTimer = 1.1
            } else {
                digThroughScreen = false
                digThroughPhase = .none
                digBurrowProgress = 0
            }
        }
    }

    func triggerDigThrough(screen: CGRect) {
        quietMode = false
        settings.chaseCursor = false
        settings.save()
        laserActive = false
        tugRope = nil
        position.y = screen.minY
        digThroughPendingManual = true
        enterState(.digging, duration: 1.1)
    }

    private func advanceAnimation(dtMs: Double) {
        let clip = atlas.clip(for: currentClipKey)
        guard !clip.durationsMs.isEmpty else { return }
        let idx = min(frameIndex, clip.durationsMs.count - 1)
        let dur = Double(max(40, clip.durationsMs[idx]))
        frameTimerMs += dtMs
        if frameTimerMs >= dur {
            frameTimerMs -= dur
            if frameIndex + 1 < clip.frames {
                frameIndex += 1
            } else if clip.loop {
                frameIndex = 0
            }
        }
    }

    // MARK: - User Interactions & Menu Actions

    func beginDrag() {
        dragShakeReversals = 0
        lastDragDeltaSign = 0
        dragShakeTimer = 0
        enterState(.dragging, duration: 999)
    }

    func dragMoved(deltaX: CGFloat, deltaY: CGFloat, screen: CGRect) {
        position.x = max(screen.minX + 30, min(screen.maxX - 30, position.x + deltaX))
        position.y = max(screen.minY, min(screen.maxY - displaySize.height, position.y + deltaY))
        if abs(deltaX) > 3 {
            let sign = deltaX > 0 ? 1 : -1
            if lastDragDeltaSign != 0 && sign != lastDragDeltaSign {
                dragShakeReversals += 1
            }
            lastDragDeltaSign = sign
        }
    }

    func endDrag(screen: CGRect) {
        if dragShakeReversals >= 5 {
            position.y = screen.minY
            enterState(.dizzy, duration: 2.8)
            spawnBurst(kind: .star, count: 4, at: CGPoint(x: position.x, y: position.y + displaySize.height * 0.8))
        } else if position.y > screen.minY + 8 {
            velocity = .zero
            enterState(.falling, duration: 10)
        } else {
            position.y = screen.minY
            enterState(.idle, duration: 1.8)
        }
    }

    func handleHover(at mouse: CGPoint, dt: Double) {
        if quietMode || state == .dragging || state == .falling || state == .jump {
            petRubCount = 0
            petRubTravel = 0
            lastPetRubDir = 0
            return
        }
        let sz = displaySize
        let padX: CGFloat = 14 * settings.scale
        let padY: CGFloat = 10 * settings.scale
        let hitRect = CGRect(
            x: position.x - sz.width * 0.5 - padX,
            y: position.y - padY,
            width: sz.width + padX * 2,
            height: sz.height + padY * 2
        )
        guard hitRect.contains(mouse) else {
            hoverOutsideAccum += dt
            if hoverOutsideAccum > 0.7 {
                petRubCount = 0
                petRubTravel = 0
                lastPetRubDir = 0
            }
            return
        }
        hoverOutsideAccum = 0
        let dx = mouse.x - lastPetRubX
        if abs(dx) >= 4 {
            petRubTravel += abs(dx)
            let dir = dx > 0 ? 1 : -1
            if lastPetRubDir != 0 && dir != lastPetRubDir {
                petRubCount += 1
            }
            lastPetRubDir = dir
            lastPetRubX = mouse.x
        }
        let now = ProcessInfo.processInfo.systemUptime
        if (petRubCount >= 2 || petRubTravel >= 85 * settings.scale) && (now - lastPetRewardTime) > 1.2 {
            petRubCount = 0
            petRubTravel = 0
            lastPetRewardTime = now
            needs.onPetted()
            spawnBurst(kind: .heart, count: 3, at: CGPoint(x: position.x, y: position.y + sz.height * 0.78))
            if state == .idle || state == .sit {
                enterState(.play, duration: 1.8)
            }
        }
    }

    func petByUser(isDoubleClick: Bool) {
        petByUser(at: CGPoint(x: displaySize.width * 0.5, y: displaySize.height * 0.5), size: displaySize, isDoubleClick: isDoubleClick)
    }

    func petByUser(at localPoint: CGPoint, size: CGSize, isDoubleClick: Bool) {
        if isDoubleClick && quietMode {
            quietMode = false
            sleepingFromCall = false
            needs.onPetted()
            spawnBurst(kind: .heart, count: 2, at: CGPoint(x: position.x, y: position.y + size.height * 0.78))
            enterState(.stretch, duration: 1.5)
            return
        }

        needs.onPetted()
        let relY = max(0, min(1, localPoint.y / max(1, size.height)))
        let rawRelX = max(0, min(1, localPoint.x / max(1, size.width)))
        let forwardRelX = facingRight ? rawRelX : (1 - rawRelX)

        if !isDoubleClick && forwardRelX >= 0.58 && relY >= 0.35 && relY <= 0.72 {
            // Nose boop -> gentle puff!
            spawnParticle(kind: .dust, at: CGPoint(x: position.x + (facingRight ? 26 : -26), y: position.y + size.height * 0.52), vx: facingRight ? 36 : -36, vy: 8)
            spawnBurst(kind: .star, count: 2, at: CGPoint(x: position.x, y: position.y + size.height * 0.78))
        } else if !isDoubleClick && relY >= 0.72 {
            // Ear poke -> curious flip or ear scratch
            facingRight.toggle()
            spawnBurst(kind: .heart, count: 2, at: CGPoint(x: position.x, y: position.y + size.height * 0.82))
            if Double.random(in: 0...1) < 0.35 && (state == .idle || state == .sit) {
                enterState(.earScratch, duration: 2.6)
            }
        } else {
            spawnBurst(kind: .heart, count: isDoubleClick ? 5 : 3, at: CGPoint(x: position.x, y: position.y + size.height * 0.75))
            if !isDoubleClick && Double.random(in: 0...1) < 0.5 && (state == .idle || state == .sit) {
                enterState(.bellyRoll, duration: 3.4)
            }
        }

        if isDoubleClick && !quietMode {
            jumpUp(vx: 0)
        } else if state == .idle || state == .sit {
            enterState(.play, duration: 1.8)
        }
    }

    func jumpUp(vx: CGFloat) {
        velocity = CGVector(dx: vx, dy: 520)
        enterState(.jump, duration: 3.0)
    }

    func toggleQuietMode(screen: CGRect) {
        quietMode.toggle()
        if quietMode {
            laserActive = false
            activeToy = nil
            activeBug = nil
            enterState(.goingToBed, duration: 20)
        } else {
            enterState(.stretch, duration: 1.5)
        }
    }

    func throwToy(kind: ToyKind, screen: CGRect) {
        quietMode = false
        let startX = screen.midX + CGFloat.random(in: -140...140)
        let startY = screen.minY + 260
        let vx = CGFloat.random(in: -220...220)
        activeToy = ThrowableToy(kind: kind, position: CGPoint(x: startX, y: startY), velocity: CGVector(dx: vx, dy: 120))
        enterState(.fetching, duration: 25)
    }

    func spawnBug(kind: BugKind, screen: CGRect) {
        quietMode = false
        let startX = CGFloat.random(in: (screen.minX + 100)...(screen.maxX - 100))
        let startY = screen.minY + 180
        activeBug = FlyingBug(kind: kind, position: CGPoint(x: startX, y: startY), velocity: CGVector(dx: 90, dy: 0))
        enterState(.butterflyHunt, duration: 20)
    }

    func toggleLaser(mouse: CGPoint) {
        quietMode = false
        laserActive.toggle()
        laserPoint = mouse
        if laserActive {
            enterState(.laserChase, duration: 999)
        } else if state == .laserChase {
            enterState(.idle, duration: 1.5)
        }
    }

    func stopLaser() {
        guard laserActive else { return }
        laserActive = false
        if state == .laserChase {
            enterState(.idle, duration: 1.5)
        }
    }

    func clearToys() {
        activeToy = nil
        activeBug = nil
        balloon = nil
        tugRope = nil
        crumbs.removeAll()
        treasure = nil
        laserActive = false
        if state == .fetching || state == .butterflyHunt || state == .laserChase || state == .tugOfWar || state == .cleaningCrumbs || state == .carryingTreasure {
            enterState(.idle, duration: 1.5)
        }
    }

    func handleCallStateChanged(isActive: Bool, screen: CGRect) {
        guard settings.pauseInCalls else {
            if sleepingFromCall {
                sleepingFromCall = false
                if quietMode && !pomodoro.isActive {
                    toggleQuietMode(screen: screen)
                }
            }
            return
        }

        if isActive && !quietMode && !sleepingFromCall {
            sleepingFromCall = true
            toggleQuietMode(screen: screen)
        } else if !isActive && sleepingFromCall {
            sleepingFromCall = false
            if quietMode && !pomodoro.isActive {
                toggleQuietMode(screen: screen)
            }
        }
    }

    func toggleUmbrella() {
        showUmbrella.toggle()
        if !showUmbrella {
            autoUmbrellaActive = false
        }
    }

    func spawnBalloon(screen: CGRect) {
        quietMode = false
        let x = screen.midX + CGFloat.random(in: -120...120)
        let y = screen.minY + 260
        balloon = BalloonProp(position: CGPoint(x: x, y: y), velocity: CGVector(dx: CGFloat.random(in: -70...70), dy: 40), colorIndex: Int.random(in: 0..<4))
    }

    func startTugOfWar(screen: CGRect, mouse: CGPoint) {
        quietMode = false
        settings.chaseCursor = false
        settings.save()
        let anchor = CGPoint(x: position.x + (facingRight ? 26 : -26), y: position.y + 34)
        tugRope = TugRopeProp(timer: 7.0, tensionPhase: 0, userEnd: mouse == .zero ? CGPoint(x: anchor.x + 80, y: anchor.y + 20) : mouse)
        enterState(.tugOfWar, duration: 7.0)
    }

    func applyWeather(_ snapshot: WeatherSnapshot?) {
        weather = snapshot
        if let snap = snapshot, settings.autoWeather && snap.isRaining {
            if !showUmbrella {
                showUmbrella = true
                autoUmbrellaActive = true
            }
        } else if autoUmbrellaActive {
            showUmbrella = false
            autoUmbrellaActive = false
        }
    }

    func feedNow(screen: CGRect) {
        quietMode = false
        settings.chaseCursor = false
        settings.showFoodBowl = true
        settings.save()
        enterState(.eating, duration: 4.5)
    }

    func triggerAction(_ action: PetState, screen: CGRect) {
        quietMode = false
        settings.chaseCursor = false
        settings.save()
        let halfW = displaySize.width * 0.45
        let minX = screen.minX + halfW
        let maxX = max(minX, screen.maxX - halfW)

        switch action {
        case .walk, .zoomies:
            walkTargetX = CGFloat.random(in: minX...maxX)
            enterState(action, duration: action == .zoomies ? 4.0 : 5.0)
        case .jump:
            jumpUp(vx: facingRight ? 90 : -90)
        case .sleep:
            let dur = isDarkAppearance ? 14.0 * 1.35 : 14.0
            enterState(settings.showBed ? .goingToBed : .sleepFloor, duration: dur)
        default:
            enterState(action, duration: 4.0)
        }
    }

    // MARK: - World Props & Particles Helpers

    private func updateToy(dt: Double, screen: CGRect, floorY: CGFloat) {
        guard var toy = activeToy, !toy.carriedByPet else { return }
        toy.velocity.dy -= 980.0 * CGFloat(dt)
        toy.position.x += toy.velocity.dx * CGFloat(dt)
        toy.position.y += toy.velocity.dy * CGFloat(dt)

        if toy.position.x < screen.minX + 20 {
            toy.position.x = screen.minX + 20
            toy.velocity.dx = abs(toy.velocity.dx) * 0.75
        } else if toy.position.x > screen.maxX - 20 {
            toy.position.x = screen.maxX - 20
            toy.velocity.dx = -abs(toy.velocity.dx) * 0.75
        }

        if toy.position.y <= floorY + 10 {
            toy.position.y = floorY + 10
            if abs(toy.velocity.dy) > 90 {
                toy.velocity.dy = -toy.velocity.dy * 0.58
                toy.velocity.dx *= 0.82
            } else {
                toy.velocity = .zero
                toy.onGround = true
            }
        }
        activeToy = toy
    }

    private func updateBug(dt: Double, screen: CGRect, floorY: CGFloat) {
        guard var bug = activeBug else { return }
        bug.lifeRemaining -= dt
        if bug.lifeRemaining <= 0 {
            activeBug = nil
            return
        }
        bug.phase += dt * 4.5
        bug.position.x += bug.velocity.dx * CGFloat(dt)
        bug.position.y += CGFloat(sin(bug.phase) * 55.0) * CGFloat(dt)
        bug.position.y = max(floorY + 70, min(floorY + 260, bug.position.y))

        if bug.position.x < screen.minX + 60 {
            bug.velocity.dx = abs(bug.velocity.dx)
        } else if bug.position.x > screen.maxX - 60 {
            bug.velocity.dx = -abs(bug.velocity.dx)
        }
        activeBug = bug
    }

    private func updateParticles(dt: Double) {
        for i in particles.indices.reversed() {
            particles[i].age += dt
            if particles[i].age >= particles[i].lifetime {
                particles.remove(at: i)
                continue
            }
            particles[i].position.x += particles[i].velocity.dx * CGFloat(dt)
            particles[i].position.y += particles[i].velocity.dy * CGFloat(dt)
        }
    }

    private func updateWeatherParticles(dt: Double, screen: CGRect, floorY: CGFloat) {
        guard isRaining || isSnowing else { return }
        weatherParticleAccum += dt
        let interval = isRaining ? 0.045 : 0.14
        while weatherParticleAccum >= interval {
            weatherParticleAccum -= interval
            let x = CGFloat.random(in: screen.minX...screen.maxX)
            let y = screen.maxY - 10
            if isRaining {
                particles.append(FloatingParticle(kind: .rainDrop, position: CGPoint(x: x, y: y), velocity: CGVector(dx: -45, dy: -460), age: 0, lifetime: 1.9, scale: settings.scale))
            } else if isSnowing {
                particles.append(FloatingParticle(kind: .snowflake, position: CGPoint(x: x, y: y), velocity: CGVector(dx: CGFloat.random(in: -22...22), dy: -95), age: 0, lifetime: 4.5, scale: settings.scale))
            }
        }
        // Remove drops that hit floor
        particles.removeAll { ($0.kind == .rainDrop || $0.kind == .snowflake) && $0.position.y < floorY }
    }

    private func updateBalloon(dt: Double, screen: CGRect, floorY: CGFloat, mouse: CGPoint) {
        guard var bal = balloon else { return }
        bal.lifeRemaining -= dt
        if bal.lifeRemaining <= 0 {
            balloon = nil
            return
        }
        bal.phase += dt * 2.5
        let windDrift: CGFloat
        if settings.autoWeather, let w = weather, w.windSpeedKmh >= 6.0 {
            windDrift = CGFloat(min(42.0, (w.windSpeedKmh - 6.0) * 1.1)) * settings.scale
        } else {
            windDrift = 0
        }
        bal.velocity.dy -= 130.0 * CGFloat(dt)
        bal.velocity.dx += (CGFloat(sin(bal.phase) * 14.0) + windDrift) * CGFloat(dt)
        bal.position.x += bal.velocity.dx * CGFloat(dt)
        bal.position.y += bal.velocity.dy * CGFloat(dt)

        if bal.position.x < screen.minX + 24 {
            bal.position.x = screen.minX + 24
            bal.velocity.dx = abs(bal.velocity.dx) * 0.85
        } else if bal.position.x > screen.maxX - 24 {
            bal.position.x = screen.maxX - 24
            bal.velocity.dx = -abs(bal.velocity.dx) * 0.85
        }
        if bal.position.y > screen.maxY - 40 {
            bal.position.y = screen.maxY - 40
            bal.velocity.dy = -abs(bal.velocity.dy) * 0.7
        }
        if bal.position.y <= floorY + 24 {
            bal.position.y = floorY + 24
            bal.velocity.dy = max(140, abs(bal.velocity.dy) * 0.85)
        }

        // Mouse bump
        if hypot(mouse.x - bal.position.x, mouse.y - bal.position.y) < 32 {
            let pushX = (bal.position.x - mouse.x) * 4.0
            bal.velocity.dx = max(-220, min(220, pushX))
            bal.velocity.dy = 220
        }

        // Pet boop
        let petCenter = CGPoint(x: position.x, y: position.y + displaySize.height * 0.55)
        if hypot(petCenter.x - bal.position.x, petCenter.y - bal.position.y) < 42 {
            bal.velocity.dx = CGFloat.random(in: -140...140)
            bal.velocity.dy = 260
            needs.onPlayed()
            spawnBurst(kind: .star, count: 2, at: bal.position)
        }

        balloon = bal
    }

    private func updateTreasure(dt: Double, floorY: CGFloat) {
        guard var tr = treasure else { return }
        if !tr.carriedByPet {
            tr.lifeRemaining -= dt
            if tr.lifeRemaining <= 0 {
                treasure = nil
                return
            }
            tr.position.y = floorY + 10
        }
        treasure = tr
    }

    func spawnParticle(kind: ParticleKind, at pos: CGPoint, vx: CGFloat, vy: CGFloat, lifetime: Double = 1.35) {
        particles.append(FloatingParticle(kind: kind, position: pos, velocity: CGVector(dx: vx, dy: vy), age: 0, lifetime: lifetime, scale: settings.scale))
    }

    func spawnBurst(kind: ParticleKind, count: Int, at pos: CGPoint) {
        for _ in 0..<count {
            let vx = CGFloat.random(in: -35...35)
            let vy = CGFloat.random(in: 28...68)
            spawnParticle(kind: kind, at: pos, vx: vx, vy: vy)
        }
    }
}
