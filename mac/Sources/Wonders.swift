import AppKit

// The little wonders: things in each world to look at and click. The garden she waters, the record player, the bonfire, the sandcastle, the
// balloon; the bridge and the lanterns; the ice, the sled, the snowman and the cocoa; the jellyfish and the sunken ship; shooting stars,
// fireworks and rainbows. What people do with them is in art/wonders.json (it works like family.json), their pictures come from
// tools/wonders_art.py. The Windows app has the same, with the same numbers, in src/Core/Wonders.cs.

final class Wonders {
    struct Thing { let key: String, art: String, does: String?, place: WorldPlace, at: Double, lane: CGFloat, wide: CGFloat, flat: Bool }
    /// One picture on screen: x is its middle, y its bottom (from the ground on the land, from the bottom of the screen in the sky, from the waterline in the water).
    struct Sprite { let id: String, art: String, frame: Int, x: CGFloat, y: CGFloat, on: Part, lane: CGFloat, click: String?, flip: Bool, alpha: CGFloat }
    enum Part { case land, sky, water, deep }
    struct Bit { let id: Int, art: String, frame: Int, frames: Int, on: Part; var x: CGFloat, y: CGFloat, vx: CGFloat, vy: CGFloat, age = 0.0; let life: Double }
    struct Remains { let art: String, at: String, frames: [Int], x: CGFloat, lane: CGFloat, place: WorldPlace; var left: Double }

    static let root = Res.json("art/wonders.json") as? [String: Any] ?? [:]
    private static let no = root["no"] as? [String: Any] ?? [:], sizes = Res.json("art/wonders_sizes.json") as? [String: [Int]] ?? [:]
    static func place(_ s: String?) -> WorldPlace { s == "arctic" ? .arctic : s == "garden" ? .garden : .beach }
    static func line(_ k: String) -> String? { no[k] as? String ?? (no[k] as? [String])?.randomElement() }
    static func song(_ i: Int) -> String? { (no["music"] as? [String])?[i] }
    static let things: [Thing] = (root["things"] as? [[String: Any]] ?? []).map { j in
        Thing(key: j["key"] as? String ?? "", art: j["art"] as? String ?? "", does: j["does"] as? String, place: place(j["place"] as? String), at: num(j["x"]) ?? 0.5, lane: CGFloat(num(j["lane"]) ?? 0), wide: CGFloat(num(j["wide"]) ?? 0), flat: j["flat"] as? Bool ?? false)
    }
    /// The world she's in, for the buttons.
    static var here = WorldPlace.beach
    static var inPond = false
    static var hereName: String { inPond ? "In the pond" : here == .arctic ? "In the Arctic" : here == .garden ? "In the garden" : "On the beach" }
    /// What anybody can do in this world.
    static func toDo() -> [(key: String, title: String)] {
        inPond ? Pond.toDo : Family.together.filter { $0.at != nil && $0.when == nil && ($0.place == nil || place($0.place) == here) && !($0.sky && here == .arctic) }.map { (key: $0.key, title: $0.title) } + (here == .beach ? [(key: "record", title: "Play a record")] : [])
    }
    static func has(_ key: String) -> Bool { Pond.has(key) || key == "record" || Family.together.contains { $0.at != nil && $0.key == key } }
    /// How far back anybody can walk here: they go round the front of the igloo, not over it.
    static func deepest(_ p: WorldPlace, _ x: CGFloat, _ width: CGFloat) -> CGFloat {
        var lane = OceanActor.maxLane
        for t in things where t.wide > 0 && t.place == p { let k = clamp((abs(x - CGFloat(t.at) * width) - t.wide) / 70, 0, 1); lane = min(lane, t.lane - 6 + (OceanActor.maxLane - t.lane + 6) * k * k * (3 - 2 * k)) }
        return lane
    }
    private static var cache: [String: CGImage] = [:]
    static func image(_ art: String, _ frame: Int) -> CGImage? {
        let key = "\(art)|\(frame)"
        if let i = cache[key] { return i }
        guard let s = sizes[art], let all = Art.png("art/wonders/\(art).png"), let i = all.cropping(to: CGRect(x: min(max(0, frame), s[2] - 1) * s[0], y: 0, width: s[0], height: s[1])) else { return nil }
        cache[key] = i; return i
    }
    static func thing(_ key: String) -> Thing? { things.first { $0.key == key } }
    static let bloom = 6, puddleAt = [0.25, 0.42, 0.75]
    static func hash(_ i: Int, _ k: Int) -> Double { let v = sin(Double(i) * 127.1 + Double(k) * 311.7) * 43758.5453; return v - floor(v) }

