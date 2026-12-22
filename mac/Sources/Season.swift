import AppKit

// The sky and the seasons: sun and moon, snow showers with everyone running for shelter, Santa hats and
// Christmas lights in December, treats, and the party. Same clock, rules and art as the Windows app
// (World.cs, Director.cs, Errands.cs, WorldViews.cs), so both islands have the same weather at the same moment.

enum Season {
    private static let d = UserDefaults.standard
    /// For --worldtest: pretend it's this moment, or that it's snowing.
    static var pretendNow: Date?, pretendSnow: Bool?
    private static var now: Date { pretendNow ?? Date() }

    /// "real" (the sky follows the real time of day), "fast" (20 minutes each) or "off".
    static var pretendSky: String?
    static var skyMode: String {
        get { pretendSky ?? d.string(forKey: "skyMode") ?? (d.object(forKey: "daynight") as? Bool == false ? "off" : "real") }
        set { d.set(newValue, forKey: "skyMode") }
    }
    static var dayNightOn: Bool { skyMode != "off" }
    /// "auto" (the seasons follow the date), "off", "on" (always Christmas), or the name of one look.
    static var christmasMode: String { get { d.string(forKey: "christmas") ?? "auto" } set { d.set(newValue, forKey: "christmas") } }

    /// 20 minutes of day, then 20 of night. It follows the real clock, so it carries on after a restart.
    static let half = 20.0 * 60
    private static var sinceStart: Double {
        let c = DateComponents(calendar: .current, year: 2026, month: 1, day: 1)
        return now.timeIntervalSince(c.date!) + Double(TimeZone.current.secondsFromGMT(for: now) - TimeZone.current.secondsFromGMT(for: c.date!))
    }
    static var clock: Double {
        if skyMode != "fast" {
            let w = Outside.shared.now, rise = w?.sunrise ?? Weather.sunrise, day = (w?.sunset ?? Weather.sunset) - rise
            let into = (hour - rise + 24).truncatingRemainder(dividingBy: 24)
            return into < day ? into / day * half : half * (1 + (into - day) / (24 - day))
        }
        let c = sinceStart.truncatingRemainder(dividingBy: 2 * half); return c < 0 ? c + 2 * half : c
    }
    private static var hour: Double { let p = Calendar.current.dateComponents([.hour, .minute, .second], from: now); return Double(p.hour ?? 12) + Double(p.minute ?? 0) / 60 + Double(p.second ?? 0) / 3600 }
    static var moonUp: Bool { dayNightOn && clock >= half }
    /// Time for the animals to be sleepy. (The winter sun sets long before bedtime.)
    static var isNight: Bool { dayNightOn && (skyMode == "fast" ? clock >= half : hour >= 22 || hour < 6) }
    /// 0 to 1 across the current day or night.
    static var progress: Double { clock.truncatingRemainder(dividingBy: half) / half }
    /// How the island looks now: the season, or the holiday that's up (Seasons.swift).
    static var look: SeasonLook {
        let mode = pretendLook ?? christmasMode, day = Calendar.current.startOfDay(for: now)
        if let l = lately, l.mode == mode, l.day == day { return l.look }
        let l = Seasons.at(mode, day); lately = (mode, day, l); return l
    }
    static var pretendLook: String?
    private static var lately: (mode: String, day: Date, look: SeasonLook)?
    static var christmas: Bool { look.id == "christmas" }
    /// Petals, leaves, fireflies or fireworks: three minutes in every ten.
    static var drifting: Bool {
        let l = look, night = moonUp
        return !l.fall.isEmpty && Calendar.current.component(.minute, from: now) % 10 < 3 && (night || !["firefly", "firework", "spark"].contains(l.fall))
    }
    /// Snow showers: five minutes out of every nine, at Christmas time.
    static var snowing: Bool {
        if let p = pretendSnow { return p }
        guard christmas else { return false }
        let m = Int((sinceStart / 60).rounded(.down)) % 9
        return (m + 9) % 9 < 5
    }
}

enum TreatBook {
    static let foods = ["bone", "fish", "banana", "strawberry", "lettuce", "cookie"]
    static let favorite = ["zorro": "bone", "bruno": "bone", "mochi": "fish", "pudding": "fish", "pebble": "fish", "bubbles": "fish", "olly": "banana", "quacky": "strawberry", "bandit": "strawberry",
                           "sheldon": "lettuce", "tater": "lettuce", "clover": "lettuce", "atlas": "cookie", "sprout": "cookie", "noodle": "cookie", "gilly": "cookie", "arpita": "cookie", "inky": "fish", "boop": "lettuce", "teddy": "strawberry"]
    static func loves(_ id: String, _ food: String) -> Bool { favorite[id] == food }
}

