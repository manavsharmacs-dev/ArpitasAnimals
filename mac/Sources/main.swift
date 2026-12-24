import AppKit
import SwiftUI

/// The app: remembers who's out, runs the animals, the menu-bar icon and the picker window.
final class AppModel: NSObject, ObservableObject, NSApplicationDelegate {
    /// Opening the app again while it's running shows the picker.
    func applicationShouldHandleReopen(_ app: NSApplication, hasVisibleWindows: Bool) -> Bool { showPicker(select: nil); return false }

    static let maxOut = 5, maxPeople = 8         // the whole family, her best friends, Arpita and Manav, beside five animals
    private let busReturn = BusReturn(), rocket = RocketLaunch()

    @Published var out: [String] = []
    @Published var skins: [String: String] = [:]
    @Published var onTop = true
    @Published var selected = "olly"
    @Published var message: String?
    /// Who she's chatting with (Chat.swift).
    @Published var chatWith = ""
    let chat = MainActor.assumeIsolated { PetChat() }
    var chatWindow: NSWindow?
    var cottageWindow: NSWindow?
    @Published var sizes: [String: Double] = [:]

    private var pets: [Pet] = []
    private var windows: [ObjectIdentifier: PetWindow] = [:]
    private var timer: Timer?
    private var timerInterval: TimeInterval = 0
    private var lastTick = CACurrentMediaTime()
    private var statusItem: NSStatusItem!
    private var pickerWindow: NSWindow?
    private var oceanWindow: OceanWorldPanel?
    private var oceanControls: OceanControlPanel?
    let ocean: OceanWorldModel = {
        let o = OceanWorldModel(), d = UserDefaults.standard
        o.wonders.garden = min(Wonders.bloom, max(0, d.integer(forKey: "garden"))); o.wonders.watered = d.string(forKey: "gardenWatered") ?? ""
        o.wonders.pond.saved = d.string(forKey: "pond") ?? ""
        o.wonders.pond.changed = { [unowned o] in d.set(o.wonders.pond.saved, forKey: "pond") }
        o.wonders.changed = { [unowned o] in d.set(o.wonders.garden, forKey: "garden"); d.set(o.wonders.watered, forKey: "gardenWatered") }
        o.wonders.notes = { CottageVault.shared.opened?.lines["bottle"] ?? [] }
        return o
    }()
    private let defaults = UserDefaults.standard

    func start() {
        out = (defaults.stringArray(forKey: "out") ?? []).filter { Roster.find($0) != nil }
        skins = defaults.dictionary(forKey: "skins") as? [String: String] ?? [:]
        sizes = defaults.dictionary(forKey: "sizes") as? [String: Double] ?? [:]
        onTop = defaults.object(forKey: "onTop") as? Bool ?? true
        if !defaults.bool(forKey: "welcomed") {
            // First launch: a few friends come out to say hi in their habitats.
            out = ["olly", "zorro", "bruno", "quacky", "clover"].filter { Roster.find($0) != nil }
            defaults.set(true, forKey: "welcomed")
        }
        Family.nextOutfit = { [weak self] id in guard let s = self else { return }; let l = Family.looks(id); s.setSkin(id, l[((l.firstIndex(of: s.skin(id)) ?? 0) + 1) % l.count]) }
        Art.skinOf = { [weak self] id in self?.skins[id] ?? "default" }
        buildStatusItem()
        sync()
        scheduleTick(at: 1.0 / 30)
        DispatchQueue.main.async { self.showOceanWorld() }
        CottageVault.shared.openRemembered()
        Timer.scheduledTimer(withTimeInterval: 25, repeats: true) { [weak self] _ in self?.checkSpecialDay() }
    }

    private func save() {
        defaults.set(out, forKey: "out")
        defaults.set(skins, forKey: "skins")
        defaults.set(sizes, forKey: "sizes")
        defaults.set(onTop, forKey: "onTop")
    }

    func skin(_ id: String) -> String { skins[id] ?? "default" }
    func size(_ id: String) -> Double { sizes[id] ?? 1 }