    /// How far the garden has grown, and the day it was last watered. It waits for her: a missed day costs nothing.
    var garden = 0, watered = "", changed: (() -> Void)?, clock: () -> Date = { Date() }
    var song = -1, t = 0.0, music = 0.0, puddles = 0.0, rainbow = 0.0, chest = 0.0, star = -1.0, starIn = 25.0, fire = 0.0, fireIn = 0.0, showIn = 5.0, pour = 0.0, wet = false, ids = 0
    /// His notes for the message in a bottle (they come from the locked cottage; no notes, no bottle).
    var notes: () -> [String] = { [] }, bottleIn = 60.0, bottleOut = false, lastNote = ""
    /// How far back everybody was a moment ago (keepOff).
    var lanes: [String: CGFloat] = [:], xs: [String: CGFloat] = [:], lanesAt = WorldPlace.beach
    var bits: [Bit] = [], remains: [Remains] = [], sprites: [Sprite] = [], layers: [String: CALayer] = [:]
    /// What's at the bottom of the garden's pond.
    let pond = Pond()
    /// The one that's going on (it stays until it's been put away).
    var plan: Gathering?
    let sky = CALayer(), water = CALayer(), deep = CALayer()

    func today() -> String { let c = Calendar.current.dateComponents([.year, .month, .day], from: clock()); return String(format: "%04d-%02d-%02d", c.year ?? 0, c.month ?? 0, c.day ?? 0) }
    func fireworks(_ secs: Double) { fire = max(fire, secs) }
    /// For trying things out.
    func now(_ what: String) { if what == "star" { starIn = 0 }; if what == "rainbow" { rainbow = 80; puddles = 120 } }
    func balloonX(_ width: CGFloat) -> CGFloat { CGFloat((0.3 * Double(width) + t * 5).truncatingRemainder(dividingBy: Double(width) + 120)) - 60 }
    func burst(_ x: CGFloat, _ y: CGFloat, _ n: Int, _ on: Part, _ frames: [Int]) {
        for i in 0..<n { ids += 1; bits.append(Bit(id: ids % 24, art: "bits", frame: frames[i % frames.count], frames: 0, on: on, x: x + CGFloat(rnd(-14, 14)), y: y + CGFloat(rnd(-8, 14)), vx: CGFloat(rnd(-36, 36)), vy: CGFloat(rnd(14, 60)), life: rnd(1, 1.8))) }
    }
}

/// How the ones who ride or glide move, from the middle of where they started. The same sums are in src/Core/Wonders.cs.
enum Moves {
    /// k: 0 where they were standing, 1 on their way.
    struct At { var x: CGFloat = 0, y: CGFloat = 0, lane: CGFloat = 0, k: CGFloat = 1, right: Bool? = nil, walk = false }
    private static func ease(_ k: Double) -> Double { let q = clamp(k, 0, 1); return q * q * (3 - 2 * q) }