final class Treat {
    let food: String, layer = CALayer()
    /// On the land: height above the ground it's on. In the water: height above the surface.
    var x: CGFloat, y: CGFloat, vy: CGFloat = 0, lane: CGFloat
    let wet: Bool
    var landed = false, eaten = false, age = 0.0
    weak var claimed: OceanActor?
    init(_ food: String, x: CGFloat, y: CGFloat, lane: CGFloat, wet: Bool) {
        self.food = food; self.x = x; self.y = y; self.lane = lane; self.wet = wet
        let img = Art.png("art/things/\(food).png")
        layer.contents = img; layer.magnificationFilter = .nearest; layer.anchorPoint = CGPoint(x: 0.5, y: 0)
        layer.bounds = CGRect(x: 0, y: 0, width: CGFloat(img?.width ?? 9) * 2, height: CGFloat(img?.height ?? 9) * 2)
    }
}

/// Something that takes over a land animal for a while.
final class LandTask {
    enum Kind { case eat(Treat), snowPlay, parade(Int) }
    let kind: Kind
    var t = 0.0, eating = -1.0, goal: CGFloat?, lined = false, cheer = -1.0
    init(_ k: Kind) { kind = k }
    var inParade: Bool { if case .parade = kind { return true }; return false }
}

/// The party: everyone lines up on the left and marches across; the swimmers leap along.
final class Party { var t = 0.0, marchAt: Double?, count = 0, arrived = 0, nextConfetti = 0.0, nextLeap = 0.0; let speed: CGFloat = 80, spacing: CGFloat = 84 }

extension OceanWorldModel {
    // MARK: treats

    /// Drops a treat from the sky near whoever loves it most. False if nobody could reach it.
    @discardableResult func dropTreat(_ food: String) -> Bool {
        guard flood == 0, !underwater, size.width > 0, treats.count < 8 else { return false }
        func inSea(_ a: OceanActor) -> Bool { a.place == .water || a.place == .leap }
        let fans = actors.filter { TreatBook.loves($0.pet.info.id, food) }
        // Into the water if that's where its fans are, or if nobody's on the land.
        let wet = !actors.isEmpty && (actors.allSatisfy(inSea) || !fans.isEmpty && fans.allSatisfy(inSea))
        let near = (wet ? fans.filter(inSea).first ?? actors.first(where: inSea) : fans.first { $0.place == .land })?.pet.x ?? size.width * CGFloat(rnd(0.25, 0.8))
        let x = clamp(near + CGFloat((chance(0.5) ? 1 : -1) * rnd(120, 260)), 70, size.width - 150)
        let t = Treat(food, x: x, y: 320, lane: wet ? 0 : CGFloat(rnd(6, 26)), wet: wet)
        treats.append(t)
        (wet ? swimLayer : landPets).addSublayer(t.layer)
        return true
    }
    private func eaten(_ t: Treat, by a: OceanActor) {
        t.eaten = true
        let loved = TreatBook.loves(a.pet.info.id, t.food)
        if a.place == .land { for _ in 0..<(loved ? 6 : 2) { addFx("heart", a.pet.x + CGFloat(rnd(-14, 14)), a.bodyHeight * 0.7, a.lane, CGFloat(rnd(-25, 25)), CGFloat(rnd(45, 90)), 1.4) } } else { a.react = 1.6; puff(a, 5) }
        if chance(0.7) { voice.speak(a.pet, "treat") }
    }
    private func updateTreats(_ dt: Double) {
        for t in treats {
            t.age += dt
            if !t.landed { t.vy -= 700 * CGFloat(dt); t.y += t.vy * CGFloat(dt); if t.y <= 0 { t.y = 0; t.landed = true; if t.wet { splash(t.x, 7) } } }
            if t.wet {
                // Whoever swims there first.
                if let a = t.claimed, a.place == .water, actors.contains(where: { $0 === a }) {
                    a.tx = t.x; a.ty = a.floatDepth(a.swimClip(under: false)); a.floating = false; a.timer = 3
                    if t.landed && abs(a.pet.x - t.x) < 26 { eaten(t, by: a) }
                } else if t.landed { t.claimed = choose(t, actors.filter { $0.place == .water && !inSocial($0) }) }
            } else if t.landed, !underwater, flood == 0, t.claimed == nil || t.claimed!.task == nil {
                t.claimed = choose(t, actors.filter { free($0) })
                if let a = t.claimed { begin(a, .eat(t)) }
            }
        }
        treats.removeAll { t in
            let gone = t.eaten || t.age > 240 || flood > 0.3
            if gone { t.layer.removeFromSuperlayer() }
            return gone
        }
    }
    private func choose(_ t: Treat, _ who: [OceanActor]) -> OceanActor? {
        who.min { score($0, t) < score($1, t) }
    }
    private func score(_ a: OceanActor, _ t: Treat) -> CGFloat { abs(a.pet.x - t.x) - (TreatBook.loves(a.pet.info.id, t.food) ? 600 : 0) }

