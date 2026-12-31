import AppKit
import SwiftUI

// Inside her cottage: photos in the gold frame with the day each was taken on the plate below, a letter on the side
// table, a calendar that counts down to the next special day, and the two of them by the fire.
// The room is art/homes/cottage_room.png (tools/cottage_room.py), four times as big. Same design as src/App/CottageUi.cs.

/// Opens the pack in the app, and remembers the key once she has typed the phrase.
final class CottageVault: ObservableObject {
    static let shared = CottageVault()
    @Published var opened: CottagePack? { didSet { for (id, l) in opened?.lines ?? [:] { Personality.own[id] = l; Personality.bags[id] = nil } } }
    private let pack = Res.data("art/cottage.bin")
    var hasPack: Bool { pack != nil }
    private static var file: URL {
        let d = FileManager.default.urls(for: .applicationSupportDirectory, in: .userDomainMask)[0].appendingPathComponent("ArpitasAnimals")
        try? FileManager.default.createDirectory(at: d, withIntermediateDirectories: true)
        return d.appendingPathComponent("cottage.key")
    }
    func tryPhrase(_ phrase: String, _ done: @escaping (Bool) -> Void) {
        guard let pack else { return done(false) }
        DispatchQueue.global(qos: .userInitiated).async {
            let key = CottagePack.key(pack, phrase), p = CottagePack.open(pack, key)
            if p != nil, let key {
                try? key.write(to: CottageVault.file, options: .atomic)
                try? FileManager.default.setAttributes([.posixPermissions: 0o600], ofItemAtPath: CottageVault.file.path)
            }
            DispatchQueue.main.async { if p != nil { self.opened = p }; done(p != nil) }
        }
    }
    func openRemembered() { if let pack, let key = try? Data(contentsOf: CottageVault.file) { opened = CottagePack.open(pack, key) } }
}

private func hex(_ v: Int, _ a: Double = 1) -> Color { Color(.sRGB, red: Double(v >> 16 & 255) / 255, green: Double(v >> 8 & 255) / 255, blue: Double(v & 255) / 255, opacity: a) }
private func color(_ c: RGB) -> Color { Color(.sRGB, red: c.r / 255, green: c.g / 255, blue: c.b / 255) }
private let line = hex(0x3a2630), crimson = hex(0x961828), red = hex(0xc81e32), gold = hex(0xe0a93c), goldL = hex(0xfbd876), goldD = hex(0xa06a1e), paper = hex(0xfff8ea), soft = hex(0x8c645a), ink = hex(0x46322d)

struct CottageView: View {
    enum Page { case room, photo, letter, days }
    @ObservedObject var vault: CottageVault
    private let fixedDay: Date?, night: () -> Bool, look: () -> SeasonLook
    private var today: Date { fixedDay ?? Date() }
    @State private var page: Page
    @State private var photo: Int
    @State private var phrase = ""
    @State private var message: String?
    @State private var opening = false
    @FocusState private var typing: Bool
    init(vault: CottageVault, today: Date? = nil, night: @escaping () -> Bool = { Season.moonUp }, look: @escaping () -> SeasonLook = { Season.look }, page: Page = .room, photo: Int = 0) {
        self.vault = vault; fixedDay = today; self.night = night; self.look = look; _page = State(initialValue: page); _photo = State(initialValue: photo)
    }

