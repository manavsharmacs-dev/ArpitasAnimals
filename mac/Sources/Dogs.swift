import AppKit

// Zorro and Bruno, with everything from their own app (ZorroBruno): zoomies, play fights, fetch, stealing
// the rope toy, belly rubs and scratches, being picked up, their bed, the leash, barking until they're
// petted, drool and potty breaks, all shaped by their personality sliders.
// The Windows app has the same in src/Core/Dogs.cs.

struct Trait {
    let key: String, title: String, lo: String, hi: String, zorro: Double, bruno: Double
    static let all: [Trait] = [
        Trait(key: "energy", title: "Energy", lo: "Couch potato", hi: "Hyper", zorro: 0.92, bruno: 0.2),
        Trait(key: "speed", title: "Speed", lo: "Slowpoke", hi: "Zippy", zorro: 0.85, bruno: 0.4),
        Trait(key: "playful", title: "Playfulness", lo: "Serious", hi: "Silly", zorro: 0.95, bruno: 0.45),
        Trait(key: "mischief", title: "Mischief", lo: "Angel", hi: "Troublemaker", zorro: 0.85, bruno: 0.1),
        Trait(key: "chase", title: "Chases cursor", lo: "Never", hi: "Obsessed", zorro: 0.75, bruno: 0.2),
        Trait(key: "affection", title: "Neediness", lo: "Independent", hi: "Velcro dog", zorro: 0.7, bruno: 0.95),
        Trait(key: "sleepy", title: "Sleepiness", lo: "Wide awake", hi: "Sleepyhead", zorro: 0.25, bruno: 0.85),
        Trait(key: "wag", title: "Tail wagging", lo: "Chill", hi: "Never stops", zorro: 0.95, bruno: 0.5),
        Trait(key: "bark", title: "Barking", lo: "Quiet", hi: "Chatty", zorro: 0.45, bruno: 0.65),
        Trait(key: "drool", title: "Drool", lo: "Dry", hi: "Waterfall", zorro: 0.05, bruno: 0.7),
        Trait(key: "poop", title: "Potty breaks", lo: "Never", hi: "Often", zorro: 0.25, bruno: 0.45),
    ]
    static func value(_ dog: String, _ key: String) -> Double {
        if let v = UserDefaults.standard.object(forKey: "trait.\(dog).\(key)") as? Double { return v }
        guard let t = all.first(where: { $0.key == key }) else { return 0.5 }
        return dog == "zorro" ? t.zorro : t.bruno
    }
    static func set(_ dog: String, _ key: String, _ v: Double) { UserDefaults.standard.set(clamp(v, 0, 1), forKey: "trait.\(dog).\(key)") }
    /// Back to who he really is.
    static func reset(_ dog: String) { for t in all { UserDefaults.standard.removeObject(forKey: "trait.\(dog).\(t.key)") } }
}

private func sgn(_ v: CGFloat) -> CGFloat { v < 0 ? -1 : 1 }
private func rndF(_ a: Double, _ b: Double) -> CGFloat { CGFloat(rnd(a, b)) }
private func mix(_ a: Double, _ b: Double, _ t: Double) -> Double { a + (b - a) * t }

// MARK: - Their things (x on screen; y = height above the ground it's on)

final class Toy {
    let kind: String, image: CGImage?
    var x: CGFloat, y: CGFloat, lane: CGFloat = 22
    var vx: CGFloat = 0, vy: CGFloat = 0, angle: CGFloat = 0, spin: CGFloat = 0
    var held = false, hidden = false, grounded = false
    weak var carrier: DogPet?
    var thrownAt = -100.0
    var origin: CGFloat = 0
    let layer = CALayer()

    init(_ kind: String, x: CGFloat, y: CGFloat) {
        self.kind = kind; self.x = x; self.y = y
        image = Props.image(kind)
        layer.contents = image; layer.magnificationFilter = .nearest
        layer.bounds = CGRect(x: 0, y: 0, width: w, height: h)
    }
    var w: CGFloat { CGFloat(image?.width ?? 8) * thingPx }
    var h: CGFloat { CGFloat(image?.height ?? 8) * thingPx }
    var free: Bool { !held && carrier == nil }
    var moving: Bool { held || carrier != nil || !hidden && !(grounded && vx == 0) }

    func step(_ dt: CGFloat, _ minX: CGFloat, _ maxX: CGFloat) {
        guard free, !hidden else { grounded = false; return }
        vy -= 1500 * dt
        x += vx * dt; y += vy * dt; angle += spin * dt
        grounded = false
        if y <= h / 2 {
            y = h / 2
            if abs(vy) > 120 { vy = -vy * 0.45; vx *= 0.75; spin *= 0.6 } else {
                vy = 0; vx *= pow(0.02, dt)                // rolls to a stop
                if abs(vx) < 3 { vx = 0 }
                spin = kind == "ball" ? -vx / (h / 2) : spin * pow(0.01, dt)
                if kind != "ball" { angle *= pow(0.001, dt) }
                grounded = true
            }
        }
        if x < minX + w / 2 { x = minX + w / 2; vx = abs(vx) * 0.6 }
        if x > maxX - w / 2 { x = maxX - w / 2; vx = -abs(vx) * 0.6 }
    }
}

final class Poop {
    let x: CGFloat, lane: CGFloat, big: Bool, layer = CALayer(), stink = CALayer()
    init(x: CGFloat, lane: CGFloat, big: Bool) {
        self.x = x; self.lane = lane; self.big = big
        for (l, n) in [(layer, big ? "poop_big" : "poop_small"), (stink, "stink_0")] {
            let img = Props.image(n)
            l.contents = img; l.magnificationFilter = .nearest; l.anchorPoint = CGPoint(x: 0.5, y: 0)
            l.bounds = CGRect(x: 0, y: 0, width: CGFloat(img?.width ?? 9) * thingPx, height: CGFloat(img?.height ?? 8) * thingPx)
        }
        stink.opacity = 0.8
    }
}

