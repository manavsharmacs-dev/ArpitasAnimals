import AppKit

// Arpita's family: Arpit (her twin), Antra (her sister), Mama Soni and Papa Soni; and her best friends, Diya and Tierra. What they do together (photos, hugs, bhangra,
// arguments, the siblings' tussle, a coin toss) is in art/family.json; Mama's velna, Papa's pranks and waving at the bus are here.
// Their words are in personality.json, their pictures come from tools/family_art.py. The Windows app has the same in src/Core/Family.cs.

/// Everyone who's a person.
let humans: Set<String> = ["arpita", "manny", "arpit", "antra", "mama", "papa", "diya", "tierra"]

enum Family {
    static let ids = ["arpit", "antra", "mama", "papa", "diya", "tierra"]
    /// Something big that's there while they're at it: from which second it shows which frames, and what's left of it afterwards.
    struct Prop { let art: String, x: CGFloat, lane: CGFloat, follow: Bool, linger: Double, left: [Int]?, steps: [[Double]] }
    struct Doing {
        let key: String, title: String, buttons: [String], lead: String?, need: [String], from: [String]?, middle: String?, prefer: String?, special: String?, then: String?, face: String
        let min: Int, max: Int, gap: CGFloat, seconds: Double, hop: CGFloat, weight: Double, leadLast: Bool, leadGap: CGFloat, call: String?
        // The little wonders' (wonders.json): any people at all, only in the dark, with the dogs, up in the sky; a gap down the middle, how high they stand, in front of the thing.
        let at: String?, place: String?, when: String?, move: String?, any: Bool, night: Bool, dogs: Bool, sky: Bool, front: Bool, split: CGFloat, lift: CGFloat, set: [Prop]
        let clips: [String: [(Double, String)]], say: [(Double, String, String)], fx: [[String: Any]]
    }
    private static let root = Res.json("art/family.json") as? [String: Any] ?? [:]
    static let twins = root["twins"] as? [String] ?? []
    /// How the Santa hat sits on somebody whose head is smaller than Arpita's: size, and how far down (fine pixels).
    static let hats: [String: (size: CGFloat, drop: CGFloat)] = (root["hats"] as? [String: Any] ?? [:]).compactMapValues { v in (v as? [Any]).flatMap { a in a.count == 2 ? (CGFloat(num(a[0]) ?? 1), CGFloat(num(a[1]) ?? 13)) : nil } }
    static let together: [Doing] = ((root["together"] as? [[String: Any]] ?? []) + (Wonders.root["together"] as? [[String: Any]] ?? [])).map { j in
        func s(_ k: String) -> String? { j[k] as? String }
        func n(_ k: String, _ d: Double) -> Double { num(j[k]) ?? d }
        var clips: [String: [(Double, String)]] = [:]
        for (who, list) in j["clips"] as? [String: [[Any]]] ?? [:] { clips[who] = list.map { (num($0[0]) ?? 0, $0[1] as? String ?? "idle") } }
        func b(_ k: String) -> Bool { j[k] as? Bool ?? false }
        let set: [Prop] = (j["set"] as? [[String: Any]] ?? []).map { q in Prop(art: q["art"] as? String ?? "", x: CGFloat(num(q["x"]) ?? 0), lane: CGFloat(num(q["lane"]) ?? 0), follow: q["follow"] as? Bool ?? false, linger: num(q["linger"]) ?? 0, left: q["left"] as? [Int], steps: (q["steps"] as? [[Any]] ?? []).map { $0.map { num($0) ?? 0 } }) }
        return Doing(key: s("key") ?? "", title: s("title") ?? "", buttons: j["buttons"] as? [String] ?? [], lead: s("lead"), need: j["need"] as? [String] ?? [], from: j["from"] as? [String], middle: s("middle"), prefer: s("prefer"),
                     special: s("special"), then: s("then"), face: s("face") ?? "center", min: Int(n("min", 2)), max: Int(n("max", 6)), gap: CGFloat(n("gap", 34)), seconds: n("seconds", 8), hop: CGFloat(n("hop", 0)), weight: n("weight", 1),
                     leadLast: j["leadLast"] as? Bool ?? false, leadGap: CGFloat(n("leadGap", 0)), call: s("call"), at: s("at"), place: s("place"), when: s("when"), move: s("move"), any: b("any"), night: b("night"), dogs: b("dogs"), sky: b("sky"), front: b("front"), split: CGFloat(n("split", 0)), lift: CGFloat(n("lift", 0)), set: set, clips: clips, say: (j["say"] as? [[Any]] ?? []).map { (num($0[0]) ?? 0, $0[1] as? String ?? "", $0[2] as? String ?? "") }, fx: j["fx"] as? [[String: Any]] ?? [])
    }
    /// The buttons somebody has (the first ones aren't in family.json).
    static func actions(_ id: String) -> [(key: String, title: String)] {
        let own: [String: [(String, String)]] = ["mama": [("rage", "Make Mama mad"), ("doggies", "Love on the dogs")], "papa": [("prank", "Prank somebody"), ("outfit", "New outfit"), ("doggies", "Love on the dogs")]]
        return (own[id] ?? []).map { (key: $0.0, title: $0.1) } + together.filter { $0.buttons.contains(id) }.map { (key: $0.key, title: $0.title) }
    }
    /// Set by the app: changes what somebody's wearing to their next outfit.
    static var nextOutfit: ((String) -> Void)?