    static func whole(_ move: String?, _ t: Double, _ secs: Double, _ center: CGFloat, _ width: CGFloat) -> At {
        if move == "balloon" { let up = ease((t - 2.5) / 6) * ease((secs - 1.5 - t) / 6); return At(x: CGFloat(sin((t - 2.5) / (secs - 4) * 2 * .pi) * 90 * up), y: CGFloat(up * 190)) }
        if move == "sled" {
            // Out past one side of the screen and back from the other: they turn round where nobody sees it.
            let p = clamp((t - 2) / (secs - 3.5), 0, 1) * 2 * Double.pi, left = center + 290, right = width - center + 290, s = CGFloat(sin(p))
            return At(x: s * (s > 0 ? right : left), right: cos(p) >= 0)
        }
        return At()
    }
    static func person(_ move: String, _ i: Int, _ n: Int, _ t: Double, _ secs: Double, _ center: CGFloat, _ width: CGFloat) -> At {
        if move == "skate" {
            let a = t * 1.05 + Double(i) * 2 * .pi / Double(n)
            return At(x: CGFloat(sin(a) * 125), lane: CGFloat(cos(a) * 11), k: CGFloat(ease(t / 1.6) * ease((secs - t) / 1.6)), right: cos(a) > 0)
        }
        if move == "bridge" {
            // Up from both ends of the bridge to the middle, and back down the way they came. The deck is an arch, 224 points long.
            let on = min(t - 0.3, secs - 0.4 - t) / 3.4, side: Double = i == 0 ? -1 : 1, d = 17 + 123 * (1 - clamp(on, 0, 1)), walk = on > 0 && on < 1
            return At(x: CGFloat(side * d), y: CGFloat(d > 112 ? 38 * (140 - d) / 28 : 38 + 36 * cos(.pi * d / 224)), right: walk ? (side < 0) == (t < secs / 2) : nil, walk: walk)
        }
        var w = whole(move, t, secs, center, width)
        if move == "sled" { w.x += (w.right == true ? -1 : 1) * (112 - CGFloat(i) * 34); w.y = 14; w.k = CGFloat(ease(t / 0.8)) }
        else { w.x += (CGFloat(i) - CGFloat(n - 1) / 2) * 38; w.y += 6 }
        return w
    }
}

extension OceanWorldModel {
    private var dark: Bool { Season.moonUp }
    private func dog(_ id: String) -> OceanActor? { actors.first { $0.pet.info.id == id && $0.place == .land } }

    /// Whether it could happen here and now (never mind who).
    func wonderCan(_ d: Family.Doing) -> Bool {
        guard d.at != nil else { return true }
        let o = wonders
        if o.plan != nil || d.place != nil && Wonders.place(d.place) != place || d.sky && place == .arctic { return false }
        if d.night && !dark && Season.dayNightOn || d.when == "puddles" && o.puddles <= 0 || d.when == "music" && o.music <= 0 { return false }
        if o.remains.contains(where: { $0.at == d.at && $0.place == place }) { return false }
        return !d.dogs || ["zorro", "bruno"].allSatisfy { id in dog(id).map { a in (a.pet as? DogPet)?.hidden == false && a.task == nil && !animalPlay.busy(a) && !family.has(a) && ![.leaving, .arriving].contains(a.pet.activityNow) } ?? false }
    }
    /// Where they do it.
    func wonderSpot(_ d: Family.Doing) -> (x: CGFloat, lane: CGFloat, flat: Bool)? {
        guard let at = d.at else { return nil }
        if let t = Wonders.thing(at) { return (CGFloat(t.at) * size.width, t.lane, t.flat) }
        return at == "balloon" ? (clamp(wonders.balloonX(size.width), 220, max(220, size.width - 220)), 12, false) : (CGFloat(Wonders.puddleAt.randomElement()!) * size.width, 12, false)
    }
    private func starAt() -> CGPoint { let k = CGFloat(wonders.star / 7); return CGPoint(x: size.width * (0.08 + 0.84 * k), y: size.height * (0.86 - 0.24 * k)) }
    private var shipX: CGFloat { max(360, size.width * 0.3) }
    private var chestX: CGFloat { shipX - 126 }

