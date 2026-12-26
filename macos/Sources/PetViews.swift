import AppKit
import CoreGraphics

// MARK: - Transparent Overlay Window (Props, Toys, Particles — Click-Through)

final class OverlayWindow: NSWindow {
    init(screenFrame: NSRect) {
        super.init(
            contentRect: screenFrame,
            styleMask: .borderless,
            backing: .buffered,
            defer: false
        )
        self.isOpaque = false
        self.backgroundColor = .clear
        self.hasShadow = false
        self.ignoresMouseEvents = true
        self.level = .floating
        self.collectionBehavior = [.canJoinAllSpaces, .fullScreenAuxiliary, .stationary]
    }
}

// MARK: - Compact Clickable Prop Hit Window (Bed / Bowls)

final class PropHitWindow: NSWindow {
    var onClicked: (() -> Void)?

    init(rect: NSRect) {
        super.init(
            contentRect: rect,
            styleMask: .borderless,
            backing: .buffered,
            defer: false
        )
        self.isOpaque = false
        self.backgroundColor = NSColor(calibratedWhite: 0, alpha: 0.001)
        self.hasShadow = false
        self.ignoresMouseEvents = false
        self.level = .floating
        self.collectionBehavior = [.canJoinAllSpaces, .fullScreenAuxiliary, .stationary]

        let hitView = PropHitView(frame: NSRect(origin: .zero, size: rect.size))
        hitView.onClicked = { [weak self] in self?.onClicked?() }
        self.contentView = hitView
    }
}

private final class PropHitView: NSView {
    var onClicked: (() -> Void)?

    override func mouseDown(with event: NSEvent) {
        onClicked?()
    }
}

// MARK: - Interactive Pet Window (Tightly wraps Filip)

final class PetWindow: NSWindow {
    var onEscapePressed: (() -> Void)?

    init(size: NSSize) {
        super.init(
            contentRect: NSRect(origin: .zero, size: size),
            styleMask: .borderless,
            backing: .buffered,
            defer: false
        )
        self.isOpaque = false
        self.backgroundColor = .clear
        self.hasShadow = false
        self.ignoresMouseEvents = false
        self.level = .floating
        self.collectionBehavior = [.canJoinAllSpaces, .fullScreenAuxiliary, .stationary]
    }

    override var canBecomeKey: Bool { true }

    override func keyDown(with event: NSEvent) {
        if event.keyCode == 53 { // Escape
            onEscapePressed?()
        } else {
            super.keyDown(with: event)
        }
    }
}

// MARK: - World Overlay View (Bed, Bowls, Toys, Bugs, Laser, Particles)

final class WorldOverlayView: NSView {
    unowned let engine: PetEngine
    var onBedClicked: (() -> Void)?
    var onFoodBowlClicked: (() -> Void)?
    var onWaterBowlClicked: (() -> Void)?

    init(frame: NSRect, engine: PetEngine) {
        self.engine = engine
        super.init(frame: frame)
    }

    required init?(coder: NSCoder) { fatalError() }

    static func bedRect(in screen: CGRect, engine: PetEngine) -> NSRect {
        let p = engine.bedPosition(in: screen)
        let w: CGFloat = 96 * engine.settings.scale
        let h: CGFloat = 24 * engine.settings.scale
        return NSRect(x: p.x - w / 2, y: p.y + 2, width: w, height: h)
    }

    static func foodBowlRect(in screen: CGRect, engine: PetEngine) -> NSRect {
        let p = engine.foodBowlPosition(in: screen)
        let w: CGFloat = 44 * engine.settings.scale
        let h: CGFloat = 18 * engine.settings.scale
        return NSRect(x: p.x - w / 2, y: p.y + 2, width: w, height: h)
    }

    static func waterBowlRect(in screen: CGRect, engine: PetEngine) -> NSRect {
        let p = engine.waterBowlPosition(in: screen)
        let w: CGFloat = 44 * engine.settings.scale
        let h: CGFloat = 18 * engine.settings.scale
        return NSRect(x: p.x - w / 2, y: p.y + 2, width: w, height: h)
    }

