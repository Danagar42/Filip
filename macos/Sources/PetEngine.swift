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
    var laserActive: Bool = false
    var laserPoint: CGPoint = .zero

    var bedOffsetFromRight: CGFloat = 110
    var foodBowlOffsetFromRight: CGFloat = 215
    var waterBowlOffsetFromRight: CGFloat = 275

    var activeToy: ThrowableToy? = nil
    var activeBug: FlyingBug? = nil
    var particles: [FloatingParticle] = []

    // Drag & shake tracking
    private var dragShakeReversals: Int = 0
    private var lastDragDeltaSign: Int = 0
    private var dragShakeTimer: Double = 0
    private var needsSaveAccum: Double = 0
    private var zzzAccum: Double = 0
    private var sweatAccum: Double = 0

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
        self.position = CGPoint(x: initialScreen.midX, y: initialScreen.minY)
        enterState(.idle, duration: 2.2)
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

    // MARK: - Main Update Loop

    func update(dt: Double, screen: CGRect, mouse: CGPoint) {
        let clampedDt = min(dt, 0.05)
        let floorY = screen.minY
        let halfW = displaySize.width * 0.42
        let minX = screen.minX + halfW
        let maxX = max(minX, screen.maxX - halfW)

        // Needs & persistence
        needs.tick(dt: clampedDt, state: state, hotDayMode: settings.hotDayMode)
        needsSaveAccum += clampedDt
        if needsSaveAccum >= 10.0 {
            needsSaveAccum = 0
            needs.save()
        }

        // Laser point tracks cursor
        if laserActive {
            laserPoint = mouse
            if state != .laserChase && state != .dragging && state != .falling {
                enterState(.laserChase, duration: 999)
            }
        }

        // Update world props
        updateToy(dt: clampedDt, screen: screen, floorY: floorY)
        updateBug(dt: clampedDt, screen: screen, floorY: floorY)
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
                position.y = floorY
                velocity = .zero
                spawnBurst(kind: .dust, count: 4, at: CGPoint(x: position.x, y: floorY + 8))
                enterState(.sit, duration: 1.0)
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
                spawnParticle(kind: .zzz, at: CGPoint(x: position.x + (facingRight ? 18 : -18), y: position.y + displaySize.height * 0.65), vx: 8, vy: 28)
            }
            if !quietMode && (stateTimer <= 0 || needs.energy > 95) {
                enterState(.stretch, duration: 1.6)
            }

        case .eating:
            let targetX = foodBowlPosition(in: screen).x
            let dx = targetX - position.x
            if abs(dx) > 18 {
                currentClipKey = "EatingApproach"
                facingRight = dx > 0
                position.x += (dx > 0 ? 1 : -1) * 165.0 * CGFloat(clampedDt)
            } else {
                currentClipKey = "EatingBite"
                facingRight = targetX >= position.x
                if stateTimer <= 0 {
                    needs.onFed()
                    spawnBurst(kind: .heart, count: 3, at: CGPoint(x: position.x, y: position.y + displaySize.height * 0.7))
                    enterState(.sit, duration: 1.8)
                }
            }

        case .drinking:
            let targetX = waterBowlPosition(in: screen).x
            let dx = targetX - position.x
            if abs(dx) > 18 {
                currentClipKey = "Walk"
                facingRight = dx > 0
                position.x += (dx > 0 ? 1 : -1) * 130.0 * CGFloat(clampedDt)
            } else {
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

        case .idle, .sit, .play, .stretch, .dizzy, .digging, .sniffing, .peeking, .run:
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
        } else if !quietMode && state != .dragging && state != .falling && state != .laserChase {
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
            enterState(.eating, duration: 4.5)
            return
        }
        if needs.energy < 24 {
            enterState(settings.showBed ? .goingToBed : .sleepFloor, duration: 14.0)
            return
        }
        if settings.hotDayMode && Double.random(in: 0...1) < 0.25 {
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
        state = newState
        currentClipKey = newState.rawValue
        frameIndex = 0
        frameTimerMs = 0
        stateTimer = duration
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

    func petByUser(isDoubleClick: Bool) {
        needs.onPetted()
        spawnBurst(kind: .heart, count: isDoubleClick ? 5 : 3, at: CGPoint(x: position.x, y: position.y + displaySize.height * 0.75))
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
        laserActive = false
        if state == .fetching || state == .butterflyHunt || state == .laserChase {
            enterState(.idle, duration: 1.5)
        }
    }

    func feedNow(screen: CGRect) {
        quietMode = false
        settings.showFoodBowl = true
        settings.save()
        enterState(.eating, duration: 4.5)
    }

    func triggerAction(_ action: PetState, screen: CGRect) {
        quietMode = false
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
            enterState(settings.showBed ? .goingToBed : .sleepFloor, duration: 14.0)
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

    func spawnParticle(kind: ParticleKind, at pos: CGPoint, vx: CGFloat, vy: CGFloat) {
        particles.append(FloatingParticle(kind: kind, position: pos, velocity: CGVector(dx: vx, dy: vy), age: 0, lifetime: 1.35, scale: settings.scale))
    }

    func spawnBurst(kind: ParticleKind, count: Int, at pos: CGPoint) {
        for _ in 0..<count {
            let vx = CGFloat.random(in: -35...35)
            let vy = CGFloat.random(in: 28...68)
            spawnParticle(kind: kind, at: pos, vx: vx, vy: vy)
        }
    }
}
