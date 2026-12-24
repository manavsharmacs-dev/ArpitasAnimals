import AppKit

// The bottom of the koi pond in the Japanese garden: feeding the koi, diving for pearls, the sunken gate with its bell, the water dragon, the turtle
// taxi, the koi race, the tea party and the lanterns. She clicks the thing itself. The Windows app has the same, with the same numbers, in
// src/Core/Pond.cs. Heights ("up") are in points from the bottom of the water; lines are in art/wonders.json ("pond").

final class Pond {
    /// Where somebody in the water should be. held: carried along (on the dragon or the turtle).
    final class Part { let who: OceanActor; var x: CGFloat = 0, up: CGFloat = 0, clip = "swim", right: Bool?, held = false, there = false, fish = -1; init(_ a: OceanActor) { who = a } }
    struct Koi { var x: CGFloat, up: CGFloat, vx: CGFloat = 0, vy: CGFloat = 0, tx: CGFloat, ty: CGFloat, rest = 0.0; let kind: Int; var right = true }
    struct Flake { let id: Int; var x: CGFloat, up: CGFloat, age = 0.0 }
    struct Oyster { var open = 0.0, rest = 0.0, pink = false }

    static let floor: CGFloat = 116, oysterAt: [CGFloat] = [0.065, 0.30, 0.57, 0.95], lampAt: [CGFloat] = [0.025, 0.26, 0.355, 0.51, 0.61, 0.705, 0.91]
    static let gateAt: CGFloat = 0.17, tableAt: CGFloat = 0.43, flagsAt: CGFloat = 0.655, turtleAt: CGFloat = 0.80, allLamps = 127
    static let seats: [[CGFloat]] = [[0], [-72, 72], [-112, 0, 112], [-124, -44, 44, 124]]
    private static let words = Wonders.root["pond"] as? [String: Any] ?? [:]
    static let toDo: [(key: String, title: String)] = (words["todo"] as? [[String]] ?? []).map { (key: $0[0], title: $0[1]) }
    static let koiNames = words["koi"] as? [String] ?? ["", "", "", ""]
    static func has(_ key: String) -> Bool { key.hasPrefix("pond_") }
    static func line(_ k: String, _ with: String = "") -> String { (words[k] as? String ?? (words[k] as? [String])?.randomElement() ?? "").replacingOccurrences(of: "{0}", with: with) }
    static let says: [String: [(Double, String)]] = (words["say"] as? [String: [[Any]]] ?? [:]).mapValues { $0.map { (num($0[0]) ?? 0, $0[1] as? String ?? "") } }

    // What's kept: her pearls and the lanterns she has lit.
    var pearls = 0, pinks = 0, sincePink = 0, lamps = 0, changed: (() -> Void)?
    var saved: String {
        get { "\(pearls)|\(pinks)|\(sincePink)|\(lamps)" }
        set { let n = newValue.split(separator: "|", omittingEmptySubsequences: false).map { max(0, Int($0) ?? 0) }; if n.count == 4 { pearls = n[0]; pinks = n[1]; sincePink = n[2]; lamps = n[3] & Pond.allLamps } }
    }
    var fish: [Koi] = [], flakes: [Flake] = [], oysters = [Oyster](repeating: Oyster(), count: 4)
    /// What's going on (a "pond_" key), who is in it, and its clock: below zero while they get into place.
    var now: String?, cast: [Part] = [], t = -1.0, winner = -1, diver: Part?, diving = -1, diveFor = 0.0
    var wait = 0.0, secs = 0.0, center: CGFloat = 0, up: CGFloat = 0, rest = 25.0, flakeIn = 0.0, wonAt = 0.0, glow = 0.0, floating = -1.0, pearlAt = CGPoint.zero, floatPink = false
    var said = 0, flakeIds = 0, fortune: String?, dragon = CGPoint(x: -200, y: 0), turtle = CGPoint.zero, dragonRight = true, turtleRight = true, placed = false, pace = [0.0, 0, 0, 0]