final class FightCloud {
    var x: CGFloat, vx: CGFloat = 0, lane: CGFloat, jitter = CGPoint.zero
    let until: Double
    var nextTurn = 0.0
    let a: DogPet, b: DogPet
    var prize: Toy?
    init(x: CGFloat, lane: CGFloat, a: DogPet, b: DogPet, until: Double, prize: Toy?) { self.x = x; self.lane = lane; self.a = a; self.b = b; self.until = until; self.prize = prize }
}

enum Props {
    private static var cache: [String: CGImage] = [:]
    /// One of the dogs' things: ball, stick, toy, poop_big, cloud_0, z, dust, heart...
    static func image(_ name: String) -> CGImage? {
        if let i = cache[name] { return i }
        let i = Art.png("art/dogprops/\(name).png")
        cache[name] = i
        return i
    }
}

// MARK: - What the dogs share

final class Pack {
    var toys: [Toy] = [], poops: [Poop] = []
    var fight: FightCloud?
    var dogs: [DogPet] = []
    var now = 0.0
    var minX: CGFloat = 0, maxX: CGFloat = 1000
    /// Little pictures that float off: kind, x, height, lane, vx, vy, life.
    var puff: (String, CGFloat, CGFloat, CGFloat, CGFloat, CGFloat, Double) -> Void = { _, _, _, _, _, _, _ in }
    /// Where a dog lies on their bed (x, height), or nil if the bed isn't out.
    var bedSpot: (DogPet) -> CGPoint? = { _ in nil }
    var bedLane: CGFloat = 33
    /// Pulls the mouse pointer to this x (the leash), keeping its height.
    var tug: ((CGFloat) -> Void)?
    var mouseBusy = false
    private var lastCursor = CGPoint.zero, lastUserMove = -10.0, tugged: CGFloat?
    var userActive: Bool { now - lastUserMove < 0.5 }
    var busy: Bool { fight != nil || toys.contains(where: \.moving) || dogs.contains(where: \.leashed) }

    func other(_ d: DogPet) -> DogPet? { dogs.first { $0 !== d } }

    func update(_ dt: Double, _ w: World) {
        now = w.now; minX = w.minX; maxX = w.maxX
        dogs = w.pets.compactMap { $0 as? DogPet }
        for d in dogs { d.pack = self }
        if hypot(w.cursor.x - lastCursor.x, w.cursor.y - lastCursor.y) > 0.5, tugged == nil || abs(w.cursor.x - tugged!) > 2 { lastUserMove = now }
        lastCursor = w.cursor; tugged = nil
        for t in toys {
            if let c = t.carrier, c.carrying !== t || !dogs.contains(where: { $0 === c }) { c.carrying = nil; t.carrier = nil }
            if let c = t.carrier {
                let m = c.mouth
                t.x = m.x; t.y = m.y; t.lane = c.lane; t.vx = 0; t.vy = 0; t.angle = 0
            } else { t.step(CGFloat(dt), minX, maxX) }
        }
        stepFight(dt)
        if dogs.isEmpty { fight = nil; clear() }
        while poops.count > 12 { remove(poops[0]) }
    }

    func clear() {
        for t in toys { t.layer.removeFromSuperlayer() }
        toys = []
        for p in poops { remove(p) }
    }
    private func remove(_ p: Poop) { p.layer.removeFromSuperlayer(); p.stink.removeFromSuperlayer(); poops.removeAll { $0 === p } }
    func pull(to x: CGFloat) { tug?(x); tugged = x }

    // MARK: toys

    private func find(_ kind: String) -> Toy {
        if let t = toys.first(where: { $0.kind == kind }) { return t }
        let t = Toy(kind, x: 0, y: 0); toys.append(t); return t
    }
    private func takeBack(_ t: Toy) { t.carrier?.carrying = nil; t.carrier = nil; t.hidden = false; t.held = false }

