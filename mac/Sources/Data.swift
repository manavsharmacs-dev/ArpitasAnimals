import AppKit

// Arpita's Animals for Mac — data: the roster, the behaviour graphs (characters.json) and the art.
// Everything is read from the same files the Windows app uses (copied into the app by build.sh).

enum Res {
    static var dir: URL { Bundle.main.resourceURL ?? URL(fileURLWithPath: ".") }
    static func data(_ path: String) -> Data? { try? Data(contentsOf: dir.appendingPathComponent(path)) }
    static func json(_ path: String) -> Any? {
        guard let d = data(path) else { return nil }
        return try? JSONSerialization.jsonObject(with: d)
    }
}

func num(_ o: Any?) -> Double? { (o as? NSNumber)?.doubleValue }

// MARK: - Roster

struct PetInfo {
    let id: String, name: String, species: String, bio: String
    let accent: NSColor
    let stats: [Int]
    let tags: [String], chases: [String], fleesFrom: [String]
    let scale: CGFloat, walk: CGFloat, run: CGFloat
    func has(_ tag: String) -> Bool { tags.contains(tag) }
}

enum Roster {
    static let all: [PetInfo] = {
        guard let arr = Res.json("roster.json") as? [[String: Any]] else { return [] }
        return arr.compactMap { d in
            guard let id = d["id"] as? String, (d["implemented"] as? Bool) ?? true else { return nil }
            let hex = UInt32((d["accent"] as? String ?? "FFFFE0E0"), radix: 16) ?? 0xFFFFE0E0
            return PetInfo(
                id: id, name: d["name"] as? String ?? id, species: d["species"] as? String ?? "",
                bio: d["bio"] as? String ?? "",
                accent: NSColor(srgbRed: CGFloat((hex >> 16) & 255) / 255, green: CGFloat((hex >> 8) & 255) / 255, blue: CGFloat(hex & 255) / 255, alpha: 1),
                stats: (d["stats"] as? [Any] ?? []).compactMap { num($0).map(Int.init) },
                tags: d["tags"] as? [String] ?? [], chases: d["chases"] as? [String] ?? [], fleesFrom: d["fleesFrom"] as? [String] ?? [],
                scale: CGFloat(num(d["scale"]) ?? 2), walk: CGFloat(num(d["walk"]) ?? 40), run: CGFloat(num(d["run"]) ?? 140))
        }
    }()
    static func find(_ id: String) -> PetInfo? { all.first { $0.id == id } }
}

// MARK: - Behaviour graphs (from characters.json)

struct GraphNode {
    let name: String, clip: String
    let minS: Double, maxS: Double
    let move: String?
    let once: Bool, blink: Bool
    let next: [(String, Double)]
    let requires: String?, follow: String?
}

struct Graph {
    let start: String
    let nodes: [String: GraphNode]
    let events: [String: [String: String]]
    func onEvent(_ evt: String, _ current: String) -> String? {
        guard let map = events[evt] else { return nil }
        return map[current] ?? map["*"]
    }
}

struct Spec {
    let id: String
    let controllers: [String]
    let graph: Graph?
    let skins: [String]
}

enum Registry {
    static let all: [String: Spec] = {
        guard let root = Res.json("characters.json") as? [String: Any] else { return [:] }
        var out: [String: Spec] = [:]
        for (id, v) in root {
            guard let d = v as? [String: Any] else { continue }
            var graph: Graph? = nil
            if let g = d["graph"] as? [String: Any], let nodes = g["nodes"] as? [String: Any] {
                var ns: [String: GraphNode] = [:]
                for (name, nv) in nodes {
                    guard let n = nv as? [String: Any] else { continue }
                    let secs = (n["secs"] as? [Any])?.compactMap { num($0) } ?? [2, 5]
                    var next: [(String, Double)] = []
                    if let nx = n["next"] as? [String: Any] { for (k, w) in nx.sorted(by: { $0.key < $1.key }) { next.append((k, num(w) ?? 1)) } }
                    ns[name] = GraphNode(name: name, clip: n["clip"] as? String ?? "idle",
                                         minS: secs.first ?? 2, maxS: secs.count > 1 ? secs[1] : (secs.first ?? 5),
                                         move: n["move"] as? String, once: n["once"] as? Bool ?? false, blink: n["blink"] as? Bool ?? false,
                                         next: next, requires: n["requires"] as? String, follow: n["follow"] as? String)
                }
                var evs: [String: [String: String]] = [:]
                if let e = g["events"] as? [String: Any] { for (k, m) in e { evs[k] = m as? [String: String] ?? [:] } }
                graph = Graph(start: g["start"] as? String ?? "idle", nodes: ns, events: evs)
            }
            let skins = (d["skins"] as? [String: Any]).map { Array($0.keys).sorted { $0 == "default" ? true : ($1 == "default" ? false : $0 < $1) } } ?? ["default"]
            out[id] = Spec(id: id, controllers: d["controllers"] as? [String] ?? [], graph: graph, skins: skins)
        }
        return out
    }()
}