    static func ease(_ k: Double) -> CGFloat { let q = clamp(k, 0, 1); return CGFloat(q * q * (3 - 2 * q)) }
    func release(_ a: Part?) { guard let a = a, a.who.guide === a else { return }; a.who.guide = nil; a.who.vx = 0; a.who.vy = 0; a.who.timer = 0; a.who.floating = false }
    func end() { cast.forEach(release); cast = []; now = nil; t = -1; winner = -1; flakes = []; fortune = nil; rest = rnd(45, 90) }
    func endDive() { release(diver); diver = nil; diving = -1 }
}

extension OceanWorldModel {
    private var pondOpen: Bool { place == .garden && underwater && flood >= 1 }
    private func pondFree(_ a: OceanActor) -> Bool { a.place == .water && a.habitat == .diver && a.club == nil && a.guide == nil }
    private func human(_ a: OceanActor) -> Bool { humans.contains(a.pet.info.id) }
    private func pondSay(_ a: OceanActor?, _ s: String?, _ secs: Double = 3.2) { if let a = a, human(a), let s = s, !s.isEmpty { a.pet.hush(); a.pet.say(s, secs) } }
    private func pondBurst(_ x: CGFloat, _ up: CGFloat, _ n: Int, _ frames: Int...) { for f in frames { wonders.burst(x, up - seaDepth, n, .deep, [f]) } }

    /// She clicked something down here (or one of the buttons; asked: whose).
    func pondClick(_ what: String, asked: OceanActor? = nil) {
        let o = wonders.pond, w = size.width
        guard pondOpen else { pondSay(asked, "When we're down in the pond!"); return }
        let near = asked ?? actors.filter { human($0) && $0.place == .water }.min { a, b in a.pet.info.id == "arpita" && b.pet.info.id != "arpita" }
        if what.hasPrefix("pond_lamp") {
            guard let i = Int(what.dropFirst(9)) ?? (0..<7).first(where: { o.lamps >> $0 & 1 == 0 }) else { pondSay(near, Pond.line("lampson")); return }
            o.lamps ^= 1 << i; o.changed?()
            if o.lamps >> i & 1 == 0 { return }
            pondBurst(Pond.lampAt[i] * w, Pond.floor + 60, 8, 0)
            if o.lamps == Pond.allLamps { o.glow = 6; for k in 0..<7 { pondBurst(Pond.lampAt[k] * w, Pond.floor + 70, 5, k % 2) }; pondSay(near, Pond.line("alllamps"), 4) } else if chance(0.5) { pondSay(near, Pond.line("lamp")) }
            return
        }
        if what.hasPrefix("pond_pearl") {
            func far(_ k: Int) -> CGFloat { abs(Pond.oysterAt[k] * w - (near?.pet.x ?? 0)) }
            let ready = (0..<4).filter { o.oysters[$0].rest <= 0 }.min { far($0) < far($1) }
            guard let i = Int(what.dropFirst(10)) ?? ready else { pondSay(near, Pond.line("none")); return }
            if o.diving == i || o.oysters[i].open > 0 { return }
            if o.oysters[i].rest > 0 { pondSay(near, Pond.line("empty")); return }
            o.endDive()
            let x = Pond.oysterAt[i] * w, can = actors.filter { human($0) && pondFree($0) }
            var a = asked.flatMap { q in can.first { $0 === q } }
            if a == nil { a = can.first { $0.pet.info.id == "arpita" } }
            if a == nil { a = can.min { abs($0.pet.x - x) < abs($1.pet.x - x) } }
            guard let a = a else { pondCollect(i, nil); return }
            let side: CGFloat = x < 120 || a.pet.x > x && x < w - 120 ? 46 : -46, p = Pond.Part(a)
            p.x = x + side; p.up = Pond.floor + 50; p.right = side < 0; a.guide = p; o.diver = p; o.diving = i; o.diveFor = 0
            return
        }
        pondStart(what, asked: asked)
    }