    // MARK: taking over an animal

    /// On the land with nothing more important going on.
    func free(_ a: OceanActor) -> Bool {
        guard a.place == .land, a.task == nil, !a.headingIn, !inSocial(a), ![.leaving, .arriving].contains(a.pet.activityNow), a.visit?.inside != true else { return false }
        if let d = a.pet as? DogPet { return !d.busy }
        return a.visit == nil || a.visit!.hop < 0 && !a.visit!.shelter
    }
    func begin(_ a: OceanActor, _ k: LandTask.Kind) {
        if inCouple(a) { endCouple() }
        if inSocial(a) { endLove() }
        endVisit(a); endTask(a)
        a.pet.y = 0
        (a.pet as? DogPet)?.away()
        a.task = LandTask(k)
    }
    func endTask(_ a: OceanActor) {
        guard a.task != nil else { return }
        a.task = nil; a.pet.y = 0; a.laneTarget = a.lane
        if let d = a.pet as? DogPet { d.idle() } else { a.pet.restOnLand() }
    }
    private func show(_ p: Pet, _ clips: [String]) { p.play(clips.first { p.sprites.has($0) } ?? "idle") }
    private static let moves = ["run", "scurry", "waddle", "scoot", "slither", "hop", "walk"], strolls = ["walk", "waddle", "scoot", "scurry", "slither", "hop"], glad = ["laugh", "wag", "happy", "flap", "clap", "idle"]
    private func go(_ a: OceanActor, _ x: CGFloat, _ lane: CGFloat, _ speed: CGFloat, _ dt: Double) -> Bool {
        let d = CGFloat(dt), dx = x - a.pet.x
        if abs(dx) > 2 { a.pet.facingRight = dx > 0; a.pet.x += clamp(dx, -speed * d, speed * d) }
        a.lane += clamp(lane - a.lane, -60 * d, 60 * d); a.laneTarget = a.lane
        return abs(x - a.pet.x) < 3 && abs(lane - a.lane) < 1
    }

    func stepTask(_ a: OceanActor, _ k: LandTask, _ dt: Double) {
        let p = a.pet
        p.clipTime += dt; k.t += dt
        switch k.kind {
        case .eat(let t):
            if t.eaten || !treats.contains(where: { $0 === t }) || k.t > 40 { endTask(a); return }
            if k.eating < 0 {
                let side: CGFloat = p.x <= t.x ? -1 : 1
                show(p, OceanWorldModel.moves)
                let fast: CGFloat = TreatBook.loves(p.info.id, t.food) ? 1.15 : 0.85
                if go(a, t.x + side * a.body("idle").width * p.scale * 0.4, max(0, t.lane - 1), max(p.info.run, 80) * fast, dt) { k.eating = 0; p.facingRight = t.x > p.x }
            } else {
                k.eating += dt
                show(p, ["nibble", "snack", "tongue_flick", "laugh", "pet_fwd", "happy", "wag", "idle"])
                if k.eating > 2.2 { eaten(t, by: a); endTask(a) }
            }
        case .snowPlay:
            // Pebble lives for this: rolling in it, belly slides, flapping.
            if !Season.snowing { endTask(a); return }
            let c = k.t.truncatingRemainder(dividingBy: 7)
            if c < 3 { show(p, ["snow_play", "happy"]); k.goal = nil }
            else if c < 5.2 {
                if k.goal == nil { k.goal = clamp(p.x + (chance(0.5) ? 160 : -160), 60, size.width - 60) }
                show(p, ["belly_slide", "waddle", "scoot"]); _ = go(a, k.goal!, a.lane, max(p.info.run * 1.4, 70), dt)
            } else { show(p, ["flap", "happy"]) }
        case .parade(let i):
            guard let party = party else { endTask(a); return }
            if k.cheer >= 0 {
                k.cheer += dt; show(p, OceanWorldModel.glad)
                let c = CGFloat((k.cheer / 0.7).truncatingRemainder(dividingBy: 1)); p.y = 4 * c * (1 - c) * 10
                if k.cheer > 2.6 { endTask(a) }
                return
            }
            let start = 70 + CGFloat(party.count - 1 - i) * party.spacing
            guard let m = party.marchAt else {
                if !k.lined { show(p, OceanWorldModel.moves); if go(a, start, 18, max(p.info.run, 130), dt) { k.lined = true; party.arrived += 1 } }
                else { p.facingRight = true; show(p, ["idle"]) }
                return
            }
            p.facingRight = true; show(p, OceanWorldModel.strolls)
            let target = start + party.speed * CGFloat(elapsed - m)
            p.x = clamp(p.x + clamp(target - p.x, -200 * CGFloat(dt), 200 * CGFloat(dt)), 20, size.width - 20)
            let c = CGFloat(((elapsed - m) * 1.8 + Double(i) * 0.3).truncatingRemainder(dividingBy: 1)); p.y = 4 * c * (1 - c) * 5
            if 70 + CGFloat(party.count - 1) * party.spacing + party.speed * CGFloat(elapsed - m) > size.width - 130 { k.cheer = 0 }
        }
    }