    /// Bruno's rope toy, dropped next to him.
    func giveToy() {
        guard let d = dogs.first(where: { !$0.isZorro }) ?? dogs.first else { return }
        let t = find("toy"); takeBack(t)
        t.x = d.x + d.dir * d.front * 1.4; t.y = 60; t.vx = 0; t.vy = 0; t.lane = d.lane
    }
    /// From the menu: the ball or stick flies across the land.
    func throwNew(_ kind: String, at x: CGFloat) {
        let t = find(kind); takeBack(t)
        t.x = clamp(x, minX + 20, maxX - 20); t.y = 130; t.lane = 22
        toss(t, vx: (t.x < (minX + maxX) / 2 ? 1 : -1) * rndF(400, 720), vy: rndF(280, 520), origin: t.x)
    }
    func toss(_ t: Toy, vx: CGFloat, vy: CGFloat, origin: CGFloat) {
        t.held = false; t.vx = vx; t.vy = vy; t.spin = -vx * 0.02; t.thrownAt = now
        t.origin = clamp(origin, minX + 60, maxX - 60)
        guard hypot(vx, vy) >= 220 else { return }          // a gentle drop isn't a throw
        for d in dogs where canFetch(d) && (chance(0.55 + 0.45 * d.trait("playful")) || d.mode == .present) { d.startFetch(t) }
    }
    private func canFetch(_ d: DogPet) -> Bool {
        if d.inBed || d.leashed || fight != nil { return false }
        switch d.mode {
        case .held, .fighting, .falling, .squat, .arriving, .leaving: return false
        case .sleep, .nap: return chance(0.2 + d.trait("playful") * 0.4)
        default: return true
        }
    }
    func tryPickup(_ d: DogPet, _ t: Toy) {
        guard t.free else { return }
        let o = other(d)
        if let o = o, o.mode == .fetch, o.fetching === t, abs(o.x - d.x) < 45, chance(0.3 + 0.35 * max(d.trait("mischief"), o.trait("mischief"))) {
            startFight(d, o, rnd(2, 3.5), prize: t); return
        }
        t.carrier = d; d.carrying = t; d.fetching = nil
        d.carryBack(to: t.origin)
        d.say(d.isZorro ? "GOT IT!" : "*proud*")
        if let o = o, o.mode == .fetch, o.fetching === t { lostFetch(o, d) }
    }
    func lostFetch(_ o: DogPet, _ winner: DogPet) {
        o.fetching = nil
        if let t = winner.carrying, chance(o.trait("mischief") * 0.6) { o.startSteal(t, 8); o.say(o.isZorro ? "gimme!" : "hey…") }
        else { o.say(o.isZorro ? "next time!" : "…you win."); o.begin(.sulk, rnd(2, 4), "sit") }
    }
    func stealable(_ d: DogPet) -> Toy? {
        guard let o = other(d), let t = toys.first(where: { $0.kind == "toy" }), !t.held, !t.hidden, canPlay(o) || o.carrying === t else { return nil }
        return t.carrier === o || t.carrier == nil && abs(t.x - o.x) < 140 ? t : nil
    }
    func steal(_ thief: DogPet, _ t: Toy) {
        guard !t.held else { return }
        let victim = t.carrier
        victim?.carrying = nil
        t.carrier = thief; thief.carrying = t; thief.stealing = nil
        let v = victim ?? other(thief)
        thief.playmate = v
        thief.run(.playFlee, to: thief.randomSpot(220), rnd(4, 7))
        thief.say(thief.isZorro ? "hehehe" : "mine now")
        guard let v = v, v.mode != .fighting, !v.inBed, !v.leashed else { return }
        if chance(0.4 + v.trait("playful") * 0.5) { v.playmate = thief; v.begin(.playChase, rnd(4, 7), "run"); v.say(v.isZorro ? "HEY!" : "…HEY.") }
        else if victim != nil { v.say("*sigh*"); v.begin(.sulk, 4, "lie") }
    }
    func drop(_ d: DogPet, gently: Bool = false) {
        guard let t = d.carrying else { return }
        t.carrier = nil; d.carrying = nil
        t.vx = d.dir * (gently ? 30 : 90); t.vy = gently ? 40 : 120
    }
    /// She clicked a toy: the dog gives it up ("throw it!!"), or it bounces.
    func click(_ t: Toy) {
        if let c = t.carrier { drop(c, gently: true); c.say(c.isZorro ? "throw it!!" : "throw it?"); c.begin(.present, 8, "sit") }
        else { t.vx = rndF(-80, 80); t.vy = 420; t.spin = rndF(-8, 8) }
    }
    func grab(_ t: Toy) {
        if let c = t.carrier { c.carrying = nil; t.carrier = nil; c.say(c.isZorro ? "hey!!" : "…oh."); c.begin(.present, 6, "sit") }
        t.held = true; t.vx = 0; t.vy = 0
    }

    // MARK: playing together

    func canPlay(_ d: DogPet) -> Bool {
        fight == nil && !d.inBed && !d.leashed && [.idle, .wander, .sit, .lie, .sleep, .pant, .present, .sulk].contains(d.mode)
    }
    func resolvePlay(_ a: DogPet) {
        guard let b = a.playmate, canPlay(b) else { a.playmate = nil; a.idle(); return }
        a.playmate = nil
        if b.mode == .sleep || b.mode == .lie, chance(1 - b.trait("playful") * 0.8) {
            b.say(b.mode == .sleep ? "zzz…" : "*huff*"); a.say("…fine."); a.zoomies(); return
        }
        if chance(0.3 + b.trait("playful") * 0.6) {
            if chance(0.55) { startFight(a, b, rnd(3, 6)); return }
            b.playmate = a; b.begin(.playChase, rnd(4, 8), "run")
            a.playmate = b; a.run(.playFlee, to: a.randomSpot(200), rnd(4, 8))
            b.say(b.isZorro ? "Get back here!" : "*lumbers after you*")
        } else { b.say(b.isZorro ? "nah" : "*sigh*"); a.zoomies() }
    }
    func caught(_ chaser: DogPet, _ runner: DogPet) {
        guard let t = runner.carrying, chance(0.5) else { startFight(chaser, runner, rnd(2.5, 4.5)); return }
        t.carrier = chaser; chaser.carrying = t; runner.carrying = nil
        chaser.say(chaser.isZorro ? "MINE!" : "mine.")
        chaser.begin(.idle, 3, "wag")
        runner.playmate = nil; runner.begin(.bow, 1.4, "bow")
    }
    func startFight(_ a: DogPet, _ b: DogPet, _ seconds: Double, prize p: Toy? = nil) {
        guard fight == nil else { return }
        var prize = p
        for d in [a, b] {
            if let t = d.carrying { prize = t; t.carrier = nil; d.carrying = nil }
            d.leashed = false; d.inBed = false; d.fetching = nil; d.playmate = nil
            d.land(); d.begin(.fighting, 999)
        }
        prize?.hidden = true
        fight = FightCloud(x: (a.x + b.x) / 2, lane: (a.lane + b.lane) / 2, a: a, b: b, until: now + seconds, prize: prize)
    }
    /// Menu: Zorro runs over and starts it, obviously.
    func playFight(_ asked: DogPet) {
        guard fight == nil else { return }
        guard let o = other(asked) else { asked.say(asked.isZorro ? "where's Bruno?" : "…where's Zorro?"); return }
        let z = asked.isZorro ? asked : o, b = asked.isZorro ? o : asked
        for d in [z, b] { d.leashed = false; if d.inBed || d.mode == .nap { d.letOut() }; if d.mode != .idle { d.idle() } }
        if abs(z.x - b.x) > 200 { z.playmate = b; z.begin(.approach, 12, "run") } else { startFight(z, b, rnd(3, 6)) }
    }
    private func stepFight(_ dt: Double) {
        guard let f = fight else { return }
        if f.a.mode != .fighting || f.b.mode != .fighting || !dogs.contains(where: { $0 === f.a }) || !dogs.contains(where: { $0 === f.b }) { endFight(); return }
        if now > f.nextTurn {
            f.vx = rndF(-90, 90); f.nextTurn = now + rnd(0.3, 0.8)
            let t = Bool.random() ? f.a : f.b
            if Bool.random() { t.say((t.isZorro ? ["Rawr!", "Grr!", "Yip!"] : ["GRRR", "Boof!", "*chomp*"]).randomElement()!, 0.7) }
        }
        f.x = clamp(f.x + f.vx * CGFloat(dt), minX + 80, maxX - 80)
        f.jitter = CGPoint(x: rnd(-2, 2), y: rnd(0, 3))
        if chance(dt * 8) { puff("dust", f.x + rndF(-30, 30), 3, f.lane, rndF(-30, 30), rndF(10, 30), 0.45) }
        if let p = f.prize { p.x = f.x; p.y = 40; p.lane = f.lane }
        if now > f.until { endFight() }
    }
    /// Breaks it up (she clicked the cloud, or they're done).
    func endFight() {
        guard let f = fight else { return }
        fight = nil
        let winner = Bool.random() ? f.a : f.b
        f.a.fling(x: f.x - 28, lane: f.lane, dir: -1)
        f.b.fling(x: f.x + 28, lane: f.lane, dir: 1)
        guard let p = f.prize else { return }
        p.hidden = false; p.carrier = winner; winner.carrying = p
        winner.say(winner.isZorro ? "victory!" : "*wins*", 1.4)
    }