    /// Starts one of the six that people do together. False if nobody can.
    @discardableResult func pondStart(_ what: String, asked: OceanActor? = nil) -> Bool {
        let o = wonders.pond, w = size.width
        guard pondOpen, o.now != what, party == nil, ["pond_feed", "pond_shrine", "pond_dragon", "pond_turtle", "pond_race", "pond_tea"].contains(what) else { return false }
        if o.now != nil { o.end() }          // something else, then
        if let a = asked, o.diver?.who === a { o.endDive() }
        let can = actors.filter(pondFree).map { a in (a, a === asked ? -2 : a.pet.info.id == "arpita" ? -1 : human(a) ? rnd(0, 1) : 5 + rnd(0, 1)) }.sorted { $0.1 < $1.1 }.map(\.0)
        var cast = Array(can.filter(human).prefix(what == "pond_race" ? 6 : what == "pond_tea" ? 4 : what == "pond_feed" ? 1 : 2))
        // Nobody else down here? Then one of the animals comes along on the rides.
        if what == "pond_dragon" || what == "pond_turtle", cast.count < 2 { cast += can.filter { !human($0) }.prefix(2 - cast.count) }
        if cast.isEmpty && what != "pond_feed" { return false }
        o.now = what; o.t = -1; o.wait = 0; o.said = 0; o.winner = -1; o.wonAt = 0; o.flakeIn = 0; o.flakes = []
        o.secs = ["pond_feed": 13, "pond_shrine": 13, "pond_dragon": 25, "pond_turtle": 30, "pond_race": 60][what] ?? 25
        cast.sort { $0.pet.x < $1.pet.x }
        switch what {
        case "pond_shrine": o.center = Pond.gateAt * w
        case "pond_tea": o.center = Pond.tableAt * w
        case "pond_turtle": o.center = o.turtle.x
        case "pond_dragon": o.center = clamp(o.dragon.x, 300, w - 300)
        case "pond_race": o.center = w * 0.58
        default: o.center = clamp(cast.first?.pet.x ?? o.fish.reduce(0) { $0 + $1.x } / CGFloat(max(1, o.fish.count)), 170, w - 170)
        }
        o.up = what == "pond_feed" ? cast.isEmpty ? seaDepth * 0.5 : clamp(cast[0].depth + seaDepth, 270, seaDepth - 170) : what == "pond_dragon" ? clamp(o.dragon.y, 270, seaDepth - 260) : Pond.floor
        o.cast = cast.map { a in let p = Pond.Part(a); a.guide = p; return p }
        if what == "pond_race" { let kinds = [0, 1, 2, 3].shuffled(); for (i, a) in o.cast.enumerated() { a.fish = kinds[i % 4] }; o.pace = (0..<4).map { _ in rnd(0, 6.28) } }
        for i in o.cast.indices { pondAim(i) }
        return true
    }

    /// Where the i-th of them belongs at this moment.
    private func pondAim(_ i: Int) {
        let o = wonders.pond, a = o.cast[i], n = o.cast.count, t = o.t, back = i == 0 && n > 1, fl = Pond.floor
        a.clip = "swim"; a.held = false; a.right = nil
        switch o.now {
        case "pond_feed": a.x = o.center; a.up = o.up; a.right = Int(t / 3) % 2 == 0; if t > 0 { a.clip = t < 7 ? "pet" : "laugh" }
        case "pond_shrine":
            // Up beside the bell, and on through the gate at the end.
            let through = Pond.ease((t - 9.5) / 3), two = i == 1
            a.x = o.center + (two ? 102 : -50) + (two ? 110 : 230) * through; a.up = fl + 62; a.right = through > 0 || !two
            a.clip = t > 0.4 && t < 2.4 && i == 0 ? "pet" : t > 3 && t < 9 ? "laugh" : "swim"
        case "pond_dragon": a.x = o.dragon.x + (o.dragonRight ? 1 : -1) * (back ? -58 : 8); a.up = o.dragon.y + (back ? 98 : 106); a.right = o.dragonRight; a.held = t >= 0; a.clip = "ride"
        case "pond_turtle": a.x = o.turtle.x + (o.turtleRight ? 1 : -1) * (back ? -64 : 4); a.up = o.turtle.y + 122; a.right = o.turtleRight; a.held = t >= 0; a.clip = "ride"
        case "pond_race":
            a.x = o.center + (CGFloat(i) - CGFloat(n - 1) / 2) * 92; a.up = fl + 50; a.right = o.fish[max(0, a.fish)].x > a.x
            a.clip = o.winner >= 0 ? o.winner == a.fish ? "laugh" : "idle" : t > 4.5 ? "laugh" : "swim"; if o.winner >= 0, o.winner == a.fish { a.up += CGFloat(abs(sin(wonders.t * 6))) * 12 }
        default: a.x = o.center + Pond.seats[n - 1][min(i, n - 1)]; a.up = fl + 52; a.right = a.x < o.center; a.clip = t < 0 ? "swim" : Int(t / 4) % n == i ? "laugh" : "idle"
        }
    }