// MARK: - Art

final class Clip {
    let frames: [CGImage]
    let seconds: Double
    init(frames: [CGImage], seconds: Double) { self.frames = frames; self.seconds = max(0.02, seconds) }
    func at(_ t: Double) -> Int { frames.isEmpty ? 0 : Int(t / seconds) % frames.count }
    var length: Double { Double(frames.count) * seconds }
}

final class SpriteSet {
    var clips: [String: Clip] = [:]
    var cellW = 60, cellH = 50, groundRow = 48
    var anchorX: CGFloat = 30

    func has(_ c: String) -> Bool { clips[c] != nil }
    func get(_ c: String) -> Clip {
        if let x = clips[c] { return x }
        if c == "run", let x = clips["walk"] { return x }
        if c == "fly", let x = clips["run"] ?? clips["walk"] { return x }
        return clips["idle"] ?? clips.values.first!
    }
}

enum Art {
    private static var cache: [String: SpriteSet] = [:]
    static var skinOf: (String) -> String = { _ in "default" }

    /// The animal's art in its chosen look (colours swapped exactly, like the Windows app).
    static func get(_ id: String) -> SpriteSet {
        let skin = skinOf(id)
        let key = id + "|" + skin
        if let s = cache[key] { return s }
        let s = load(id, skin: skin)
        cache[key] = s
        return s
    }

    static func skins(_ id: String) -> [String] {
        guard let meta = Res.json("art/\(id).json") as? [String: Any], let pals = meta["palettes"] as? [String: Any] else { return ["default"] }
        return Array(pals.keys).sorted { $0 == "default" ? true : ($1 == "default" ? false : $0 < $1) }
    }

    static func skinLabel(_ s: String) -> String {
        s.split(separator: "_").map { $0.prefix(1).uppercased() + $0.dropFirst() }.joined(separator: " ")
    }

    private static func load(_ id: String, skin: String) -> SpriteSet {
        let set = SpriteSet()
        guard let meta = Res.json("art/\(id).json") as? [String: Any] else { return set }
        set.cellW = Int(num(meta["cellW"]) ?? 60)
        set.cellH = Int(num(meta["cellH"]) ?? 50)
        set.groundRow = Int(num(meta["groundY"]) ?? Double(set.cellH - 2))
        set.anchorX = CGFloat(num(meta["anchorX"]) ?? Double(set.cellW) / 2)
        var map: [UInt32: UInt32] = [:]
        if let pals = meta["palettes"] as? [String: Any], let p = pals[skin] as? [String: String] {
            for (from, to) in p { map[hex(from)] = hex(to) }
        }
        let anims = meta["anims"] as? [String: Any] ?? [:]
        for (name, v) in anims {
            guard let a = v as? [String: Any], let strip = png("art/\(id)/\(name).png", recolor: map) else { continue }
            let n = Int(num(a["frames"]) ?? 1)
            var frames: [CGImage] = []
            for i in 0..<n {
                if let f = strip.cropping(to: CGRect(x: i * set.cellW, y: 0, width: set.cellW, height: set.cellH)) { frames.append(f) }
            }
            if !frames.isEmpty { set.clips[name] = Clip(frames: frames, seconds: num(a["seconds"]) ?? 0.2) }
        }
        return set
    }

    private static func hex(_ s: String) -> UInt32 { UInt32(s.trimmingCharacters(in: CharacterSet(charactersIn: "#")), radix: 16) ?? 0 }

    /// Loads a PNG as raw RGBA pixels (exact colours, no colour management), swapping palette colours.
    static func png(_ path: String, recolor: [UInt32: UInt32] = [:]) -> CGImage? {
        guard let d = Res.data(path), let src = CGImageSourceCreateWithData(d as CFData, nil),
              let img = CGImageSourceCreateImageAtIndex(src, 0, nil) else { return nil }
        let w = img.width, h = img.height
        var px = [UInt8](repeating: 0, count: w * h * 4)
        let cs = CGColorSpace(name: CGColorSpace.sRGB)!
        guard let ctx = CGContext(data: &px, width: w, height: h, bitsPerComponent: 8, bytesPerRow: w * 4, space: cs,
                                  bitmapInfo: CGImageAlphaInfo.premultipliedLast.rawValue) else { return img }
        ctx.draw(img, in: CGRect(x: 0, y: 0, width: w, height: h))
        if !recolor.isEmpty {
            for i in stride(from: 0, to: px.count, by: 4) where px[i + 3] == 255 {
                let rgb = (UInt32(px[i]) << 16) | (UInt32(px[i + 1]) << 8) | UInt32(px[i + 2])
                if let to = recolor[rgb] {
                    px[i] = UInt8((to >> 16) & 255); px[i + 1] = UInt8((to >> 8) & 255); px[i + 2] = UInt8(to & 255)
                }
            }
        }
        return ctx.makeImage()
    }
}
