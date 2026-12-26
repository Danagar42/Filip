import Foundation
import AppKit
import CoreGraphics

final class SpriteAtlas {
    private(set) var clips: [String: ClipData] = [:]
    private(set) var rows: Int = 18
    private(set) var cols: Int = 4
    private(set) var frameSize: CGSize = CGSize(width: 120, height: 120)
    private(set) var hasBuiltInSleepBed: Bool = false

    private var rightFrames: [Int: [NSImage]] = [:]
    private var leftFrames: [Int: [NSImage]] = [:]

    init(headlessForTesting: Bool) {
        self.rows = 18
        self.cols = 4
        self.frameSize = CGSize(width: 120, height: 124)
        self.hasBuiltInSleepBed = headlessForTesting
        self.clips = [
            "Idle": ClipData(row: 0, frames: 4, loop: true, durationsMs: [1400, 1400, 90, 90]),
            "Walk": ClipData(row: 1, frames: 4, loop: true, durationsMs: [165, 165, 165, 165]),
            "Run": ClipData(row: 2, frames: 4, loop: true, durationsMs: [75, 75, 75, 75]),
            "Sit": ClipData(row: 3, frames: 4, loop: true, durationsMs: [520, 520, 520, 520]),
            "Sleep": ClipData(row: 4, frames: 4, loop: true, durationsMs: [620, 620, 620, 620]),
            "Jump": ClipData(row: 5, frames: 4, loop: false, durationsMs: [120, 120, 120, 120]),
            "Play": ClipData(row: 6, frames: 4, loop: true, durationsMs: [220, 160, 160, 280]),
            "Stretch": ClipData(row: 7, frames: 4, loop: false, durationsMs: [300, 620, 340, 280]),
            "EatingApproach": ClipData(row: 2, frames: 4, loop: true, durationsMs: [145, 145, 145, 145]),
            "EatingBite": ClipData(row: 8, frames: 4, loop: true, durationsMs: [175, 175, 175, 175]),
            "LickGround": ClipData(row: 11, frames: 4, loop: true, durationsMs: [165, 165, 165, 165]),
            "ButterflyHunt": ClipData(row: 2, frames: 4, loop: true, durationsMs: [90, 90, 90, 90])
        ]
    }

    init?() {
        guard let manifestURL = Self.findResource(name: "animations", ext: "json"),
              let sheetURL = Self.findResource(name: "frenchie_sheet", ext: "png"),
              let manifestData = try? Data(contentsOf: manifestURL),
              let manifest = try? JSONDecoder().decode(AnimationManifest.self, from: manifestData),
              let sheetNSImage = NSImage(contentsOf: sheetURL),
              let sheetCG = sheetNSImage.cgImage(forProposedRect: nil, context: nil, hints: nil)
        else {
            return nil
        }

        self.rows = max(1, manifest.rows)
        self.cols = max(1, manifest.cols)
        for entry in manifest.clips {
            self.clips[entry.Key] = entry.Value
        }

        sliceAndNormalize(sheet: sheetCG)
    }

    private static func findResource(name: String, ext: String) -> URL? {
        if let url = Bundle.main.url(forResource: name, withExtension: ext) {
            return url
        }
        let cwdURL = URL(fileURLWithPath: FileManager.default.currentDirectoryPath)
            .appendingPathComponent("\(name).\(ext)")
        if FileManager.default.fileExists(atPath: cwdURL.path) {
            return cwdURL
        }
        return nil
    }

    private func sliceAndNormalize(sheet: CGImage) {
        let cellW = sheet.width / cols
        let cellH = sheet.height / rows

        var trimmedCells: [[CGImage?]] = Array(repeating: Array(repeating: nil, count: cols), count: rows)
        var maxTrimW = 1
        var maxTrimH = 1

        for r in 0..<rows {
            for c in 0..<cols {
                let rect = CGRect(x: c * cellW, y: r * cellH, width: cellW, height: cellH)
                guard let cropped = sheet.cropping(to: rect) else { continue }
                if let bounds = nonTransparentBounds(of: cropped),
                   let trimmed = cropped.cropping(to: bounds) {
                    trimmedCells[r][c] = trimmed
                    maxTrimW = max(maxTrimW, trimmed.width)
                    maxTrimH = max(maxTrimH, trimmed.height)
                } else {
                    trimmedCells[r][c] = cropped
                    maxTrimW = max(maxTrimW, cropped.width)
                    maxTrimH = max(maxTrimH, cropped.height)
                }
            }
        }

        let targetHeight: CGFloat = 124.0
        let aspect = CGFloat(maxTrimW) / CGFloat(maxTrimH)
        let targetWidth = round(targetHeight * aspect)
        self.frameSize = CGSize(width: targetWidth, height: targetHeight)
        let scale = targetHeight / CGFloat(maxTrimH)

        if rows > 4, let sleepCell = trimmedCells[4][0] {
            hasBuiltInSleepBed = detectOrangeBed(in: sleepCell)
        }

        for r in 0..<rows {
            var rList: [NSImage] = []
            var lList: [NSImage] = []
            for c in 0..<cols {
                guard let trimmed = trimmedCells[r][c] else { continue }
                let rightImg = renderNSImage(from: trimmed, canvasSize: frameSize, scale: scale, flippedHorizontal: false)
                let leftImg = renderNSImage(from: trimmed, canvasSize: frameSize, scale: scale, flippedHorizontal: true)
                rList.append(rightImg)
                lList.append(leftImg)
            }
            rightFrames[r] = rList
            leftFrames[r] = lList
        }
    }