    /// One swimmer on the way to its place, or in it (updateWater).
    func stepGuide(_ a: OceanActor, _ g: Pond.Part, _ dt: Double) {
        let p = a.pet, person = human(a), d = CGFloat(dt), dx = g.x - p.x, dy = g.up - seaDepth - a.depth, dist = hypot(dx, dy), near = dist < 7
        if near { g.there = true }
        if g.held && g.there { p.x = g.x; a.depth += dy } else if dist > 0.01 { let go = min(dist, min(g.held ? 420 : 190, 26 + dist * 1.8) * d); p.x += dx / dist * go; a.depth += dy / dist * go }
        if !near && !g.held && abs(dx) > 8 { p.facingRight = dx > 0 } else if let r = g.right { p.facingRight = r }
        a.frameOverride = nil
        let swim = a.swimClip(under: true)
        p.play(person && (near || g.held) ? a.dry.has(g.clip) ? g.clip : g.clip == "ride" || !a.dry.has("laugh") ? swim : "laugh" : swim)
        if p.info.id == "pebble", p.clip == "belly_slide" { let c = a.dry.get(p.clip); a.frameOverride = 1 + Int(p.clipTime / c.seconds) % max(1, c.frames.count - 1) }
        let tilt = near || g.held || dist < 1 ? 0 : clamp(atan2(dy, max(24, abs(dx))), -0.4, 0.4)
        a.pitch += (tilt - a.pitch) * min(1, d * 4); a.vx = 0; a.vy = 0
        if chance(dt * 0.7) { puff(a, 1) }
    }

    private func pondCollect(_ i: Int, _ by: OceanActor?) {
        let o = wonders.pond, pink = o.sincePink >= 14 || chance(0.08)
        o.oysters[i] = .init(open: 6, rest: rnd(150, 260), pink: pink); o.pearls += 1; if pink { o.pinks += 1; o.sincePink = 0 } else { o.sincePink += 1 }
        o.floating = 0; o.floatPink = pink; o.pearlAt = CGPoint(x: Pond.oysterAt[i] * size.width, y: Pond.floor + 26)
        if pink { pondBurst(o.pearlAt.x, Pond.floor + 40, 10, 0, 1) } else { pondBurst(o.pearlAt.x, Pond.floor + 40, 6, 0) }
        o.changed?()
        pondSay(by, pink ? Pond.line("pink") : o.pearls == 1 ? Pond.line("first") : Pond.line("pearl", "\(o.pearls)"), 4)
    }