    /// Their pictures: 240×224 on a 120×112 canvas, like Manav's. One set per outfit.
    static func looks(_ id: String) -> [String] { let o = outfits(id); return ["default"] + o.keys.filter { $0 != "default" }.sorted() }
    private static func outfits(_ id: String) -> [String: String] { (Res.json("art/\(id).json") as? [String: Any])?["outfits"] as? [String: String] ?? [:] }
    static func art(_ id: String, _ skin: String) -> SpriteSet {
        let set = SpriteSet(), o = outfits(id), look = o[skin] ?? o["default"] ?? ""
        set.cellW = 120; set.cellH = 112; set.groundRow = 107; set.anchorX = 60
        for (name, v) in (Res.json("art/\(id).json") as? [String: Any])?["anims"] as? [String: [String: Any]] ?? [:] {
            guard let strip = Art.png("art/\(id)/\(look)-\(name).png") else { continue }
            let w = strip.height * 120 / 112, n = max(Int(num(v["frames"]) ?? 1), strip.width / max(1, w))          // (Papa's outfits take turns: a longer strip)
            let frames = (0..<n).compactMap { strip.cropping(to: CGRect(x: $0 * w, y: 0, width: w, height: strip.height)) }
            set.clips[name] = Clip(frames: frames, seconds: num(v["seconds"]) ?? 0.2)
            set.bodies[name] = CGRect(x: 42, y: 8, width: 36, height: 100)
        }
        if let walk = set.clips["walk"] { set.clips["run"] = Clip(frames: walk.frames, seconds: 0.09); set.bodies["run"] = set.bodies["walk"] }
        return set
    }
}

/// Several people doing something together, on one clock.
final class Gathering {
    let what: Family.Doing, row: [OceanActor], center: CGFloat, same: String?
    private(set) var lane: CGFloat
    var t = -1.0, wait = 0.0, said = 0, next: [Double], fighting = false, heads: Bool?, shown = false, cloud = rnd(3.5, 5.5), until: Double
    var wrecked = false, finished = false, throwIn = 1.2, arm: [Double], hit: [Double]
    init(_ d: Family.Doing, _ cast: [OceanActor], width: CGFloat, at: (x: CGFloat, lane: CGFloat, flat: Bool)?) {
        arm = cast.map { _ in -9 }; hit = arm
        what = d; same = Family.twins.randomElement(); until = d.seconds
        // In the order they're standing, so nobody has to cross over; the one who belongs in the middle goes there.
        var r = cast.sorted { $0.pet.x < $1.pet.x }
        if let i = r.firstIndex(where: { $0.pet.info.id == d.middle }) { let m = r.remove(at: i); r.insert(m, at: (r.count + 1) / 2) }
        if d.leadLast, let i = r.firstIndex(where: { $0.pet.info.id == d.lead }) { let l = r.remove(at: i); r.insert(l, at: 0) }
        row = r
        let half = (CGFloat(r.count - 1) * d.gap + d.leadGap + d.split) / 2, lo = 60 + half, hi = Swift.max(lo, width - 60 - half), n = CGFloat(r.count)
        center = clamp(at?.x ?? r.reduce(0) { $0 + $1.pet.x } / n, lo, hi); lane = at.map { clamp($0.lane + ($0.flat ? 22 : d.front ? -8 : 2), 4, OceanActor.maxLane - 10) } ?? clamp(r.reduce(0) { $0 + $1.lane } / n, 8, OceanActor.maxLane - 14)
        // Not in the middle of the igloo or the bridge: the whole row stays before it.
        if d.move == nil && (d.at == nil || d.at == "puddle") { for x in stride(from: center - half - 20, through: center + half + 20, by: 20) { lane = Swift.min(lane, Wonders.deepest(Wonders.here, x, width)) } }
        if d.at == "balloon" { lane = Swift.min(lane, Wonders.deepest(Wonders.here, center, width)) }
        next = d.fx.map { num($0["at"]) ?? 0 }
    }
    func place(_ i: Int) -> CGFloat { center + CGFloat(i) * what.gap + (i > 0 ? what.leadGap : 0) + (i >= (row.count + 1) / 2 ? what.split : 0) - (CGFloat(row.count - 1) * what.gap + what.leadGap + what.split) / 2 }
    func one(_ who: String?) -> OceanActor? {
        guard let who = who else { return nil }
        if who.hasPrefix("first:") { return who.dropFirst(6).split(separator: ",").lazy.compactMap { self.one(String($0)) }.first ?? row[0] }
        if who == "lead" { return row.first { $0.pet.info.id == what.lead } }
        if who == "rest" { return row.filter { $0.pet.info.id != what.lead }.randomElement() }
        return row.first { $0.pet.info.id == who }
    }
}
/// Mama with the velna.
final class Velna { let mama: OceanActor; var t = 0.0, target: OceanActor?, swing = -1.0, dogRest = 0.0, patting = 0.0, lineRest = 3.0, calm = false; init(_ m: OceanActor, _ t: OceanActor?) { mama = m; target = t } }
/// Somebody getting away from her.
final class Dodging { let who: OceanActor; var way: CGFloat, jump = -1.0, turn = 0.0; init(_ a: OceanActor, _ way: CGFloat) { who = a; self.way = way } }
/// Papa, tiptoeing up behind somebody.
final class Boo { let papa: OceanActor, them: OceanActor; var part = 0, t = 0.0; init(_ p: OceanActor, _ o: OceanActor) { papa = p; them = o } }
/// Mama or Papa with one of the dogs.
final class Doting { let who: OceanActor, dog: OceanActor, treat = chance(0.35); var t = 0.0, there = false; init(_ a: OceanActor, _ d: OceanActor) { who = a; dog = d } }
final class Waving { let who: OceanActor, x: CGFloat, secs: Double, say: Double, line: String; var t = 0.0; init(_ a: OceanActor, _ x: CGFloat, _ secs: Double, _ say: Double, _ line: String) { who = a; self.line = line; self.x = x; self.secs = secs; self.say = say } }