    private static func box(_ x: CGFloat, _ y: CGFloat, _ w: CGFloat, _ h: CGFloat) -> CGRect { CGRect(x: x * 4, y: y * 4, width: w * 4, height: h * 4) }
    private let frameBox = box(80, 13, 76, 57), plaque = box(92, 79, 52, 8), calendar = box(181, 9, 38, 33), envelope = box(24, 73, 24, 15), glass = box(15, 18, 38, 40)
    private let cabinet = box(65, 71, 24, 54)
    /// The arcade machine's one game, in the browser. It plays without wifi after it has been opened once with it.
    static let arcade = URL(string: "https://arpadrive.chuchobay-racers.workers.dev")!
    private static let room = Art.png("art/homes/cottage_room.png")
    private static var rooms: [String: CGImage] = [:]
    private static func dressed(_ id: String) -> CGImage? { if let i = rooms[id] { return i }; let i = Art.png("art/homes/cottage_\(id).png"); rooms[id] = i; return i }
    private static var pictures: [Int: NSImage] = [:]
    private func picture(_ i: Int) -> NSImage? {
        guard let p = vault.opened, p.photos.indices.contains(i) else { return nil }
        let k = p.photos[i].jpeg.hashValue
        if let img = CottageView.pictures[k] { return img }
        let img = NSImage(data: p.photos[i].jpeg); CottageView.pictures[k] = img; return img
    }
    private func turn(_ by: Int) { if let n = vault.opened?.photos.count, n > 0 { photo = (photo + by + n) % n } }

    var body: some View {
        ZStack(alignment: .topLeading) {
            TimelineView(.animation(minimumInterval: 1 / 15)) { t in Canvas { c, _ in draw(c, t.date.timeIntervalSinceReferenceDate.truncatingRemainder(dividingBy: 10000)) } }
            if let p = vault.opened { inside(p) } else { Color(.sRGB, red: 0.157, green: 0.063, blue: 0.094, opacity: 0.6); lock }
        }
        .frame(width: 960, height: 600).clipped().environment(\.colorScheme, .light)
    }

    // MARK: what she can click

    private func at<V: View>(_ r: CGRect, @ViewBuilder _ v: () -> V) -> some View { v().frame(width: r.width, height: r.height).offset(x: r.minX, y: r.minY) }
    private func spot(_ r: CGRect, _ help: String, _ act: @escaping () -> Void) -> some View { at(r) { Button(action: act) { Color.white.opacity(0.001).contentShape(Rectangle()) }.buttonStyle(.plain).help(help) } }
    private func arrow(_ r: CGRect, _ s: String, _ size: CGFloat, _ key: KeyEquivalent, _ by: Int) -> some View {
        at(r) {
            Button { turn(by) } label: {
                Image(systemName: s).font(.system(size: size, weight: .heavy)).foregroundColor(.white).frame(width: r.width, height: r.height)
                    .background(RoundedRectangle(cornerRadius: 10).fill(red)).overlay(RoundedRectangle(cornerRadius: 10).stroke(hex(0x620c18), lineWidth: 2)).contentShape(Rectangle())
            }.buttonStyle(.plain).keyboardShortcut(key, modifiers: [])
        }
    }
    private func label(_ s: String, _ size: CGFloat) -> some View { Text(s).font(.system(size: size, weight: .bold)).foregroundColor(hex(0x5a3410)).shadow(color: hex(0xfff0be, 0.7), radius: 0, x: 0, y: 1).lineLimit(1).minimumScaleFactor(0.6) }