    func updatePond(_ dt: Double) {
        let o = wonders.pond, w = size.width
        guard place == .garden else { if o.now != nil || o.diver != nil { o.end(); o.endDive() }; return }
        for i in o.oysters.indices { o.oysters[i].open -= dt; o.oysters[i].rest -= dt }
        guard flood > 0 else { if o.now != nil { o.end() }; o.endDive(); return }
        if o.fish.isEmpty { o.fish = (0..<8).map { Pond.Koi(x: CGFloat(rnd(80, Double(w) - 80)), up: CGFloat(rnd(200, Double(seaDepth) - 120)), tx: w / 2, ty: 300, kind: $0 % 4) } }
        if !o.placed { o.placed = true; o.dragon = CGPoint(x: w * 0.55, y: seaDepth * 0.52); o.turtle = CGPoint(x: Pond.turtleAt * w, y: Pond.floor - 14) }
        if !pondOpen || party != nil { if o.now != nil { o.end() }; o.endDive() }
        func lost(_ a: Pond.Part) -> Bool { a.who.guide !== a || a.who.place != .water || !actors.contains { $0 === a.who } }
        if o.cast.contains(where: lost) { o.end() }
        if let d = o.diver, lost(d) { o.endDive() }
        o.glow -= dt
        if o.floating >= 0 { o.floating += dt; if o.floating > 3.4 { o.floating = -1 } }
        if let d = o.diver {
            o.diveFor += dt
            if o.diving >= 0 { if d.there || o.diveFor > 14 { pondCollect(o.diving, d.who); o.diving = -1; d.clip = "laugh"; o.diveFor = -4 } } else if o.diveFor > 0 { o.endDive() }
        }
        mounts(dt)
        if o.now != nil { runPond(dt) } else if pondOpen, party == nil {
            o.rest -= dt
            if o.rest <= 0 {
                o.rest = rnd(45, 90); let people = actors.filter { human($0) && pondFree($0) }.count
                if people > 0, let k = (["pond_feed", "pond_shrine", "pond_dragon", "pond_turtle"] + (people > 1 ? ["pond_race", "pond_tea"] : [])).randomElement() { pondStart(k) }
            }
        }
        swimKoi(dt)
    }

    private func runPond(_ dt: Double) {
        let o = wonders.pond, w = size.width, fl = Pond.floor
        if o.t < 0 {
            o.wait += dt
            let ready = o.cast.allSatisfy(\.there) && (o.now != "pond_dragon" || abs(o.dragon.x - o.center) < 3) && (o.now != "pond_race" || o.fish[0..<4].allSatisfy { abs($0.x - 70) < 14 })
            if ready || o.wait > 16 { o.t = 0; o.cast.forEach { $0.who.pet.hush() } }
        } else { o.t += dt }
        for i in o.cast.indices { pondAim(i) }
        let t = o.t
        guard t >= 0 else { return }
        func at(_ x: Double) -> Bool { t >= x && t - dt < x }
        let say = Pond.says[o.now!] ?? []
        while o.said < say.count, t >= say[o.said].0 { let any = say[o.said].1.split(separator: "|"); o.said += 1; pondSay(o.cast.randomElement()?.who, any.randomElement().map(String.init), 3) }
        switch o.now {
        case "pond_feed":
            o.flakeIn -= dt
            if t < 8, o.flakeIn <= 0, o.flakes.count < 18 { o.flakeIn = 0.22; o.flakeIds += 1; let used = Set(o.flakes.map(\.id)), free = (0..<24).first { !used.contains($0) } ?? 0; o.flakes.append(.init(id: free, x: o.center + CGFloat(rnd(-80, 80)), up: o.up + CGFloat(rnd(50, 80)))) }
        case "pond_shrine":
            if at(1) { pondBurst(o.center, fl + 130, 8, 0, 5) }
            if at(2.8) { o.fortune = Pond.line("fortune"); pondSay(o.cast[0].who, o.fortune, 7) }
            if t > 9.5 { o.fortune = nil }
        case "pond_dragon", "pond_turtle":
            let m = o.now == "pond_dragon" ? o.dragon : o.turtle
            if chance(dt * 2) { pondBurst(m.x + CGFloat(rnd(-90, 90)), m.y + CGFloat(rnd(20, 90)), 1, 0) }
        case "pond_race":
            for (i, a) in o.cast.enumerated() where at(0.2 + Double(i) * 0.5) { pondSay(a.who, Pond.line("pick", Pond.koiNames[a.fish]), 2.4) }
            if at(3.6) { pondSay(o.cast[0].who, Pond.line("go"), 1.6) }
            if o.winner < 0, at(7) || at(10) || at(13), let a = o.cast.randomElement() { pondSay(a.who, Pond.line("cheer", Pond.koiNames[a.fish]), 2) }
            if o.winner < 0, t > 4.5, let first = (0..<4).max(by: { o.fish[$0].x < o.fish[$1].x }), o.fish[first].x >= w - 90 || t > 40 {
                o.winner = first; o.wonAt = t; o.secs = t + 6; pondBurst(o.fish[first].x, o.fish[first].up, 10, 0, 2)
                for a in o.cast { pondSay(a.who, a.fish == first ? Pond.line("won", Pond.koiNames[a.fish]) : chance(0.6) ? Pond.line("lost", Pond.koiNames[a.fish]) : nil, 4) }
            }
        default: if at(12) { pondBurst(o.center, fl + 90, 4, 1) }
        }
        if t > o.secs { o.end() }
    }