    override func mouseDown(with event: NSEvent) {
        guard let screen = window?.frame else { return }
        let pt = NSEvent.mouseLocation
        if engine.settings.showBed && Self.bedRect(in: screen, engine: engine).insetBy(dx: -6, dy: -6).contains(pt) {
            onBedClicked?()
        } else if engine.settings.showFoodBowl && Self.foodBowlRect(in: screen, engine: engine).insetBy(dx: -6, dy: -6).contains(pt) {
            onFoodBowlClicked?()
        } else if engine.settings.showWaterBowl && Self.waterBowlRect(in: screen, engine: engine).insetBy(dx: -6, dy: -6).contains(pt) {
            onWaterBowlClicked?()
        }
    }

    override func draw(_ dirtyRect: NSRect) {
        guard let origin = window?.frame.origin else { return }
        let screen = window?.frame ?? bounds

        if engine.settings.showBed && !(engine.state == .sleep && engine.atlas.hasBuiltInSleepBed) {
            let p = toLocal(engine.bedPosition(in: screen), windowOrigin: origin)
            drawBed(at: p, scale: engine.settings.scale)
        }
        if engine.settings.showFoodBowl {
            let p = toLocal(engine.foodBowlPosition(in: screen), windowOrigin: origin)
            drawBowl(at: p, isWater: false, scale: engine.settings.scale)
        }
        if engine.settings.showWaterBowl {
            let p = toLocal(engine.waterBowlPosition(in: screen), windowOrigin: origin)
            drawBowl(at: p, isWater: true, scale: engine.settings.scale)
        }
        if engine.showUmbrella {
            let p = toLocal(engine.umbrellaPosition(in: screen), windowOrigin: origin)
            drawUmbrella(at: p, scale: engine.settings.scale)
        }
        for crumb in engine.crumbs {
            let p = toLocal(crumb.position, windowOrigin: origin)
            drawCrumb(at: p, scale: engine.settings.scale)
        }
        if let treasure = engine.treasure {
            let p = toLocal(treasure.position, windowOrigin: origin)
            drawTreasure(treasure, at: p, scale: engine.settings.scale)
        }
        if let toy = engine.activeToy {
            let p = toLocal(toy.position, windowOrigin: origin)
            drawToy(toy, at: p, scale: engine.settings.scale)
        }
        if let bal = engine.balloon {
            let p = toLocal(bal.position, windowOrigin: origin)
            drawBalloon(bal, at: p, scale: engine.settings.scale)
        }
        if let rope = engine.tugRope {
            let petAnchor = CGPoint(x: engine.position.x + (engine.facingRight ? 26 : -26), y: engine.position.y + 34)
            drawTugRope(from: toLocal(petAnchor, windowOrigin: origin), to: toLocal(rope.userEnd, windowOrigin: origin), phase: rope.tensionPhase)
        }
        if let bug = engine.activeBug {
            let p = toLocal(bug.position, windowOrigin: origin)
            drawBug(bug, at: p)
        }
        if engine.laserActive {
            let p = toLocal(engine.laserPoint, windowOrigin: origin)
            drawLaserDot(at: p)
        }
        for particle in engine.particles {
            let p = toLocal(particle.position, windowOrigin: origin)
            drawParticle(particle, at: p)
        }
    }

    private func toLocal(_ screenPoint: CGPoint, windowOrigin: CGPoint) -> CGPoint {
        CGPoint(x: screenPoint.x - windowOrigin.x, y: screenPoint.y - windowOrigin.y)
    }