    // MARK: the party

    @discardableResult func startParty() -> Bool {
        if underwater { return flood == 1 && place == .beach && everyoneToClub() }      // down here the party is at Club Arpita
        guard flood == 0, party == nil, !actors.isEmpty else { return false }
        endFamily(); endCouple(); endLove()
        for d in pack.dogs { if d.leashed { d.toggleLeash() }; d.letOut() }
        pack.endFight()
        let line = actors.filter { $0.place == .land && !$0.headingIn && $0.pet.activityNow != .arriving && (($0.pet as? DogPet).map { ![.held, .falling].contains($0.mode) } ?? true) }.sorted { $0.pet.x > $1.pet.x }
        let p = Party(); p.count = line.count
        party = p
        for (i, a) in line.enumerated() { begin(a, .parade(i)) }
        return true
    }
    private func updateParty(_ dt: Double) {
        guard let p = party else { return }
        p.t += dt
        if p.marchAt == nil && (p.arrived >= p.count || p.t > 9) { p.marchAt = elapsed }
        p.nextConfetti -= dt
        if p.nextConfetti <= 0 { p.nextConfetti = 0.35; for _ in 0..<12 { addFx("confetti\(Int.random(in: 0..<5))", CGFloat(rnd(0, Double(size.width))), 260, 0, CGFloat(rnd(-25, 25)), CGFloat(rnd(-10, 30)), rnd(2.5, 4)) } }
        p.nextLeap -= dt
        if p.nextLeap <= 0 {
            p.nextLeap = 2.4
            for a in actors where a.place == .water { if canLeap(a) { startLeap(a, alongside: true) } else { a.react = 1.4 } }
        }
        let over = p.count == 0 ? p.t > 12 : !actors.contains { $0.task?.inParade == true }
        if over || p.t > 60 || flood > 0 { party = nil; for a in actors where a.task?.inParade == true { endTask(a) } }
    }

    // MARK: snow

    /// Off to shelter when it snows: their own home if they have one. Pebble plays, Tater soaks; the people stay out in it.
    private func shelter(_ a: OceanActor) {
        let id = a.pet.info.id
        // Pudding's home is down on the seabed, and she's a seal: she plays too.
        if id == "pebble" || id == "pudding" { begin(a, .snowPlay); return }
        if let d = a.pet as? DogPet { if d.mode != .goNap && d.mode != .nap { d.headForBed() }; return }
        guard let v = homeVisit(a, night: false) else { return }
        v.shelter = true; v.left = .infinity
        endVisit(a); a.visit = v
        if id == "mochi" || chance(0.4) { voice.speak(a.pet, "snow") }
    }

    // MARK: every tick

    func updateSeason(_ dt: Double) {
        let snow = Season.snowing
        Outside.shared.update()
        let rest = Season.look.snow      // snow that stays all winter
        snowDepth = snowDepth < rest ? min(rest, snowDepth + dt / 20) : clamp(snowDepth + (snow || Outside.shared.now?.kind == "snow" ? dt / 180 : -dt / 120), rest, 1)
        updateTreats(dt)
        updateParty(dt)
        for a in actors where a.place == .land {
            if let v = a.visit, v.shelter, !snow { v.shelter = false; v.left = rnd(1, 6) }
            // They notice one by one.
            if snow, place == .beach, !a.pet.info.isPerson, party == nil, !underwater, free(a), a.visit?.shelter != true, chance(dt * 0.5), treats.allSatisfy({ $0.claimed !== a }) {
                if let d = a.pet as? DogPet, [.goNap, .nap, .bed].contains(d.mode) { continue }
                shelter(a)
            }
        }
    }

