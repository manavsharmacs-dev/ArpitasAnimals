import AppKit
import ImageIO
import SwiftUI
import UniformTypeIdentifiers

// Cottage Maker: Manny puts the photos, the letter and the dates in here, types the secret phrase himself, and it locks
// them into src/App/Art/cottage.bin for both apps. The phrase is never saved or shown to anyone; everything else is kept
// in ~/Documents/Arpita Cottage on his Mac, not in the project (the project is public).

let home = FileManager.default.homeDirectoryForCurrentUser
let folder = home.appendingPathComponent("Documents/Arpita Cottage"), project = home.appendingPathComponent("Projects/ArpitasAnimals")

/// Everyday words for a phrase nobody could guess.
let words = "acorn anchor apple apron arrow autumn bagel bakery bamboo banjo barn basket beach beacon bean bell berry bicycle biscuit blanket blossom boat bonfire book bottle bread breeze brick bridge bubble bucket butter button cabin cactus camera candle canoe canyon carpet carrot castle cedar cello cereal chalk cherry chess chimney cider cinnamon circus clay cliff clock cloud clover cobalt cocoa comet compass cookie copper coral cotton cricket crystal cupcake curtain daisy dancer denim desert diamond dinner dolphin donut dragon drum eagle echo elbow ember engine fabric falcon feather fence fern fiddle field flute forest fossil fountain fox galaxy garden garlic ginger glacier globe goose grape guitar hammer harbor harvest hazel helmet hiking honey horizon iceberg indigo island ivory jacket jasmine jelly jigsaw jungle kayak kettle kitten koala ladder lagoon lantern laundry lavender lemon library lighthouse lilac linen lobster lunch magnet mango maple marble market meadow melon mirror mitten moon mosaic mountain muffin museum mustard napkin nectar needle noodle notebook nutmeg oasis ocean olive onion orbit orchard otter oven paddle painter pancake panda paper parade parrot pasta peach peanut pebble pencil pepper piano picnic pillow pilot pine pirate planet plum pocket pond popcorn poppy postcard pretzel puddle pumpkin puzzle quilt rabbit radio raft rainbow raven ribbon river robin rocket rooster saddle saffron sailor salad sandal saturn scarf seashell shadow shovel silver sketch sled slipper snowman soup sparrow spice spoon squirrel stable station stone stream sugar summit sunset sweater swing taco tango teapot temple thunder ticket tiger toast tomato tractor trail train trumpet tulip tunnel turtle umbrella valley vanilla velvet village violet violin waffle wagon walnut waterfall whale whistle willow window winter wizard yogurt zebra zipper".split(separator: " ").map(String.init)

struct Shot: Identifiable, Equatable {
    let id: String           // the file's name
    var thumb: NSImage?, meta: String?, small = false
    var use = true, dated = false, date = Date()
}

func calendarDay(_ s: String?) -> Date? { CottagePack.day(s).flatMap { Calendar.current.date(from: $0) } }
func dayText(_ d: Date) -> String { CottagePack.text(Calendar.current.dateComponents([.year, .month, .day], from: d)) }

/// The day a photo was taken, from the camera's own note inside it.
func taken(_ src: CGImageSource) -> String? {
    let p = CGImageSourceCopyPropertiesAtIndex(src, 0, nil) as? [CFString: Any], exif = p?[kCGImagePropertyExifDictionary] as? [CFString: Any]
    guard let s = exif?[kCGImagePropertyExifDateTimeOriginal] as? String, s.count >= 10 else { return nil }
    let d = s.prefix(10).replacingOccurrences(of: ":", with: "-")
    return CottagePack.day(d) == nil ? nil : d
}
func shrunk(_ src: CGImageSource, _ size: Int) -> CGImage? {
    CGImageSourceCreateThumbnailAtIndex(src, 0, [kCGImageSourceCreateThumbnailFromImageAlways: true, kCGImageSourceCreateThumbnailWithTransform: true, kCGImageSourceThumbnailMaxPixelSize: size] as CFDictionary)
}
/// A fresh copy of only the picture: no place, camera or anything else comes along.
func clean(_ url: URL) -> Data? {
    guard let src = CGImageSourceCreateWithURL(url as CFURL, nil), let img = shrunk(src, 1200) else { return nil }
    let out = NSMutableData()
    guard let d = CGImageDestinationCreateWithData(out, UTType.jpeg.identifier as CFString, 1, nil) else { return nil }
    CGImageDestinationAddImage(d, img, [kCGImageDestinationLossyCompressionQuality: 0.84] as CFDictionary)
    return CGImageDestinationFinalize(d) ? out as Data : nil
}

