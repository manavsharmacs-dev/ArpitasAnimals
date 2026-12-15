import AppKit
import SwiftUI

/// The app: remembers who's out, runs the animals, the menu-bar icon and the picker window.
final class AppModel: NSObject, ObservableObject {
    static let maxOut = 5

    @Published var out: [String] = []
    @Published var skins: [String: String] = [:]
    @Published var onTop = true
    @Published var selected = "olly"
    @Published var message: String?

    private var pets: [Pet] = []
    private var windows: [ObjectIdentifier: PetWindow] = [:]
    private var timer: Timer?
    private var timerInterval: TimeInterval = 0
    private var lastTick = CACurrentMediaTime()
    private var statusItem: NSStatusItem!
    private var pickerWindow: NSWindow?
    private let defaults = UserDefaults.standard

    func start() {
        out = (defaults.stringArray(forKey: "out") ?? []).filter { Roster.find($0) != nil }
        skins = defaults.dictionary(forKey: "skins") as? [String: String] ?? [:]
        onTop = defaults.object(forKey: "onTop") as? Bool ?? true
        if !defaults.bool(forKey: "welcomed") {
            // First launch: a few friends come out to say hi, and the picker opens.
            out = ["olly", "zorro", "bruno", "quacky", "clover"].filter { Roster.find($0) != nil }
            defaults.set(true, forKey: "welcomed")
            DispatchQueue.main.async { self.showPicker(select: nil) }
        }
        Art.skinOf = { [weak self] id in self?.skins[id] ?? "default" }
        buildStatusItem()
        sync()
        scheduleTick(at: 1.0 / 30)
    }

    private func save() {
        defaults.set(out, forKey: "out")
        defaults.set(skins, forKey: "skins")
        defaults.set(onTop, forKey: "onTop")
    }

    func skin(_ id: String) -> String { skins[id] ?? "default" }

    // MARK: who's out

    func isOut(_ id: String) -> Bool { out.contains(id) }

    func toggle(_ id: String) {
        if let i = out.firstIndex(of: id) { out.remove(at: i) }
        else if out.count >= AppModel.maxOut { message = "Only \(AppModel.maxOut) animals can play at once. Put one away first!"; return }
        else { out.append(id) }
        message = nil
        save(); sync()
    }

    func putEveryoneAway() { out.removeAll(); save(); sync() }

    func setSkin(_ id: String, _ s: String) {
        skins[id] = s
        save()
        for p in pets where p.info.id == id { p.sprites = Art.get(id) }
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
            p.y = w.floorY
            pets.append(p)
            windows[ObjectIdentifier(p)] = PetWindow(pet: p, app: self)
        }
        for p in pets where !out.contains(p.info.id) && p.activityNow != .leaving { p.leave(w) }
    }

    private func tick() {
        let now = CACurrentMediaTime()
        let dt = min(0.25, now - lastTick)
        lastTick = now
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
        let nextInterval: TimeInterval = pets.contains(where: \.wantsFast) ? 1.0 / 30 : 1.0 / 8
        if nextInterval != timerInterval { scheduleTick(at: nextInterval) }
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
        m.addItem(.separator())
        let top = NSMenuItem(title: "Keep animals on top of apps", action: #selector(menuOnTop(_:)), keyEquivalent: ""); top.target = self
        top.state = onTop ? .on : .off; m.addItem(top)
        let away = NSMenuItem(title: "Put everyone away", action: #selector(menuAllAway(_:)), keyEquivalent: ""); away.target = self; m.addItem(away)
        m.addItem(.separator())
        m.addItem(withTitle: "Quit Arpita's Animals", action: #selector(NSApplication.terminate(_:)), keyEquivalent: "q")
        statusItem.menu = m
    }

    @objc func menuOpen(_ s: Any?) { showPicker(select: nil) }
    @objc func menuOnTop(_ s: Any?) { setOnTop(!onTop) }
    @objc func menuAllAway(_ s: Any?) { putEveryoneAway() }
    @objc func menuPutAway(_ s: NSMenuItem) { if let id = s.representedObject as? String, isOut(id) { toggle(id) } }
    @objc func menuComeHere(_ s: NSMenuItem) {
        guard let id = s.representedObject as? String else { return }
        for p in pets where p.info.id == id { p.callTo(NSEvent.mouseLocation.x) }
    }
    @objc func menuSkin(_ s: NSMenuItem) { if let a = s.representedObject as? [String], a.count == 2 { setSkin(a[0], a[1]) } }

    // MARK: picker window

    func showPicker(select: String?) {
        if let id = select { selected = id }
        if pickerWindow == nil {
            let w = NSWindow(contentRect: NSRect(x: 0, y: 0, width: 980, height: 640), styleMask: [.titled, .closable, .miniaturizable], backing: .buffered, defer: false)
            w.title = "Arpita's Animals"
            w.isReleasedWhenClosed = false
            w.contentView = NSHostingView(rootView: PickerView(app: self))
            w.center()
            pickerWindow = w
        }
        NSApp.activate(ignoringOtherApps: true)
        pickerWindow?.makeKeyAndOrderFront(nil)
    }
}

// The app runs from the menu bar (no Dock icon), like the Windows version runs from the tray.
if CommandLine.arguments.contains("--selftest") {
    // Loads every animal's art and behaviour data, runs each for a simulated minute, and reports.
    var ok = true
    print("roster: \(Roster.all.count) animals, registry: \(Registry.all.count) specs")
    for info in Roster.all {
        let set = Art.get(info.id)
        let p = Pet(info: info, sprites: set, x: 600)
        var w = World(minX: 0, maxX: 1440, maxY: 900, floorY: 80, cursor: .zero, now: 0, pets: [p])
        var minX: CGFloat = .infinity, maxX: CGFloat = -.infinity
        for i in 0..<1800 { w.now = Double(i) / 30; p.update(1.0 / 30, w); minX = min(minX, p.x); maxX = max(maxX, p.x) }
        let good = !set.clips.isEmpty && set.has("idle") && minX >= 0 && maxX <= 1440
        if !good { ok = false }
        print("\(good ? "ok " : "BAD") \(info.id): \(set.clips.count) clips, graph: \(p.spec?.graph != nil), skins: \(Art.skins(info.id).count), x \(Int(minX))..\(Int(maxX)), state \(p.state)")
    }
    print(ok ? "SELFTEST PASSED" : "SELFTEST FAILED")
    exit(ok ? 0 : 1)
}

let app = NSApplication.shared
let model = AppModel()
app.setActivationPolicy(.accessory)
model.start()
app.run()