    func setSize(_ id: String, _ value: Double) {
        sizes[id] = clamp(value, 0.6, 1.8)
        save()
        // Animals read their size live, here and in the world.
    }

    // MARK: who's out

    func isOut(_ id: String) -> Bool { out.contains(id) }

    func toggle(_ id: String) {
        let person = humans.contains(id)
        if let i = out.firstIndex(of: id) { if id == "arpit" { callBus() }; if id == "tierra" { callRocket() }; out.remove(at: i) }
        else if out.filter({ humans.contains($0) == person }).count >= (person ? AppModel.maxPeople : AppModel.maxOut) { message = "Only \(AppModel.maxOut) animals and \(AppModel.maxPeople) people can play at once. Put one away first!"; return }
        else { if id == "arpit" { busReturn.cancel() }; if id == "tierra" { rocket.cancel() }; out.append(id) }
        message = nil
        save(); sync()
    }

    func putEveryoneAway() { if out.contains("arpit") { callBus() }; if out.contains("tierra") { callRocket() }; out.removeAll(); save(); sync() }

    /// Arpit is called back: the bus picks him up from wherever he is. (Its own window has him from here on.)
    private func callBus() {
        let line = Personality.all["arpit"]?.lines["ride_home"]?.randomElement()
        if ocean.isActive {
            guard let panel = oceanWindow, let a = ocean.actors.first(where: { $0.pet.info.id == "arpit" }) else { return }
            let o = panel.frame.origin, y = a.place == .land ? ocean.ground(a.lane) + a.pet.y : ocean.center(a).y - 54 * a.pet.scale
            if busReturn.start(feet: CGPoint(x: o.x + a.pet.x, y: o.y + y), scale: a.pet.scale, line: line) { ocean.goodbye(x: a.pet.x) }
        } else if let p = pets.first(where: { $0.info.id == "arpit" && !$0.done && $0.activityNow != .leaving }) {
            if busReturn.start(feet: CGPoint(x: p.x, y: p.y), scale: p.scale, line: line) { p.done = true; windows[ObjectIdentifier(p)]?.orderOut(nil) }
        }
    }

    /// Tierra goes home by rocketship, from wherever she is.
    private func callRocket() {
        let line = Personality.all["tierra"]?.lines["ride_home"]?.randomElement()
        if ocean.isActive {
            guard let panel = oceanWindow, let a = ocean.actors.first(where: { $0.pet.info.id == "tierra" }) else { return }
            let o = panel.frame.origin, y = a.place == .land ? ocean.ground(a.lane) + a.pet.y : ocean.center(a).y - 54 * a.pet.scale
            rocket.start(feet: CGPoint(x: o.x + a.pet.x, y: o.y + y), scale: a.pet.scale, line: line)
            if rocket.active { ocean.goodbye(x: a.pet.x, leaving: "tierra") }
        } else if let p = pets.first(where: { $0.info.id == "tierra" && !$0.done && $0.activityNow != .leaving }) {
            rocket.start(feet: CGPoint(x: p.x, y: p.y), scale: p.scale, line: line)
            if rocket.active { p.done = true; windows[ObjectIdentifier(p)]?.orderOut(nil) }
        }
    }

    func setSkin(_ id: String, _ s: String) {
        skins[id] = s
        save()
        for p in pets where p.info.id == id { p.sprites = Art.get(id) }
        ocean.reloadArt(id)
    }

    func setOnTop(_ v: Bool) {
        onTop = v
        save()
        for w in windows.values { w.setOnTop(v) }
        buildStatusItem()
    }

    private func world() -> World {
        let screen = NSScreen.main ?? NSScreen.screens[0]
        let vf = screen.visibleFrame
        return World(minX: vf.minX, maxX: vf.maxX, maxY: vf.maxY, floorY: vf.minY, cursor: NSEvent.mouseLocation, now: CACurrentMediaTime(), pets: pets)
    }