    private func drawBed(at p: CGPoint, scale: CGFloat) {
        let w: CGFloat = 96 * scale
        let h: CGFloat = 24 * scale
        let rect = NSRect(x: p.x - w / 2, y: p.y + 2, width: w, height: h)

        NSColor(calibratedWhite: 0, alpha: 0.16).setFill()
        NSBezierPath(ovalIn: rect.offsetBy(dx: 0, dy: -2)).fill()

        NSColor(calibratedRed: 0.89, green: 0.45, blue: 0.14, alpha: 1.0).setFill()
        NSBezierPath(roundedRect: rect, xRadius: h * 0.45, yRadius: h * 0.45).fill()

        let inner = rect.insetBy(dx: 10 * scale, dy: 5 * scale)
        NSColor(calibratedRed: 0.98, green: 0.78, blue: 0.48, alpha: 1.0).setFill()
        NSBezierPath(roundedRect: inner, xRadius: inner.height * 0.45, yRadius: inner.height * 0.45).fill()

        let cal = Calendar.current
        let month = cal.component(.month, from: Date())
        let day = cal.component(.day, from: Date())
        if month == 12 || (month == 1 && day <= 14) {
            let colors: [NSColor] = [
                NSColor(calibratedRed: 1.0, green: 0.88, blue: 0.48, alpha: 1.0),
                NSColor(calibratedRed: 1.0, green: 0.46, blue: 0.36, alpha: 1.0),
                NSColor(calibratedRed: 0.50, green: 0.88, blue: 0.55, alpha: 1.0),
                NSColor(calibratedRed: 1.0, green: 0.77, blue: 0.33, alpha: 1.0)
            ]
            let count = 6
            for i in 0..<count {
                let frac = CGFloat(i + 1) / CGFloat(count + 1)
                let bx = rect.minX + rect.width * frac
                let by = rect.maxY - (i % 2 == 0 ? 2.5 : 4.0) * scale
                let r = 2.6 * scale
                let c = colors[i % colors.count]
                c.withAlphaComponent(0.38).setFill()
                NSBezierPath(ovalIn: NSRect(x: bx - r * 1.9, y: by - r * 1.9, width: r * 3.8, height: r * 3.8)).fill()
                c.setFill()
                NSBezierPath(ovalIn: NSRect(x: bx - r, y: by - r, width: r * 2, height: r * 2)).fill()
            }
        }
    }

    private func drawBowl(at p: CGPoint, isWater: Bool, scale: CGFloat) {
        let w: CGFloat = 44 * scale
        let h: CGFloat = 14 * scale
        let base = NSRect(x: p.x - w / 2, y: p.y + 2, width: w, height: h)

        NSColor(calibratedWhite: 0, alpha: 0.15).setFill()
        NSBezierPath(ovalIn: base.offsetBy(dx: 0, dy: -2)).fill()

        let bodyColor = isWater
            ? NSColor(calibratedRed: 0.24, green: 0.56, blue: 0.85, alpha: 1.0)
            : NSColor(calibratedRed: 0.82, green: 0.34, blue: 0.25, alpha: 1.0)
        bodyColor.setFill()
        NSBezierPath(roundedRect: base, xRadius: 5 * scale, yRadius: 5 * scale).fill()

        let topRect = NSRect(x: base.minX + 3 * scale, y: base.maxY - 5 * scale, width: w - 6 * scale, height: 6 * scale)
        if isWater {
            NSColor(calibratedRed: 0.52, green: 0.86, blue: 0.98, alpha: 0.95).setFill()
        } else {
            NSColor(calibratedRed: 0.48, green: 0.28, blue: 0.14, alpha: 1.0).setFill()
        }
        NSBezierPath(ovalIn: topRect).fill()
    }

    private func drawToy(_ toy: ThrowableToy, at p: CGPoint, scale: CGFloat) {
        switch toy.kind {
        case .ball:
            let r: CGFloat = 10 * scale
            let rect = NSRect(x: p.x - r, y: p.y - r, width: r * 2, height: r * 2)
            NSColor(calibratedRed: 0.78, green: 0.94, blue: 0.18, alpha: 1.0).setFill()
            NSBezierPath(ovalIn: rect).fill()
            NSColor(calibratedWhite: 1, alpha: 0.75).setStroke()
            let stripe = NSBezierPath(ovalIn: rect.insetBy(dx: 2.5, dy: 2.5))
            stripe.lineWidth = 1.5
            stripe.stroke()
        case .bone:
            let w: CGFloat = 24 * scale
            let h: CGFloat = 8 * scale
            NSColor(calibratedRed: 0.96, green: 0.93, blue: 0.84, alpha: 1.0).setFill()
            NSBezierPath(roundedRect: NSRect(x: p.x - w / 2, y: p.y - h / 2, width: w, height: h), xRadius: 3, yRadius: 3).fill()
            let knob: CGFloat = 7 * scale
            for dx in [-w / 2, w / 2] {
                for dy in [-h / 2, h / 2] {
                    NSBezierPath(ovalIn: NSRect(x: p.x + dx - knob / 2, y: p.y + dy - knob / 2, width: knob, height: knob)).fill()
                }
            }
        }
    }