    // MARK: potty

    func addPoop(_ d: DogPet) {
        poops.append(Poop(x: clamp(d.x - d.dir * d.rear * 0.85, minX + 10, maxX - 10), lane: d.lane, big: !d.isZorro))
        if chance(0.4) { d.say(d.isZorro ? "oops" : "*no shame*", 1.3) }
    }
    func scoop(_ p: Poop) {
        remove(p)
        for _ in 0..<5 { puff("sparkle", p.x, 10, p.lane, rndF(-60, 60), rndF(30, 90), 0.7) }
    }
    func scoopAll() { for p in poops { scoop(p) } }
}

// MARK: - One dog

enum DogMode {
    case arriving, idle, wander, sit, lie, sleep, pant, sulk, zoomies, chaseCursor, chaseFriend, petted, bellyRub, scratch, barkForPets, squat
    case approach, bow, playChase, playFlee, steal, fetch, carryBack, present, held, falling, fighting, goNap, nap, bed, leash, skid, leaving, dance, tag, away
}

final class DogPet: Pet {
    var pack: Pack
    private(set) var mode: DogMode = .arriving
    private var began = 0.0, until = 0.0, now = 0.0, reactDelay = 0.0, rate = 1.0
    private var goal: CGFloat = 0, counter = 0
    private var vy: CGFloat = 0, airVx: CGFloat = 0
    private var lastPetted = 0.0, nextPoop = Double.infinity, nextDrool = 0.0, nextFx = 0.0, nextChatter = 0.0, lastPounce = 0.0, chaseRest = rnd(5, 15)
    private var pooped = false, started = false
    private var heldOffset = CGPoint.zero
    /// The pointer: x on screen, y above the ground he's standing on.
    private var cursor = CGPoint.zero
    private var leashTo: CGFloat?, leashPause = 0.0, leashRest = "sit"
    var leashed = false, inBed = false
    var carrying: Toy?, fetching: Toy?, stealing: Toy?
    weak var playmate: DogPet?
    private weak var friend: Pet?
    /// How far back on the land he is, and where he'd like to be (the world moves him there).
    var lane: CGFloat = 20, laneWish: CGFloat?

    init(info: PetInfo, sprites: SpriteSet, x: CGFloat, pack: Pack) { self.pack = pack; super.init(info: info, sprites: sprites, x: x) }

    var isZorro: Bool { info.id == "zorro" }
    var dir: CGFloat { facingRight ? 1 : -1 }
    func trait(_ k: String) -> Double { Trait.value(info.id, k) }

    private var speedMul: CGFloat { CGFloat(0.65 + 0.7 * trait("speed")) * (scale / info.scale).squareRoot() }
    private var walkSpeed: CGFloat { (isZorro ? 52 : 40) * speedMul }
    private var runSpeed: CGFloat { (isZorro ? 190 : 138) * speedMul }
    var front: CGFloat { (isZorro ? 16.5 : 24.5) * scale }
    var rear: CGFloat { (isZorro ? 11.5 : 21.5) * scale }
    var bodyH: CGFloat { (isZorro ? 23 : 39) * scale }
    /// Where a carried toy goes and where the leash clips on (y above his ground).
    var mouth: CGPoint { let run = clip == "run" || clip == "carry_run"; return at(isZorro ? 14 : 23, run ? (isZorro ? 13 : 24) : isZorro ? 14.5 : 30) }
    var collar: CGPoint { at(isZorro ? 7 : 12, isZorro ? 13 : 27) }
    private func at(_ ahead: CGFloat, _ up: CGFloat) -> CGPoint { CGPoint(x: x + dir * ahead * scale, y: y + up * scale) }

    var hidden: Bool { mode == .fighting }
    override var chaseTarget: Pet? { mode == .chaseFriend ? friend : nil }
    override var activityNow: Activity {
        switch mode {
        case .arriving: return .arriving
        case .leaving: return .leaving
        case .chaseFriend: return .chasing
        case .playFlee: return .fleeing
        case .sleep: return .sleeping
        case .bed, .nap: return clip == "sleep" ? .sleeping : .sitting
        case .sit, .lie, .sulk, .present: return .sitting
        case .wander, .barkForPets, .carryBack, .goNap: return .walking
        case .zoomies, .chaseCursor, .approach, .playChase, .steal, .fetch: return .coming
        default: return .idle
        }
    }
    override var wantsFast: Bool { y > 0 && !inBed && mode != .nap || ![.idle, .sit, .lie, .sleep, .pant, .sulk, .present, .bow, .bed, .nap].contains(mode) }
    /// In the middle of something with her or the other dog.
    var busy: Bool { leashed || inBed || ![.idle, .wander, .sit, .lie, .sleep, .pant, .sulk, .chaseFriend, .zoomies, .chaseCursor, .barkForPets, .present].contains(mode) }

    // MARK: modes