    /// She clicked one of them.
    func wonder(_ what: String, asked: OceanActor? = nil) {
        if Pond.has(what) { pondClick(what, asked: asked); return }
        let o = wonders
        let who = asked ?? actors.filter { humans.contains($0.pet.info.id) && $0.place == .land && !($0.visit?.inside == true && $0.visit?.there == true) && !family.hides($0) }.min { a, b in a.pet.info.id == "arpita" && b.pet.info.id != "arpita" }
        func say(_ s: String?) { if let w = who, let s = s { w.pet.hush(); w.pet.say(s, 3.2) } }
        switch what {
        case "garden":
            if o.watered == o.today() { say(Wonders.line("watered")); return }
            o.watered = o.today(); o.pour = 2.6; o.garden = min(Wonders.bloom, o.garden + 1); o.changed?()
            say(Wonders.line(o.garden == Wonders.bloom ? "bloom" : "water"))
        case "record":
            o.song = (o.song + 1) % 3; o.music = 24; voice.bpm = [84.0, 120, 144][o.song]; say(Wonders.song(o.song))
            if o.plan == nil { gather("record_dance") }
        case "star":
            guard o.star >= 0 else { return }
            let p = starAt(); o.star = -1; o.starIn = rnd(45, 100); o.burst(p.x, p.y, 14, .sky, [0, 0, 1]); say(Wonders.line("wish"))
        case "bottle":
            let can = o.notes()
            guard o.bottleOut, let reader = who ?? actors.first(where: { $0.place == .land }), let n = (can.count > 1 ? can.filter { $0 != o.lastNote } : can).randomElement() else { return }
            o.lastNote = n; o.bottleOut = false; o.bottleIn = rnd(600, 1200); reader.pet.hush(); reader.pet.say(n, 14)
            for i in 0..<5 { addFx("heart", reader.pet.x + CGFloat(i * 12 - 24), reader.bodyHeight, reader.lane, CGFloat(rnd(-14, 14)), CGFloat(rnd(30, 60)), 1.8) }
        case "chest":
            if o.chest <= 0 { o.chest = 9; o.burst(chestX, 74 - seaDepth, 12, .deep, [2, 3, 2, 1]) }
        default:
            guard let d = Family.together.first(where: { $0.at != nil && $0.key == what }), o.plan?.what.key != what else { return }
            if o.plan != nil { endGathering(); o.plan = nil }          // something else, then
            guard !gather(what, with: asked?.pet.info.id) else { return }
            if let a = asked, !dryLand || a.place != .land { say("When we're back on land!"); return }
            say(Wonders.line(d.night && !dark && Season.dayNightOn ? "night" : d.dogs && (dog("zorro") == nil || dog("bruno") == nil) ? "dogs" : "people"))
        }
    }

    /// Nobody walks through anything: round the front of the igloo and the bridge, and past everything else on the side they came from. After everybody has moved.
    func keepOff(_ dt: Double) {
        let o = wonders; if o.lanesAt != place { o.lanesAt = place; o.lanes = [:]; o.xs = [:] }
        for a in actors {
            let id = a.pet.info.id
            guard a.place == .land else { o.lanes[id] = nil; o.xs[id] = nil; continue }
            let was = o.lanes[id] ?? a.lane, x = a.pet.x, now = a.pet.activityNow
            if !((family.gathering?.t ?? -1) >= 0 && family.has(a)) {
                a.lane = min(a.lane, Wonders.deepest(place, x, size.width))
                // Somebody who has to get to the other side of it walks back out and round its end.
                let going = a.visit != nil && a.visit?.there != true
                var want: CGFloat?
                if let g = family.gathering, g.row.contains(where: { $0 === a }) { want = g.lane } else if case .eat(let t)? = a.task?.kind { want = max(0, t.lane - 1) } else if going { want = a.visit?.lane }
                func side(_ at: CGFloat, _ lane: CGFloat, _ half: CGFloat) {
                    if abs(x - at) > half + 12 { return }
                    let front = was <= lane, round = want.map { front ? $0 > lane : $0 <= lane } ?? false
                    if round, let from = o.xs[id] { let way: CGFloat = from < at ? -1 : 1; a.lane = front ? lane : lane + 1; a.pet.x = clamp(from + way * 100 * CGFloat(dt), 30, size.width - 30); a.pet.facingRight = way > 0 }
                    else if front && a.lane > lane - 3 { a.lane = max(0, lane - 3) }
                    else if !front && a.lane < lane + 1 { a.lane = lane + 1; if a.headingIn { a.pet.x = clamp(a.pet.x + (x < at ? -90 : 90) * CGFloat(dt), 30, size.width - 30) } }
                }
                if a.visit == nil || going, !animalPlay.busy(a), !(a.pet is DogPet) || now == .walking || now == .idle {
                    for t in Wonders.things where t.place == place && !t.flat && t.wide == 0 { side(CGFloat(t.at) * size.width, t.lane, t.key == "garden" ? 58 : 34) }
                    for r in o.remains where r.place == place { side(r.x, r.lane, 36) }
                    if a.visit == nil { for h in homes where h.lift == 0 && h.kind.h > 20 { side(h.x, h.lane, h.kind.w * h.kind.scale / 2) } }
                }
            }
            o.xs[id] = a.pet.x
            o.lanes[id] = a.lane
        }
    }