    /// Puts the sky, the snow and the treats on screen (inside render's transaction).
    func renderSeason() {
        // The sun or the moon, crossing behind everything.
        sky.isHidden = !Season.dayNightOn || flood > 0.97
        if !sky.isHidden {
            let night = Season.moonUp, phase = Int(elapsed * 2) % 6, w = Outside.shared.now?.kind ?? "clear", key = (night ? "m" : "s") + "\(phase)" + w
            if key != skyKey { skyKey = key; sky.contents = SkyArt.image(night: night, phase: phase, weather: w) }
            let t = Season.progress, low = landBase + 20
            sky.position = CGPoint(x: (40 + CGFloat(t) * (size.width - 80)).rounded(), y: (low + CGFloat(sin(.pi * t)) * (size.height - landBase) * 0.78).rounded())
        }
        // Snow settles on the land in steps, and on the roofs.
        let level = snowDepth > 0.66 ? 3 : snowDepth > 0.33 ? 2 : snowDepth > 0.06 ? 1 : 0
        let look = Season.look
        if level != snowLevel || look.key != landLook { snowLevel = level; landLook = look.key; landPicture.contents = Scenery.land(width: size.width, snow: place.snows ? level : 0, look: look, place: place) }
        let cap = snowDepth > 0.6 ? 3 : snowDepth > 0.25 ? 2 : snowDepth > 0.05 ? 1 : 0, bulbs = look.twinkle ? Int(elapsed * 2) % max(1, look.string.count) : 0
        for h in homes { h.dress(cap: cap, bulbs: bulbs, look: look) }
        let kind = Outside.shared.now?.kind, wet = (kind == "rain" || kind == "storm") && flood < 0.97
        if wet != (rainfall.superlayer != nil) { if wet { rainfall.start(size, ground: landBase + 30, rain: true); root.insertSublayer(rainfall, above: landGroup) } else { rainfall.removeFromSuperlayer() } }
        let falling = (Season.snowing || kind == "snow" || place.alwaysSnowing) && flood < 0.97 && place.snows
        if falling != (snowfall.superlayer != nil) {
            if falling { snowfall.start(size, ground: landBase + 30); root.insertSublayer(snowfall, above: landGroup) } else { snowfall.removeFromSuperlayer() }
        }
        // The garden always has petals drifting down.
        var drift = Season.drifting && !wet && !falling && flood < 0.3 && place == .beach ? look.key : "", fallLook = look
        if drift.isEmpty && !wet && !falling && flood < 0.3 {
            if place == .garden { drift = "garden"; fallLook = SeasonLook(fall: "petal", fallColors: [RGB(255, 206, 222), RGB(250, 170, 198), RGB(255, 240, 244)]) }
        }
        if drift != driftfall.kind {
            driftfall.removeFromSuperlayer(); driftfall.kind = drift
            if !drift.isEmpty { driftfall.drift(size, ground: landBase + (place == .garden ? 6 : 30), look: fallLook); root.insertSublayer(driftfall, above: landGroup) }
        }
        for t in treats {
            t.layer.position = CGPoint(x: t.x.rounded(), y: (t.wet ? t.y - 8 : 16 + t.lane + t.y).rounded())
            t.layer.zPosition = t.wet ? 21 : 100 - t.lane + 0.2
        }
    }

    /// Santa hats at Christmas, witch hats at Halloween (not over a scuba mask).
    func hat(_ a: OceanActor, _ img: CGImage) {
        let person = a.pet.info.isPerson
        let kind = Season.look.hat
        guard !kind.isEmpty, !(person && a.place != .land), let at = HatArt.spot(img, center: person), let pic = kind == "witch" ? HatArt.witch : HatArt.image else { a.hat.isHidden = true; return }
        if a.hat.superlayer == nil { a.hat.magnificationFilter = .nearest; a.hat.anchorPoint = CGPoint(x: 0.5, y: 0); a.layer.addSublayer(a.hat) }
        a.hat.isHidden = false; a.hat.contents = pic
        let fit = person ? Family.hats[a.pet.info.id] : nil          // a smaller head than Arpita's
        let px = a.layer.bounds.width / CGFloat(img.width), s = person ? 3 * (fit?.size ?? 1) * a.pet.scale / a.pet.info.scale : min(a.pet.scale, 1.6 * a.pet.scale / a.pet.info.scale)
        a.hat.bounds = CGRect(x: 0, y: 0, width: CGFloat(pic.width) * s, height: CGFloat(pic.height) * s)
        a.hat.position = CGPoint(x: CGFloat(at.x) * px, y: a.layer.bounds.height - CGFloat(at.y) * px - (fit.map { $0.drop * px } ?? 2.2 * s))
    }
}

// MARK: - Drawing