final class Maker: ObservableObject {
    static let kinds = [("anniversary", "Our anniversary"), ("met", "The day we met"), ("birthday-her", "Your birthday"), ("birthday-him", "Manav's birthday")]
    @Published var shots: [Shot] = []
    @Published var letter = ""
    @Published var bottle = ""      // the notes in the bottle, one line each, kept in bottle.txt
    @Published var quacky = ""      // one line each, kept in quacky.txt
    @Published var days: [String: Date] = [:]
    @Published var status = ""
    @Published var good = false
    @Published var busy = false
    private let dir: URL
    private var draft: URL { dir.appendingPathComponent("draft.json") }

    init(_ dir: URL) { self.dir = dir; load() }

    func load() {
        try? FileManager.default.createDirectory(at: dir, withIntermediateDirectories: true)
        let o = (try? Data(contentsOf: draft)).flatMap { try? JSONSerialization.jsonObject(with: $0) as? [String: Any] } ?? [:]
        letter = o["letter"] as? String ?? ""
        bottle = (try? String(contentsOf: dir.appendingPathComponent("bottle.txt"), encoding: .utf8)) ?? ""
        quacky = (try? String(contentsOf: dir.appendingPathComponent("quacky.txt"), encoding: .utf8)) ?? ""
        days = (o["days"] as? [String: String] ?? [:]).compactMapValues(calendarDay)
        let saved = o["photos"] as? [[String: Any]] ?? [], order = saved.compactMap { $0["file"] as? String }
        let files = ((try? FileManager.default.contentsOfDirectory(at: dir, includingPropertiesForKeys: nil)) ?? []).filter { ["jpg", "jpeg", "png", "heic", "tif", "tiff", "webp"].contains($0.pathExtension.lowercased()) }
        var list = files.compactMap { f -> Shot? in
            guard let src = CGImageSourceCreateWithURL(f as CFURL, nil), let t = shrunk(src, 240) else { return nil }
            var s = Shot(id: f.lastPathComponent, thumb: NSImage(cgImage: t, size: .zero), meta: taken(src))
            let p = CGImageSourceCopyPropertiesAtIndex(src, 0, nil) as? [CFString: Any]
            s.small = max((p?[kCGImagePropertyPixelWidth] as? NSNumber)?.intValue ?? 0, (p?[kCGImagePropertyPixelHeight] as? NSNumber)?.intValue ?? 0) < 700
            if let d = calendarDay(s.meta) { s.date = d; s.dated = true }
            if let was = saved.first(where: { $0["file"] as? String == s.id }) {
                s.use = was["use"] as? Bool ?? true
                if was["changed"] as? Bool == true || s.meta == nil { if let d = calendarDay(was["date"] as? String) { s.date = d; s.dated = true } else if was["changed"] as? Bool == true { s.dated = false } }
            }
            return s
        }
        list.sort { a, b in
            let i = order.count > 1 ? order.firstIndex(of: a.id) ?? .max : 0, j = order.count > 1 ? order.firstIndex(of: b.id) ?? .max : 0
            if i != j { return i < j }      // the order he left them in, new ones last
            if a.dated != b.dated { return a.dated }
            return a.dated && a.date != b.date ? a.date < b.date : a.id < b.id
        }
        shots = list
    }
    func save() {
        let photos = shots.map { s -> [String: Any] in
            var o: [String: Any] = ["file": s.id, "use": s.use, "changed": (s.dated ? dayText(s.date) : nil) != s.meta]
            if s.dated { o["date"] = dayText(s.date) }
            return o
        }
        try? bottle.write(to: dir.appendingPathComponent("bottle.txt"), atomically: true, encoding: .utf8)
        try? quacky.write(to: dir.appendingPathComponent("quacky.txt"), atomically: true, encoding: .utf8)
        let o: [String: Any] = ["letter": letter, "days": days.mapValues(dayText), "photos": photos]
        if let d = try? JSONSerialization.data(withJSONObject: o, options: [.prettyPrinted, .sortedKeys]) { try? d.write(to: draft, options: .atomic) }
    }
    func byDate() { shots.sort { a, b in a.dated != b.dated ? a.dated : a.dated && a.date != b.date ? a.date < b.date : a.id < b.id } }
    func move(_ s: Shot, _ by: Int) { if let i = shots.firstIndex(of: s), shots.indices.contains(i + by) { shots.swapAt(i, i + by) } }
    func add(_ urls: [URL]) {
        for u in urls where FileManager.default.fileExists(atPath: u.path) {
            let to = dir.appendingPathComponent(u.lastPathComponent)
            if !FileManager.default.fileExists(atPath: to.path) { try? FileManager.default.copyItem(at: u, to: to) }
        }
        save(); load()
    }