final class FamilyLife {
    var rest = 25.0, gathering: Gathering?, velna: Velna?, dodging: [Dodging] = [], boo: Boo?, doting: [Doting] = [], waving: [Waving] = []
    var active: Bool { gathering != nil || velna != nil || boo != nil || !doting.isEmpty || !waving.isEmpty }
    func has(_ a: OceanActor) -> Bool {
        gathering?.row.contains { $0 === a } == true || velna?.mama === a || dodging.contains { $0.who === a } || boo?.papa === a || doting.contains { $0.who === a } || waving.contains { $0.who === a }
    }
    /// In a cloud of dust with a sibling.
    func hides(_ a: OceanActor) -> Bool { gathering?.fighting == true && gathering!.row.contains { $0 === a } || gathering != nil && gathering!.what.dogs && gathering!.t >= 0 && a.pet is DogPet }
}

extension OceanWorldModel {
    private func member(_ id: String) -> OceanActor? { actors.first { $0.pet.info.id == id } }
    var dryLand: Bool { flood < 0.02 && !underwater && party == nil }

    /// On the land and not in the middle of something (asked: her buttons can interrupt a visit or a cuddle).
    private func kinReady(_ a: OceanActor?, _ asked: Bool) -> Bool {
        guard let a = a, a.place == .land, !a.headingIn, a.task == nil, !animalPlay.busy(a), !family.has(a), ![.leaving, .arriving].contains(a.pet.activityNow) else { return false }
        if let l = love, l.kind == .deer, l.me === a || l.them === a { return false }
        return asked || a.visit == nil && !inSocial(a) && a.pet.activityNow != .sleeping
    }
    private func take(_ a: OceanActor) { if inCouple(a) { endCouple() }; if let l = love, l.me === a || l.them === a { endLove() }; endVisit(a) }
    private func letGo(_ a: OceanActor) { if a.place == .land { a.pet.y = 0; a.pet.restOnLand(); a.laneTarget = a.lane } }

    private func cast(_ d: Family.Doing, _ asked: Bool, with: String? = nil) -> [OceanActor]? {
        guard dryLand, family.gathering == nil, wonderCan(d) else { return nil }
        let can = actors.filter { a in let id = a.pet.info.id; return humans.contains(id) && kinReady(a, asked) && (d.from == nil || id == d.lead || d.from!.contains(id)) }
        var out: [OceanActor] = []
        for id in [d.lead].compactMap({ $0 }) + d.need { guard let a = can.first(where: { $0.pet.info.id == id }) else { return nil }; out.append(a) }
        if let w = with, let a = can.first(where: { $0.pet.info.id == w }), !out.contains(where: { $0 === a }) { out.append(a) }
        let others = can.filter { a in !out.contains { $0 === a } }.map { a in (a, (a.pet.info.id == d.middle ? -2 : a.pet.info.id == d.prefer && chance(0.6) ? -1 : 0) + rnd(0, 0.9)) }.sorted { $0.1 < $1.1 }
        for (a, _) in others where out.count < d.max { out.append(a) }
        return out.count >= d.min && (d.any || out.contains { Family.ids.contains($0.pet.info.id) }) ? out : nil
    }
    @discardableResult func gather(_ key: String, asked: Bool = true, with: String? = nil) -> Bool {
        guard let d = Family.together.first(where: { $0.key == key }), let c = cast(d, asked, with: with) else { return false }
        c.forEach(take); let g = Gathering(d, c, width: size.width, at: wonderSpot(d)); family.gathering = g; if d.at != nil { wonders.plan = g }
        if let call = d.call, let l = g.one("lead") { l.pet.hush(); voice.speak(l.pet, call) }          // over here!
        return true
    }
    func endGathering() { guard let g = family.gathering else { return }; family.gathering = nil; g.row.forEach(letGo) }
    func endFamily() {
        endGathering()
        let f = family, all = [f.velna?.mama, f.boo?.papa].compactMap { $0 } + f.dodging.map(\.who) + f.doting.map(\.who) + f.waving.map(\.who)
        f.velna = nil; f.boo = nil; f.dodging = []; f.doting = []; f.waving = []; all.forEach(letGo)
    }