/// Reads a picture's pixels (RGBA, top row first).
struct Pixels {
    let w: Int, h: Int, px: [UInt8]
    init?(_ img: CGImage) {
        w = img.width; h = img.height
        var data = [UInt8](repeating: 0, count: w * h * 4)
        guard let c = CGContext(data: &data, width: w, height: h, bitsPerComponent: 8, bytesPerRow: w * 4, space: CGColorSpace(name: CGColorSpace.sRGB)!, bitmapInfo: CGImageAlphaInfo.premultipliedLast.rawValue) else { return nil }
        c.draw(img, in: CGRect(x: 0, y: 0, width: w, height: h))
        px = data
    }
    func solid(_ x: Int, _ y: Int) -> Bool { px[(y * w + x) * 4 + 3] > 200 }
    /// Where this picture says the top of the head is, if it does.
    func crown() -> Int? {
        for i in 0..<(w * h) where px[i * 4 + 3] == 255 {
            let r = UInt32(px[i * 4]), g = UInt32(px[i * 4 + 1]), b = UInt32(px[i * 4 + 2])
            if Art.crowns.contains(r * 65536 + g * 256 + b) { return i }
        }
        return nil
    }
}

enum HatArt {
    static let image = Art.png("art/things/hat.png"), witch = Art.png("art/homes/hat_witch.png")
    private static var spots: [ObjectIdentifier: (CGImage, (x: Double, y: Double)?)] = [:]
    /// The top of its head in this picture (the animals all face right): the front-most pixel of the biggest shape's top rows.
    static func spot(_ img: CGImage, center: Bool) -> (x: Double, y: Double)? {
        let key = ObjectIdentifier(img)
        if let s = spots[key] { return s.1 }
        var found: (x: Double, y: Double)?
        if let p = Pixels(img), let c = p.crown() {
            found = (Double(c % p.w), Double(c / p.w))        // this picture says where
        } else if let p = Pixels(img) {
            var seen = [Bool](repeating: false, count: p.w * p.h), best: [Int] = []
            for i in 0..<(p.w * p.h) where !seen[i] && p.solid(i % p.w, i / p.w) {
                var group = [i], k = 0; seen[i] = true
                while k < group.count {
                    let c = group[k], x = c % p.w, y = c / p.w; k += 1
                    for (nx, ny) in [(x - 1, y), (x + 1, y), (x, y - 1), (x, y + 1)] where nx >= 0 && ny >= 0 && nx < p.w && ny < p.h {
                        let n = ny * p.w + nx
                        if !seen[n] && p.solid(nx, ny) { seen[n] = true; group.append(n) }
                    }
                }
                if group.count > best.count { best = group }
            }
            if let top = best.map({ $0 / p.w }).min() {
                let xs = best.filter { $0 / p.w < top + (center ? 2 : 3) }.map { $0 % p.w }
                found = (center ? Double(xs.reduce(0, +)) / Double(xs.count) : Double(xs.max()!) - 2, Double(top))
            }
        }
        if spots.count > 4000 { spots.removeAll() }
        spots[key] = (img, found)
        return found
    }
}

enum SkyArt {
    private static var cache: [String: CGImage] = [:]
    /// The same little sun and crescent moon as on Windows (30 pixels, 3 points each).
    static func image(night: Bool, phase: Int, weather: String = "clear") -> CGImage {
        let key = "\(night)\(phase)" + weather
        if let i = cache[key] { return i }
        let n = 30, c = PixelCanvas(n, n), mid = 14.5, line = RGB(58, 33, 32), t = Double(phase) / 2
        for y in 0..<n { for x in 0..<n {
            let dx = Double(x) - mid, dy = Double(y) - mid, d = hypot(dx, dy)
            if night {
                let e = hypot(Double(x) - mid - 4.5, Double(y) - mid + 2.5)
                if d <= 8.5 && e > 7.2 { c.set(x, y, d > 7.6 || e < 8.1 ? line : dx < -4 ? RGB(255, 246, 196) : RGB(242, 230, 168)) }
            } else if d <= 7.5 { c.set(x, y, d > 6.6 ? line : dx + dy < -4 ? RGB(255, 243, 168) : dx + dy > 5 ? RGB(245, 184, 58) : RGB(255, 216, 74)) }
            else if d <= 13.5 && d >= 9.5 && abs(sin((atan2(dy, dx) + (phase % 2 == 1 ? .pi / 8 : 0)) * 4)) < 0.16 { c.set(x, y, RGB(255, 194, 58)) }
        } }
        if night {
            for (x, y) in [(9, 12), (11, 17), (8, 16)] { c.set(x, y, RGB(214, 201, 135)) }
            let tw = Int(t * 1.5)
            for (i, (x, y)) in [(24, 4), (4, 4), (26, 22), (19, 2), (2, 24)].enumerated() {
                c.set(x, y, (tw + i) % 3 == 0 ? RGB(255, 255, 255) : RGB(255, 240, 160))
                if (tw + i) % 2 == 0 { for (a, b) in [(x - 1, y), (x + 1, y), (x, y - 1), (x, y + 1)] { c.set(a, b, RGB(255, 240, 160), 0.6) } }
            }
        } else {
            for (x, y) in [(12, 13), (17, 13), (13, 16), (14, 17), (15, 17), (16, 16)] { c.set(x, y, line) }
            for x in [11, 18] { c.set(x, 15, RGB(255, 158, 138)) }
        }
        if weather != "clear" {
            // A cloud across it, when it's cloudy where she is.
            let dark = weather == "rain" || weather == "storm", light = dark ? RGB(180, 189, 206) : RGB(255, 255, 255), shade = dark ? RGB(141, 152, 175) : RGB(213, 224, 240)
            func round(_ x: Int, _ y: Int, _ cx: Double, _ cy: Double, _ r: Double) -> Bool { (Double(x) - cx) * (Double(x) - cx) + (Double(y) - cy) * (Double(y) - cy) <= r * r }
            func cloud(_ x: Int, _ y: Int) -> Bool { y <= 24 && (round(x, y, 11, 21, 4.5) || round(x, y, 17, 18, 5.5) || round(x, y, 23, 21, 4.5) || y >= 20 && x >= 10 && x <= 24) }
            for y in 10..<n { for x in 4..<n {
                if cloud(x, y) { c.set(x, y, !cloud(x, y + 1) || !cloud(x, y + 2) ? shade : light) }
                else if cloud(x - 1, y) || cloud(x + 1, y) || cloud(x, y - 1) || cloud(x, y + 1) { c.set(x, y, line) }
            } }
            if weather == "storm" && phase % 3 != 0 { for (x, y) in [(17, 25), (16, 26), (17, 26), (18, 26), (17, 27), (16, 28), (16, 29)] { c.set(x, y, RGB(255, 216, 74)) } }
        }
        let img = c.image(); cache[key] = img
        return img
    }
}