    @ViewBuilder private func inside(_ p: CottagePack) -> some View {
        if !p.photos.isEmpty {
            at(frameBox) { if let i = picture(photo) { Image(nsImage: i).resizable().interpolation(.high).aspectRatio(contentMode: .fit) } }
            at(plaque) { label(CottagePack.label(p.photos[photo].taken), 15) }
            spot(frameBox, "See it bigger") { page = .photo }
            if p.photos.count > 1 && page == .room {
                arrow(CGRect(x: frameBox.minX + 6, y: frameBox.minY + 96, width: 32, height: 36), "chevron.left", 14, .leftArrow, -1)
                arrow(CGRect(x: frameBox.maxX - 38, y: frameBox.minY + 96, width: 32, height: 36), "chevron.right", 14, .rightArrow, 1)
            }
        }
        if !p.letter.isEmpty { spot(envelope.insetBy(dx: -8, dy: -8), "Read the letter") { page = .letter } }
        if let d = p.coming(today).first {
            let left = d.daysLeft(today)
            at(calendar) {
                VStack(spacing: 0) {
                    Text(d.name.uppercased()).font(.system(size: 13, weight: .bold)).foregroundColor(.white).lineLimit(1).minimumScaleFactor(0.5).padding(.horizontal, 6).frame(height: 36)
                    Text(left == 0 ? "Today!" : "\(left)").font(.system(size: left == 0 ? 32 : 48, weight: .heavy)).foregroundColor(crimson).frame(maxHeight: .infinity)
                    if left > 0 { Text(left == 1 ? "day to go" : "days to go").font(.system(size: 14, weight: .bold)).foregroundColor(soft).padding(.bottom, 12) }
                }
            }
            spot(calendar, "All our special days") { page = .days }
        }
        if page == .room { spot(cabinet, "Play ArpaDrive") { NSWorkspace.shared.open(CottageView.arcade) } }
        let holiday = look().id.isEmpty ? nil : Seasons.today(today)
        if let cheer = p.on(today).first?.greeting(today) ?? holiday?.say {
            at(CGRect(x: 250, y: 556, width: 460, height: 36)) {
                Text(cheer).font(.system(size: 19, weight: .bold)).foregroundColor(.white).frame(maxWidth: .infinity, maxHeight: .infinity)
                    .background(RoundedRectangle(cornerRadius: 12).fill(crimson)).overlay(RoundedRectangle(cornerRadius: 12).stroke(goldL, lineWidth: 3))
            }
        }
        if page != .room {
            hex(0x281018, 0.7).contentShape(Rectangle()).onTapGesture { page = .room }
            Button("") { page = .room }.keyboardShortcut(.cancelAction).opacity(0).frame(width: 0, height: 0)
            switch page {
            case .photo: big(p)
            case .letter: letter(p)
            default: days(p)
            }
            at(CGRect(x: 910, y: 14, width: 36, height: 36)) {
                Button { page = .room } label: { Image(systemName: "xmark").font(.system(size: 15, weight: .heavy)).foregroundColor(.white).frame(width: 36, height: 36).background(RoundedRectangle(cornerRadius: 10).fill(red)) }.buttonStyle(.plain)
            }
        }
    }

    @ViewBuilder private func big(_ p: CottagePack) -> some View {
        if let i = picture(photo) {
            let s = min(740 / i.size.width, 468 / i.size.height), w = i.size.width * s, h = i.size.height * s, text = CottagePack.label(p.photos[photo].taken)
            at(CGRect(x: 0, y: 8, width: 960, height: 508)) {
                Image(nsImage: i).resizable().interpolation(.high).frame(width: w, height: h)
                    .padding(4).background(goldD).padding(4).background(goldL).padding(4).background(gold).padding(4).background(goldD).padding(4).background(line)
                    .onTapGesture { turn(1) }
            }
            if !text.isEmpty { at(CGRect(x: 350, y: 526, width: 260, height: 40)) { label(text, 19).frame(width: 260, height: 40).background(gold).overlay(alignment: .top) { goldL.frame(height: 4) }.overlay(alignment: .bottom) { goldD.frame(height: 4) }.padding(4).background(line) } }
            if p.photos.count > 1 {
                arrow(CGRect(x: 24, y: 240, width: 44, height: 52), "chevron.left", 20, .leftArrow, -1)
                arrow(CGRect(x: 892, y: 240, width: 44, height: 52), "chevron.right", 20, .rightArrow, 1)
            }
        }
    }

    private func letter(_ p: CottagePack) -> some View {
        at(CGRect(x: 190, y: 26, width: 580, height: 548)) {
            ScrollView { Text(p.letter).font(.custom("Noteworthy-Light", size: 19)).foregroundColor(hex(0x5a2c34)).lineSpacing(3).frame(maxWidth: .infinity, alignment: .leading).textSelection(.enabled).padding(.horizontal, 46).padding(.vertical, 32) }
                .padding(.vertical, 8).background(paper).overlay(alignment: .top) { red.frame(height: 2).padding(12) }.padding(4).background(line)
        }
    }