    /// What's wrong with the phrase, or nil.
    static func problem(_ a: String, _ b: String) -> String? {
        let w = CottagePack.tidy(a).split(separator: " ")
        if w.count < 4 || Set(w).count < 4 || w.joined().count < 14 { return "Use at least four different words, so nobody can guess it." }
        return CottagePack.tidy(a) == CottagePack.tidy(b) ? nil : "The two don't match."
    }
    func lock(_ phrase: String, to out: URL, _ done: @escaping () -> Void = {}) {
        save(); busy = true; status = "Locking…"; good = false
        let use = shots.filter(\.use), text = letter.trimmingCharacters(in: .whitespacesAndNewlines), dir = dir
        func lines(_ t: String) -> [String] { var seen = Set<String>(); return t.split(whereSeparator: \.isNewline).map { $0.trimmingCharacters(in: .whitespaces) }.filter { !$0.isEmpty && seen.insert($0).inserted } }
        let quacks = lines(quacky), notes = lines(bottle)
        let when = Maker.kinds.compactMap { k in self.days[k.0].flatMap { d in CottagePack.day(dayText(d)).map { SpecialDay(kind: k.0, name: k.1, date: $0) } } }
        DispatchQueue.global(qos: .userInitiated).async {
            var p = CottagePack(); p.letter = text; p.days = when; if !quacks.isEmpty { p.lines["quacky"] = quacks }; if !notes.isEmpty { p.lines["bottle"] = notes }
            for s in use { if let j = clean(dir.appendingPathComponent(s.id)) { p.photos.append(CottagePhoto(jpeg: j, taken: s.dated ? CottagePack.day(dayText(s.date)) : nil)) } }
            var say = "Something went wrong, nothing was changed.", ok = false
            // Opens it again with the phrase before it counts.
            if let d = p.sealed(phrase), let back = CottagePack.open(d, CottagePack.key(d, phrase)), back.photos.count == use.count, back.letter == text, back.lines["quacky"] ?? [] == quacks, back.lines["bottle"] ?? [] == notes {
                do { try d.write(to: out, options: .atomic); ok = true; say = "Locked: \(use.count) photos, \(text.isEmpty ? "no letter yet" : "the letter"), \(when.count) dates, \(quacks.count) Quacky lines, \(notes.count) bottle notes (\(d.count / 1024) KB). Tell Claude it's locked and it goes out with the next update." }
                catch { say = "Couldn't save it: \(error.localizedDescription)" }
            }
            DispatchQueue.main.async { self.busy = false; self.good = ok; self.status = say; done() }
        }
    }
}

struct MakerView: View {
    @ObservedObject var m: Maker
    @State private var phrase = ""
    @State private var again = ""
    @State private var show = false
    init(m: Maker) { self.m = m }