    private func drawBug(_ bug: FlyingBug, at p: CGPoint) {
        let wingOffset = CGFloat(sin(bug.phase * 4.0) * 4.0)
        switch bug.kind {
        case .butterfly:
            NSColor(calibratedRed: 1.0, green: 0.65, blue: 0.22, alpha: 0.92).setFill()
            NSBezierPath(ovalIn: NSRect(x: p.x - 9, y: p.y + wingOffset, width: 8, height: 10)).fill()
            NSBezierPath(ovalIn: NSRect(x: p.x + 1, y: p.y + wingOffset, width: 8, height: 10)).fill()
            NSColor.darkGray.setFill()
            NSBezierPath(roundedRect: NSRect(x: p.x - 1.5, y: p.y - 3, width: 3, height: 10), xRadius: 1.5, yRadius: 1.5).fill()
        case .firefly:
            NSColor(calibratedRed: 0.72, green: 1.0, blue: 0.35, alpha: 0.35).setFill()
            NSBezierPath(ovalIn: NSRect(x: p.x - 8, y: p.y - 8, width: 16, height: 16)).fill()
            NSColor(calibratedRed: 0.85, green: 1.0, blue: 0.45, alpha: 1.0).setFill()
            NSBezierPath(ovalIn: NSRect(x: p.x - 3, y: p.y - 3, width: 6, height: 6)).fill()
        }
    }

    private func drawLaserDot(at p: CGPoint) {
        NSColor(calibratedRed: 1.0, green: 0.12, blue: 0.12, alpha: 0.32).setFill()
        NSBezierPath(ovalIn: NSRect(x: p.x - 10, y: p.y - 10, width: 20, height: 20)).fill()
        NSColor(calibratedRed: 1.0, green: 0.15, blue: 0.15, alpha: 1.0).setFill()
        NSBezierPath(ovalIn: NSRect(x: p.x - 4, y: p.y - 4, width: 8, height: 8)).fill()
    }

    private func drawUmbrella(at p: CGPoint, scale: CGFloat) {
        let poleH: CGFloat = 148 * scale
        let canopyR: CGFloat = 68 * scale

        NSColor(calibratedWhite: 0, alpha: 0.14).setFill()
        NSBezierPath(ovalIn: NSRect(x: p.x - 30 * scale, y: p.y, width: 60 * scale, height: 10 * scale)).fill()

        // Pole
        NSColor(calibratedRed: 0.45, green: 0.28, blue: 0.14, alpha: 1.0).setStroke()
        let pole = NSBezierPath()
        pole.lineWidth = 3.5 * scale
        pole.move(to: CGPoint(x: p.x, y: p.y + 6 * scale))
        pole.line(to: CGPoint(x: p.x, y: p.y + poleH))
        pole.stroke()

        // Canopy dome (arc in macOS coordinates: 0...180 is top semicircle)
        let center = CGPoint(x: p.x, y: p.y + poleH - canopyR * 0.42)
        let canopy = NSBezierPath()
        canopy.move(to: CGPoint(x: center.x - canopyR, y: center.y))
        canopy.appendArc(withCenter: center, radius: canopyR, startAngle: 180, endAngle: 0, clockwise: true)
        canopy.close()
        NSColor(calibratedRed: 0.88, green: 0.24, blue: 0.22, alpha: 0.94).setFill()
        canopy.fill()

        NSColor(calibratedRed: 0.98, green: 0.88, blue: 0.72, alpha: 0.92).setStroke()
        canopy.lineWidth = 2.0 * scale
        canopy.stroke()
    }

    private func drawCrumb(at p: CGPoint, scale: CGFloat) {
        let s: CGFloat = 5 * scale
        NSColor(calibratedRed: 0.56, green: 0.34, blue: 0.16, alpha: 1.0).setFill()
        NSBezierPath(ovalIn: NSRect(x: p.x - s / 2, y: p.y, width: s, height: s * 0.8)).fill()
    }