    private func days(_ p: CottagePack) -> some View {
        at(CGRect(x: 250, y: 0, width: 460, height: 600)) {
            VStack(spacing: 0) {
                Text("Our special days").font(.system(size: 25, weight: .bold)).foregroundColor(.white).frame(maxWidth: .infinity).frame(height: 60).background(crimson)
                ForEach(Array(p.coming(today).enumerated()), id: \.offset) { i, d in
                    let left = d.daysLeft(today)
                    if i > 0 { hex(0xf0dcc8).frame(height: 2).padding(.horizontal, 28) }
                    HStack {
                        VStack(alignment: .leading, spacing: 4) {
                            Text(d.name).font(.system(size: 19, weight: .bold)).foregroundColor(ink)
                            Text(CottageView.full.string(from: d.next(today))).font(.system(size: 14)).foregroundColor(soft)
                        }
                        Spacer()
                        Text(left == 0 ? "Today!" : left == 1 ? "Tomorrow" : "\(left) days").font(.system(size: 19, weight: .bold)).foregroundColor(crimson)
                    }.padding(.horizontal, 28).frame(height: 74)
                }
            }.background(paper).padding(4).background(line)
        }
    }
    private static let full: DateFormatter = { let f = DateFormatter(); f.locale = Locale(identifier: "en_US_POSIX"); f.dateFormat = "EEEE, MMMM d"; return f }()

    // MARK: the lock

    private var lock: some View {
        at(CGRect(x: 250, y: 130, width: 460, height: 330)) {
            VStack(spacing: 14) {
                Image(systemName: "lock.fill").font(.system(size: 44)).foregroundColor(gold).overlay(Image(systemName: "heart.fill").font(.system(size: 13)).foregroundColor(crimson).offset(y: 9))
                Text("Arpita's cottage is locked").font(.system(size: 23, weight: .bold)).foregroundColor(crimson)
                Text("Manav has the secret phrase. Type it to open the door.").font(.system(size: 14)).foregroundColor(ink)
                TextField("", text: $phrase).textFieldStyle(.plain).font(.system(size: 17)).multilineTextAlignment(.center).foregroundColor(ink).focused($typing).onSubmit(open)
                    .padding(12).background(RoundedRectangle(cornerRadius: 8).fill(.white)).overlay(RoundedRectangle(cornerRadius: 8).stroke(hex(0x965a5a), lineWidth: 2)).padding(.horizontal, 36).disabled(opening)
                Text(opening ? "Trying the lock…" : message ?? "You'll only have to do this once.").font(.system(size: 13)).foregroundColor(message != nil && !opening ? red : soft)
                Button(action: open) { Text("Open").font(.system(size: 17, weight: .bold)).foregroundColor(.white).frame(width: 160, height: 40).background(RoundedRectangle(cornerRadius: 10).fill(red)) }.buttonStyle(.plain).disabled(opening)
            }.frame(width: 452, height: 322).background(paper).overlay(alignment: .top) { crimson.frame(height: 12) }.padding(4).background(line)
        }.onAppear { typing = true }
    }
    private func open() {
        guard !opening, !CottagePack.tidy(phrase).isEmpty else { return }
        opening = true
        vault.tryPhrase(phrase) { ok in opening = false; if ok { phrase = "" } else { message = "That's not it. Check the spelling and try again."; typing = true } }
    }

    // MARK: the room