    /// Makes the desktop match `out`.
    func sync() {
        let w = world()
        for id in out where !pets.contains(where: { $0.info.id == id && $0.activityNow != .leaving }) {
            guard let info = Roster.find(id) else { continue }
            let x = CGFloat(rnd(Double(w.minX + 120), Double(max(w.minX + 121, w.maxX - 260))))
            let p = Pet(info: info, sprites: Art.get(id), x: x)
            p.size = { [weak self] in CGFloat(self?.size(id) ?? 1) }
            p.y = w.floorY
            pets.append(p)
            windows[ObjectIdentifier(p)] = PetWindow(pet: p, app: self)
        }
        for p in pets where !out.contains(p.info.id) && p.activityNow != .leaving { p.leave(w) }
        if ocean.isActive {
            // Their desktop selves are hidden, so there's no walking off to wait for.
            for p in pets where !out.contains(p.info.id) { windows.removeValue(forKey: ObjectIdentifier(p))?.orderOut(nil) }
            pets.removeAll { !out.contains($0.info.id) }
        }
        ocean.sync(ids: out, size: { [weak self] id in CGFloat(self?.size(id) ?? 1) })
    }

    private func tick() {
        let now = CACurrentMediaTime()
        let dt = min(0.25, now - lastTick)
        lastTick = now
        busReturn.tick(dt); rocket.tick(dt)
        if ocean.isActive { tickOcean(dt); return }
        var w = world()
        w.pets = pets
        var remaining = dt
        while remaining > 1e-6 {
            let s = min(remaining, 1.0 / 30)
            for p in pets { p.update(s, w) }
            remaining -= s
        }
        for p in pets {
            let id = ObjectIdentifier(p)
            if p.done { windows[id]?.orderOut(nil); windows[id] = nil } else { windows[id]?.render() }
        }
        pets.removeAll { $0.done }
        let nextInterval: TimeInterval = busReturn.active || rocket.active || pets.contains(where: \.wantsFast) ? 1.0 / 30 : 1.0 / 8
        if nextInterval != timerInterval { scheduleTick(at: nextInterval) }
    }

    private func tickOcean(_ dt: Double) {
        guard let panel = oceanWindow else { return }
        let origin = panel.frame.origin, mouse = NSEvent.mouseLocation
        let cursor = CGPoint(x: mouse.x - origin.x, y: mouse.y - origin.y)
        // Re-fits itself if the Dock is shown, hidden or resized.
        if let screen = panel.screen ?? NSScreen.main { ocean.layout(size: panel.frame.size, dock: max(0, screen.visibleFrame.minY - screen.frame.minY)) }
        ocean.pack.mouseBusy = NSEvent.pressedMouseButtons != 0
        var remaining = dt
        while remaining > 1e-6 { let s = min(remaining, 1.0 / 30); ocean.tick(dt: s, cursor: cursor); remaining -= s }
        // Flooded = in front of the apps. Draining keeps it there until the water is back down.
        let front = ocean.underwater || ocean.flood > 0
        panel.place(front: front)
        for w in [pickerWindow, chatWindow] { w?.level = front ? NSWindow.Level(rawValue: NSWindow.Level.floating.rawValue + 1) : .normal }
        // On the desktop only the animals take clicks; underwater the sea does, not the apps hidden behind it.
        let ignore = !front && !ocean.wantsMouse(at: cursor)
        if panel.ignoresMouseEvents != ignore { panel.ignoresMouseEvents = ignore }
        let covered = !front && !panel.occlusionState.contains(.visible)
        let next: TimeInterval = busReturn.active || rocket.active ? 1.0 / 30 : covered ? 0.5 : ocean.wantsFast ? 1.0 / 30 : 1.0 / 10
        if next != timerInterval { scheduleTick(at: next) }
    }

    private func scheduleTick(at interval: TimeInterval) {
        timer?.invalidate()
        timerInterval = interval
        timer = Timer.scheduledTimer(withTimeInterval: interval, repeats: true) { [weak self] _ in self?.tick() }
        RunLoop.main.add(timer!, forMode: .common)
    }

    // MARK: menu bar