    /// Mama has had enough. Whoever is near had better run; `first` is who started it.
    @discardableResult func anger(_ first: OceanActor? = nil, asked: Bool = false) -> Bool {
        guard dryLand, family.velna == nil, let m = member("mama"), kinReady(m, asked) else { return false }
        take(m); family.velna = Velna(m, first); m.pet.hush(); voice.speak(m.pet, "rage"); return true
    }
    @discardableResult func prank(asked: Bool = false) -> Bool {
        guard dryLand, family.boo == nil, let p = member("papa"), kinReady(p, asked) else { return false }
        let can = actors.filter { $0 !== p && !($0.pet is DogPet) && $0.pet.info.id != "atlas" && kinReady($0, asked) }.map { ($0, (humans.contains($0.pet.info.id) ? 0.0 : 1) + rnd(0, 1.4) + Double(abs($0.pet.x - p.pet.x)) / 600) }.sorted { $0.1 < $1.1 }
        guard let them = can.first?.0 else { return false }
        take(p); family.boo = Boo(p, them); voice.speak(p.pet, "prank"); return true
    }
    /// Both of them melt when it comes to Zorro and Bruno.
    @discardableResult func dote(_ id: String, asked: Bool = false) -> Bool {
        guard dryLand, let p = member(id), kinReady(p, asked), let d = actors.filter({ ($0.pet as? DogPet)?.busy == false && $0.place == .land && !inSocial($0) && $0.task == nil }).randomElement() else { return false }
        take(p); family.doting.append(Doting(p, d)); return true
    }
    /// The bus has come for Arpit: everybody on the land waves.
    func goodbye(x: CGFloat, leaving: String = "arpit") {
        guard dryLand else { return }
        if family.gathering != nil { endGathering() }
        for (n, a) in actors.filter({ humans.contains($0.pet.info.id) && $0.pet.info.id != leaving && kinReady($0, true) }).enumerated() { take(a); family.waving.append(Waving(a, x, 6, 0.6 + Double(n) * 1.5, leaving == "tierra" ? "rocket_wave" : "bus_wave")) }
    }
    private func newOutfit(_ a: OceanActor) -> Bool {
        guard let change = Family.nextOutfit, a.place == .land else { return false }
        for i in 0..<14 { addFx(i % 3 == 0 ? "sparkle" : "dust", a.pet.x + CGFloat(rnd(-26, 26)), CGFloat(rnd(6, 100)), a.lane, CGFloat(rnd(-20, 20)), CGFloat(rnd(6, 26)), 0.8) }
        change(a.pet.info.id); a.pet.hush(); voice.speak(a.pet, "outfit"); return true
    }

    /// One of their buttons (or "With the family"). True if it was one; says why when it can't happen.
    func familyCommand(_ id: String, _ key: String) -> Bool {
        let d = Family.together.first { $0.key == key }
        guard d != nil || ["rage", "prank", "outfit", "doggies"].contains(key), humans.contains(id), let a = member(id) else { return false }
        let ok = key == "rage" ? anger(asked: true) : key == "prank" ? prank(asked: true) : key == "outfit" ? newOutfit(a) : key == "doggies" ? dote(id, asked: true) : gather(key, with: d!.max == 2 && d!.lead != id ? id : nil)
        if ok { return true }
        let missing = d.flatMap { d in ([d.lead].compactMap { $0 } + d.need).first { member($0) == nil } }.flatMap { Roster.find($0)?.name }
        a.pet.say(!dryLand || a.place != .land ? "When we're back on land!" : key == "doggies" ? "Where are my doggies?" : missing != nil ? "Where's \(missing!)?" : actors.filter { humans.contains($0.pet.info.id) }.count < 2 ? "Where is everybody?" : "In a minute!", 2.5)
        return true
    }

    // MARK: every tick

