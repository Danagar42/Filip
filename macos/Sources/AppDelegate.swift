import AppKit
import CoreAudio

final class AppDelegate: NSObject, NSApplicationDelegate, NSMenuDelegate {
    private var statusItem: NSStatusItem!
    private var overlayWindow: OverlayWindow!
    private var overlayView: WorldOverlayView!
    private var bedHitWindow: PropHitWindow!
    private var foodHitWindow: PropHitWindow!
    private var waterHitWindow: PropHitWindow!
    private var petWindow: PetWindow!
    private var petView: PetCanvasView!

    private var engine: PetEngine!
    private let weatherService = WeatherService()
    private let updateChecker = UpdateChecker()
    private var cityPickerWindow: CityPickerWindow?
    private var weatherTimer: Timer?
    private var timer: Timer?
    private var currentTimerInterval: TimeInterval = 1.0 / 30.0
    private var activeScreen: NSScreen?
    private var callCheckAccum: Double = 0
    private var callCheckInFlight: Bool = false
    private var appearanceCheckAccum: Double = 0
    private var lastTick: TimeInterval = ProcessInfo.processInfo.systemUptime
    private var escMonitor: Any?
    private var lastPetRenderHash: Int = 0
    private var lastOverlayRenderHash: Int = 0

    func applicationDidFinishLaunching(_ notification: Notification) {
        guard let atlas = SpriteAtlas() else {
            let alert = NSAlert()
            alert.messageText = Strings.petName
            alert.informativeText = "Could not load frenchie_sheet.png or animations.json from app bundle."
            alert.runModal()
            NSApp.terminate(nil)
            return
        }

        activeScreen = NSScreen.screens.first ?? NSScreen.main
        let screenFrame = activeScreen?.visibleFrame ?? NSRect(x: 0, y: 0, width: 1280, height: 800)
        engine = PetEngine(atlas: atlas, initialScreen: screenFrame)
        engine.isDarkAppearance = NSApp.effectiveAppearance.bestMatch(from: [.darkAqua, .aqua]) == .darkAqua

        overlayWindow = OverlayWindow(screenFrame: screenFrame)
        overlayView = WorldOverlayView(frame: NSRect(origin: .zero, size: screenFrame.size), engine: engine)
        overlayView.onBedClicked = { [weak self] in
            guard let self = self else { return }
            self.engine.toggleQuietMode(screen: self.currentScreen)
        }
        overlayView.onFoodBowlClicked = { [weak self] in
            guard let self = self else { return }
            self.engine.feedNow(screen: self.currentScreen)
        }
        overlayView.onWaterBowlClicked = { [weak self] in
            guard let self = self else { return }
            self.engine.triggerAction(.drinking, screen: self.currentScreen)
        }
        overlayWindow.contentView = overlayView
        overlayWindow.orderFrontRegardless()

        bedHitWindow = PropHitWindow(rect: WorldOverlayView.bedRect(in: screenFrame, engine: engine))
        bedHitWindow.onClicked = { [weak self] in
            guard let self = self else { return }
            self.engine.toggleQuietMode(screen: self.currentScreen)
        }
        foodHitWindow = PropHitWindow(rect: WorldOverlayView.foodBowlRect(in: screenFrame, engine: engine))
        foodHitWindow.onClicked = { [weak self] in
            guard let self = self else { return }
            self.engine.feedNow(screen: self.currentScreen)
        }
        waterHitWindow = PropHitWindow(rect: WorldOverlayView.waterBowlRect(in: screenFrame, engine: engine))
        waterHitWindow.onClicked = { [weak self] in
            guard let self = self else { return }
            self.engine.triggerAction(.drinking, screen: self.currentScreen)
        }
        syncPropHitWindows(screen: screenFrame)

        let petSize = engine.displaySize
        petWindow = PetWindow(size: petSize)
        petView = PetCanvasView(frame: NSRect(origin: .zero, size: petSize), engine: engine)
        petView.menuProvider = { [weak self] in self?.buildMenu() ?? NSMenu() }
        petWindow.contentView = petView
        petWindow.onEscapePressed = { [weak self] in
            self?.engine.stopLaser()
            self?.syncLaserEscMonitor()
        }
        syncPetWindowFrame()
        petWindow.orderFrontRegardless()

        // Menu Bar Icon
        statusItem = NSStatusBar.system.statusItem(withLength: NSStatusItem.squareLength)
        if let btn = statusItem.button {
            if let icon = atlas.menuBarIcon() {
                btn.image = icon
            } else {
                btn.title = "🐶"
            }
            btn.toolTip = Strings.petName
        }
        let statusMenu = NSMenu()
        statusMenu.delegate = self
        statusItem.menu = statusMenu

        // Global Esc monitor is attached only while laser pointer is active (syncLaserEscMonitor)
        NotificationCenter.default.addObserver(
            self,
            selector: #selector(screenParametersChanged),
            name: NSApplication.didChangeScreenParametersNotification,
            object: nil
        )

        lastTick = ProcessInfo.processInfo.systemUptime
        scheduleTimer(interval: 1.0 / 30.0)

        DispatchQueue.main.asyncAfter(deadline: .now() + 4.0) { [weak self] in
            self?.updateChecker.checkForUpdates(manual: false)
        }
        if engine.settings.autoWeather {
            refreshWeather(force: true)
        }
        let wt = Timer(timeInterval: 1800.0, repeats: true) { [weak self] _ in
            guard let self = self, self.engine.settings.autoWeather else { return }
            self.refreshWeather(force: false)
        }
        RunLoop.main.add(wt, forMode: .common)
        weatherTimer = wt
    }