    func updateWonders(_ dt: Double) {
        let o = wonders; o.t += dt; Wonders.here = place; Wonders.inPond = place == .garden && underwater
        updatePond(dt)
        if let g = o.plan, family.gathering !== g {
            if g.finished { for q in g.what.set where q.left != nil { o.remains.append(.init(art: q.art, at: g.what.at ?? "", frames: q.left!, x: g.center + q.x, lane: g.lane + q.lane, place: place, left: q.linger)) } }
            o.plan = nil
        }
        for i in o.remains.indices { o.remains[i].left -= dt }
        o.remains.removeAll { $0.left <= 0 }
        if let g = o.plan, g.what.dogs, g.t >= 0 {          // they're in the sled's picture
            let x = g.center + Moves.whole("sled", g.t, g.what.seconds, g.center, size.width).x
            for (id, dx) in [("zorro", CGFloat(20)), ("bruno", 90)] { if let d = dog(id) { d.pet.hush(); d.pet.x = clamp(x + dx, 40, size.width - 40) } }
        }
        if o.music > 0 { o.music -= dt; if o.music <= 0 { voice.bpm = 108 } }
        if place == .beach, !o.bottleOut { o.bottleIn -= dt; if o.bottleIn <= 0 { o.bottleOut = !o.notes().isEmpty; o.bottleIn = 60 } }
        o.chest -= dt; o.pour -= dt; o.rainbow -= dt; o.puddles -= dt
        let kind = Outside.shared.now?.kind, raining = kind == "rain" || kind == "storm"
        if o.wet && !raining && place != .arctic { o.puddles = 150; if !dark { o.rainbow = 90 } }
        o.wet = raining
        if o.star >= 0 { o.star += dt; if o.star > 7 { o.star = -1; o.starIn = rnd(45, 100) } }
        else if dark || place == .arctic || o.starIn <= 0 { o.starIn -= dt; if o.starIn <= 0 { o.star = 0 } }

        let c = Calendar.current.dateComponents([.month, .day, .hour], from: o.clock()), hour = c.hour ?? 0
        if c.month == 12 && c.day == 31 && hour >= 18 || c.month == 1 && c.day == 1 && (hour < 3 || hour >= 18) { o.showIn -= dt; if o.showIn <= 0 { o.showIn = 420; o.fireworks(45) } }
        if o.fire > 0 {
            o.fire -= dt; o.fireIn -= dt
            if o.fireIn <= 0 { o.fireIn = rnd(0.35, 0.9); o.ids += 1; o.bits.append(.init(id: 100 + o.ids % 8, art: "firework\(Int.random(in: 0..<3))", frame: 0, frames: 8, on: .sky, x: size.width * CGFloat(rnd(0.1, 0.9)), y: size.height * CGFloat(rnd(0.5, 0.8)), vx: 0, vy: 0, life: 1.4)) }
        }
        if o.music > 0, place == .beach, flood < 0.02, chance(dt * 1.6), let r = Wonders.thing("record") { o.ids += 1; o.bits.append(.init(id: o.ids % 24, art: "bits", frame: 5, frames: 0, on: .land, x: CGFloat(r.at) * size.width + 20, y: r.lane + 74, vx: CGFloat(rnd(4, 24)), vy: CGFloat(rnd(20, 36)), life: 1.8)) }
        for i in o.bits.indices { o.bits[i].age += dt; o.bits[i].x += o.bits[i].vx * CGFloat(dt); o.bits[i].y += o.bits[i].vy * CGFloat(dt); if o.bits[i].frames == 0 { o.bits[i].vy -= 22 * CGFloat(dt) } }
        o.bits.removeAll { $0.age > $0.life }
    }