    private func draw(_ c: GraphicsContext, _ time: Double) {
        let dark = night(), look = self.look(), snow = look.id == "christmas" || look.snow > 0
        func noise(_ a: Int, _ b: Int) -> Double { let v = sin(Double(a) * 127.1 + Double(b) * 311.7) * 43758.5453; return v - v.rounded(.down) }
        func dot(_ k: Color, _ x: Double, _ y: Double, _ w: Double = 1, _ h: Double = 1) { c.fill(Path(CGRect(x: x.rounded(.down) * 4, y: y.rounded(.down) * 4, width: w * 4, height: h * 4)), with: .color(k)) }
        c.fill(Path(glass), with: .linearGradient(Gradient(colors: dark ? [hex(0x201c4c), hex(0x6e4e8c)] : [hex(0x7ec8f0), hex(0xffe2ce)]), startPoint: glass.origin, endPoint: CGPoint(x: glass.minX, y: glass.maxY)))
        if dark { for i in 0..<12 where (Int(time) + i) % 7 != 0 { dot(hex(0xfff4c8), 15 + noise(i, 1) * 37, 18 + noise(i, 2) * 26) } }
        for x in 0..<38 { let up = (7 + sin(Double(x) * 0.2) * 2).rounded(.down); dot(snow ? hex(0xeef4ff) : dark ? hex(0x2f5a50) : color(look.hill), Double(15 + x), 58 - up, 1, up) }
        if snow { for i in 0..<26 { dot(.white, 15 + (noise(i, 3) * 38 + sin(time + Double(i)) * 2 + 38).truncatingRemainder(dividingBy: 37), 18 + (noise(i, 4) * 40 + time * Double(5 + i % 4)).truncatingRemainder(dividingBy: 39)) } } else if !look.fallColors.isEmpty {
            let lights = ["firefly", "firework", "spark"].contains(look.fall)
            for i in 0..<14 {
                let k = color(look.fallColors[i % look.fallColors.count]), n = Double(i)
                if !lights {
                    let x = (noise(i, 3) * 38 + sin(time + n) * 3 + 38).truncatingRemainder(dividingBy: 37), y = (noise(i, 4) * 40 + time * Double(3 + i % 3)).truncatingRemainder(dividingBy: 39)
                    dot(k, 15 + x, 18 + y)
                } else if dark && sin(time * 2 + n * 1.7) > 0.2 { dot(k, 15 + noise(i, 3) * 37, (look.fall == "firework" ? 19 : 36) + noise(i, 4) * 18) }
            }
        }
        let whole = CGRect(x: 0, y: 0, width: 960, height: 600)
        func layer(_ i: CGImage?, _ r: CGRect) { if let i { c.draw(Image(decorative: i, scale: 1).interpolation(.none), in: r) } }
        layer(CottageView.room, whole)
        let beat = Int(time * 7)
        if look.id != "summer" { for i in 0..<18 {      // flowers in the hearth in summer
            let mid = 1 - abs(Double(i) - 8.5) / 9, tall = 4 + mid * 12 + noise(i, beat) * 5
            func flame(_ k: Color, _ part: Double) { let h = (tall * part).rounded(); dot(k, Double(191 + i), 104 - h, 1, h) }
            flame(hex(0xe8552c), 1); if mid > 0.15 { flame(hex(0xffa23a), 0.68) }; if mid > 0.4 { flame(hex(0xffe27a), 0.36) }
        } }
        if look.id != "summer" { c.fill(Path(ellipseIn: CGRect(x: 600, y: 225, width: 400, height: 400)), with: .radialGradient(Gradient(colors: [hex(0xffa850, (dark ? 0.29 : 0.16) + Double(beat % 3) * 0.02), hex(0xffa850, 0)]), center: CGPoint(x: 800, y: 425), startRadius: 0, endRadius: 200)) }
        if !look.id.isEmpty { layer(CottageView.dressed(look.id), whole) }
        // the arcade machine, with its name over the screen
        for (x, y, w, h, k) in [(65, 71, 24, 54, 0x3a2630), (67, 73, 20, 50, 0x961828), (68, 74, 18, 8, 0xfbd876), (69, 85, 16, 18, 0x141a3a), (70, 86, 14, 6, 0x7ec8f0), (70, 92, 14, 10, 0x4a4a5a), (76, 93, 2, 2, 0xffffff), (76, 98, 2, 3, 0xffffff), (73, 97, 8, 4, 0xc81e32), (74, 95, 6, 2, 0xc81e32), (73, 101, 2, 2, 0x141a3a), (79, 101, 2, 2, 0x141a3a), (66, 104, 22, 6, 0x3a2630), (71, 105, 2, 3, 0xffffff), (70, 103, 4, 3, 0xc81e32), (78, 106, 3, 3, 0xfbd876), (82, 106, 3, 3, 0x5fc8ff), (72, 113, 10, 8, 0x3a2630), (76, 115, 2, 3, 0xfbd876)] { dot(hex(k), Double(x), Double(y), Double(w), Double(h)) }
        c.draw(Text("ARPADRIVE").font(.system(size: 11, weight: .heavy)).foregroundColor(crimson), at: CGPoint(x: 308, y: 312))
        // the two of them on the rug
        for (id, x, tall, flip) in [("arpita", 422.0, 190.0, false), ("manny", 533, 200, true)] {
            let clip = Art.get(id).get("idle")
            guard !clip.frames.isEmpty, let first = ChatView.trimmed(clip.frames[0]), let now = ChatView.trimmed(clip.frames[Int(time / max(0.05, clip.seconds)) % clip.frames.count]) else { continue }
            let k = min(2, tall / Double(first.height)), w = Double(now.width) * k, h = Double(now.height) * k
            var g = c
            if flip { g.translateBy(x: x * 2, y: 0); g.scaleBy(x: -1, y: 1) }
            g.draw(Image(decorative: now, scale: 1).interpolation(.none), in: CGRect(x: x - w / 2, y: 554 - h, width: w, height: h))
        }
        let bob = sin(time * 2) * 4
        for (x, y, w) in [(0, 0, 2), (3, 0, 2), (0, 1, 5), (1, 2, 3), (2, 3, 1)] { c.fill(Path(CGRect(x: 466 + Double(x) * 4, y: 372 + bob + Double(y) * 4, width: Double(w) * 4, height: 4)), with: .color(hex(0xe23a52))) }
        if vault.opened?.on(today).isEmpty == false || vault.opened != nil && !look.id.isEmpty && Seasons.today(today)?.party == true {
            let k = [hex(0xff5fa2), hex(0xffd34a), hex(0x5fc8ff), hex(0x7cdc6a), .white]
            for i in 0..<70 { c.fill(Path(CGRect(x: noise(i, 5) * 960 + sin(time + Double(i)) * 14, y: (noise(i, 6) * 600 + time * Double(40 + i % 5 * 14)).truncatingRemainder(dividingBy: 600), width: 8, height: 8)), with: .color(k[i % 5])) }
        }
    }
}