    func applicationWillTerminate(_ notification: Notification) {
        engine?.needs.save()
        engine?.settings.save()
        timer?.invalidate()
        weatherTimer?.invalidate()
        if let m = escMonitor {
            NSEvent.removeMonitor(m)
            escMonitor = nil
        }
    }

    private func scheduleTimer(interval: TimeInterval) {
        if abs(interval - currentTimerInterval) < 0.002 && timer != nil { return }
        timer?.invalidate()
        currentTimerInterval = interval
        let t = Timer(timeInterval: interval, repeats: true) { [weak self] _ in
            self?.tick()
        }
        RunLoop.main.add(t, forMode: .common)
        timer = t
    }

    private func syncLaserEscMonitor() {
        if engine.laserActive && escMonitor == nil {
            escMonitor = NSEvent.addGlobalMonitorForEvents(matching: .keyDown) { [weak self] event in
                if event.keyCode == 53 {
                    DispatchQueue.main.async {
                        self?.engine.stopLaser()
                        self?.syncLaserEscMonitor()
                    }
                }
            }
        } else if !engine.laserActive, let m = escMonitor {
            NSEvent.removeMonitor(m)
            escMonitor = nil
        }
    }

    private func resolveActiveScreenFrame() -> NSRect {
        if let current = activeScreen, NSScreen.screens.contains(current) {
            return current.visibleFrame
        }
        activeScreen = NSScreen.screens.first ?? NSScreen.main
        return activeScreen?.visibleFrame ?? NSRect(x: 0, y: 0, width: 1280, height: 800)
    }

    @objc private func screenParametersChanged() {
        activeScreen = NSScreen.screens.first { s in
            s.visibleFrame.contains(engine.position)
        } ?? NSScreen.screens.first ?? NSScreen.main
        let screenFrame = resolveActiveScreenFrame()
        overlayWindow.setFrame(screenFrame, display: false)
        overlayView.frame = NSRect(origin: .zero, size: screenFrame.size)
        overlayView.needsDisplay = true
    }