    var body: some View {
        HSplitView {
            VStack(alignment: .leading, spacing: 8) {
                HStack {
                    Text("Photos").font(.title2.bold()); Spacer()
                    Button("Sort by date") { m.byDate() }
                    Button("Add photos…") { let o = NSOpenPanel(); o.allowedContentTypes = [.image]; o.allowsMultipleSelection = true; if o.runModal() == .OK { m.add(o.urls) } }
                }
                Text("The date comes from inside each photo. Change it if the camera's clock was wrong, or turn it off.").font(.callout).foregroundColor(.secondary)
                List { ForEach($m.shots) { $s in row($s) } }
                    .onDrop(of: [.fileURL], isTargeted: nil) { items in
                        for i in items { _ = i.loadObject(ofClass: URL.self) { u, _ in if let u { DispatchQueue.main.async { m.add([u]) } } } }
                        return true
                    }
            }.padding().frame(minWidth: 470)
            VStack(alignment: .leading, spacing: 10) {
                // Scrolls, so the phrase, the button and what it says are always in sight below.
                ScrollView { VStack(alignment: .leading, spacing: 10) {
                Text("Your letter").font(.title2.bold())
                TextEditor(text: $m.letter).font(.custom("Noteworthy-Light", size: 17)).frame(minHeight: 150).overlay(RoundedRectangle(cornerRadius: 6).stroke(Color.secondary.opacity(0.4)))
                Text("Quacky's private lines").font(.title2.bold())
                Text("One on each line. He only says these once the cottage has been unlocked.").font(.callout).foregroundColor(.secondary)
                TextEditor(text: $m.quacky).font(.system(size: 13)).frame(minHeight: 130).overlay(RoundedRectangle(cornerRadius: 6).stroke(Color.secondary.opacity(0.4)))
                Text("Message in a bottle").font(.title2.bold())
                Text("One note on each line. A bottle washes up on the beach with one of them, once the cottage has been unlocked.").font(.callout).foregroundColor(.secondary)
                TextEditor(text: $m.bottle).font(.system(size: 13)).frame(minHeight: 110).overlay(RoundedRectangle(cornerRadius: 6).stroke(Color.secondary.opacity(0.4)))
                Text("Special days").font(.title2.bold())
                ForEach(Maker.kinds, id: \.0) { k in
                    HStack {
                        Toggle(k.0 == "birthday-her" ? "Arpita's birthday" : k.0 == "birthday-him" ? "Your birthday" : k.1, isOn: Binding(get: { m.days[k.0] != nil }, set: { m.days[k.0] = $0 ? Date() : nil }))
                        Spacer()
                        if m.days[k.0] != nil { DatePicker("", selection: Binding(get: { m.days[k.0] ?? Date() }, set: { m.days[k.0] = $0 }), displayedComponents: .date).labelsHidden() }
                    }
                }
                }.padding(.trailing, 10) }
                Divider()
                HStack { Text("The secret phrase").font(.title2.bold()); Spacer(); Toggle("Show", isOn: $show); Button("Suggest one") { var r = SystemRandomNumberGenerator(); phrase = (0..<5).map { _ in words.randomElement(using: &r)! }.joined(separator: " "); again = phrase; show = true } }
                Text("Four or more words. It isn't saved anywhere, so write it down for Arpita and don't put it in a chat or the project. If it's lost, lock everything again with a new one.").font(.callout).foregroundColor(.secondary).fixedSize(horizontal: false, vertical: true)
                if show { TextField("Phrase", text: $phrase); TextField("Again", text: $again) } else { SecureField("Phrase", text: $phrase); SecureField("Again", text: $again) }
                HStack {
                    Button("Lock it all in the cottage") {
                        if let p = Maker.problem(phrase, again) { m.good = false; m.status = p; return }
                        m.lock(phrase, to: project.appendingPathComponent("src/App/Art/cottage.bin"))
                    }.buttonStyle(.borderedProminent).tint(.red).disabled(m.busy)
                    if m.busy { ProgressView().controlSize(.small) }
                }
                Text(m.status).font(.headline).foregroundColor(m.good ? .green : .red).fixedSize(horizontal: false, vertical: true)
            }.padding().frame(minWidth: 400)
        }
        .textFieldStyle(.roundedBorder).frame(minWidth: 960, minHeight: 780)
        .onChange(of: m.letter) { _ in m.save() }.onChange(of: m.quacky) { _ in m.save() }.onChange(of: m.bottle) { _ in m.save() }.onChange(of: m.shots) { _ in m.save() }.onChange(of: m.days) { _ in m.save() }
    }
    private func row(_ s: Binding<Shot>) -> some View {
        HStack(spacing: 12) {
            Toggle("", isOn: s.use).labelsHidden()
            if let t = s.wrappedValue.thumb { Image(nsImage: t).resizable().aspectRatio(contentMode: .fit).frame(width: 84, height: 84) }
            VStack(alignment: .leading, spacing: 5) {
                HStack { Toggle("Date", isOn: s.dated); if s.wrappedValue.dated { DatePicker("", selection: s.date, displayedComponents: .date).labelsHidden() } }
                Text(s.wrappedValue.meta == nil ? "This photo has no date inside" : s.wrappedValue.dated && dayText(s.wrappedValue.date) == s.wrappedValue.meta ? "From the photo" : "Changed by you").font(.caption).foregroundColor(s.wrappedValue.meta == nil ? .orange : .secondary)
                if s.wrappedValue.small { Text("Small copy: add the original for a sharper picture").font(.caption).foregroundColor(.orange) }
            }
            Spacer()
            VStack { Button("↑") { m.move(s.wrappedValue, -1) }; Button("↓") { m.move(s.wrappedValue, 1) } }
        }.opacity(s.wrappedValue.use ? 1 : 0.45).padding(.vertical, 3)
    }
}