extension AppModel {
    func showCottage() {
        if cottageWindow == nil {
            let w = NSWindow(contentRect: NSRect(x: 0, y: 0, width: 960, height: 600), styleMask: [.titled, .closable, .miniaturizable], backing: .buffered, defer: false)
            w.title = "Arpita's cottage"; w.isReleasedWhenClosed = false; w.appearance = NSAppearance(named: .aqua)
            w.contentView = NSHostingView(rootView: CottageView(vault: .shared)); w.center()
            cottageWindow = w
        } else if cottageWindow?.isVisible == false { cottageWindow?.contentView = NSHostingView(rootView: CottageView(vault: .shared)) }
        NSApp.activate(ignoringOtherApps: true)
        cottageWindow?.makeKeyAndOrderFront(nil)
    }
    @objc func menuCottage(_ s: Any?) { showCottage() }

    /// On an anniversary or a birthday (once the cottage has been unlocked), or a holiday: a party, once that day.
    func checkSpecialDay() {
        guard ocean.isActive else { return }
        let today = Date(), c = Calendar.current.dateComponents([.year, .month, .day], from: today), key = CottagePack.text(c)
        func done(_ k: String) -> Bool { UserDefaults.standard.string(forKey: k) == key }
        let who = ocean.actors.first { $0.pet.info.id == "manny" } ?? ocean.actors.first { $0.pet.info.id == "arpita" } ?? ocean.actors.first
        guard let who else { return }
        if let d = CottageVault.shared.opened?.on(today).first, !done("partied") {
            if ocean.startParty() { UserDefaults.standard.set(key, forKey: "partied"); ocean.wonders.fireworks(60); who.pet.say(d.greeting(today), 8) }
        } else if Season.christmasMode != "off", let h = Seasons.today(today), !done("greeted") {      // a holiday, in its turn
            if h.party && !ocean.startParty() { return }
            UserDefaults.standard.set(key, forKey: "greeted"); who.pet.say(h.say, 8)
        }
    }