    func updateFamily(_ dt: Double) {
        let f = family
        for a in actors where Family.ids.contains(a.pet.info.id) && a.pet.speech != nil && a.place == .land && !animalBusy(a) && !inSocial(a) && a.visit == nil && [.idle, .sitting].contains(a.pet.activityNow) { a.pet.play("smile") }
        if f.active, !dryLand { endFamily() }
        func here(_ a: OceanActor) -> Bool { actors.contains { $0 === a } && a.place == .land && a.task == nil }
        if let g = f.gathering { if g.row.allSatisfy(here) { step(g, dt) } else { endGathering() } }
        if let v = f.velna { if here(v.mama) { step(v, dt) } else { f.velna = nil } }
        for d in f.dodging { if f.velna == nil || f.velna!.t > 13 || !here(d.who) { f.dodging.removeAll { $0 === d }; letGo(d.who) } else { step(d, dt) } }
        if let b = f.boo { if here(b.papa), here(b.them) { step(b, dt) } else { f.boo = nil; letGo(b.papa) } }
        for d in f.doting { if here(d.who), here(d.dog) { step(d, dt) } else { f.doting.removeAll { $0 === d }; letGo(d.who) } }
        for w in f.waving {
            w.t += dt; w.who.pet.clipTime += dt; w.who.pet.facingRight = w.x > w.who.pet.x; w.who.pet.play("laugh"); w.who.pet.y = 0
            if w.t > w.say && w.t - dt <= w.say { w.who.pet.hush(); voice.speak(w.who.pet, w.line) }
            if w.t > w.secs || !here(w.who) { f.waving.removeAll { $0 === w }; letGo(w.who) }
        }
        f.rest -= dt
        guard f.rest <= 0 else { return }
        f.rest = 6
        guard dryLand, !Season.snowing, !f.active, actors.contains(where: { humans.contains($0.pet.info.id) }) else { return }
        var can: [(Double, () -> Bool)] = []
        for d in Family.together where d.weight > 0 && cast(d, false) != nil { can.append((d.weight, { self.gather(d.key, asked: false) })) }
        if kinReady(member("mama"), false) { can.append((0.8, { self.anger() })); can.append((1.6, { self.dote("mama") })) }
        if kinReady(member("papa"), false) { can.append((1.4, { self.prank() })); can.append((1.6, { self.dote("papa") })) }
        var r = rnd(0, can.reduce(0) { $0 + $1.0 })
        for (w, go) in can { r -= w; if r <= 0 { if go() { f.rest = f.gathering?.what.at != nil ? rnd(80, 160) : rnd(30, 60) }; return } }
    }

    private func slide(_ a: OceanActor, to x: CGFloat, _ speed: CGFloat, _ dt: Double, lane: CGFloat? = nil, _ laneSpeed: CGFloat = 60) -> Bool {
        let dx = x - a.pet.x, v = speed * CGFloat(dt)
        if abs(dx) > 2 { a.pet.facingRight = dx > 0 }
        a.pet.x += clamp(dx, -v, v)
        if let l = lane { let q = laneSpeed * CGFloat(dt); a.lane += clamp(clamp(l, 0, OceanActor.maxLane) - a.lane, -q, q); a.laneTarget = a.lane }
        return abs(x - a.pet.x) < 2
    }

    private func step(_ g: Gathering, _ dt: Double) {
        let d = g.what
        for a in g.row { a.pet.clipTime += dt }
        func lane(_ a: OceanActor) -> CGFloat { g.lane - (a.pet.info.id == d.middle ? 1.5 : 0) + (d.key == "selfie" && a.pet.info.id == d.lead ? 1.5 : 0) }
        if g.t < 0 {
            g.wait += dt
            var all = true
            for (i, a) in g.row.enumerated() {
                let there = slide(a, to: g.place(i), d.at != nil ? 120 : 85, dt, lane: lane(a)) && abs(a.lane - lane(a)) < 2
                a.pet.y = 0; a.pet.play(there ? "idle" : "walk"); if there { a.pet.facingRight = g.place(i) <= g.center + 1 } else { all = false }
            }
            if all { g.t = 0; g.row.forEach { $0.pet.hush() } } else if g.wait > 34 { endGathering() }
            return
        }
        g.t += dt
        while g.said < d.say.count, g.t >= d.say[g.said].0 {
            let s = d.say[g.said]; g.said += 1
            if s.2.hasPrefix("!") { if let a = g.one(s.1), let line = s.2.dropFirst().split(separator: "|").randomElement() { a.pet.hush(); a.pet.say(String(line), 3) } }
            else if s.1 == "same", let line = g.same { g.row.forEach { $0.pet.say(line, 2.2) } } else if let a = g.one(s.1) { a.pet.hush(); voice.speak(a.pet, s.2) }
        }
        for (i, f) in d.fx.enumerated() where g.t >= g.next[i] { let e = num(f["every"]); g.next[i] = e != nil && g.t < d.seconds - 1 ? g.next[i] + e! : .infinity; effect(f, g) }
        if d.special == "coin" { coin(g) }
        if d.special == "tussle" { tussle(g, dt) }
        if d.special == "castle", !g.wrecked, g.t >= 13.6 { wreck(g) }
        if d.special == "snowball", g.t < d.seconds - 3 { g.throwIn -= dt; if g.throwIn <= 0 { toss(g) } }
        let beat = voice.beat(elapsed), hop = abs(CGFloat(sin(beat * .pi))), lead = g.one("lead")
        for (i, a) in g.row.enumerated() {
            a.lane = lane(a); a.laneTarget = a.lane; a.pet.x = g.place(i)
            switch d.face {
            case "right": a.pet.facingRight = true
            case "beat": a.pet.facingRight = (Int(floor(beat / 2)) + i) % 2 == 0
            case "lead" where lead != nil && lead !== a: a.pet.facingRight = lead!.pet.x > a.pet.x
            default: a.pet.facingRight = g.place(i) <= g.center + 1
            }
            let id = a.pet.info.id, list = d.clips[id] ?? d.clips[id == d.lead ? "lead" : "rest"] ?? d.clips["all"] ?? [], was = list.last { g.t >= $0.0 }?.1 ?? "idle"
            var c = was, lift = d.lift
            if d.special == "snowball" {
                if g.t - g.arm[i] < 0.4 { c = "pet" } else if g.t > g.hit[i], g.t < g.hit[i] + 0.8 { c = "laugh" }
                if g.t > g.hit[i], g.t < g.hit[i] + 0.3 { lift += 6 }
                if g.t >= g.hit[i], g.t - dt < g.hit[i] { for _ in 0..<5 { addFx("dust", a.pet.x + CGFloat(rnd(-14, 14)), CGFloat(rnd(46, 76)), g.lane, CGFloat(rnd(-30, 30)), CGFloat(rnd(4, 30)), 0.6) } }
            }
            if d.special == "castle", id == "papa", g.t > 12, g.t < 15.4 {          // he can't help himself
                let k = min(1, min(g.t - 12, 15.4 - g.t)); c = k < 1 ? "walk" : "laugh"
                a.pet.x += (g.center - a.pet.x) * CGFloat(k); if k >= 1 { lift = abs(CGFloat(sin(g.t * 9))) * 16 }
            }
            if let move = d.move {
                let m = Moves.person(move, i, g.row.count, g.t, d.seconds, g.center, size.width)
                a.pet.x += (g.center + m.x - a.pet.x) * m.k; lift += m.y * m.k; a.lane += m.lane * m.k; a.laneTarget = a.lane; if m.walk { c = "walk" }; if let r = m.right, m.k > 0.5 { a.pet.facingRight = r }
            }
            a.pet.play(a.pet.sprites.has(c) ? c : ["hug", "smile"].contains(c) ? "laugh" : "idle")
            a.pet.y = lift + (d.hop > 0 ? (i % 2 == 0 ? hop : 1 - hop) * d.hop : 0)
        }
        guard g.t > g.until else { return }
        g.finished = true
        endGathering()
        // An argument that a coin has to settle; a fight that Mama heard.
        if let n = d.then { gather(n) } else if d.special == "tussle", chance(0.45) { anger(g.one("lead")) }
    }