    private func buildStatusItem() {
        if statusItem == nil {
            statusItem = NSStatusBar.system.statusItem(withLength: NSStatusItem.variableLength)
            statusItem.button?.title = "🐾"
            statusItem.button?.toolTip = "Arpita's Animals"
        }
        let m = NSMenu()
        let open = NSMenuItem(title: "Choose animals…", action: #selector(menuOpen(_:)), keyEquivalent: "o"); open.target = self; m.addItem(open)
        let talk = NSMenuItem(title: "Chat…", action: #selector(menuChat(_:)), keyEquivalent: ""); talk.target = self; m.addItem(talk)
        let sea = NSMenuItem(title: ocean.isActive ? "Close the island" : "Open the island", action: #selector(menuOcean(_:)), keyEquivalent: ""); sea.target = self; m.addItem(sea)
        if ocean.isActive {
            let dive = NSMenuItem(title: ocean.underwater ? "Back up to the land" : "Go underwater", action: #selector(menuDive(_:)), keyEquivalent: ""); dive.target = self; m.addItem(dive)
            let place = NSMenuItem(title: "Place coral at a click…", action: #selector(menuCoral(_:)), keyEquivalent: ""); place.target = self; m.addItem(place)
            let grass = NSMenuItem(title: "Place sea grass at a click…", action: #selector(menuGrass(_:)), keyEquivalent: ""); grass.target = self; m.addItem(grass)
            let weed = NSMenuItem(title: "Place seaweed at a click…", action: #selector(menuWeed(_:)), keyEquivalent: ""); weed.target = self; m.addItem(weed)
        }
        if ocean.isActive && ocean.underwater {
            let party = NSMenuItem(title: "Everyone to the club!", action: #selector(menuParty(_:)), keyEquivalent: ""); party.target = self; m.addItem(party)
        }
        if ocean.isActive && !ocean.underwater {
            let treats = NSMenuItem(title: "Drop a treat", action: nil, keyEquivalent: ""), list = NSMenu()
            for f in TreatBook.foods {
                let i = NSMenuItem(title: f.capitalized, action: #selector(menuTreat(_:)), keyEquivalent: ""); i.target = self; i.representedObject = f
                if let c = Art.png("art/things/\(f).png") { i.image = NSImage(cgImage: c, size: NSSize(width: CGFloat(c.width) * 1.5, height: CGFloat(c.height) * 1.5)) }
                list.addItem(i)
            }
            treats.submenu = list; m.addItem(treats)
            let party = NSMenuItem(title: "Party!", action: #selector(menuParty(_:)), keyEquivalent: ""); party.target = self; m.addItem(party)
        }
        if CottageVault.shared.hasPack { let inside = NSMenuItem(title: "Inside your cottage…", action: #selector(menuCottage(_:)), keyEquivalent: ""); inside.target = self; m.addItem(inside) }
        let sun = NSMenuItem(title: "Sun and moon", action: nil, keyEquivalent: ""), suns = NSMenu()
        for (v, t) in [("real", "Like the real ones"), ("fast", "20 minutes each"), ("off", "Off")] {
            let i = NSMenuItem(title: t, action: #selector(menuSun(_:)), keyEquivalent: ""); i.target = self; i.representedObject = v; i.state = Season.skyMode == v ? .on : .off; suns.addItem(i)
        }
        sun.submenu = suns; m.addItem(sun)
        let sign = NSMenuItem(title: "Time and weather sign", action: #selector(menuSign(_:)), keyEquivalent: ""); sign.target = self; sign.state = SignArt.on ? .on : .off; m.addItem(sign)
        let town = NSMenuItem(title: Outside.shared.town.map { "Weather for \($0)…" } ?? "Choose a town for the weather…", action: #selector(menuTown(_:)), keyEquivalent: ""); town.target = self; m.addItem(town)
        let xmas = NSMenuItem(title: "Seasons and holidays", action: nil, keyEquivalent: ""), when = NSMenu()
        for (v, t) in [("auto", "Follow the calendar"), ("off", "Off")] + Seasons.names.map({ ($0.0, "Keep it " + $0.1) }) {
            if v == Seasons.names.first?.0 { when.addItem(.separator()) }
            let i = NSMenuItem(title: t, action: #selector(menuChristmas(_:)), keyEquivalent: ""); i.target = self; i.representedObject = v; i.state = Season.christmasMode == v ? .on : .off; when.addItem(i)
        }
        xmas.submenu = when; m.addItem(xmas)
        if ocean.isActive {
            let bird = NSMenuItem(title: "Birdhouse on your cottage", action: nil, keyEquivalent: ""), sub = NSMenu()
            for (v, t) in [("left", "On the left wall"), ("right", "On the right wall"), ("off", "None")] {
                let i = NSMenuItem(title: t, action: #selector(menuBirdhouse(_:)), keyEquivalent: ""); i.target = self; i.representedObject = v
                i.state = ocean.birdhouseSide == v ? .on : .off; sub.addItem(i)
            }
            bird.submenu = sub; m.addItem(bird)
        }
        m.addItem(.separator())
        let top = NSMenuItem(title: "Keep animals on top of apps", action: #selector(menuOnTop(_:)), keyEquivalent: ""); top.target = self
        top.state = onTop ? .on : .off; m.addItem(top)
        let away = NSMenuItem(title: "Put everyone away", action: #selector(menuAllAway(_:)), keyEquivalent: ""); away.target = self; m.addItem(away)
        m.addItem(.separator())
        let stop = NSMenuItem(title: "🛑 Kill switch — Stop Arpita’s Animals", action: #selector(menuStop(_:)), keyEquivalent: ""); stop.target = self; m.addItem(stop)
        m.addItem(withTitle: "Quit Arpita's Animals", action: #selector(NSApplication.terminate(_:)), keyEquivalent: "q")
        statusItem.menu = m
    }

    @objc func menuOpen(_ s: Any?) { showPicker(select: (s as? NSMenuItem)?.representedObject as? String) }
    @objc func menuBirdhouse(_ s: NSMenuItem) { if let v = s.representedObject as? String { ocean.birdhouseSide = v; buildStatusItem() } }
    @objc func menuTreat(_ s: NSMenuItem) { if let f = s.representedObject as? String { ocean.dropTreat(f) } }
    @objc func menuParty(_ s: Any?) { ocean.startParty() }
    @objc func menuSun(_ s: NSMenuItem) { if let v = s.representedObject as? String { Season.skyMode = v; buildStatusItem() } }
    @objc func menuSign(_ s: Any?) { SignArt.on.toggle(); ocean.layoutHomes(); buildStatusItem() }
    @objc func menuTown(_ s: Any?) {
        guard let typed = SignArt.askTown() else { return }
        Outside.shared.choose(typed) { [weak self] problem in
            self?.buildStatusItem()
            if let p = problem { let a = NSAlert(); a.messageText = p; a.window.level = NSWindow.Level(rawValue: NSWindow.Level.floating.rawValue + 2); a.runModal() }
        }
    }
    @objc func menuChristmas(_ s: NSMenuItem) { if let v = s.representedObject as? String { Season.christmasMode = v; buildStatusItem() } }
    @objc func menuOcean(_ s: Any?) { ocean.isActive ? hideOceanWorld() : showOceanWorld() }
    @objc func menuDive(_ s: Any?) { ocean.toggleDive(); buildStatusItem() }
    @objc func menuCoral(_ s: Any?) { ocean.chooseDecoration("coral") }
    @objc func menuGrass(_ s: Any?) { ocean.chooseDecoration("sea grass") }
    @objc func menuWeed(_ s: Any?) { ocean.chooseDecoration("seaweed") }
    @objc func menuStop(_ s: Any?) { stopNow() }
    @objc func menuOnTop(_ s: Any?) { setOnTop(!onTop) }
    @objc func menuAllAway(_ s: Any?) { putEveryoneAway() }
    @objc func menuPutAway(_ s: NSMenuItem) { if let id = s.representedObject as? String, isOut(id) { toggle(id) } }
    @objc func menuComeHere(_ s: NSMenuItem) {
        guard let id = s.representedObject as? String else { return }
        if ocean.isActive { ocean.callTo(id, x: NSEvent.mouseLocation.x - (oceanWindow?.frame.minX ?? 0)); return }
        for p in pets where p.info.id == id { p.callTo(NSEvent.mouseLocation.x) }
    }
    @objc func menuSkin(_ s: NSMenuItem) { if let a = s.representedObject as? [String], a.count == 2 { setSkin(a[0], a[1]) } }

    // MARK: picker window

    func showPicker(select: String?) {
        if let id = select { selected = id }
        if pickerWindow == nil {
            let w = NSWindow(contentRect: NSRect(x: 0, y: 0, width: 1000, height: 680), styleMask: [.titled, .closable, .miniaturizable], backing: .buffered, defer: false)
            w.title = "Arpita's Animals"
            w.isReleasedWhenClosed = false
            w.appearance = NSAppearance(named: .aqua)      // the picker is always cream, so its text must always be dark
            w.contentView = NSHostingView(rootView: PickerView(app: self))
            w.center()
            pickerWindow = w
        }
        NSApp.activate(ignoringOtherApps: true)
        pickerWindow?.makeKeyAndOrderFront(nil)
    }

    func showOceanWorld() {
        if oceanWindow == nil {
            let screen = NSScreen.main ?? NSScreen.screens[0]
            oceanWindow = OceanWorldPanel(screen: screen, world: ocean, app: self)
            oceanControls = OceanControlPanel(screen: screen, world: ocean, stop: { [weak self] in self?.stopNow() })
            // On the leash the dogs may tug the pointer along while she isn't moving it.
            ocean.pack.tug = { [weak self] x in
                guard let left = self?.oceanWindow?.frame.minX, let h = NSScreen.screens.first?.frame.height else { return }
                CGWarpMouseCursorPosition(CGPoint(x: left + x, y: h - NSEvent.mouseLocation.y))
                CGAssociateMouseAndMouseCursorPosition(1)
            }
            ocean.onChat = { [weak self] in self?.showChat(nil) }
            ocean.onSign = { [weak self] in DispatchQueue.main.async { self?.menuTown(nil) } }
            if CottageVault.shared.hasPack { ocean.onCottage = { [weak self] in DispatchQueue.main.async { self?.showCottage() } } }
            ocean.onInputModeChange = { [weak self] in self?.buildStatusItem() }
            ocean.onDiveChange = { [weak self] in self?.buildStatusItem(); self?.scheduleTick(at: 1.0 / 30) }
            NotificationCenter.default.addObserver(forName: NSApplication.didChangeScreenParametersNotification, object: nil, queue: .main) { [weak self] _ in
                guard let s = NSScreen.main else { return }
                self?.oceanWindow?.setFrame(s.frame, display: true)
                self?.oceanControls?.setFrame(OceanControlPanel.frame(on: s), display: true)
            }
        }
        ocean.isActive = true
        for w in windows.values { w.orderOut(nil) }
        tickOcean(1.0 / 30)
        oceanWindow?.orderFrontRegardless()
        oceanControls?.orderFrontRegardless()
        buildStatusItem()
    }

    func hideOceanWorld() {
        ocean.isActive = false
        ocean.chooseDecoration(nil)
        pickerWindow?.level = .normal
        oceanWindow?.orderOut(nil)
        oceanControls?.orderOut(nil)
        buildStatusItem()
    }

    func stopNow() {
        hideOceanWorld()
        NSApp.terminate(nil)
    }
}

// The app runs from the menu bar (no Dock icon), like the Windows version runs from the tray.
if CommandLine.arguments.contains("--selftest") {
    // Loads every animal's art and behaviour data, runs each for a simulated minute, and reports.
    var ok = true
    // The cottage: opens the same made-up pack as tests/CottageTests.cs, only with its phrase, and one it locked itself.
    let sample = Data(base64Encoded: "QUFDT1RUMQoAAAPoc3Nzc3Nzc3Nzc3Nzc3Nzc2lpaWlpaWlpaWlpaWlpaWkcpkJzwP1SLEXawMFaY6zoK+TtjviNphvcsAX+Qf5epxc5wU8GxwyD2p5hFtHjSVE/Jod4cExxGaYCgf9chh1nBCu4wvAgcds+3kE+cNDiF3gqsXxaLqlG6pj1i+5AgDk22/fOVouC+GdCl4gpopRmjUMekClahMtbpIfJtpzHnvledmIpWRN0ACAcWs+QEKSfUMsBDmc8Yq6SN9cJK7EUMnQH6VXIT009ezFYbxJJ4hEb/wZdaQ6XFqXL1UYZc8hEk7PXMHJVuQwLvZWe0NE3Z7ldeiaFOL32X6E67HxFmz8wxeuvIZ39rghVteaVJ9fgmNOqZ8w2FGLuxuDk1pWklzKxWq4WfOC1SXr0NKUidqYMQt7bF+RHmQS3Gl9HY+DGPR0vaBcTNQy9D7r0ILHWq8hZsCdFOkjQV1HuirsJ/GnCYtU0NP4o3rqhS8pmi6I64d8TLM3EuIzr5WUaNXRD5T1oJT7b7TOooGdM28CzPsDNl/yS53F1s9zAhmnoo04=")!
    let found = CottagePack.open(sample, CottagePack.key(sample, "  Purple otter, LANTERN   soup! ")), dec = Calendar.current.date(from: DateComponents(year: 2026, month: 12, day: 16, hour: 22))!
    let mine = found?.sealed("purple otter lantern soup").flatMap { CottagePack.open($0, CottagePack.key($0, "Purple Otter Lantern Soup")) }
    let cottage = found?.letter == "Hi \u{2764} there" && found?.photos.map { String(decoding: $0.jpeg, as: UTF8.self) } == ["one", "three"] && CottagePack.label(found?.photos[0].taken) == "August 21, 2025"
        && found?.coming(dec).map { "\($0.name) \($0.daysLeft(dec))" } == ["Your birthday 4", "Our anniversary 74"] && mine?.lines["quacky"] == ["Quack one", "Quack two", "Quack three"] && mine?.photos.count == 2 && mine?.letter == found?.letter
        && CottagePack.open(sample, CottagePack.key(sample, "purple otter lantern soap")) == nil
    print("\(cottage ? "ok " : "BAD") cottage"); ok = ok && cottage
    print("roster: \(Roster.all.count) animals, registry: \(Registry.all.count) specs")
    for info in Roster.all {
        let set = Art.get(info.id)
        let p = Pet(info: info, sprites: set, x: 600)
        var w = World(minX: 0, maxX: 1440, maxY: 900, floorY: 80, cursor: .zero, now: 0, pets: [p])
        var minX: CGFloat = .infinity, maxX: CGFloat = -.infinity
        for i in 0..<1800 { w.now = Double(i) / 30; p.update(1.0 / 30, w); minX = min(minX, p.x); maxX = max(maxX, p.x) }
        let good = !set.clips.isEmpty && set.has("idle") && minX >= 0 && maxX <= 1440
        if !humans.contains(info.id) && Art.skins(info.id).count != 5 { print("BAD \(info.id) should have 5 looks: \(Art.skins(info.id))"); ok = false }
        if !good { ok = false }
        print("\(good ? "ok " : "BAD") \(info.id): \(set.clips.count) clips, graph: \(p.spec?.graph != nil), skins: \(Art.skins(info.id).count), x \(Int(minX))..\(Int(maxX)), state \(p.state)")
    }
    print(ok ? "SELFTEST PASSED" : "SELFTEST FAILED")
    exit(ok ? 0 : 1)
}

if let i = CommandLine.arguments.firstIndex(of: "--worldtest") {
    // Plays the desktop world without a screen: checks the habitat rules on every step and saves pictures.
    // Usage: --worldtest [folder for the pictures]
    exit(WorldTest.run(folder: CommandLine.arguments.count > i + 1 ? CommandLine.arguments[i + 1] : nil))
}

let app = NSApplication.shared
let model = AppModel()
if let i = CommandLine.arguments.firstIndex(of: "--pickershots"), CommandLine.arguments.count > i + 1 {
    // Saves pictures of the picker with the Mac in dark mode (it must look the same as in light mode).
    let folder = CommandLine.arguments[i + 1]
    try? FileManager.default.createDirectory(atPath: folder, withIntermediateDirectories: true)
    app.appearance = NSAppearance(named: .darkAqua)
    model.out = ["zorro", "bruno", "arpita"]
    for (n, (id, tab)) in [("zorro", "About"), ("bruno", "Personality"), ("zorro", "Things to do"), ("arpita", "Looks"), ("quacky", "About"), ("arpita", "On the beach")].enumerated() {
        model.selected = id
        let view = NSHostingView(rootView: PickerView(app: model, tab: tab))
        view.frame = NSRect(x: 0, y: 0, width: 1000, height: 680)
        let w = NSWindow(contentRect: view.frame, styleMask: [.borderless], backing: .buffered, defer: false)
        w.contentView = view; view.layoutSubtreeIfNeeded()
        RunLoop.main.run(until: Date().addingTimeInterval(0.4))
        if let rep = view.bitmapImageRepForCachingDisplay(in: view.bounds) {
            view.cacheDisplay(in: view.bounds, to: rep)
            try? rep.representation(using: .png, properties: [:])?.write(to: URL(fileURLWithPath: "\(folder)/picker\(n)-\(id)-\(tab.replacingOccurrences(of: " ", with: "")).png"))
        }
    }
    exit(0)
}
if let i = CommandLine.arguments.firstIndex(of: "--cottageshots"), CommandLine.arguments.count > i + 1 { AppModel.cottageShots(CommandLine.arguments[i + 1]); exit(0) }
if let i = CommandLine.arguments.firstIndex(of: "--chattest"), CommandLine.arguments.count > i + 2 {
    // --chattest <stand-in server> <folder>: asks a few things and saves pictures of the chat.
    ChatBook.server = CommandLine.arguments[i + 1]
    let folder = CommandLine.arguments[i + 2], talk = model.chat, view = NSHostingView(rootView: ChatView(chat: talk, app: model))
    view.frame = NSRect(x: 0, y: 0, width: 720, height: 740)
    let w = NSWindow(contentRect: view.frame, styleMask: [.borderless], backing: .buffered, defer: false)
    w.appearance = NSAppearance(named: .aqua); w.contentView = view
    func wait(_ s: Double, _ done: () -> Bool = { false }) { let end = Date().addingTimeInterval(s); while Date() < end && !done() { RunLoop.main.run(until: Date().addingTimeInterval(0.05)) } }
    func shot(_ n: String) { wait(0.5); if let r = view.bitmapImageRepForCachingDisplay(in: view.bounds) { view.cacheDisplay(in: view.bounds, to: r); try? r.representation(using: .png, properties: [:])?.write(to: URL(fileURLWithPath: "\(folder)/\(n).png")) } }
    MainActor.assumeIsolated {
        talk.useKey(nil); model.chatWith = "quacky"; shot("chat1-key")
        talk.useKey("sk-wrong"); talk.ask("quacky", "hello?"); wait(10) { talk.who == nil }; print("wrong key:", talk.with("quacky").last?.text ?? "nothing")
        talk.useKey("sk-test0123456789abcdef"); model.chatWith = "clover"; shot("chat2-hello")
        model.chatWith = "atlas"; talk.ask("atlas", "Why is the sky blue?"); wait(0.1); shot("chat3-thinking"); wait(20) { talk.who == nil }
        print("answer:", talk.with("atlas").last?.text ?? "nothing")
        talk.ask("atlas", "And at night?"); wait(1.5); talk.stop(); wait(5) { talk.who == nil }
        print("stopped:", talk.with("atlas").last?.text ?? "nothing"); shot("chat4-talk")
        print("keys:", KeyVault.clean(" \"Bearer sk-0123456789abcdef0123\"\n") ?? "BAD", KeyVault.clean("hello") == nil ? "ok" : "BAD")
    }
    exit(0)
}
app.setActivationPolicy(.accessory)
app.delegate = model
model.start()
app.run()