    private func detectOrangeBed(in image: CGImage) -> Bool {
        let w = image.width
        let h = image.height
        let bytesPerRow = w * 4
        var pixels = [UInt8](repeating: 0, count: h * bytesPerRow)
        guard let ctx = CGContext(
            data: &pixels,
            width: w,
            height: h,
            bitsPerComponent: 8,
            bytesPerRow: bytesPerRow,
            space: CGColorSpaceCreateDeviceRGB(),
            bitmapInfo: CGImageAlphaInfo.premultipliedLast.rawValue
        ) else { return false }

        ctx.draw(image, in: CGRect(x: 0, y: 0, width: w, height: h))
        var opaqueCount = 0
        var orangeCount = 0
        for y in 0..<h {
            let rowOffset = y * bytesPerRow
            for x in 0..<w {
                let idx = rowOffset + x * 4
                let a = pixels[idx + 3]
                if a < 128 { continue }
                opaqueCount += 1
                let r = Int(pixels[idx])
                let g = Int(pixels[idx + 1])
                let b = Int(pixels[idx + 2])
                if r >= 175 && g >= 70 && g <= 190 && b <= 95 && (r - b) >= 85 {
                    orangeCount += 1
                }
            }
        }
        return opaqueCount > 0 && orangeCount > 60 && (orangeCount * 100 / opaqueCount) >= 4
    }

    private func nonTransparentBounds(of image: CGImage) -> CGRect? {
        let w = image.width
        let h = image.height
        let bytesPerRow = w * 4
        var pixels = [UInt8](repeating: 0, count: h * bytesPerRow)
        guard let ctx = CGContext(
            data: &pixels,
            width: w,
            height: h,
            bitsPerComponent: 8,
            bytesPerRow: bytesPerRow,
            space: CGColorSpaceCreateDeviceRGB(),
            bitmapInfo: CGImageAlphaInfo.premultipliedLast.rawValue
        ) else { return nil }

        ctx.draw(image, in: CGRect(x: 0, y: 0, width: w, height: h))

        var minX = w, minY = h, maxX = -1, maxY = -1
        for y in 0..<h {
            let rowOffset = y * bytesPerRow
            for x in 0..<w {
                let alpha = pixels[rowOffset + x * 4 + 3]
                if alpha > 12 {
                    if x < minX { minX = x }
                    if x > maxX { maxX = x }
                    if y < minY { minY = y }
                    if y > maxY { maxY = y }
                }
            }
        }

        guard maxX >= minX && maxY >= minY else { return nil }
        return CGRect(x: minX, y: minY, width: maxX - minX + 1, height: maxY - minY + 1)
    }

    private func renderNSImage(from cgImage: CGImage, canvasSize: CGSize, scale: CGFloat, flippedHorizontal: Bool) -> NSImage {
        let img = NSImage(size: canvasSize)
        img.lockFocus()
        if let ctx = NSGraphicsContext.current?.cgContext {
            ctx.interpolationQuality = .none
            let drawW = CGFloat(cgImage.width) * scale
            let drawH = CGFloat(cgImage.height) * scale
            let drawX = (canvasSize.width - drawW) * 0.5
            let drawY: CGFloat = 0
            if flippedHorizontal {
                ctx.translateBy(x: canvasSize.width, y: 0)
                ctx.scaleBy(x: -1, y: 1)
            }
            ctx.draw(cgImage, in: CGRect(x: drawX, y: drawY, width: drawW, height: drawH))
        }
        img.unlockFocus()
        return img
    }

    func clip(for key: String) -> ClipData {
        return clips[key] ?? clips["Idle"] ?? ClipData(row: 0, frames: 4, loop: true, durationsMs: [400, 400, 400, 400])
    }

    func frame(clipKey: String, frameIndex: Int, facingRight: Bool) -> NSImage? {
        let c = clip(for: clipKey)
        let list = facingRight ? rightFrames[c.row] : leftFrames[c.row]
        guard let frames = list, !frames.isEmpty else { return nil }
        let idx = max(0, frameIndex % frames.count)
        return frames[idx]
    }

    func menuBarIcon() -> NSImage? {
        guard let base = frame(clipKey: "Idle", frameIndex: 0, facingRight: true) else { return nil }
        let iconSize = NSSize(width: 20, height: 20)
        let icon = NSImage(size: iconSize)
        icon.lockFocus()
        base.draw(in: NSRect(origin: .zero, size: iconSize),
                  from: NSRect(origin: .zero, size: base.size),
                  operation: .sourceOver,
                  fraction: 1.0)
        icon.unlockFocus()
        icon.isTemplate = false
        return icon
    }
}