    private func effect(_ f: [String: Any], _ g: Gathering) {
        let kind = f["kind"] as? String ?? "", on = f["on"] as? String ?? "", y = CGFloat(num(f["y"]) ?? 60), life = num(f["life"]) ?? 1, rise = CGFloat(num(f["rise"]) ?? 0)
        func put(_ x: CGFloat, _ lane: CGFloat) { if kind == "splash" { addFx(kind, x + CGFloat(rnd(-14, 14)), y, lane, CGFloat(rnd(-50, 50)), rise, 0.7); return }; addFx(kind, x, y, lane, rise > 0 ? CGFloat(rnd(-12, 12)) : 0, rise, life) }
        switch on {
        case "all": for a in g.row { put(a.pet.x, g.lane) }
        case "reach": for a in g.row { put(a.pet.x + (a.pet.facingRight ? 26 : -26), g.lane) }
        case "camera": put(g.center, g.lane * 0.3)               // in front of them, nearer to us
        case "between": put((g.row[0].pet.x + g.row.last!.pet.x) / 2, g.lane)
        case "hand": let l = g.one("lead") ?? g.row[0]; put(l.pet.x + (l.pet.facingRight ? 34 : -34), g.lane)
        case "random": put(g.row.randomElement()!.pet.x, g.lane)
        default: if let a = g.one(on) { put(a.pet.x, g.lane) }
        }
    }

    /// Papa did it, if he was there; or a wave.
    private func wreck(_ g: Gathering) {
        g.wrecked = true
        let papa = g.one("papa")
        for _ in 0..<12 { addFx(papa != nil ? "dust" : "splash", g.center + CGFloat(rnd(-40, 40)), CGFloat(rnd(4, 40)), g.lane, CGFloat(rnd(-60, 60)), CGFloat(rnd(30, 120)), 0.8) }
        g.row.forEach { $0.pet.hush() }
        papa?.pet.say("Oops! It was like that when I got here.", 4)
        g.row.first { $0.pet.info.id != "papa" }?.pet.say(papa != nil ? "PAPAAA!" : "Noooo! The WAVE!", 3)
    }
    private func toss(_ g: Gathering) {
        g.throwIn = rnd(0.35, 0.8)
        let half = (g.row.count + 1) / 2, i = Int.random(in: 0..<g.row.count), to = i < half ? Int.random(in: half..<g.row.count) : Int.random(in: 0..<half), fly = 0.7
        let x = g.row[i].pet.x + (i < half ? 24 : -24)
        g.arm[i] = g.t; g.hit[to] = g.t + fly
        addFx("snowball", x, 62, g.lane, (g.row[to].pet.x - x) / CGFloat(fly), 190, fly)
    }

