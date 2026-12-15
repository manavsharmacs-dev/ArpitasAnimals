import AppKit

/// `--worldtest [folder]`: see main.swift.
enum WorldTest {
    static func run(folder: String?) -> Int32 {
        let screen = CGSize(width: 1470, height: 956)
        var problems: [String: Int] = [:]
        func play(_ w: OceanWorldModel, _ seconds: Double) {
            for _ in 0..<Int(seconds * 30) { w.tick(dt: 1.0 / 30, cursor: .zero); for p in w.problems() { problems[p.replacingOccurrences(of: #"\(.*\)"#, with: "", options: .regularExpression), default: 0] += 1 } }
        }
        // Every animal, in groups like the app allows, through day on land, flood, underwater and back.
        let ids = Roster.all.map(\.id)
        var swam: Set<String> = [], returned: Set<String> = []
        for dock in [CGFloat(0), 78] {
            for start in stride(from: 0, to: ids.count, by: 4) {
                let w = OceanWorldModel()
                w.layout(size: screen, dock: dock)
                w.sync(ids: Array(ids[start..<min(ids.count, start + 4)]), size: { _ in 1 })
                for _ in 0..<150 {
                    play(w, 1)
                    for a in w.actors where a.habitat != .swimmer { if a.place == .water { swam.insert(a.pet.info.id) } else if a.place == .land && swam.contains(a.pet.info.id) { returned.insert(a.pet.info.id) } }
                }
                w.toggleDive(); play(w, 25)
                for a in w.actors where (a.habitat == .diver || a.habitat == .swimmer) && a.place != .water { problems["\(a.pet.info.id) didn't come underwater (\(a.place))", default: 0] += 1 }
                w.toggleDive(); play(w, 70)
                // Changing your mind halfway, over and over.
                for _ in 0..<30 { w.toggleDive(); play(w, Double.random(in: 0.2...3)) }
                if w.underwater { w.toggleDive() }
                play(w, 10)
            }
        }
        print("went swimming: \(swam.sorted()), came back out: \(returned.sorted())")
        for (p, n) in problems.sorted(by: { $0.key < $1.key }) { print("PROBLEM \(p) ×\(n)") }

        if let folder = folder {
            try? FileManager.default.createDirectory(atPath: folder, withIntermediateDirectories: true)
            for (name, cast) in [("a", ["zorro", "bubbles", "clover", "pebble", "tater"]), ("b", ["bruno", "mochi", "quacky", "gilly", "sprout"]), ("c", ["olly", "atlas", "bandit", "pudding", "sheldon"])] {
                let w = OceanWorldModel()
                w.layout(size: screen, dock: 0)
                w.sync(ids: cast, size: { _ in 1 })
                w.tick(dt: 1.0 / 30, cursor: .zero)
                play(w, 4); save(w, "\(folder)/\(name)1-land.png")
                play(w, 34); save(w, "\(folder)/\(name)2-later.png")
                w.toggleDive()
                play(w, 0.6); save(w, "\(folder)/\(name)3-flooding.png")
                play(w, 0.5); save(w, "\(folder)/\(name)4-flooding.png")
                play(w, 6); save(w, "\(folder)/\(name)5-underwater.png")
                w.toggleDive(); play(w, 5); save(w, "\(folder)/\(name)6-back.png")
            }
        }
        print(problems.isEmpty ? "WORLDTEST PASSED" : "WORLDTEST FAILED")
        return problems.isEmpty ? 0 : 1
    }

    private static func save(_ w: OceanWorldModel, _ path: String) {
        let s = w.size
        guard let c = CGContext(data: nil, width: Int(s.width), height: Int(s.height), bitsPerComponent: 8, bytesPerRow: 0, space: CGColorSpace(name: CGColorSpace.sRGB)!, bitmapInfo: CGImageAlphaInfo.premultipliedLast.rawValue) else { return }
        // A stand-in wallpaper and app window, to show what stays visible.
        c.setFillColor(CGColor(srgbRed: 0.55, green: 0.5, blue: 0.68, alpha: 1)); c.fill(CGRect(origin: .zero, size: s))
        c.setFillColor(CGColor(srgbRed: 0.95, green: 0.95, blue: 0.96, alpha: 1)); c.fill(CGRect(x: 380, y: 330, width: 700, height: 500))
        c.interpolationQuality = .none
        w.root.render(in: c)
        if let img = c.makeImage(), let d = NSBitmapImageRep(cgImage: img).representation(using: .png, properties: [:]) { try? d.write(to: URL(fileURLWithPath: path)) }
    }
}