/// Falling snow. The graphics system moves the flakes by itself, so it costs the app next to nothing.
final class Snowfall: CAEmitterLayer {
    var kind = ""
    /// Petals, leaves, hearts, colours, sparks, fireflies or fireworks.
    func drift(_ size: CGSize, ground: CGFloat, look: SeasonLook) {
        frame = CGRect(origin: .zero, size: size); masksToBounds = false; emitterShape = .line; beginTime = CACurrentMediaTime()
        let fall = look.fall, up = fall == "firefly" || fall == "spark", drop = size.height - ground, wide = Float(size.width / 1470) / Float(max(1, look.fallColors.count))
        emitterPosition = CGPoint(x: size.width / 2, y: up ? ground + 20 : size.height + 6); emitterSize = CGSize(width: size.width, height: 1)
        if fall == "firework" {
            emitterPosition = CGPoint(x: size.width / 2, y: ground + drop * 0.45); emitterSize = CGSize(width: size.width * 0.85, height: size.height * 0.2); emitterShape = .rectangle
        }
        let shapes: [String: [String]] = ["petal": ["##", "#."], "leaf": [".#.", "###", "##.", "#.."], "heart": ["##.##", "#####", ".###.", "..#.."], "powder": [".##.", "####", ".##."], "firefly": ["##", "##"], "spark": ["#"], "firework": ["##", "##"]]
        emitterCells = look.fallColors.map { color in
            let c = CAEmitterCell(), rows = shapes[fall] ?? ["#"], pic = PixelCanvas(rows[0].count, rows.count)
            for (y, r) in rows.enumerated() { for (x, ch) in r.enumerated() where ch == "#" { pic.set(x, y, color, fall == "powder" ? 0.6 : 1) } }
            c.contents = pic.image(); c.magnificationFilter = "nearest"; c.scale = 2
            switch fall {
            case "firefly":
                c.birthRate = 3 * wide; c.lifetime = 7; c.lifetimeRange = 3; c.velocity = 12; c.velocityRange = 10; c.emissionRange = .pi; c.yAcceleration = 1.5; c.alphaSpeed = -0.13
            case "spark":
                c.birthRate = 16 * wide; c.lifetime = 5; c.lifetimeRange = 2; c.velocity = 34; c.velocityRange = 14; c.emissionLongitude = .pi / 2; c.emissionRange = 0.5; c.alphaSpeed = -0.2
            case "firework":
                // An unseen seed that goes off where it's born.
                let seed = CAEmitterCell()
                seed.birthRate = 0.55 * wide; seed.lifetime = 0.12; seed.contents = PixelCanvas(1, 1).image()
                c.birthRate = 420; c.duration = 0.1; c.lifetime = 1.4; c.lifetimeRange = 0.4; c.velocity = 105; c.velocityRange = 50; c.emissionRange = .pi * 2; c.yAcceleration = -34; c.alphaSpeed = -0.65; c.scale = 1.4
                seed.emitterCells = [c]; return seed
            default:
                let speed = fall == "powder" ? 30.0 : 44.0
                c.birthRate = (fall == "petal" ? 7 : 5) * wide; c.velocity = CGFloat(speed); c.velocityRange = 14; c.emissionLongitude = -.pi / 2; c.emissionRange = 0.5; c.xAcceleration = 0.6; c.lifetime = Float(drop / CGFloat(speed)); c.lifetimeRange = 1.5
                // Every one of them comes all the way down: the slowest has time to, and the picture ends at the ground.
                c.lifetime = Float(drop / CGFloat((speed - 14) * 0.85)); c.lifetimeRange = 0; masksToBounds = true
                frame = CGRect(x: 0, y: ground, width: size.width, height: drop); emitterPosition = CGPoint(x: size.width / 2, y: drop + 6)
                if fall == "petal" || fall == "leaf" { c.spin = 0.8; c.spinRange = 2 }
            }
            return c
        }
    }
    func start(_ size: CGSize, ground: CGFloat, rain: Bool = false) {
        frame = CGRect(origin: .zero, size: size)
        emitterShape = .line; emitterPosition = CGPoint(x: size.width / 2, y: size.height + 6); emitterSize = CGSize(width: size.width, height: 1)
        let fall = size.height - ground
        if rain {
            let c = CAEmitterCell(), pic = PixelCanvas(1, 8)
            pic.rect(0, 0, 1, 8, RGB(140, 200, 245), 0.75)
            c.contents = pic.image(); c.magnificationFilter = "nearest"
            c.birthRate = Float(110 * size.width / 1470); c.emissionLongitude = -.pi / 2; c.velocity = 620; c.velocityRange = 80; c.lifetime = Float(fall / 620); c.lifetimeRange = 0.12
            emitterCells = [c]; beginTime = CACurrentMediaTime()
            return
        }
        emitterCells = [(2, 38.0, 5.0), (3, 56.0, 3.0)].map { (d, speed, rate) in
            let c = CAEmitterCell(), pic = PixelCanvas(d + 2, d + 2)
            pic.rect(0, 0, d + 2, d + 2, RGB(120, 150, 190), 0.28); pic.rect(1, 1, d, d, RGB(255, 255, 255))      // a faint edge, so it shows on white
            c.contents = pic.image(); c.magnificationFilter = "nearest"
            c.birthRate = Float(rate * Double(size.width) / 1470); c.emissionLongitude = -.pi / 2; c.velocity = CGFloat(speed); c.velocityRange = 8; c.xAcceleration = 0.4
            c.emissionRange = 0.3; c.lifetime = Float(fall / CGFloat(speed)); c.lifetimeRange = 1.2
            return c
        }
        beginTime = CACurrentMediaTime()
    }
}