final class Delegate: NSObject, NSApplicationDelegate { func applicationShouldTerminateAfterLastWindowClosed(_ a: NSApplication) -> Bool { true } }

let args = CommandLine.arguments
if args.count > 3, args[1] == "--test" {      // --test <folder> <out> [picture]: locks a folder with a made-up phrase
    let m = Maker(URL(fileURLWithPath: args[2]))
    for s in m.shots { print(s.id, "inside:", s.meta ?? "none", "shown:", s.dated ? dayText(s.date) : "none", s.small ? "small" : "") }
    print("weak phrase:", Maker.problem("i love you", "i love you") ?? "BAD", "| fine:", Maker.problem("Purple otter lantern soup", "purple otter lantern soup") ?? "ok")
    var over = false
    m.lock("purple otter lantern soup", to: URL(fileURLWithPath: args[3])) { over = true }
    while !over { RunLoop.main.run(until: Date().addingTimeInterval(0.05)) }
    print(m.status)
    if args.count > 4 {
        let v = NSHostingView(rootView: MakerView(m: m)); v.frame = NSRect(x: 0, y: 0, width: 1040, height: 860)
        let w = NSWindow(contentRect: v.frame, styleMask: [.borderless], backing: .buffered, defer: false); w.contentView = v
        RunLoop.main.run(until: Date().addingTimeInterval(1))
        if let r = v.bitmapImageRepForCachingDisplay(in: v.bounds) { v.cacheDisplay(in: v.bounds, to: r); try? r.representation(using: .png, properties: [:])?.write(to: URL(fileURLWithPath: args[4])) }
    }
    exit(m.good ? 0 : 1)
}
let app = NSApplication.shared, delegate = Delegate()
app.setActivationPolicy(.regular); app.delegate = delegate
let bar = NSMenu(), first = NSMenuItem(), edit = NSMenuItem(), firstMenu = NSMenu(), editMenu = NSMenu(title: "Edit")
firstMenu.addItem(withTitle: "Quit Cottage Maker", action: #selector(NSApplication.terminate(_:)), keyEquivalent: "q")
for (t, a, k) in [("Undo", "undo:", "z"), ("Cut", "cut:", "x"), ("Copy", "copy:", "c"), ("Paste", "paste:", "v"), ("Select All", "selectAll:", "a")] { editMenu.addItem(withTitle: t, action: Selector((a)), keyEquivalent: k) }
first.submenu = firstMenu; edit.submenu = editMenu; bar.addItem(first); bar.addItem(edit); app.mainMenu = bar
let window = NSWindow(contentRect: NSRect(x: 0, y: 0, width: 1040, height: 860), styleMask: [.titled, .closable, .miniaturizable, .resizable], backing: .buffered, defer: false)
window.title = "Cottage Maker"; window.appearance = NSAppearance(named: .aqua); window.contentView = NSHostingView(rootView: MakerView(m: Maker(folder))); window.center(); window.makeKeyAndOrderFront(nil)
app.activate(ignoringOtherApps: true)
app.run()