    func begin(_ m: DogMode, _ seconds: Double, _ c: String? = nil, rate r: Double = 1) {
        mode = m; began = now; until = now + seconds
        if let c = c { anim(c, r) }
    }
    private func anim(_ c: String, _ r: Double = 1) { play(c); rate = r }
    private var timeUp: Bool { now >= until }
    func land() { y = 0; vy = 0; airVx = 0 }
    func run(_ m: DogMode, to tx: CGFloat, _ seconds: Double) { goal = tx; begin(m, seconds, carrying != nil ? "carry_run" : "run") }
    private var bark: String { (isZorro ? ["Arf!", "Arf arf!", "Yip!", "Woof!"] : ["WOOF.", "Woof!", "Boof.", "WOOF!"]).randomElement()! }

    func randomSpot(_ far: CGFloat) -> CGFloat {
        let lo = pack.minX + rear + 10, hi = pack.maxX - rear - 10
        for _ in 0..<8 { let t = rndF(Double(lo), Double(hi)); if abs(t - x) >= far { return t } }
        return x < (lo + hi) / 2 ? hi : lo
    }
    /// Heads for tx; true on arrival.
    @discardableResult private func go(_ to: CGFloat, _ speed: CGFloat, _ dt: Double, run: Bool) -> Bool {
        let tx = clamp(to, pack.minX + rear + 6, pack.maxX - rear - 6), d = tx - x
        if abs(d) < 3 { return true }
        facingRight = d > 0
        x += sgn(d) * min(abs(d), speed * CGFloat(dt))
        if run { anim(carrying != nil ? "carry_run" : "run", Double(clamp(speed / (isZorro ? 150 : 260), 0.55, 1.8))) }
        else { anim("walk", Double(clamp(speed / (isZorro ? 42 : 88), 0.4, 2.2))) }
        return abs(tx - x) < 3
    }
    private func face(_ px: CGFloat) { if abs(px - x) > 4 { facingRight = px > x } }

    func idle() {
        let w = chance(trait("wag") * 0.8)
        begin(.idle, rnd(2, 6) * (1.7 - trait("energy")), w ? "wag" : "idle", rate: w ? 0.6 + trait("wag") : 1)
    }
    func zoomies() {
        guard !leashed, !inBed else { return }
        counter = Int.random(in: 3...6); goal = randomSpot(250)
        begin(.zoomies, 25, "run")
        if Bool.random() { say(isZorro ? "ZOOMIES!" : "*rare zoomies*") }
    }
    func startFetch(_ t: Toy) {
        let asleep = mode == .sleep || mode == .nap
        if mode == .nap { land() }
        fetching = t; reactDelay = (isZorro ? rnd(0, 0.25) : rnd(0.25, 0.8)) + (asleep ? 0.6 : 0)
        begin(.fetch, 20, "bark")
        if chance(0.6) { say(isZorro ? "!!!" : "!") }
    }
    func startSteal(_ t: Toy, _ secs: Double) { stealing = t; begin(.steal, secs, "run") }
    func carryBack(to tx: CGFloat) { goal = tx; begin(.carryBack, 20, "walk") }
    private func hearts(_ n: Int, ahead: CGFloat = 0) { for _ in 0..<n { pack.puff("heart", x + dir * ahead + rndF(-12, 12), y + bodyH + rndF(0, 8), lane, rndF(-12, 12), rndF(45, 70), 1.3) } }

    // MARK: what she does

    /// One click: he leans into her hand.
    func pet() {
        lastPetted = now; hearts(2)
        switch mode {
        case .held, .fighting, .falling, .leaving, .arriving: return
        case .sleep, .bed, .nap: say("♥ zzz", 1.2); return              // sleepy happy; stays put
        case .barkForPets: say(isZorro ? "♥!" : "finally ♥", 1.8)
        default: break
        }
        petFrom = nil
        begin(.petted, 2.4, "pet_up")
    }
    /// Arpita (her character) is petting him: he leans into her hand for as long as she keeps it up.
    func pettedBy(_ px: CGFloat) {
        if [.held, .fighting, .falling, .leaving, .arriving, .bed, .nap, .sleep].contains(mode) { return }
        petFrom = px; lastPetted = now
        if mode != .petted { hearts(2); begin(.petted, 1, "pet_fwd") } else { until = now + 0.5 }
    }
    private var petFrom: CGFloat?
    /// Off doing something the world is in charge of (a treat, the parade), and back again with `idle()`.
    func away() { pack.drop(self); leashed = false; if inBed || mode == .nap { letOut() }; friend = nil; playmate = nil; land(); begin(.away, 9999) }
    /// Snow: into bed, if it's out.
    func headForBed() { if pack.bedSpot(self) != nil { begin(.goNap, 40, "walk") } }
    /// Arpita has him in her arms / is dancing with him / is running away from him, laughing.
    func liftedUp() { pack.drop(self); begin(.held, 9999, "pet_up") }
    func boogie(_ right: Bool) { if mode != .dance { begin(.dance, 1, "wag", rate: 1.8) }; until = now + 0.4; facingRight = right }
    func follow(_ px: CGFloat) { if mode != .tag { begin(.tag, 1, "run") }; until = now + 0.4; goal = px }
    override func restOnLand() { if mode == .petted || mode == .arriving { idle() } }
    /// Double-click: Zorro rolls over for belly rubs, Bruno does the happy leg-kick.
    func bellyRub() {
        if [.held, .fighting, .falling, .bed, .nap, .leaving].contains(mode) { pet(); return }
        lastPetted = now
        if isZorro { begin(.bellyRub, 4.5, "belly"); say("♥ belly rubs ♥") } else { begin(.scratch, 4.5, "scratch"); say("♥ right there ♥") }
    }
    func pickUp(_ p: CGPoint) {
        guard mode != .fighting, mode != .leaving else { return }
        inBed = false
        heldOffset = CGPoint(x: x - p.x, y: y - p.y - 10); vy = 0; airVx = 0
        begin(.held, 9999, "walk", rate: 2.4)
        if Bool.random() { say(isZorro ? "Wheee!" : "…hm?") }
    }
    func letGo() { vy = 0; airVx = 0; begin(.falling, 5, "walk", rate: 2.4) }
    func fling(x fx: CGFloat, lane l: CGFloat, dir d: CGFloat) {
        x = fx; lane = l; laneWish = l; facingRight = d < 0
        begin(.falling, 5, "walk", rate: 2.4)
        y = 1; vy = 300; airVx = d * 160
    }
    func putInBed() {
        guard pack.bedSpot(self) != nil, mode != .leaving, mode != .fighting else { return }
        leashed = false; pack.drop(self); inBed = true; land()
        begin(.bed, 9999, "lie"); say(isZorro ? "but… zoomies…" : "♥ bed ♥")
    }
    func letOut() {
        guard inBed || mode == .bed || mode == .nap else { return }
        inBed = false; land(); x += isZorro ? -30 : 30
        begin(.idle, 1.5, "wag", rate: 1.2)
    }
    func toggleLeash() {
        if leashed { leashed = false; if mode == .leash || mode == .skid { idle() }; return }
        guard mode != .leaving, mode != .fighting else { return }
        letOut(); pack.drop(self); leashed = true; leashTo = nil
        begin(.leash, 9999, "wag"); say(isZorro ? "WALK?! WALK!!" : "walkies… ok")
    }
    func potty() { if busy && mode != .leash { return }; pooped = false; begin(.squat, 2.2, "squat") }