    private func drawTreasure(_ tr: TreasureProp, at p: CGPoint, scale: CGFloat) {
        let r: CGFloat = 9 * scale
        switch tr.kind {
        case .coin:
            NSColor(calibratedRed: 1.0, green: 0.82, blue: 0.14, alpha: 1.0).setFill()
            NSBezierPath(ovalIn: NSRect(x: p.x - r, y: p.y - r, width: r * 2, height: r * 2)).fill()
            NSColor(calibratedRed: 0.82, green: 0.58, blue: 0.05, alpha: 1.0).setStroke()
            NSBezierPath(ovalIn: NSRect(x: p.x - r * 0.65, y: p.y - r * 0.65, width: r * 1.3, height: r * 1.3)).stroke()
        case .gem:
            let path = NSBezierPath()
            path.move(to: CGPoint(x: p.x, y: p.y + r))
            path.line(to: CGPoint(x: p.x + r, y: p.y))
            path.line(to: CGPoint(x: p.x, y: p.y - r))
            path.line(to: CGPoint(x: p.x - r, y: p.y))
            path.close()
            NSColor(calibratedRed: 0.22, green: 0.86, blue: 0.98, alpha: 1.0).setFill()
            path.fill()
        case .clover:
            NSColor(calibratedRed: 0.24, green: 0.78, blue: 0.32, alpha: 1.0).setFill()
            let leaf: CGFloat = r * 0.72
            NSBezierPath(ovalIn: NSRect(x: p.x - leaf, y: p.y, width: leaf, height: leaf)).fill()
            NSBezierPath(ovalIn: NSRect(x: p.x, y: p.y, width: leaf, height: leaf)).fill()
            NSBezierPath(ovalIn: NSRect(x: p.x - leaf * 0.5, y: p.y - leaf * 0.7, width: leaf, height: leaf)).fill()
        }
    }

    private func drawBalloon(_ bal: BalloonProp, at p: CGPoint, scale: CGFloat) {
        let colors: [NSColor] = [
            NSColor(calibratedRed: 0.96, green: 0.28, blue: 0.36, alpha: 0.92),
            NSColor(calibratedRed: 0.24, green: 0.66, blue: 0.98, alpha: 0.92),
            NSColor(calibratedRed: 0.98, green: 0.78, blue: 0.20, alpha: 0.92),
            NSColor(calibratedRed: 0.62, green: 0.42, blue: 0.95, alpha: 0.92)
        ]
        let color = colors[bal.colorIndex % colors.count]
        let rx: CGFloat = 15 * scale
        let ry: CGFloat = 19 * scale

        let string = NSBezierPath()
        string.lineWidth = 1.3
        NSColor(calibratedWhite: 0.6, alpha: 0.8).setStroke()
        string.move(to: CGPoint(x: p.x, y: p.y - ry))
        string.curve(
            to: CGPoint(x: p.x + CGFloat(sin(bal.phase) * 6), y: p.y - ry - 26 * scale),
            controlPoint1: CGPoint(x: p.x - 5, y: p.y - ry - 10 * scale),
            controlPoint2: CGPoint(x: p.x + 5, y: p.y - ry - 18 * scale)
        )
        string.stroke()

        color.setFill()
        NSBezierPath(ovalIn: NSRect(x: p.x - rx, y: p.y - ry, width: rx * 2, height: ry * 2)).fill()
        NSColor(calibratedWhite: 1.0, alpha: 0.45).setFill()
        NSBezierPath(ovalIn: NSRect(x: p.x - rx * 0.55, y: p.y + ry * 0.2, width: rx * 0.45, height: ry * 0.5)).fill()
    }

    private func drawTugRope(from a: CGPoint, to b: CGPoint, phase: Double) {
        let mid = CGPoint(x: (a.x + b.x) / 2, y: (a.y + b.y) / 2 - 8 + CGFloat(sin(phase) * 4))
        let rope = NSBezierPath()
        rope.lineWidth = 5.0
        rope.lineCapStyle = .round
        NSColor(calibratedRed: 0.78, green: 0.62, blue: 0.38, alpha: 1.0).setStroke()
        rope.move(to: a)
        rope.curve(to: b, controlPoint1: mid, controlPoint2: mid)
        rope.stroke()

        NSColor(calibratedRed: 0.88, green: 0.32, blue: 0.25, alpha: 1.0).setFill()
        NSBezierPath(ovalIn: NSRect(x: b.x - 5, y: b.y - 5, width: 10, height: 10)).fill()
    }