    /// What there is to draw this moment.
    private func layWonders() {
        let o = wonders, w = size.width, t = o.t, g = o.plan, on = g != nil && g!.t >= 0
        o.sprites = []
        func put(_ id: String, _ art: String, _ frame: Int, _ x: CGFloat, _ y: CGFloat, _ part: Wonders.Part = .land, lane: CGFloat = 0, click: String? = nil, flip: Bool = false, alpha: Double = 1) {
            o.sprites.append(.init(id: id, art: art, frame: frame, x: x, y: y, on: part, lane: lane, click: click, flip: flip, alpha: CGFloat(clamp(alpha, 0, 1))))
        }
        let back = OceanActor.maxLane + 1
        if flood < 0.97 {
            for th in Wonders.things where th.place == place && !o.remains.contains(where: { $0.at == th.key && $0.place == place }) {
                if on, th.key == g!.what.at, !g!.what.set.isEmpty { continue }
                let x = CGFloat(th.at) * w; var f = 0
                if th.key == "garden" {
                    f = o.garden; let slide = CGFloat(2.6 - o.pour) * 20, pouring = o.pour > 0.4 && o.pour < 2.2
                    if o.pour > 0 { put("can", "can", pouring ? 1 : 0, x + 26 - slide, th.lane + 70, lane: th.lane - 1) }
                    if pouring { for i in 0..<4 { put("wet\(i)", "bits", 4, x - 6 - slide - CGFloat(i) * 5, th.lane + 62 - CGFloat((t * 90 + Double(i) * 17).truncatingRemainder(dividingBy: 46)), lane: th.lane - 1.1) } }
                }
                if th.key == "record", o.music > 0 { f = 1 + Int(t * 4) % 2 }
                if th.key == "cocoa" { f = Int(t * 4) % 3 }
                put(th.key, th.art, f, x, th.lane, lane: th.flat ? back : th.key == "bridge" ? th.lane + 4 : th.lane, click: th.does == "" ? nil : th.does ?? th.key)
                if th.key == "bridge" { put("rail", "bridge_rail", 0, x, th.lane, lane: th.lane - 2) }
            }
            for r in o.remains where r.place == place { put("left_" + r.at, r.art, r.frames[0] + Int(t * 7) % r.frames[1], r.x, r.lane, lane: r.lane, alpha: r.left / 2) }
            if on, let g = g {
                for q in g.what.set {
                    let st = q.steps.last { $0[0] <= g.t } ?? q.steps[0], m = q.follow ? Moves.whole(g.what.move, g.t, g.what.seconds, g.center, w) : Moves.At()
                    put("set_" + q.art, q.art, g.wrecked ? 4 : Int(st[1]) + Int(g.t * 8) % Int(st[2]), g.center + q.x + m.x, g.lane + q.lane + m.y, lane: g.lane + q.lane, flip: m.right == false)
                }
                if g.what.special == "castle", g.t > 12.6, g.t < 15.6, g.one("papa") == nil { put("surf", "surf", Int(t * 5) % 2, g.center, -56 + 52 * CGFloat(sin((g.t - 12.6) / 3 * .pi)), lane: -6) }
            }
            if place != .arctic {
                if o.puddles > 0 { for i in 0..<3 { put("puddle\(i)", "puddle", Int(t * 1.5 + Double(i)) % 2, CGFloat(Wonders.puddleAt[i]) * w, 6, lane: back, click: "puddles", alpha: o.puddles / 6) } }
                if o.rainbow > 0 { put("rainbow", "rainbow", 0, w * 0.4, landBase + 70, .sky, alpha: min(90 - o.rainbow, o.rainbow) / 6) }
                if !(on && g!.what.at == "balloon") { put("balloon_far", "balloon_far", 0, o.balloonX(w), size.height * 0.66 + CGFloat(sin(t * 0.4)) * 10, .sky, click: "balloon") }
            }
            if o.star >= 0 { let p = starAt(); put("star", "star", Int(t * 8) % 2, p.x, p.y, .sky, click: "star", alpha: min(o.star, 7 - o.star) * 2) }
            if place == .beach, o.bottleOut { put("bottle", "bottle", Int(t * 0.8) % 2, w * 0.26 + CGFloat(sin(t * 0.3)) * 14, -20 + CGFloat(sin(t * 1.3)) * 3, .water, click: "bottle") }
            if place == .garden, dark { for i in 0..<7 {
                let x = Wonders.hash(i, 7) * 0.4 * Double(w) + Double(i) * Double(w) / 7 + t * (3 + Wonders.hash(i, 8) * 3)
                put("lantern\(i)", "lantern", Int(t * 1.2 + Double(i) * 0.7) % 2, CGFloat(x.truncatingRemainder(dividingBy: Double(w) + 60)) - 30, CGFloat(-14 - Wonders.hash(i, 9) * 16 + sin(t * 1.1 + Double(i)) * 2.5), .water)
            } }
        }
        if place == .arctic, flood > 0 {
            put("ship", "ship", 0, shipX, 14 - seaDepth, .deep)
            put("chest", "chest", o.chest > 0 ? 1 : 0, chestX, 26 - seaDepth, .deep, click: "chest")
            for i in 0..<6 { let d = Double(i); put("jelly\(i)", "jelly\(i % 3)", Int(t * 5 + d * 2) % 6, w * CGFloat(0.08 + 0.17 * d) + CGFloat(sin(t * 0.2 + d * 2)) * 40, seaDepth * CGFloat(0.44 + 0.24 * sin(t * 0.16 + d * 1.7)) - seaDepth, .deep) }
        }
        if place == .garden, flood > 0 { layPond { id, art, f, x, y, on, click, flip, alpha in put(id, art, f, x, y, on, click: click, flip: flip, alpha: alpha) } }
        for b in o.bits where b.on == .deep ? flood > 0 : flood < 0.97 {
            let k = b.age / b.life
            put("bit\(b.id)", b.art, b.frames > 0 ? min(b.frames - 1, Int(k * Double(b.frames))) : b.frame, b.x, b.y, b.on, lane: -8, alpha: b.frames > 0 || k < 0.6 ? 1 : (1 - k) / 0.4)
        }
    }