    override func hop() { pet() }
    override func callTo(_ tx: CGFloat) {
        if [.leaving, .held, .fighting].contains(mode) { return }
        letOut(); counter = 0; begin(.barkForPets, 12, "run")       // runs over and sits by the pointer
    }
    override func leave(_ w: World) {
        leashed = false; inBed = false; pack.drop(self)
        if let f = pack.fight, f.a === self || f.b === self { pack.endFight() }
        goal = x < (w.minX + w.maxX) / 2 ? w.minX - widthPt : w.maxX + widthPt
        begin(.leaving, 30, "run")
    }
    @discardableResult override func trigger(_ s: String) -> Bool { action(s) }

    /// His buttons and menu items.
    func action(_ a: String) -> Bool {
        switch a {
        case "pet": pet()
        case "belly": bellyRub()
        case "zoomies": letOut(); zoomies()
        case "fight": pack.playFight(self)
        case "leash": toggleLeash()
        case "bed": if inBed || mode == .nap { letOut() } else { putInBed() }
        case "potty": potty()
        case "ball", "stick": pack.throwNew(a, at: cursor.x)
        case "toy": pack.giveToy()
        case "scoop": pack.scoopAll()
        default: return false
        }
        return true
    }

    // MARK: what to do next

    private func decide() {
        if inBed { begin(.bed, 9999, "lie"); return }
        if leashed { begin(.leash, 9999, leashRest); leashTo = nil; return }
        let e = trait("energy"), sl = trait("sleepy")
        if mode == .lie || mode == .sit && sl > 0.6, chance(sl * 0.8) { begin(.sleep, rnd(20, 70) * (0.4 + sl), "sleep"); return }
        var o: [(Double, () -> Void)] = [
            (1, { self.idle() }),
            (0.6 + e, { self.goal = self.randomSpot(80); self.begin(.wander, 30, "walk") }),
            (0.4 + (1 - e) * 0.8, { self.begin(.sit, rnd(4, 10) * (1.5 - e), "sit") }),
            (sl * 0.9, { self.begin(.lie, rnd(6, 16) * (0.5 + sl), "lie") }),
            (sl * 0.35, { if self.pack.bedSpot(self) != nil { self.begin(.goNap, 40, "walk") } else { self.idle() } }),
            (e * e * 0.7, { self.zoomies() }),
            (trait("chase") * 0.55, { self.begin(.chaseCursor, rnd(4, 8) * (0.6 + self.trait("chase")), "run") }),
        ]
        if let p = pack.other(self), pack.canPlay(p) { o.append((trait("mischief") * 0.6, { self.playmate = p; self.begin(.approach, 12, "run") })) }
        if let t = pack.stealable(self) { o.append((trait("mischief") * 0.45, { self.startSteal(t, 12) })) }
        if now - lastPetted > mix(300, 45, trait("affection")) { o.append((pow(trait("affection"), 3) * 1.1, { self.counter = 1; self.begin(.barkForPets, 25, "walk") })) }
        var r = rnd(0, o.reduce(0) { $0 + $1.0 })
        for (w, f) in o { r -= w; if r <= 0 { f(); return } }
        idle()
    }
    /// Chasing the other animals around (Zorro chases nearly everyone, then catches his breath).
    private func spotFriend(_ w: World, _ dt: Double) -> Bool {
        chaseRest -= dt
        guard !info.chases.isEmpty, chaseRest <= 0, !leashed, !inBed, chance((0.03 + 0.12 * trait("energy")) * dt) else { return false }
        guard let prey = w.pets.filter({ p in p !== self && p.info.tags.contains { info.chases.contains($0) } && abs(p.x - x) < 500 }).min(by: { abs($0.x - x) < abs($1.x - x) }) else { return false }
        friend = prey; chaseRest = rnd(14, 30)
        begin(.chaseFriend, 2.5 + 2 * trait("energy"), "run")
        prey.fire("startled")
        return true
    }

    // MARK: the loop

