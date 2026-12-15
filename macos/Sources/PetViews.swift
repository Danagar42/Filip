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

    init(frame: NSRect, engine: PetEngine) {
        self.engine = engine
        super.init(frame: frame)
    }

    required init?(coder: NSCoder) { fatalError() }

    override func draw(_ dirtyRect: NSRect) {
        guard let origin = window?.frame.origin else { return }
        let screen = window?.frame ?? bounds

        if engine.settings.showBed {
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
        if let toy = engine.activeToy {
            let p = toLocal(toy.position, windowOrigin: origin)
            drawToy(toy, at: p, scale: engine.settings.scale)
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
        let size = bounds.size
        // Subtle ground shadow when near floor
        if let screen = NSScreen.main?.visibleFrame, engine.position.y <= screen.minY + 12 {
            let shadowW = size.width * 0.52
            let shadowRect = NSRect(x: (size.width - shadowW) / 2, y: 2, width: shadowW, height: 10)
            NSColor(calibratedWhite: 0, alpha: 0.16).setFill()
            NSBezierPath(ovalIn: shadowRect).fill()
        }

        if let sprite = engine.atlas.frame(clipKey: engine.currentClipKey, frameIndex: engine.frameIndex, facingRight: engine.facingRight) {
            sprite.draw(in: bounds, from: NSRect(origin: .zero, size: sprite.size), operation: .sourceOver, fraction: 1.0)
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
        engine.beginDrag()
    }

    override func mouseDragged(with event: NSEvent) {
        guard let screen = NSScreen.main?.visibleFrame else { return }
        let pt = NSEvent.mouseLocation
        let dx = pt.x - lastDragScreenPoint.x
        let dy = pt.y - lastDragScreenPoint.y
        lastDragScreenPoint = pt

        if hypot(pt.x - dragStartScreenPoint.x, pt.y - dragStartScreenPoint.y) > 5 {
            didDragMove = true
        }
        engine.dragMoved(deltaX: dx, deltaY: dy, screen: screen)
    }

    override func mouseUp(with event: NSEvent) {
        guard let screen = NSScreen.main?.visibleFrame else { return }
        if didDragMove {
            engine.endDrag(screen: screen)
        } else {
            engine.endDrag(screen: screen)
            engine.petByUser(isDoubleClick: event.clickCount >= 2)
        }
    }

    override func rightMouseDown(with event: NSEvent) {
        guard let menu = menuProvider?() else { return }
        NSMenu.popUpContextMenu(menu, with: event, for: self)
    }
}