    private func tick() {
        let now = ProcessInfo.processInfo.systemUptime
        let dt = max(0.001, now - lastTick)
        lastTick = now

        if engine.state == .dragging {
            let mouse = NSEvent.mouseLocation
            if let hit = NSScreen.screens.first(where: { $0.frame.contains(mouse) }), hit != activeScreen {
                activeScreen = hit
            }
        }

        let screen = resolveActiveScreenFrame()
        if overlayWindow.frame != screen {
            overlayWindow.setFrame(screen, display: false)
            overlayView.frame = NSRect(origin: .zero, size: screen.size)
            lastOverlayRenderHash = 0
        }

        let mouse = NSEvent.mouseLocation
        syncPropHitWindows(screen: screen)

        engine.update(dt: dt, screen: screen, mouse: mouse)
        syncLaserEscMonitor()

        appearanceCheckAccum += dt
        if appearanceCheckAccum >= 10.0 {
            appearanceCheckAccum = 0
            engine.isDarkAppearance = NSApp.effectiveAppearance.bestMatch(from: [.darkAqua, .aqua]) == .darkAqua
        }

        callCheckAccum += dt
        if callCheckAccum >= 2.5 {
            callCheckAccum = 0
            updateCallQuietState(screen: screen)
        }

        let isSleeping = (engine.state == .sleep || engine.state == .sleepFloor)
        let hasDynamicOverlay = !engine.particles.isEmpty
            || engine.activeToy != nil
            || engine.activeBug != nil
            || engine.balloon != nil
            || engine.tugRope != nil
            || engine.laserActive
            || engine.isRaining
            || engine.isSnowing
            || !engine.crumbs.isEmpty
            || engine.treasure != nil
        let isCalmState = (engine.state == .idle || engine.state == .sit)
        let desiredInterval: TimeInterval
        if isSleeping {
            desiredInterval = 1.0 / 15.0
        } else if isCalmState && !hasDynamicOverlay {
            desiredInterval = 1.0 / 10.0
        } else {
            desiredInterval = 1.0 / 30.0
        }
        scheduleTimer(interval: desiredInterval)

        syncPetWindowFrame()

        var petHash = Hasher()
        petHash.combine(engine.currentClipKey)
        petHash.combine(engine.frameIndex)
        petHash.combine(engine.facingRight)
        petHash.combine(Int(round(engine.position.x)))
        petHash.combine(Int(round(engine.position.y)))
        petHash.combine(Int(round(engine.digBurrowProgress * 100)))
        petHash.combine(engine.settings.thoughtBubbles)
        petHash.combine(engine.state)
        let newPetHash = petHash.finalize()
        if newPetHash != lastPetRenderHash {
            lastPetRenderHash = newPetHash
            petView.needsDisplay = true
        }

        var overlayHash = Hasher()
        overlayHash.combine(engine.settings.showBed)
        overlayHash.combine(engine.settings.showFoodBowl)
        overlayHash.combine(engine.settings.showWaterBowl)
        overlayHash.combine(engine.showUmbrella)
        overlayHash.combine(Double(engine.settings.scale))
        overlayHash.combine(engine.state == .sleep && engine.atlas.hasBuiltInSleepBed)
        overlayHash.combine(engine.particles.count)
        overlayHash.combine(engine.crumbs.count)
        overlayHash.combine(engine.activeToy != nil)
        overlayHash.combine(engine.activeBug != nil)
        overlayHash.combine(engine.balloon != nil)
        overlayHash.combine(engine.tugRope != nil)
        overlayHash.combine(engine.treasure != nil)
        overlayHash.combine(engine.laserActive)
        let newOverlayHash = overlayHash.finalize()
        if hasDynamicOverlay || newOverlayHash != lastOverlayRenderHash {
            lastOverlayRenderHash = newOverlayHash
            overlayView.needsDisplay = true
        }
    }