    /// --cottageshots <folder>: the cottage with made-up memories.
    static func cottageShots(_ folder: String) {
        let v = CottageVault()
        func shot(_ n: String, _ page: CottageView.Page, _ day: String, _ dark: Bool, _ i: Int = 0) {
            let d = Calendar.current.date(from: CottagePack.day(day)!)!
            let view = NSHostingView(rootView: CottageView(vault: v, today: d, night: { dark }, look: { Seasons.at("auto", d) }, page: page, photo: i))
            view.frame = NSRect(x: 0, y: 0, width: 960, height: 600)
            let w = NSWindow(contentRect: view.frame, styleMask: [.borderless], backing: .buffered, defer: false); w.appearance = NSAppearance(named: .aqua); w.contentView = view
            RunLoop.main.run(until: Date().addingTimeInterval(0.5))
            if let r = view.bitmapImageRepForCachingDisplay(in: view.bounds) { view.cacheDisplay(in: view.bounds, to: r); try? r.representation(using: .png, properties: [:])?.write(to: URL(fileURLWithPath: "\(folder)/\(n).png")) }
        }
        shot("cottage1-locked", .room, "2026-09-03", false)
        func made(_ w: CGFloat, _ h: CGFloat) -> Data {
            let i = NSImage(size: NSSize(width: w, height: h), flipped: false) { r in NSColor.systemBlue.setFill(); r.fill(); NSColor.systemYellow.setFill(); NSBezierPath(ovalIn: NSRect(x: 40, y: h - 190, width: 150, height: 150)).fill(); return true }
            return NSBitmapImageRep(data: i.tiffRepresentation!)!.representation(using: .jpeg, properties: [:])!
        }
        var p = CottagePack()
        p.photos = [CottagePhoto(jpeg: made(800, 600), taken: CottagePack.day("2025-08-21")), CottagePhoto(jpeg: made(450, 800), taken: CottagePack.day("2026-05-21"))]
        p.letter = "Dear you,\n\nThis is where the letter goes. It's only here to see how it looks.\n\n" + String(repeating: "Another line about nothing in particular. ", count: 26) + "\n\nYours"
        p.days = [("anniversary", "Our anniversary", "2025-02-02"), ("met", "The day we met", "2024-10-05"), ("birthday-her", "Your birthday", "2000-05-06"), ("birthday-him", "Manav's birthday", "2000-07-08")].map { SpecialDay(kind: $0.0, name: $0.1, date: CottagePack.day($0.2)!) }
        v.opened = p
        shot("cottage2-room", .room, "2026-12-16", true); shot("cottage3-party", .room, "2027-02-02", false, 1); shot("cottage4-photo", .photo, "2026-09-03", false, 1)
        shot("cottage5-letter", .letter, "2026-09-03", false); shot("cottage6-days", .days, "2026-09-03", false); shot("cottage7-diwali", .room, "2027-10-29", true); shot("cottage8-summer", .room, "2027-07-20", true)
    }
}