    /// The dragon and the turtle, by themselves or with somebody on their backs. A ride goes out past the right and comes back in from the left: right round the pond.
    private func mounts(_ dt: Double) {
        let o = wonders.pond, w = size.width, d = CGFloat(dt), margin: CGFloat = 200, low = Pond.floor - 14, home = Pond.turtleAt * w
        func ride(_ from: CGFloat, _ secs: Double, _ laps: CGFloat) -> CGFloat {
            let k = clamp((o.t - 0.8) / (secs - 1.6), 0, 1), far = laps * (w + 2 * margin) * CGFloat(k - 0.8 * sin(2 * .pi * k) / (2 * .pi))
            return (from + margin + far).truncatingRemainder(dividingBy: w + 2 * margin) - margin
        }
        o.dragonRight = true
        if o.now == "pond_dragon" {
            if o.t < 0 { let q = o.center - o.dragon.x; o.dragon.x += clamp(q, -170 * d, 170 * d); if abs(q) > 3 { o.dragonRight = q > 0 }; o.dragon.y += (o.up - o.dragon.y) * min(1, d * 2) }
            else { o.dragon = CGPoint(x: ride(o.center, 25, 2), y: o.up + CGFloat(sin(clamp((o.t - 0.8) / 23.4, 0, 1) * 6 * .pi)) * min(60, (seaDepth - 480) / 2)) }
        } else {
            o.dragon.x += 15 * d; if o.dragon.x > w + 200 { o.dragon.x = -200 }
            o.dragon.y += (seaDepth * 0.52 + CGFloat(sin(wonders.t * 0.35)) * 26 - o.dragon.y) * min(1, d * 0.8)
        }
        if o.now == "pond_turtle", o.t >= 0 { o.turtle = CGPoint(x: ride(home, 30, 1), y: low + (130 + CGFloat(sin(o.t * 1.2)) * 14) * Pond.ease(o.t / 4) * Pond.ease((30 - o.t) / 4)); o.turtleRight = true }
        else {
            // Back to where it sleeps (it was let go in the middle of a ride, or nothing at all has happened).
            o.turtleRight = abs(o.turtle.x - home) < 4 || o.turtle.x < home
            o.turtle.x += clamp(home - o.turtle.x, -90 * d, 90 * d); o.turtle.y += clamp(low - o.turtle.y, -50 * d, 50 * d)
        }
    }

