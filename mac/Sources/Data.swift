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
    /// People have their own page on the picker: give them the tag "human" in roster.json and they're on it.
    var isPerson: Bool { has("human") }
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
    /// Extra buttons: its own little tricks.
    let actions: [(String, String)]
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
            out[id] = Spec(id: id, controllers: d["controllers"] as? [String] ?? [], graph: graph, skins: skins,
                           actions: (d["actions"] as? [[String: Any]] ?? []).compactMap { a in (a["key"] as? String).flatMap { k in (a["label"] as? String).map { (k, $0) } } })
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
    /// Where the body is inside the cell (pixels, y down), per clip. Only filled in by `Art.dry`.
    var bodies: [String: CGRect] = [:]
    func body(_ c: String) -> CGRect { bodies[c] ?? bodies["idle"] ?? CGRect(x: 10, y: 10, width: cellW - 20, height: cellH - 12) }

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
    /// Some pictures say where the hat goes: the pixel in one of these colours.
    static var crowns: Set<UInt32> = []
    static var skinOf: (String) -> String = { _ in "default" }
    /// Its art wearing a particular look, whatever it has on now.
    static func get(_ id: String, as skin: String) -> SpriteSet { let now = skinOf; skinOf = { _ in skin }; defer { skinOf = now }; return get(id) }

    /// The animal's art in its chosen look (colours swapped exactly, like the Windows app).
    static func get(_ id: String) -> SpriteSet {
        let skin = skinOf(id)
        let key = id + "|" + skin
        if let s = cache[key] { return s }
        let s = load(id, skin: skin)
        cache[key] = s
        return s
    }

    /// The animal alone, without the ripples, spray and sparkles painted around it for the plain desktop
    /// (the world has real water). Same idea as the Windows app's `Dry`.
    static func dry(_ id: String) -> SpriteSet {
        if humans.contains(id) || ["inky", "boop", "teddy"].contains(id) { return get(id) }
        let key = id + "|" + skinOf(id) + "|dry"
        if let s = cache[key] { return s }
        let src = get(id), out = SpriteSet()
        out.cellW = src.cellW; out.cellH = src.cellH; out.groundRow = src.groundRow; out.anchorX = src.anchorX
        for (name, clip) in src.clips {
            var union = CGRect.null
            let frames = clip.frames.map { f -> CGImage in
                let (img, box) = bodyOnly(f)
                union = union.union(box)
                return img
            }
            out.clips[name] = Clip(frames: frames, seconds: clip.seconds)
            if !union.isNull { out.bodies[name] = union }
        }
        cache[key] = out
        return out
    }

    private static func bodyOnly(_ f: CGImage) -> (CGImage, CGRect) {
        let w = f.width, h = f.height
        var px = [UInt8](repeating: 0, count: w * h * 4)
        let cs = CGColorSpace(name: CGColorSpace.sRGB)!
        guard let ctx = CGContext(data: &px, width: w, height: h, bitsPerComponent: 8, bytesPerRow: w * 4, space: cs, bitmapInfo: CGImageAlphaInfo.premultipliedLast.rawValue) else { return (f, .null) }
        ctx.draw(f, in: CGRect(x: 0, y: 0, width: w, height: h))
        func isWater(_ i: Int) -> Bool {
            let r = Int(px[i * 4]), g = Int(px[i * 4 + 1]), b = Int(px[i * 4 + 2])
            return b >= 150 && g >= 130 && r <= 190 && b > r + 30
        }
        // A painted waterline is a long flat run of blue touching the body: rub those rows out first.
        for y in (h * 3 / 5)..<h {
            let blue = (0..<w).filter { px[(y * w + $0) * 4 + 3] > 0 && isWater(y * w + $0) }
            if blue.count >= 24 { for x in blue { for k in 0..<4 { px[(y * w + x) * 4 + k] = 0 } } }
        }
        // Keep the biggest connected piece: the animal.
        var group = [Int](repeating: 0, count: w * h), best: [Int] = [], n = 0
        for start in 0..<(w * h) where group[start] == 0 && px[start * 4 + 3] > 0 {
            n += 1
            var members = [start], i = 0
            group[start] = n
            while i < members.count {
                let c = members[i], cx = c % w, cy = c / w
                i += 1
                for dy in -1...1 { for dx in -1...1 {
                    let x = cx + dx, y = cy + dy
                    guard x >= 0, y >= 0, x < w, y < h else { continue }
                    let q = y * w + x
                    if group[q] == 0 && px[q * 4 + 3] > 0 { group[q] = n; members.append(q) }
                } }
            }
            if members.count > best.count { best = members }
        }
        guard !best.isEmpty else { return (f, .null) }
        let keep = group[best[0]]
        for i in 0..<(w * h) where group[i] != keep { for k in 0..<4 { px[i * 4 + k] = 0 } }
        let xs = best.map { $0 % w }, ys = best.map { $0 / w }
        let box = CGRect(x: xs.min()!, y: ys.min()!, width: xs.max()! - xs.min()! + 1, height: ys.max()! - ys.min()! + 1)
        return (ctx.makeImage() ?? f, box)
    }

    /// The looks everyone has on top of the ones in their own json (skins.json, made by tools/skins.py).
    private static let extra = Res.json("art/skins.json") as? [String: [String: [String: String]]] ?? [:]

    static func skins(_ id: String) -> [String] {
        if id == "arpita" { return ArpitaArt.looks }
        if id == "manny" { return MannyArt.looks }
        if Family.ids.contains(id) { return Family.looks(id) }
        let own = (Res.json("art/\(id).json") as? [String: Any])?["palettes"] as? [String: Any] ?? [:]
        return ["default"] + (Array(own.keys).filter { $0 != "default" } + Array((extra[id] ?? [:]).keys)).sorted()
    }

    static func skinLabel(_ s: String) -> String {
        s.split(separator: "_").map { $0.prefix(1).uppercased() + $0.dropFirst() }.joined(separator: " ")
    }

    private static func load(_ id: String, skin: String) -> SpriteSet {
        if id == "arpita" { return ArpitaArt.make(skin) }
        if id == "manny" { return MannyArt.make(skin) }
        if Family.ids.contains(id) { return Family.art(id, skin) }
        let set = SpriteSet()
        guard let meta = Res.json("art/\(id).json") as? [String: Any] else { return set }
        set.cellW = Int(num(meta["cellW"]) ?? 60)
        set.cellH = Int(num(meta["cellH"]) ?? 50)
        set.groundRow = Int(num(meta["groundY"]) ?? Double(set.cellH - 2))
        set.anchorX = CGFloat(num(meta["anchorX"]) ?? Double(set.cellW) / 2)
        // Some looks are drawings of their own: Teddy's, how much wool Boop has ("wool_2", or "mint+wool_2" with a colour), what Inky hides as.
        let drawn = id == "teddy" ? (skin == "default" ? "" : skin) : skin.hasPrefix("wool_") || skin.hasPrefix("camo_") ? skin : skin.contains("+") ? String(skin.split(separator: "+")[1]) : "", skin = String(skin.split(separator: "+").first ?? "default")
        var map: [UInt32: UInt32] = [:]
        if let pals = meta["palettes"] as? [String: Any], let p = pals[skin] as? [String: String] {
            for (from, to) in p { map[hex(from)] = hex(to) }
        }
        for (from, to) in extra[id]?[skin] ?? [:] { map[hex(from)] = hex(to) }
        for c in meta["crowns"] as? [String] ?? [] { crowns.insert(hex(c)) }
        let anims = meta["anims"] as? [String: Any] ?? [:]
        for (name, v) in anims {
            let variant = drawn == "" ? "" : drawn + "-"
            guard let a = v as? [String: Any], let strip = png("art/\(id)/\(variant)\(name).png", recolor: map) else { continue }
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
