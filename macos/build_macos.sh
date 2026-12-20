#!/usr/bin/env bash
set -euo pipefail

ROOT_DIR="$(cd "$(dirname "$0")/.." && pwd)"
MACOS_DIR="$ROOT_DIR/macos"
DIST_DIR="$MACOS_DIR/dist"
APP_NAME="MiniFilip"
APP_BUNDLE="$DIST_DIR/$APP_NAME.app"
BUILD_TMP="$MACOS_DIR/.build_tmp"

rm -rf "$DIST_DIR" "$BUILD_TMP"
mkdir -p "$DIST_DIR" "$BUILD_TMP" "$APP_BUNDLE/Contents/MacOS" "$APP_BUNDLE/Contents/Resources"

SOURCES=("$MACOS_DIR/Sources/"*.swift)

echo "Compiling arm64..."
swiftc -O -target arm64-apple-macosx12.0 -framework Cocoa -framework CoreGraphics -framework CoreAudio \
  -o "$BUILD_TMP/${APP_NAME}_arm64" "${SOURCES[@]}"

echo "Compiling x86_64..."
swiftc -O -target x86_64-apple-macosx12.0 -framework Cocoa -framework CoreGraphics -framework CoreAudio \
  -o "$BUILD_TMP/${APP_NAME}_x86_64" "${SOURCES[@]}"

echo "Creating Universal Binary..."
lipo -create \
  "$BUILD_TMP/${APP_NAME}_arm64" \
  "$BUILD_TMP/${APP_NAME}_x86_64" \
  -output "$APP_BUNDLE/Contents/MacOS/$APP_NAME"
chmod +x "$APP_BUNDLE/Contents/MacOS/$APP_NAME"

echo "Copying resources..."
cp "$ROOT_DIR/frenchie_sheet.png" "$APP_BUNDLE/Contents/Resources/frenchie_sheet.png"
cp "$ROOT_DIR/animations.json" "$APP_BUNDLE/Contents/Resources/animations.json"
cp "$ROOT_DIR/balance.json" "$APP_BUNDLE/Contents/Resources/balance.json"

echo "Generating AppIcon.icns from sprite sheet..."
ICONSET="$BUILD_TMP/AppIcon.iconset"
mkdir -p "$ICONSET"
BASE_PNG="$BUILD_TMP/icon_1024.png"

swift - "$ROOT_DIR/frenchie_sheet.png" "$BASE_PNG" <<'SWIFT'
import AppKit
import CoreGraphics

let args = CommandLine.arguments
let srcURL = URL(fileURLWithPath: args[1])
let dstURL = URL(fileURLWithPath: args[2])

guard let nsImg = NSImage(contentsOf: srcURL),
      let cgImg = nsImg.cgImage(forProposedRect: nil, context: nil, hints: nil) else {
    fatalError("Failed to load sprite sheet")
}
let cellW = cgImg.width / 4
let cellH = cgImg.height / 18
guard let cell = cgImg.cropping(to: CGRect(x: 0, y: 0, width: cellW, height: cellH)) else {
    fatalError("Failed to crop icon cell")
}

let size = 1024
let rep = NSBitmapImageRep(
    bitmapDataPlanes: nil,
    pixelsWide: size,
    pixelsHigh: size,
    bitsPerSample: 8,
    samplesPerPixel: 4,
    hasAlpha: true,
    isPlanar: false,
    colorSpaceName: .deviceRGB,
    bytesPerRow: 0,
    bitsPerPixel: 0
)!
NSGraphicsContext.saveGraphicsState()
NSGraphicsContext.current = NSGraphicsContext(bitmapImageRep: rep)
NSColor.clear.setFill()
NSRect(x: 0, y: 0, width: size, height: size).fill()
if let ctx = NSGraphicsContext.current?.cgContext {
    ctx.interpolationQuality = .high
    let pad: CGFloat = 90
    ctx.draw(cell, in: CGRect(x: pad, y: pad, width: CGFloat(size) - pad * 2, height: CGFloat(size) - pad * 2))
}
NSGraphicsContext.restoreGraphicsState()
try! rep.representation(using: .png, properties: [:])!.write(to: dstURL)
SWIFT