    override func update(_ dt: Double, _ w: World) {
        if done { return }
        now = w.now; cursor = w.cursor; laneWish = nil
        if !started {
            started = true; began = now; until = now + 0.35; lastPetted = now; y = 60; vy = -200
            schedulePoop(); nextDrool = now + rnd(5, 15); nextChatter = now + 3
        }
        clipTime += dt * rate
        let nose = x + dir * front * 0.7
        switch mode {
        case .arriving: play("idle"); if y <= 0 { idle() }
        case .idle, .sit, .lie, .pant, .sulk:
            if mode == .idle, spotFriend(w, dt) { break }
            if timeUp { decide() }
        case .wander:
            if spotFriend(w, dt) { break }
            if go(goal, walkSpeed, dt, run: false) || timeUp { if Bool.random() { idle() } else { decide() } }
        case .sleep: if timeUp { idle() }
        case .zoomies:
            if go(goal, runSpeed * 1.3, dt, run: true) { counter -= 1; if counter <= 0 { begin(.pant, rnd(2, 4), "wag", rate: 1.5) } else { goal = randomSpot(250) } }
            if y <= 0 && chance(dt * 0.5) { vy = 230 }
            if timeUp { begin(.pant, 3, "wag", rate: 1.5) }
        case .chaseFriend:
            if let f = friend, !f.done, !timeUp, !go(f.x, runSpeed, dt, run: true), abs(f.x - x) >= 14 { break }
            friend = nil; begin(.pant, rnd(2, 4), "wag", rate: 1.4)
        case .chaseCursor: chaseCursor(dt)
        case .petted:
            face(petFrom ?? cursor.x); anim(petFrom == nil && cursor.y > y + bodyH - 6 ? "pet_up" : "pet_fwd")
            if now > nextFx { hearts(1, ahead: front * 0.6); nextFx = now + 0.35 }
            if timeUp { petFrom = nil; begin(.idle, rnd(1.5, 3), "wag", rate: 0.8 + trait("wag")) }
        case .bellyRub, .scratch:
            if now > nextFx { hearts(1); nextFx = now + 0.4 }
            if timeUp { if mode == .scratch { begin(.sit, 3, "sit") } else { begin(.idle, 2, "wag", rate: 1.6) } }
        case .barkForPets: barkForPets(dt)
        case .squat:
            if !pooped && now - began > 1.3 { pooped = true; pack.addPoop(self); schedulePoop() }
            if timeUp { goal = x + dir * 90; begin(.wander, 6, "walk"); if leashed { decide() } }
        case .approach:
            guard let p = playmate, pack.canPlay(p), !timeUp else { playmate = nil; idle(); break }
            laneWish = p.lane
            if go(p.x - sgn(p.x - x) * (p.front * 0.8 + 26), runSpeed, dt, run: true) { face(p.x); begin(.bow, 1.6, "bow"); say(["Play?!", "Arf! Arf!", "Hey. Hey. HEY."].randomElement()!) }
        case .bow:
            if let p = playmate { face(p.x) }
            if timeUp { if playmate != nil { pack.resolvePlay(self) } else { begin(.idle, 2, "wag", rate: 1.4) } }
        case .playChase:
            guard let p = playmate, p.mode == .playFlee || p.mode == .steal || p.carrying != nil, !timeUp else { playmate = nil; begin(.pant, rnd(2, 4), "wag", rate: 1.3); break }
            laneWish = p.lane
            go(p.x, runSpeed * 0.95, dt, run: true)
            if abs(p.x - x) < 24 + front * 0.5 { pack.caught(self, p) }
        case .playFlee:
            if go(goal, runSpeed, dt, run: true) { goal = randomSpot(150); if let p = playmate, abs(goal - p.x) < abs(x - p.x) { goal = randomSpot(200) } }
            if timeUp { pack.drop(self); playmate = nil; begin(.pant, rnd(2, 4), "wag", rate: 1.4) }
        case .steal:
            guard let t = stealing, !t.held, !t.hidden, t.carrier !== self, !timeUp else { stealing = nil; idle(); break }
            laneWish = t.lane
            go(t.x - dir * front * 0.7, runSpeed, dt, run: true)
            if abs(t.x - nose) < 16 && t.y < bodyH { pack.steal(self, t) }
        case .fetch:
            guard let t = fetching, !t.held, !t.hidden else { fetching = nil; begin(.idle, 2, "wag"); break }
            if let c = t.carrier, c !== self { pack.lostFetch(self, c); break }
            if now - began < reactDelay { face(t.x); break }
            laneWish = t.lane
            if y <= 0 { go(t.x + (t.grounded ? 0 : t.vx * 0.25) - dir * front * 0.7, runSpeed * 1.05, dt, run: true) }
            if abs(t.x - nose) < 16 && t.y < bodyH * 0.75 { pack.tryPickup(self, t) } else if timeUp { fetching = nil; idle() }
        case .carryBack:
            guard carrying != nil else { idle(); break }
            let far = abs(goal - x) > 170
            if go(goal, far ? runSpeed * 0.85 : walkSpeed * 1.3, dt, run: far) {
                pack.drop(self, gently: true); face(cursor.x); begin(.present, 12, "sit"); say(isZorro ? "Again! Again!" : "…again?")
            } else if timeUp { pack.drop(self); idle() }
        case .present: face(cursor.x); if timeUp { idle() }
        case .held: x = cursor.x + heldOffset.x; y = max(0, cursor.y + heldOffset.y)
        case .falling: if y <= 0 && vy <= 0 && now - began > 0.05 { landed() }
        case .fighting: if let f = pack.fight, f.a === self || f.b === self { x = f.x; y = 0; laneWish = f.lane } else { idle() }
        case .goNap:
            guard let b = pack.bedSpot(self), !timeUp else { idle(); break }
            laneWish = pack.bedLane
            if go(b.x, walkSpeed, dt, run: false) && abs(lane - pack.bedLane) < 2 { begin(.nap, rnd(40, 120) * (0.5 + trait("sleepy")), "lie") }
        case .bed, .nap:
            guard let b = pack.bedSpot(self) else { inBed = false; land(); idle(); break }
            x = b.x; y = b.y; lane = pack.bedLane; laneWish = lane; facingRight = isZorro
            if now - began > 4 { play("sleep") }
            rate = 1
            if mode == .nap && timeUp && !Season.snowing { letOut() }
        case .leash, .skid: leashStep(dt)
        case .away: break
        case .dance: if y <= 0 { vy = 130 }; if timeUp { begin(.pant, 2, "wag", rate: 1.5) }
        case .tag: if abs(goal - x) > 46 { go(goal, runSpeed, dt, run: true) } else { anim("bark") }; if timeUp { begin(.pant, 3, "wag", rate: 1.5) }
        case .leaving:
            facingRight = goal > x; anim("run"); y = 0
            x += sgn(goal - x) * min(abs(goal - x), runSpeed * 1.2 * CGFloat(dt))
            if abs(goal - x) < 3 { done = true }
            return
        }
        ambient()
        physics(CGFloat(dt))
        x = clamp(x, w.minX + rear, w.maxX - rear)
    }