extension Home {
    /// Snow on the roof, and the season's lights or flowers along the top.
    func dress(cap: Int, bulbs: Int, look: SeasonLook) {
        let sign = kind.kind == "sign", key = "\(cap)|\(look.key)\(bulbs)" + (sign ? SignArt.key(Date()) : "")
        guard key != dressed else { return }
        dressed = key
        if let i = looks[key] { layer.contents = i; return }
        guard let img = Art.png("art/homes/\(kind.kind).png"), let p = Pixels(img) else { return }
        // Three rows are added on top for the snow; the layer is that much taller.
        let c = PixelCanvas(p.w, p.h + 3), colors = look.string
        for y in 0..<p.h { for x in 0..<p.w { let i = (y * p.w + x) * 4; if p.px[i + 3] > 0 { let a = Double(p.px[i + 3]) / 255; c.set(x, y + 3, RGB(Double(p.px[i]) / a, Double(p.px[i + 1]) / a, Double(p.px[i + 2]) / a), a) } } }
        for x in 0..<p.w {
            guard let top = (0..<p.h).first(where: { p.solid(x, $0) }) else { continue }
            if !colors.isEmpty, x >= 2, x < p.w - 2, (x - 2) % 5 == 0 { for k in 0..<4 where top + 1 + k / 2 < p.h && p.solid(x + k % 2, top + 1 + k / 2) { c.set(x + k % 2, top + 4 + k / 2, colors[(x / 5 + bulbs) % colors.count]) } }
            let n = cap == 0 ? 0 : cap + ((x * 7) % 5 == 0 ? 1 : 0)
            if n > 0 { for k in 1...n { c.set(x, top + 3 - k, k == n ? RGB(220, 235, 250) : RGB(255, 255, 255)) } }
        }
        if sign { SignArt.write(on: c, top: 3, Date()) }
        let i = c.image(); if !sign { looks[key] = i }
        layer.contents = i
        layer.bounds.size.height = CGFloat(p.h + 3) * kind.scale
    }
}