    private func coin(_ g: Gathering) {
        guard let a = g.one("lead") else { return }
        let x = g.row.count > 1 ? g.center : a.pet.x + (a.pet.facingRight ? 30 : -30)
        if g.heads == nil, g.t > 1.7 { g.heads = Bool.random(); addFx("coin", x, 62, g.lane, 0, 190, 1.7) }
        if let h = g.heads, !g.shown, g.t > 3.35 {
            g.shown = true; addFx(h ? "coin_heads" : "coin_tails", x, 56, g.lane, 0, 0, 5.5)
            for _ in 0..<5 { addFx("sparkle", x + CGFloat(rnd(-18, 18)), 56 + CGFloat(rnd(-16, 16)), g.lane, 0, 0, 0.7) }
            a.pet.hush(); a.pet.say(h ? "It's HEADS!" : "It's TAILS!", 5)
        }
    }

    private func tussle(_ g: Gathering, _ dt: Double) {
        let now = g.t > 5.2 && g.t < 5.2 + g.cloud
        if now && !g.fighting { g.row.forEach { $0.pet.hush() }; addFx("tussle", g.center, 44, g.lane, 0, 0, g.cloud); g.until = 5.2 + g.cloud + 4.2 }
        if !now && g.fighting, let a = g.one("lead"), let b = g.one("rest") { let won = Bool.random(); voice.speak(a.pet, won ? "tussle_won" : "tussle_lost"); voice.speak(b.pet, won ? "tussle_lost" : "tussle_won") }
        if now && chance(dt * 4) { addFx(chance(0.4) ? "sparkle" : "dust", g.center + CGFloat(rnd(-80, 80)), CGFloat(rnd(4, 96)), g.lane, CGFloat(rnd(-40, 40)), CGFloat(rnd(10, 50)), 0.6) }
        g.fighting = now
    }

    /// She goes for whoever is nearest, they run, and she never quite gets anyone. The dogs are safe, always.
    private func step(_ v: Velna, _ dt: Double) {
        let m = v.mama, p = m.pet, f = family
        v.t += dt; p.clipTime += dt; p.y = 0
        if v.t < 1.5 { if let t = v.target { p.facingRight = t.pet.x > p.x }; p.play("swing"); p.y = abs(CGFloat(sin(v.t * 24))) * 3; return }
        if v.t > 13 {
            if !v.calm { v.calm = true; p.hush(); voice.speak(p, "rage_over"); for _ in 0..<4 { addFx("heart", p.x + CGFloat(rnd(-14, 14)), 92, m.lane, CGFloat(rnd(-14, 14)), CGFloat(rnd(40, 75)), 1.3) } }
            p.play("smile"); if v.t > 16 { f.velna = nil; letGo(m) }
            return
        }
        func canRun(_ a: OceanActor) -> Bool { a !== m && !(a.pet is DogPet) && a.pet.info.id != "atlas" && a.place == .land && a.visit?.inside != true && (f.dodging.contains { $0.who === a } || kinReady(a, true) || f.gathering?.row.contains { $0 === a } == true) }
        func far(_ a: OceanActor) -> CGFloat { abs(a.pet.x - p.x) }
        let can = actors.filter(canRun).sorted { far($0) < far($1) }
        for a in can where far(a) < 230 && !f.dodging.contains(where: { $0.who === a }) {
            if f.gathering?.row.contains(where: { $0 === a }) == true { endGathering() }
            take(a); f.dodging.append(Dodging(a, a.pet.x >= p.x ? 1 : -1))
            if humans.contains(a.pet.info.id) { a.pet.hush(); if f.dodging.filter({ $0.who.pet.speech != nil }).count < 2 { voice.speak(a.pet, "flee") } } else if a.pet.speech == nil { a.pet.say("!!", 1.2) }
        }
        if v.target == nil || !canRun(v.target!) || far(v.target!) > 500 || chance(dt * 0.25) { v.target = can.first }
        // A doggie in the way: she melts for a second.
        v.dogRest -= dt
        if v.patting <= 0, v.dogRest <= 0, let d = actors.first(where: { ($0.pet as? DogPet)?.hidden == false && $0.place == .land && far($0) < 46 }) {
            v.patting = 1.9; v.dogRest = 7; p.facingRight = d.pet.x > p.x; p.hush(); voice.speak(p, "rage_dog"); (d.pet as? DogPet)?.pettedBy(p.x)
        }
        v.patting -= dt
        if v.patting > 0 { p.play("pet"); return }
        guard let t = v.target else { p.play("mad"); return }
        let dx = t.pet.x - p.x
        if v.swing < 0 && abs(dx) < 60 { v.swing = 0; if v.lineRest <= 0 { v.lineRest = 4; p.hush(); voice.speak(p, "rage_swing") } }
        v.lineRest -= dt
        if v.swing >= 0 {
            v.swing += dt; p.play("swing"); p.facingRight = dx > 0
            if v.swing > 0.18 && v.swing - dt <= 0.18 {
                for _ in 0..<4 { addFx("dust", p.x + (p.facingRight ? 48 : -48) + CGFloat(rnd(-8, 8)), CGFloat(rnd(4, 40)), m.lane, CGFloat(rnd(-20, 20)), CGFloat(rnd(8, 26)), 0.6) }
                if let d = f.dodging.first(where: { $0.who === t }), d.jump < 0 { d.jump = 0 }          // missed!
            }
            if v.swing > 0.42 { v.swing = -1 }
            return
        }
        p.play("mad"); if abs(dx) > 30 { _ = slide(m, to: t.pet.x, 150, dt, lane: t.lane) }
    }