    private func drawParticle(_ particle: FloatingParticle, at p: CGPoint) {
        let alpha = CGFloat(max(0.0, 1.0 - (particle.age / particle.lifetime)))
        let text: String
        let color: NSColor
        switch particle.kind {
        case .heart:
            text = "♥"; color = NSColor(calibratedRed: 0.95, green: 0.25, blue: 0.38, alpha: alpha)
        case .zzz:
            text = "Z"; color = NSColor(calibratedRed: 0.35, green: 0.55, blue: 0.95, alpha: alpha)
        case .star:
            text = "★"; color = NSColor(calibratedRed: 1.0, green: 0.82, blue: 0.15, alpha: alpha)
        case .sweat:
            text = "💧"; color = NSColor(calibratedRed: 0.35, green: 0.75, blue: 1.0, alpha: alpha)
        case .dust:
            NSColor(calibratedWhite: 0.75, alpha: alpha * 0.55).setFill()
            NSBezierPath(ovalIn: NSRect(x: p.x - 4, y: p.y - 4, width: 8, height: 8)).fill()
            return
        case .rainDrop:
            NSColor(calibratedRed: 0.55, green: 0.78, blue: 1.0, alpha: 0.65).setStroke()
            let drop = NSBezierPath()
            drop.lineWidth = 1.4
            drop.move(to: p)
            drop.line(to: CGPoint(x: p.x - 2.5, y: p.y - 11))
            drop.stroke()
            return
        case .snowflake:
            NSColor(calibratedWhite: 1.0, alpha: 0.85).setFill()
            NSBezierPath(ovalIn: NSRect(x: p.x - 2.5, y: p.y - 2.5, width: 5, height: 5)).fill()
            return
        }
        let attrs: [NSAttributedString.Key: Any] = [
            .font: NSFont.boldSystemFont(ofSize: 15 * particle.scale),
            .foregroundColor: color
        ]
        (text as NSString).draw(at: p, withAttributes: attrs)
    }
}

// MARK: - Interactive Pet Canvas View

final class PetCanvasView: NSView {
    unowned let engine: PetEngine
    var menuProvider: (() -> NSMenu)?

    private var dragStartScreenPoint: NSPoint = .zero
    private var lastDragScreenPoint: NSPoint = .zero
    private var didDragMove: Bool = false

    init(frame: NSRect, engine: PetEngine) {
        self.engine = engine
        super.init(frame: frame)
    }

    required init?(coder: NSCoder) { fatalError() }