    private func syncPropHitWindows(screen: NSRect) {
        let showBed = engine.settings.showBed && !(engine.state == .sleep && engine.atlas.hasBuiltInSleepBed)
        updateHitWindow(bedHitWindow, visible: showBed, rect: WorldOverlayView.bedRect(in: screen, engine: engine))
        updateHitWindow(foodHitWindow, visible: engine.settings.showFoodBowl, rect: WorldOverlayView.foodBowlRect(in: screen, engine: engine))
        updateHitWindow(waterHitWindow, visible: engine.settings.showWaterBowl, rect: WorldOverlayView.waterBowlRect(in: screen, engine: engine))
    }

    private func updateHitWindow(_ win: PropHitWindow?, visible: Bool, rect: NSRect) {
        guard let win = win else { return }
        if !visible {
            if win.isVisible { win.orderOut(nil) }
            return
        }
        let target = rect.insetBy(dx: -4, dy: -4)
        if win.frame != target {
            win.setFrame(target, display: false)
        }
        if !win.isVisible {
            win.orderFrontRegardless()
        }
    }

    private func updateCallQuietState(screen: NSRect) {
        guard engine.settings.pauseInCalls else {
            engine.handleCallStateChanged(isActive: false, screen: screen)
            return
        }

        if callCheckInFlight { return }
        callCheckInFlight = true
        DispatchQueue.global(qos: .utility).async { [weak self] in
            guard let self = self else { return }
            let active = self.isMicrophoneInUse()
            DispatchQueue.main.async {
                self.callCheckInFlight = false
                self.engine.handleCallStateChanged(isActive: active, screen: self.currentScreen)
            }
        }
    }

    private func isMicrophoneInUse() -> Bool {
        var deviceID = AudioDeviceID(0)
        var size = UInt32(MemoryLayout<AudioDeviceID>.size)
        var address = AudioObjectPropertyAddress(
            mSelector: kAudioHardwarePropertyDefaultInputDevice,
            mScope: kAudioObjectPropertyScopeGlobal,
            mElement: kAudioObjectPropertyElementMain
        )
        let devStatus = AudioObjectGetPropertyData(
            AudioObjectID(kAudioObjectSystemObject),
            &address,
            0,
            nil,
            &size,
            &deviceID
        )
        guard devStatus == noErr, deviceID != kAudioObjectUnknown else {
            return false
        }

        var isRunning: UInt32 = 0
        var runSize = UInt32(MemoryLayout<UInt32>.size)
        var runAddress = AudioObjectPropertyAddress(
            mSelector: kAudioDevicePropertyDeviceIsRunningSomewhere,
            mScope: kAudioDevicePropertyScopeInput,
            mElement: kAudioObjectPropertyElementMain
        )
        let runStatus = AudioObjectGetPropertyData(
            deviceID,
            &runAddress,
            0,
            nil,
            &runSize,
            &isRunning
        )
        return runStatus == noErr && isRunning != 0
    }

    private func syncPetWindowFrame() {
        let size = engine.displaySize
        let origin = CGPoint(x: round(engine.position.x - size.width / 2), y: round(engine.position.y))
        let newFrame = NSRect(origin: origin, size: size)
        if petWindow.frame != newFrame {
            petWindow.setFrame(newFrame, display: false)
            petView.frame = NSRect(origin: .zero, size: size)
        }
    }

    // MARK: - NSMenuDelegate

    func menuNeedsUpdate(_ menu: NSMenu) {
        menu.removeAllItems()
        populateMenu(menu)
    }

    private func buildMenu() -> NSMenu {
        let m = NSMenu()
        populateMenu(m)
        return m
    }