    /// Away from Mama, whichever way there's room; cornered, over the top of her.
    private func step(_ d: Dodging, _ dt: Double) {
        guard let m = family.velna?.mama else { return }
        let a = d.who, p = a.pet, lo: CGFloat = 45, hi = size.width - 45, from = p.x - m.pet.x
        p.clipTime += dt; d.turn -= dt
        if d.turn <= 0 && (p.x <= lo && d.way < 0 || p.x >= hi && d.way > 0) { d.way = -d.way; d.turn = 1.6; d.jump = 0 } else if d.turn <= 0 && from * d.way < 0 && abs(from) > 60 { d.way = -d.way }
        if abs(from) > 300 { p.facingRight = from < 0; p.play("idle") } else {
            p.facingRight = d.way > 0; p.play(["run", "scurry", "hop", "belly_slide", "scoot", "waddle", "slither", "walk"].first { p.sprites.has($0) } ?? "idle")
            p.x = clamp(p.x + d.way * clamp(p.info.run * 1.02, 84, 135) * (d.jump >= 0 ? 1.5 : 1) * CGFloat(dt), lo - 1, hi + 1)
        }
        p.y = 0
        if d.jump >= 0 { d.jump += dt / 0.5; if d.jump >= 1 { d.jump = -1 } else { p.y = CGFloat(4 * d.jump * (1 - d.jump)) * (d.turn > 0 ? 70 : 34) } }
    }

    private func step(_ b: Boo, _ dt: Double) {
        let p = b.papa, t = b.them, right = t.pet.x > p.pet.x, isMama = t.pet.info.id == "mama"
        b.t += dt; p.pet.clipTime += dt; p.pet.y = 0
        switch b.part {
        case 0:             // shhh
            p.pet.play("walk")
            let side: CGFloat = right ? -1 : 1, behind = t.pet.x + side * (humans.contains(t.pet.info.id) ? 34 : 24 + t.body("idle").width * t.pet.scale / 2)
            let there = slide(p, to: behind, abs(behind - p.pet.x) > 140 ? 95 : 46, dt, lane: t.lane - 1, 40)      // hurries over, tiptoes the last bit
            if there { b.part = 1; b.t = 0; p.pet.facingRight = right } else if b.t > 20 { family.boo = nil; letGo(p) }
        case 1:
            p.pet.play("idle"); p.pet.facingRight = right
            guard b.t > 0.7 else { return }
            b.part = 2; b.t = 0; p.pet.hush(); p.pet.say("BOO!!", 1.2)
            if !family.has(t), !animalPlay.busy(t) { take(t) }
            t.pet.hop()
            for i in 0..<16 { addFx("confetti\(i % 5)", t.pet.x + CGFloat(rnd(-14, 14)), 70, t.lane, CGFloat(rnd(-70, 70)), CGFloat(rnd(30, 80)), 1.6) }
            if humans.contains(t.pet.info.id) { t.pet.hush(); voice.speak(t.pet, "pranked") } else { t.pet.say("!!", 1.5) }
        default:
            p.pet.play("laugh")
            if b.t > 1.5 && b.t - dt <= 1.5 { if isMama { p.pet.hush() }; voice.speak(p.pet, isMama ? "flee" : "prank_won") }
            if b.t > (isMama ? 1.9 : 4) { family.boo = nil; letGo(p); if isMama { anger(p, asked: true) } }
        }
    }

    private func step(_ d: Doting, _ dt: Double) {
        let p = d.who, g = d.dog
        d.t += dt; p.pet.clipTime += dt; p.pet.y = 0
        if !d.there {
            let right = g.pet.x > p.pet.x; p.pet.play("walk")
            if slide(p, to: clamp(g.pet.x + (right ? -1 : 1) * (g.body("idle").width * g.pet.scale / 2 + 24), 40, size.width - 40), 80, dt, lane: g.lane - 1) { d.there = true; d.t = 0; p.pet.facingRight = g.pet.x > p.pet.x; voice.speak(p.pet, d.treat ? "treat_give" : "pet") } else if d.t > 16 { family.doting.removeAll { $0 === d }; letGo(p) }
            return
        }
        p.pet.play("pet"); (g.pet as? DogPet)?.pettedBy(p.pet.x)
        if chance(dt * 2.5) { addFx("heart", g.pet.x + CGFloat(rnd(-16, 16)), 40, g.lane, CGFloat(rnd(-14, 14)), CGFloat(rnd(40, 75)), 1.3) }
        if d.t > 4.5 { family.doting.removeAll { $0 === d }; letGo(p) }
    }
}