    /// Inside render's transaction.
    func renderWonders() {
        let o = wonders
        for l in [o.sky, o.water, o.deep] where l.anchorPoint != .zero { l.anchorPoint = .zero }
        if o.sky.superlayer == nil { root.insertSublayer(o.sky, below: landGroup) }
        if o.water.superlayer !== waterGroup { waterGroup.addSublayer(o.water) }
        if o.deep.superlayer !== bed { bed.addSublayer(o.deep) }
        layWonders()
        var seen = Set<String>()
        for s in o.sprites {
            guard let img = Wonders.image(s.art, s.frame) else { continue }
            seen.insert(s.id)
            let parent = s.on == .land ? landPets : s.on == .sky ? o.sky : s.on == .water ? o.water : o.deep
            let l = o.layers[s.id] ?? { let n = CALayer(); n.magnificationFilter = .nearest; n.anchorPoint = CGPoint(x: 0.5, y: 0); o.layers[s.id] = n; return n }()
            if l.superlayer !== parent { l.removeFromSuperlayer(); parent.addSublayer(l) }
            l.contents = img; l.bounds = CGRect(x: 0, y: 0, width: img.width * 2, height: img.height * 2)
            l.position = CGPoint(x: (s.x + (s.on == .land || s.on == .sky ? shift : 0)).rounded(), y: (s.y + (s.on == .land ? 16 : 0)).rounded())
            l.transform = CATransform3DMakeScale(s.flip ? -1 : 1, 1, 1); l.opacity = Float(s.alpha)
            if s.on == .land { l.zPosition = 100 - s.lane }
        }
        for (id, l) in o.layers where !seen.contains(id) { l.removeFromSuperlayer(); o.layers[id] = nil }
    }

    /// The one under the pointer that she can click.
    func wonderAt(_ p: CGPoint) -> String? {
        for s in wonders.sprites.reversed() where s.click != nil {
            guard s.on == .deep || s.id.hasPrefix("p_") ? flood > 0.9 : flood < 0.3, let img = Wonders.image(s.art, s.frame) else { continue }
            let y = s.on == .land ? ground(0) + s.y : s.on == .sky ? s.y : waterline + s.y
            if abs(p.x - s.x) < CGFloat(img.width) * 0.92, p.y > y, p.y < y + CGFloat(img.height) * 2 { return s.click }
        }
        return nil
    }
}