    private func populateMenu(_ menu: NSMenu) {
        let statusStr = Strings.formatMenuStatus(
            hunger: engine.needs.hungerTag,
            energy: engine.needs.energyTag,
            social: engine.needs.socialTag
        )
        let header = NSMenuItem(title: statusStr, action: nil, keyEquivalent: "")
        header.isEnabled = false
        menu.addItem(header)

        let bondItem = NSMenuItem(title: Strings.formatBondStatus(bondLabel: engine.needs.bondLabel), action: nil, keyEquivalent: "")
        bondItem.isEnabled = false
        menu.addItem(bondItem)

        menu.addItem(.separator())

        let quietItem = NSMenuItem(
            title: engine.quietMode ? Strings.menuWakeUp : Strings.menuQuietSleep,
            action: #selector(toggleQuiet),
            keyEquivalent: ""
        )
        quietItem.target = self
        quietItem.state = engine.quietMode ? .on : .off
        menu.addItem(quietItem)

        let chaseItem = NSMenuItem(title: Strings.menuChaseCursor, action: #selector(toggleChaseCursor), keyEquivalent: "")
        chaseItem.target = self
        chaseItem.state = engine.settings.chaseCursor ? .on : .off
        menu.addItem(chaseItem)

        menu.addItem(.separator())

        // Bed, Toys & Food submenu
        let toysItem = NSMenuItem(title: Strings.menuBedToysFood, action: nil, keyEquivalent: "")
        let toysMenu = NSMenu()
        addToggleItem(to: toysMenu, title: Strings.menuOrangeBed, checked: engine.settings.showBed, action: #selector(toggleBed))
        addToggleItem(to: toysMenu, title: Strings.menuFoodBowl, checked: engine.settings.showFoodBowl, action: #selector(toggleFoodBowl))
        addToggleItem(to: toysMenu, title: Strings.menuWaterBowl, checked: engine.settings.showWaterBowl, action: #selector(toggleWaterBowl))
        addToggleItem(to: toysMenu, title: Strings.menuRainUmbrella, checked: engine.showUmbrella, action: #selector(toggleUmbrella))
        toysMenu.addItem(.separator())
        addActionItem(to: toysMenu, title: Strings.menuFeedNow, action: #selector(feedNow))
        toysMenu.addItem(.separator())
        addActionItem(to: toysMenu, title: Strings.menuSpawnBalloon, action: #selector(spawnBalloon))
        addActionItem(to: toysMenu, title: Strings.menuThrowBall, action: #selector(throwBall))
        addActionItem(to: toysMenu, title: Strings.menuThrowBone, action: #selector(throwBone))
        addActionItem(to: toysMenu, title: Strings.menuSpawnButterfly, action: #selector(spawnButterfly))
        addActionItem(to: toysMenu, title: Strings.menuSpawnFirefly, action: #selector(spawnFirefly))
        addActionItem(to: toysMenu, title: Strings.menuTugOfWar, action: #selector(startTugOfWar))
        addToggleItem(to: toysMenu, title: Strings.menuLaserPointer, checked: engine.laserActive, action: #selector(toggleLaser))
        toysMenu.addItem(.separator())
        addActionItem(to: toysMenu, title: Strings.menuClearToys, action: #selector(clearToys))
        toysItem.submenu = toysMenu
        menu.addItem(toysItem)

        // Trigger Action submenu
        let actItem = NSMenuItem(title: Strings.menuTriggerAction, action: nil, keyEquivalent: "")
        let actMenu = NSMenu()
        let actions: [(String, PetState)] = [
            (Strings.actionWalk, .walk),
            (Strings.actionSit, .sit),
            (Strings.actionSleep, .sleep),
            (Strings.actionPlay, .play),
            (Strings.actionStretch, .stretch),
            (Strings.actionYawn, .yawn),
            (Strings.actionEarScratch, .earScratch),
            (Strings.actionBellyRoll, .bellyRoll),
            (Strings.actionJump, .jump),
            (Strings.actionZoomies, .zoomies),
            (Strings.actionDig, .digging),
            (Strings.actionSniff, .sniffing),
            (Strings.actionPant, .panting),
            (Strings.actionDizzy, .dizzy)
        ]
        for (title, st) in actions {
            let item = NSMenuItem(title: title, action: #selector(triggerAction(_:)), keyEquivalent: "")
            item.target = self
            item.representedObject = st.rawValue
            actMenu.addItem(item)
        }
        let digThroughItem = NSMenuItem(title: Strings.actionDigThrough, action: #selector(triggerDigThrough), keyEquivalent: "")
        digThroughItem.target = self
        actMenu.addItem(digThroughItem)
        actItem.submenu = actMenu
        menu.addItem(actItem)

        // Size submenu
        let sizeItem = NSMenuItem(title: Strings.menuSize, action: nil, keyEquivalent: "")
        let sizeMenu = NSMenu()
        for pct in [75, 100, 125, 150] {
            let scale = CGFloat(pct) / 100.0
            let item = NSMenuItem(title: "\(pct)%", action: #selector(setScale(_:)), keyEquivalent: "")
            item.target = self
            item.tag = pct
            item.state = abs(engine.settings.scale - scale) < 0.05 ? .on : .off
            sizeMenu.addItem(item)
        }
        sizeItem.submenu = sizeMenu
        menu.addItem(sizeItem)

        // Settings submenu
        let settingsItem = NSMenuItem(title: Strings.menuSettings, action: nil, keyEquivalent: "")
        let settingsMenu = NSMenu()
        addToggleItem(to: settingsMenu, title: Strings.optAutonomousLife, checked: engine.settings.autonomousLife, action: #selector(toggleAutonomous))
        addToggleItem(to: settingsMenu, title: Strings.optHotDay, checked: engine.settings.hotDayMode, action: #selector(toggleHotDay))
        let weatherTitle: String
        if engine.settings.autoWeather, let w = engine.weather {
            weatherTitle = Strings.formatAutoWeatherMenu(tempC: w.temperatureC, isRaining: w.isRaining, isSnowing: w.isSnowing)
        } else {
            weatherTitle = Strings.optAutoWeather
        }
        addToggleItem(to: settingsMenu, title: weatherTitle, checked: engine.settings.autoWeather, action: #selector(toggleAutoWeather))
        addActionItem(to: settingsMenu, title: Strings.optChooseCity, action: #selector(openCityPicker))
        addActionItem(to: settingsMenu, title: Strings.optRefreshLocation, action: #selector(refreshWeatherLocation))
        addToggleItem(to: settingsMenu, title: Strings.optThoughtBubbles, checked: engine.settings.thoughtBubbles, action: #selector(toggleThoughts))
        addToggleItem(to: settingsMenu, title: Strings.optPauseInCalls, checked: engine.settings.pauseInCalls, action: #selector(togglePauseInCalls))
        addToggleItem(to: settingsMenu, title: Strings.optStartup, checked: isStartupEnabled, action: #selector(toggleStartup))
        settingsMenu.addItem(.separator())
        addActionItem(to: settingsMenu, title: Strings.optLanguage, action: #selector(toggleLanguage))
        addActionItem(to: settingsMenu, title: Strings.menuCheckUpdates, action: #selector(checkForUpdates))
        settingsItem.submenu = settingsMenu
        menu.addItem(settingsItem)

        let pomoItem = NSMenuItem(title: engine.pomodoro.isActive ? "\(Strings.menuPomodoro) (\(engine.pomodoro.formatRemaining()))" : Strings.menuPomodoro, action: nil, keyEquivalent: "")
        let pomoMenu = NSMenu()
        addActionItem(to: pomoMenu, title: Strings.menuPomodoro25, action: #selector(startPomodoro25))
        addActionItem(to: pomoMenu, title: Strings.menuPomodoro50, action: #selector(startPomodoro50))
        addToggleItem(to: pomoMenu, title: Strings.menuPomodoroAutoRepeat, checked: engine.settings.pomodoroAutoRepeat, action: #selector(togglePomodoroAutoRepeat))
        pomoMenu.addItem(.separator())
        if engine.pomodoro.isActive {
            addActionItem(to: pomoMenu, title: Strings.menuPomodoroStop, action: #selector(stopPomodoro))
        }
        pomoItem.submenu = pomoMenu
        menu.addItem(pomoItem)

        menu.addItem(.separator())
        addActionItem(to: menu, title: Strings.menuHowToPlay, action: #selector(showHelp))
        addActionItem(to: menu, title: Strings.menuExit, action: #selector(quitApp))
    }

    private func addActionItem(to menu: NSMenu, title: String, action: Selector) {
        let item = NSMenuItem(title: title, action: action, keyEquivalent: "")
        item.target = self
        menu.addItem(item)
    }

    private func addToggleItem(to menu: NSMenu, title: String, checked: Bool, action: Selector) {
        let item = NSMenuItem(title: title, action: action, keyEquivalent: "")
        item.target = self
        item.state = checked ? .on : .off
        menu.addItem(item)
    }

    // MARK: - Menu Actions

    private var currentScreen: NSRect {
        resolveActiveScreenFrame()
    }

    @objc private func toggleQuiet() { engine.toggleQuietMode(screen: currentScreen) }
    @objc private func toggleChaseCursor() {
        engine.settings.chaseCursor.toggle()
        engine.settings.save()
    }
    @objc private func toggleBed() { engine.settings.showBed.toggle(); engine.settings.save() }
    @objc private func toggleFoodBowl() { engine.settings.showFoodBowl.toggle(); engine.settings.save() }
    @objc private func toggleWaterBowl() { engine.settings.showWaterBowl.toggle(); engine.settings.save() }
    @objc private func toggleUmbrella() { engine.toggleUmbrella() }
    @objc private func feedNow() { engine.feedNow(screen: currentScreen) }
    @objc private func spawnBalloon() { engine.spawnBalloon(screen: currentScreen) }
    @objc private func throwBall() { engine.throwToy(kind: .ball, screen: currentScreen) }
    @objc private func throwBone() { engine.throwToy(kind: .bone, screen: currentScreen) }
    @objc private func spawnButterfly() { engine.spawnBug(kind: .butterfly, screen: currentScreen) }
    @objc private func spawnFirefly() { engine.spawnBug(kind: .firefly, screen: currentScreen) }
    @objc private func startTugOfWar() { engine.startTugOfWar(screen: currentScreen, mouse: NSEvent.mouseLocation) }
    @objc private func toggleLaser() {
        engine.toggleLaser(mouse: NSEvent.mouseLocation)
        syncLaserEscMonitor()
    }
    @objc private func clearToys() { engine.clearToys() }

    private func refreshWeather(force: Bool) {
        weatherService.fetchIfNeeded(force: force) { [weak self] snap in
            self?.engine.applyWeather(snap)
        }
    }

    @objc private func triggerAction(_ sender: NSMenuItem) {
        guard let raw = sender.representedObject as? String, let st = PetState(rawValue: raw) else { return }
        engine.triggerAction(st, screen: currentScreen)
    }

    @objc private func triggerDigThrough() {
        engine.triggerDigThrough(screen: currentScreen)
    }

    @objc private func setScale(_ sender: NSMenuItem) {
        engine.settings.scale = CGFloat(sender.tag) / 100.0
        engine.settings.save()
        syncPetWindowFrame()
    }

    @objc private func toggleAutonomous() { engine.settings.autonomousLife.toggle(); engine.settings.save() }
    @objc private func toggleHotDay() { engine.settings.hotDayMode.toggle(); engine.settings.save() }
    @objc private func toggleAutoWeather() {
        engine.settings.autoWeather.toggle()
        engine.settings.save()
        if engine.settings.autoWeather {
            refreshWeather(force: true)
        }
    }
    @objc private func openCityPicker() {
        if let existing = cityPickerWindow {
            existing.makeKeyAndOrderFront(nil)
            NSApp.activate(ignoringOtherApps: true)
            return
        }
        let picker = CityPickerWindow(
            currentCity: weatherService.currentCityName,
            isManual: weatherService.isManualCity
        ) { [weak self] chosen in
            guard let self = self else { return }
            self.cityPickerWindow = nil
            if let city = chosen {
                self.weatherService.setManualCity(city)
            } else {
                self.weatherService.clearManualCity()
            }
            self.engine.settings.autoWeather = true
            self.engine.settings.save()
            self.refreshWeather(force: true)
        }
        cityPickerWindow = picker
        NSApp.activate(ignoringOtherApps: true)
        picker.makeKeyAndOrderFront(nil)
    }

    @objc private func refreshWeatherLocation() {
        weatherService.clearManualCity()
        if engine.settings.autoWeather {
            refreshWeather(force: true)
        }
    }
    @objc private func checkForUpdates() {
        updateChecker.checkForUpdates(manual: true)
    }
    @objc private func toggleThoughts() { engine.settings.thoughtBubbles.toggle(); engine.settings.save() }
    @objc private func togglePauseInCalls() { engine.settings.pauseInCalls.toggle(); engine.settings.save() }
    @objc private func startPomodoro25() {
        engine.pomodoro.start(workMinutes: 25, breakMinutes: 5, autoRepeat: engine.settings.pomodoroAutoRepeat)
        if !engine.quietMode { engine.toggleQuietMode(screen: currentScreen) }
    }
    @objc private func startPomodoro50() {
        engine.pomodoro.start(workMinutes: 50, breakMinutes: 10, autoRepeat: engine.settings.pomodoroAutoRepeat)
        if !engine.quietMode { engine.toggleQuietMode(screen: currentScreen) }
    }
    @objc private func togglePomodoroAutoRepeat() {
        engine.settings.pomodoroAutoRepeat.toggle()
        engine.pomodoro.autoRepeat = engine.settings.pomodoroAutoRepeat
        engine.settings.save()
    }
    @objc private func stopPomodoro() { engine.pomodoro.stop() }

    private var launchAgentURL: URL {
        FileManager.default.homeDirectoryForCurrentUser
            .appendingPathComponent("Library/LaunchAgents/com.minifilip.pet.plist")
    }

    private var isStartupEnabled: Bool {
        FileManager.default.fileExists(atPath: launchAgentURL.path)
    }

    @objc private func toggleStartup() {
        if isStartupEnabled {
            try? FileManager.default.removeItem(at: launchAgentURL)
        } else {
            let bundlePath = Bundle.main.bundlePath
            if bundlePath.hasPrefix("/Volumes/") || bundlePath.contains("/AppTranslocation/") {
                NSApp.activate(ignoringOtherApps: true)
                let alert = NSAlert()
                alert.messageText = Strings.startupMoveWarningTitle
                alert.informativeText = Strings.startupMoveWarningBody
                alert.runModal()
                return
            }
            let dir = launchAgentURL.deletingLastPathComponent()
            try? FileManager.default.createDirectory(at: dir, withIntermediateDirectories: true)
            let plist: [String: Any] = [
                "Label": "com.minifilip.pet",
                "ProgramArguments": ["/usr/bin/open", "-a", bundlePath],
                "RunAtLoad": true
            ]
            if let data = try? PropertyListSerialization.data(fromPropertyList: plist, format: .xml, options: 0) {
                try? data.write(to: launchAgentURL)
            }
        }
    }

    @objc private func toggleLanguage() { Strings.useEnglish.toggle() }

    @objc private func showHelp() {
        NSApp.activate(ignoringOtherApps: true)
        let alert = NSAlert()
        alert.messageText = Strings.helpTitle
        alert.informativeText = Strings.helpBody
        alert.icon = engine.atlas.frame(clipKey: "Idle", frameIndex: 0, facingRight: true)
        alert.runModal()
    }

    @objc private func quitApp() {
        NSApp.terminate(nil)
    }
}