    override func draw(_ dirtyRect: NSRect) {
        NSGraphicsContext.current?.imageInterpolation = .none
        let size = bounds.size
        let isBurrowing = engine.state == .digging && engine.digThroughScreen &&
            (engine.digThroughPhase == .sinking || engine.digThroughPhase == .underground)

        if isBurrowing {
            let holeAlpha = engine.digThroughHoleAlpha
            if holeAlpha > 0.04 {
                let openFrac = min(1.0, 0.35 + engine.digBurrowProgress * 0.85)
                let holeW = size.width * 0.62 * openFrac
                let holeRect = NSRect(x: (size.width - holeW) / 2, y: 0, width: holeW, height: 10)
                NSColor(calibratedRed: 0.46, green: 0.34, blue: 0.23, alpha: 0.72 * holeAlpha).setFill()
                NSBezierPath(ovalIn: holeRect.insetBy(dx: -4, dy: -2)).fill()
                NSColor(calibratedRed: 0.11, green: 0.08, blue: 0.10, alpha: 0.85 * holeAlpha).setFill()
                NSBezierPath(ovalIn: holeRect).fill()
            }

            if engine.digBurrowProgress < 1.0,
               let sprite = engine.atlas.frame(clipKey: engine.currentClipKey, frameIndex: engine.frameIndex, facingRight: engine.facingRight) {
                let sinkY = size.height * engine.digBurrowProgress
                NSGraphicsContext.saveGraphicsState()
                NSBezierPath(rect: bounds).addClip()
                let drawRect = NSRect(x: 0, y: -sinkY, width: size.width, height: size.height)
                sprite.draw(in: drawRect, from: NSRect(origin: .zero, size: sprite.size), operation: .sourceOver, fraction: 1.0)
                NSGraphicsContext.restoreGraphicsState()
            }

            if holeAlpha > 0.04 {
                let openFrac = min(1.0, 0.35 + engine.digBurrowProgress * 0.85)
                let holeW = size.width * 0.62 * openFrac
                let lipRect = NSRect(x: (size.width - holeW) / 2 - 4, y: 0, width: holeW + 8, height: 4)
                NSColor(calibratedRed: 0.38, green: 0.27, blue: 0.18, alpha: 0.82 * holeAlpha).setFill()
                NSBezierPath(roundedRect: lipRect, xRadius: 2, yRadius: 2).fill()
            }
            return
        }

        // Subtle ground shadow when near floor
        if let screen = (window?.screen ?? NSScreen.main)?.visibleFrame, engine.position.y <= screen.minY + 12 {
            let shadowW = size.width * 0.52
            let shadowRect = NSRect(x: (size.width - shadowW) / 2, y: 2, width: shadowW, height: 10)
            NSColor(calibratedWhite: 0, alpha: 0.16).setFill()
            NSBezierPath(ovalIn: shadowRect).fill()
        }

        if let sprite = engine.atlas.frame(clipKey: engine.currentClipKey, frameIndex: engine.frameIndex, facingRight: engine.facingRight) {
            let isSleeping = engine.state == .sleep || engine.state == .sleepFloor
            let alpha: CGFloat = engine.isDarkAppearance ? (isSleeping ? 0.84 : 0.88) : 1.0
            sprite.draw(in: bounds, from: NSRect(origin: .zero, size: sprite.size), operation: .sourceOver, fraction: alpha)
        }

        // Optional thought bubble when hungry or sleepy
        if engine.settings.thoughtBubbles && engine.state != .dragging && engine.state != .sleep {
            var icon: String? = nil
            if engine.needs.hunger < 28 { icon = "🍖" }
            else if engine.needs.energy < 24 { icon = "💤" }
            else if engine.needs.social < 30 { icon = "💛" }

            if let icon = icon {
                let bubbleRect = NSRect(x: size.width * 0.58, y: size.height * 0.72, width: 28, height: 22)
                NSColor(calibratedWhite: 1.0, alpha: 0.92).setFill()
                NSBezierPath(roundedRect: bubbleRect, xRadius: 9, yRadius: 9).fill()
                NSColor(calibratedWhite: 0.75, alpha: 0.8).setStroke()
                NSBezierPath(roundedRect: bubbleRect, xRadius: 9, yRadius: 9).stroke()
                let attrs: [NSAttributedString.Key: Any] = [.font: NSFont.systemFont(ofSize: 13)]
                (icon as NSString).draw(at: NSPoint(x: bubbleRect.minX + 6, y: bubbleRect.minY + 3), withAttributes: attrs)
            }
        }
    }

    override func mouseDown(with event: NSEvent) {
        let pt = NSEvent.mouseLocation
        dragStartScreenPoint = pt
        lastDragScreenPoint = pt
        didDragMove = false
    }

    override func mouseDragged(with event: NSEvent) {
        let screen = (window?.screen ?? NSScreen.screens.first ?? NSScreen.main)?.visibleFrame
            ?? NSRect(x: 0, y: 0, width: 1280, height: 800)
        let pt = NSEvent.mouseLocation
        let dx = pt.x - lastDragScreenPoint.x
        let dy = pt.y - lastDragScreenPoint.y
        lastDragScreenPoint = pt

        if !didDragMove && hypot(pt.x - dragStartScreenPoint.x, pt.y - dragStartScreenPoint.y) > 5 {
            didDragMove = true
            engine.beginDrag()
        }
        if didDragMove {
            engine.dragMoved(deltaX: dx, deltaY: dy, screen: screen)
        }
    }

    override func mouseUp(with event: NSEvent) {
        let screen = (window?.screen ?? NSScreen.screens.first ?? NSScreen.main)?.visibleFrame
            ?? NSRect(x: 0, y: 0, width: 1280, height: 800)
        if didDragMove {
            engine.endDrag(screen: screen)
        } else {
            let localPt = convert(event.locationInWindow, from: nil)
            engine.petByUser(at: localPt, size: bounds.size, isDoubleClick: event.clickCount >= 2)
        }
    }

    override func rightMouseDown(with event: NSEvent) {
        guard let menu = menuProvider?() else { return }
        NSMenu.popUpContextMenu(menu, with: event, for: self)
    }
}