    private func chaseCursor(_ dt: Double) {
        let dx = cursor.x - x
        if abs(dx) > 18 + front * 0.3 { if y <= 0 { go(cursor.x, runSpeed, dt, run: true) } } else {
            face(cursor.x)
            if cursor.y < bodyH * 1.9 && y <= 0 && now - lastPounce > 0.9 { vy = isZorro ? 390 : 280; lastPounce = now; anim("run", 0.3) }   // pounce!
            else if y <= 0 { anim("bark"); if now > nextChatter { say(bark, 0.9); nextChatter = now + rnd(1.2, 2.5) } }
        }
        if timeUp { if Bool.random() { begin(.bow, 1.2, "bow") } else { begin(.pant, 2.5, "wag", rate: 1.4) } }
    }
    private func barkForPets(_ dt: Double) {
        let gap = 30 + front, called = counter == 0         // "Come here!" runs over; otherwise he trots up and asks
        if abs(cursor.x - x) > gap + 50 { go(cursor.x - sgn(cursor.x - x) * gap, called ? runSpeed : walkSpeed * 1.4, dt, run: called) } else {
            face(cursor.x)
            if called { begin(.present, rnd(4, 7), "sit"); return }
            anim("bark")
            if now > nextChatter { say(isZorro ? "Arf! (pet me)" : ["WOOF.", "Woof! Woof!", "BOOF. (scratches pls)", "Woof?"].randomElement()!, 1.1); nextChatter = now + rnd(1.2, 1.8) }
        }
        if timeUp { begin(.sulk, rnd(4, 8), "lie"); if !called { say("*sigh*") } }
    }

    static let leashLength: CGFloat = 190
    private func leashStep(_ dt: Double) {
        let L = DogPet.leashLength, dx = cursor.x - x
        if pack.userActive {
            leashTo = nil
            if abs(dx) > L {
                // She's pulling: he gets dragged along, paws braced.
                x = cursor.x - sgn(dx) * L; facingRight = dx > 0
                if mode != .skid { begin(.skid, 0.4, "sit") } else { until = now + 0.3 }
            } else if mode == .leash {
                if abs(dx) > L * 0.55 { let r = abs(dx) > L * 0.85; go(cursor.x - sgn(dx) * L * 0.3, r ? runSpeed * 0.8 : walkSpeed * 1.3, dt, run: r) }
                else { face(cursor.x); anim("wag", 0.8 + trait("wag")) }
            }
        } else if mode == .leash {
            // She's resting the mouse: he goes sniffing around and tugs the pointer along.
            if leashTo == nil && now > leashPause { leashTo = clamp(x + rndF(-320, 320), pack.minX + 60, pack.maxX - 60) }
            if let t = leashTo {
                let there = go(t, walkSpeed * (isZorro ? 1.3 : 1), dt, run: false), n = cursor.x - x
                if abs(n) > L { if pack.tug != nil && !pack.mouseBusy { pack.pull(to: x + sgn(n) * L) } else { x = cursor.x - sgn(n) * L; leashTo = nil } }
                if there { leashTo = nil; leashPause = now + rnd(2, 6); leashRest = ["sit", "idle", "wag"].randomElement()! }
            } else { anim(leashRest, leashRest == "wag" ? 0.8 + trait("wag") : 1) }
        }
        if mode == .skid && timeUp { begin(.leash, 9999, "wag") }
    }
    private func physics(_ dt: CGFloat) {
        if [.held, .fighting, .bed, .nap].contains(mode) || y <= 0 && vy <= 0 { return }
        vy -= 1500 * dt; y += vy * dt; x += airVx * dt; airVx *= pow(0.4, dt)
        if y > 0 { return }
        land()
        if mode == .falling { landed() }
    }
    private func landed() {
        dust(3)
        if let t = carrying, now - t.thrownAt < 40 { carryBack(to: t.origin) }
        else if leashed { begin(.leash, 9999, "wag") }
        else if isZorro && chance(trait("energy") * 0.5) { zoomies() }
        else { begin(.idle, rnd(1.5, 3), "wag", rate: 1.2) }
    }
    private func dust(_ n: Int) { for _ in 0..<n { pack.puff("dust", x - dir * rear * 0.6 + rndF(-6, 6), y + 3, lane, rndF(-30, 30), rndF(10, 30), 0.45) } }
    private func schedulePoop() { let p = trait("poop"); nextPoop = p < 0.02 ? .infinity : now + mix(1500, 120, p) * rnd(0.7, 1.3) }
    private func ambient() {
        let d = trait("drool")
        if d > 0.02 && now > nextDrool {
            if [.idle, .sit, .petted, .present, .barkForPets, .pant, .leash, .lie, .scratch].contains(mode) { let m = mouth; pack.puff("drop", m.x, m.y, lane, 0, -10, 4) }
            nextDrool = now + mix(25, 2.5, d) * rnd(0.6, 1.4)
        }
        if [.idle, .sit, .present, .wander].contains(mode) && now > nextChatter { if speech == nil && chance(trait("bark") * 0.35) { say(bark, 1) }; nextChatter = now + rnd(4, 10) }
        if now > nextPoop && (mode == .idle || mode == .wander) { potty() }
        if clip == "sleep" && now > nextFx { pack.puff("z", x + dir * front * 0.5, y + bodyH * 0.55, lane, 12, 26, 2.2); nextFx = now + 1.6 }
        if y <= 0 && now > nextFx && (clip == "run" || clip == "carry_run" || mode == .skid) { dust(1); nextFx = now + (mode == .zoomies ? 0.1 : 0.2) }
    }
}