    private func swimKoi(_ dt: Double) {
        let o = wonders.pond, w = size.width, d = CGFloat(dt), t = o.t
        for i in o.flakes.indices { o.flakes[i].age += dt; o.flakes[i].up -= 24 * d; o.flakes[i].x += CGFloat(sin(o.flakes[i].age * 3 + Double(o.flakes[i].id))) * 10 * d }
        o.flakes.removeAll { $0.up < Pond.floor || $0.age > 12 }
        for i in o.fish.indices {
            var k = o.fish[i], fast: CGFloat = 46; let race = o.now == "pond_race" && i < 4
            defer { o.fish[i] = k }
            if race {
                let lane = Pond.floor + 150 + CGFloat(i) * min(46, (seaDepth - Pond.floor - 260) / 4)
                if t < 4.5 { k.tx = 70; k.ty = lane; fast = 260 }
                else if o.winner < 0 {
                    // Each gets tired and gets going again in its own time; nobody knows who will win.
                    let slow = 0.42 * sin(t * 1.3 + o.pace[i]), quick = 0.22 * sin(t * 2.9 + o.pace[i] * 2), off = min(1, (t - 4.5) / 0.5)
                    let go = (w - 160) / 9.5 * CGFloat((1 + slow + quick) * off)
                    k.x = min(w - 90, k.x + go * d); k.up += (lane + CGFloat(sin(t * 5 + Double(i))) * 4 - k.up) * min(1, d * 4); k.vx = go; k.vy = 0; k.right = true; continue
                } else if i == o.winner { let a = (t - o.wonAt) * 2.2; k.tx = w - 210 + CGFloat(cos(a)) * 60; k.ty = lane + CGFloat(sin(a)) * 40; fast = 200 }
            }
            if o.now == "pond_feed" {
                fast = 150
                func far(_ f: Pond.Flake) -> CGFloat { let dx = abs(f.x - k.x), dy = abs(f.up - k.up); return dx + dy + CGFloat((f.id + i) % 4 * 30) }
                let eat = o.flakes.indices.min { far(o.flakes[$0]) < far(o.flakes[$1]) }
                if let e = eat, i % 2 == o.flakeIds % 2 || o.flakes.count > 5 {
                    k.tx = o.flakes[e].x; k.ty = o.flakes[e].up
                    if abs(k.x - k.tx) < 24, abs(k.up - k.ty) < 14 { o.flakes.remove(at: e); if chance(0.12) { pondBurst(k.x, k.up + 14, 1, 1) } }
                } else { let a = wonders.t * 0.9 + Double(i) * .pi / 4; k.tx = o.center + CGFloat(cos(a)) * CGFloat(96 + i % 3 * 18); k.ty = o.up + CGFloat(sin(a)) * 74 }
            } else if !race {
                k.rest -= dt
                if k.rest <= 0 || abs(k.x - k.tx) + abs(k.up - k.ty) < 20 { k.rest = rnd(5, 13); k.tx = CGFloat(rnd(50, Double(w) - 50)); k.ty = CGFloat(rnd(210, max(240, Double(seaDepth) - 110))) }
            }
            let dx = k.tx - k.x, dy = k.ty - k.up, dist = max(1, hypot(dx, dy)), want = min(fast, dist * 2), q = min(1, d * 3)
            k.vx += (dx / dist * want - k.vx) * q; k.vy += (dy / dist * want * 0.7 - k.vy) * q; k.x += k.vx * d; k.up += k.vy * d
            if abs(k.vx) > 6 { k.right = k.vx > 0 }
            if race, t < 4.5, abs(k.x - 70) < 20 { k.right = true }
        }
    }