sips -z 16 16     "$BASE_PNG" --out "$ICONSET/icon_16x16.png" >/dev/null
sips -z 32 32     "$BASE_PNG" --out "$ICONSET/icon_16x16@2x.png" >/dev/null
sips -z 32 32     "$BASE_PNG" --out "$ICONSET/icon_32x32.png" >/dev/null
sips -z 64 64     "$BASE_PNG" --out "$ICONSET/icon_32x32@2x.png" >/dev/null
sips -z 128 128   "$BASE_PNG" --out "$ICONSET/icon_128x128.png" >/dev/null
sips -z 256 256   "$BASE_PNG" --out "$ICONSET/icon_128x128@2x.png" >/dev/null
sips -z 256 256   "$BASE_PNG" --out "$ICONSET/icon_256x256.png" >/dev/null
sips -z 512 512   "$BASE_PNG" --out "$ICONSET/icon_256x256@2x.png" >/dev/null
sips -z 512 512   "$BASE_PNG" --out "$ICONSET/icon_512x512.png" >/dev/null
cp "$BASE_PNG"                      "$ICONSET/icon_512x512@2x.png"
iconutil -c icns "$ICONSET" -o "$APP_BUNDLE/Contents/Resources/AppIcon.icns"

APP_VERSION="$(sed -n 's/.*AssemblyVersion("\([0-9]*\.[0-9]*\.[0-9]*\).*/\1/p' "$ROOT_DIR/AssemblyInfo.cs" | head -n 1)"
if [ -z "$APP_VERSION" ]; then APP_VERSION="1.3.0"; fi
echo "Bundle version: $APP_VERSION"

cat > "$APP_BUNDLE/Contents/Info.plist" <<PLIST
<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0">
<dict>
    <key>CFBundleName</key>
    <string>Mini Filip</string>
    <key>CFBundleDisplayName</key>
    <string>Mini Filip</string>
    <key>CFBundleIdentifier</key>
    <string>com.minifilip.pet</string>
    <key>CFBundleVersion</key>
    <string>${APP_VERSION}</string>
    <key>CFBundleShortVersionString</key>
    <string>${APP_VERSION}</string>
    <key>CFBundlePackageType</key>
    <string>APPL</string>
    <key>CFBundleExecutable</key>
    <string>MiniFilip</string>
    <key>CFBundleIconFile</key>
    <string>AppIcon</string>
    <key>LSMinimumSystemVersion</key>
    <string>12.0</string>
    <key>LSUIElement</key>
    <true/>
    <key>NSHighResolutionCapable</key>
    <true/>
</dict>
</plist>
PLIST

echo "Ad-hoc signing app..."
codesign --force --deep --sign - "$APP_BUNDLE"

echo "Packaging MiniFilip.dmg..."
DMG_STAGING="$BUILD_TMP/dmg_staging"
mkdir -p "$DMG_STAGING"
cp -R "$APP_BUNDLE" "$DMG_STAGING/"
ln -s /Applications "$DMG_STAGING/Applications"

cat > "$DMG_STAGING/ЯК ЗАПУСТИТИ.txt" <<'TXT'
Міні Філіп для MacBook
======================

1. Перетягніть MiniFilip.app у папку Applications (Програми).
2. Відкрийте MiniFilip з Applications.

Якщо macOS покаже попередження "Неможливо відкрити, оскільки розробника не перевірено":
  1) Натисніть "Готово" (Done) або "OK".
  2) Відкрийте "Системні параметри" (System Settings) -> "Конфіденційність і безпека" (Privacy & Security).
  3) Прокрутіть униз і натисніть "Все одно відкрити" (Open Anyway) біля MiniFilip.
  4) Введіть пароль Mac — і далі програма відкриватиметься одразу одним кліком!

Керування:
• Правий клік по Філіпу або іконка у верхній панелі меню — іграшки, їжа, дії та налаштування.
• Клік — погладити, подвійний клік — радісний стрибок, перетягування — перенести по екрану.

Автозапуск (щоб Філіп з'являвся сам при ввімкненні Mac):
• У меню Філіпа: Налаштування -> Запускати разом із macOS.
• Або через систему: Системні параметри -> Загальні -> Елементи входу -> "+" -> вибрати MiniFilip з Applications.
TXT

hdiutil create \
  -volname "Mini Filip" \
  -srcfolder "$DMG_STAGING" \
  -ov -format UDZO \
  "$DIST_DIR/$APP_NAME.dmg"

rm -rf "$BUILD_TMP"
echo "Done: $DIST_DIR/$APP_NAME.dmg"