    /// What there is to draw. deep: behind the swimmers; water: in front of them.
    func layPond(_ put: (_ id: String, _ art: String, _ frame: Int, _ x: CGFloat, _ y: CGFloat, _ on: Wonders.Part, _ click: String?, _ flip: Bool, _ alpha: Double) -> Void) {
        let o = wonders.pond, w = size.width, t = wonders.t, fl = Pond.floor, clock = o.t
        func one(_ id: String, _ art: String, _ f: Int, _ x: CGFloat, _ up: CGFloat, _ on: Wonders.Part = .deep, _ click: String? = nil, flip: Bool = false, alpha: Double = 1) { put("p_" + id, art, f, x, up - seaDepth, on, click, flip, alpha) }
        func turn(_ rate: Double, _ n: Int) -> Int { Int(t * rate) % n }
        for i in 0..<7 { one("lamp\(i)", "lamp", o.lamps >> i & 1 == 0 ? 0 : 1 + Int(t * 1.3 + Double(i) * 0.6) % 2, Pond.lampAt[i] * w, fl - 8 + (o.glow > 0 ? CGFloat(abs(sin(t * 5 + Double(i)))) * 4 : 0), .deep, "pond_lamp\(i)") }
        one("flags", "flags", turn(3, 3), Pond.flagsAt * w, fl - 6, .deep, "pond_race")
        let gate = Pond.gateAt * w, ringing = o.now == "pond_shrine" && clock > 0.8 && clock < 3.4
        one("gate", "torii", 0, gate, fl - 10, .deep, "pond_shrine"); one("bell", "bell", ringing ? 1 + turn(6, 2) : 0, gate, fl + 58, .deep, "pond_shrine"); one("post", "torii_post", 0, gate, fl - 10, .water)
        for (i, y) in o.oysters.enumerated() { one("oyster\(i)", "oyster", y.open > 0 ? y.open > 5.4 ? y.pink ? 3 : 2 : 4 : y.rest > 0 ? 0 : 1, Pond.oysterAt[i] * w, fl - 12, .deep, "pond_pearl\(i)") }
        // The pot goes round and fills each cup, and the cups float up to them.
        let tea = o.now == "pond_tea" && clock >= 0, table = Pond.tableAt * w, on: Wonders.Part = tea ? .water : .deep, n = tea ? o.cast.count : 4, seat = Pond.seats[n - 1]
        one("table", "tea_table", 0, table, fl - 10, on, "pond_tea")
        let round = tea ? clock.truncatingRemainder(dividingBy: Double(n) * 2) / 2 : 0, pour = min(Int(round), n - 1), pouring = tea && clock < 9
        for i in 0..<n {
            let x = table + (tea ? seat[i] * 0.62 : (CGFloat(i) - 1.5) * 34 + (i > 1 ? 8 : -8)), y = fl + 34 + CGFloat(sin(t * 1.4 + Double(i) * 1.7)) * 3, sip = tea && clock > 9 ? CGFloat(max(0, sin(clock * 0.8 + Double(i) * 1.6))) : 0
            one("cup\(i)", "cup", Int(t * 2 + Double(i)) % 2, x + (tea ? seat[i] * 0.26 * sip : 0), y + sip * 34, on, "pond_tea")
        }
        one("pot", "teapot", pouring && round - Double(pour) > 0.35 ? 1 : 0, pouring ? table + seat[pour] * 0.62 + 34 : table, fl + (pouring ? 74 : 40) + CGFloat(sin(t * 1.1)) * 4, on, "pond_tea")
        let awake = o.now == "pond_turtle" && clock >= 0 || o.turtle.y > fl - 10
        one("turtle", "turtle", awake ? 1 + turn(5, 4) : 0, o.turtle.x, o.turtle.y, o.now == "pond_turtle" && clock >= 0 ? .water : .deep, "pond_turtle", flip: awake && !o.turtleRight)
        let ridden = o.now == "pond_dragon" && clock >= 0
        if o.dragon.x > -190, o.dragon.x < w + 190 { one("dragon", "dragon", turn(ridden ? 10 : 6, 6), o.dragon.x, o.dragon.y, ridden ? .water : .deep, "pond_dragon", flip: !o.dragonRight) }
        if o.now == "pond_race" { one("finish", "finish", 0, w - 62, fl + 120) }
        for (i, k) in o.fish.enumerated() { one("koi\(i)", "pond_koi", k.kind * 4 + Int(t * (abs(k.vx) > 90 ? 12 : 6) + Double(i)) % 4, k.x, k.up - 19, .deep, "pond_feed", flip: !k.right) }
        for f in o.flakes { one("flake\(f.id)", "flake", 0, f.x, f.up) }
        if o.fortune != nil { one("fortune", "fortune", 0, gate, fl + 10 + 8 * Pond.ease(clock - 2.8), .water, alpha: Double(Pond.ease((clock - 2.8) / 0.6))) }
        if o.floating >= 0 { one("pearl", "pearl", o.floatPink ? 1 : 0, o.pearlAt.x, o.pearlAt.y + 70 * Pond.ease(o.floating / 2), .water, alpha: (3.4 - o.floating) / 0.8) }
    }
}
