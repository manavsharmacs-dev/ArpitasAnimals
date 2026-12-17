import AppKit

// Arpita and her animals. She's lively and laughs a lot, and she cannot cope with how cute they are, the dogs
// most of all: heart eyes, fists up, then she runs over and squishes them. Her words are in personality.json.
// The Windows app has the same in src/Core/Arpita.cs.

/// Something she's doing with one of them.
final class Love {
    enum Kind: String, CaseIterable {
        case squish, pet, carry, dance, treat, race, fetch, ride, deer
        var title: String {
            switch self {
            case .squish: return "Cuteness attack!"
            case .pet: return "Pet someone"
            case .carry: return "Pick someone up"
            case .dance: return "Dance party"
            case .treat: return "Give a treat"
            case .race: return "Catch me if you can"
            case .fetch: return "Play fetch"
            case .ride: return "Ride Manny"
            case .deer: return "Ride Teddy"
            }
        }
        var seconds: Double { [.squish: 5.5, .pet: 4.5, .carry: 10, .dance: 7, .treat: 4, .race: 8, .fetch: 3, .ride: 11, .deer: 40][self]! }
    }
    let kind: Kind, me: OceanActor, them: OceanActor
    /// 0: overcome by cuteness, 1: on her way over, 2: together.
    var stage: Int, t = 0.0, goal: CGFloat = 0, laps = 0
    /// On Teddy. 0: he bows, 1: she gets on, 2: off they go, 3: she gets off.
    var part = 0, partT = 0.0, from = CGPoint.zero, air = 0.0, rest = 0.0, leaps = 0, dip: CGFloat = 0
    init(_ kind: Kind, _ me: OceanActor, _ them: OceanActor) { self.kind = kind; self.me = me; self.them = them; stage = kind == .squish ? 0 : 1 }
}

extension OceanWorldModel {
    private static let small: Set<String> = ["zorro", "mochi", "quacky", "sprout", "pebble", "sheldon", "noodle", "bandit", "atlas"]
    private var arpita: OceanActor? { actors.first { $0.pet.info.id == "arpita" } }
    func inSocial(_ a: OceanActor) -> Bool { animalBusy(a) || inCouple(a) || (love.map { $0.me === a || $0.them === a } ?? false) }

    func canLove(_ k: Love.Kind, _ f: OceanActor) -> Bool {
        guard let p = arpita, p !== f, !humans.contains(f.pet.info.id), !inCouple(p), !animalBusy(p), !animalBusy(f) else { return false }
        let id = f.pet.info.id
        if k == .deer && id != "teddy" { return false }
        if k == .ride { return id == "bubbles" && p.place == .water && f.place == .water }
        guard p.task == nil, f.task == nil, party == nil, !Season.snowing || p.visit == nil,
              p.place == .land, f.place == .land, flood < 0.05, f.visit == nil, !p.headingIn, !f.headingIn, f.pet.activityNow != .leaving, f.pet.activityNow != .arriving else { return false }
        if let d = f.pet as? DogPet, d.busy { return false }
        switch k {
        case .carry: return OceanWorldModel.small.contains(id)
        case .fetch: return f.pet is DogPet
        case .race: return !["sheldon", "noodle", "tater", "atlas"].contains(id)
        default: return true
        }
    }

    /// Starts something with a particular animal, or with whoever she likes best (the dogs). False if nobody's around for it.
    @discardableResult func startLove(_ k: Love.Kind, with id: String? = nil) -> Bool {
        guard let p = arpita else { return false }
        if k != .ride, p.place != .land, flood == 0, !underwater { loveWish = k; p.untilHome = 0; p.waterSeconds = 99; p.timer = 0; p.floating = false; p.pet.say("Coming!!", 1.5); return true }
        let can = actors.filter { (id == nil || $0.pet.info.id == id) && canLove(k, $0) }
        guard let f = pick(can) else { if id == nil { p.pet.say(k == .ride ? "Manny! Come get me! (We both have to be in the water.)" : k == .deer ? "Where's my Teddy?!" : "Where is everybody?!", 2.5) }; return false }
        endLove(); endVisit(p); endVisit(f)
        love = Love(k, p, f)
        if k == .squish { line("love_" + f.pet.info.id, or: "love") }
        return true
    }
    private func pick(_ list: [OceanActor]) -> OceanActor? {
        var r = rnd(0, list.reduce(0) { $0 + ($1.pet is DogPet ? 4 : 1) })
        for a in list { r -= a.pet is DogPet ? 4 : 1; if r <= 0 { return a } }
        return list.last
    }
    private func line(_ kind: String, or other: String? = nil) {
        guard let p = arpita else { return }
        if !voice.speak(p.pet, kind), let o = other { voice.speak(p.pet, o) }
    }
    private func heartsOver(_ a: OceanActor, _ n: Int) {
        for _ in 0..<n { addFx("heart", a.pet.x + CGFloat(rnd(-16, 16)), a.pet.y + a.bodyHeight * CGFloat(rnd(0.6, 1)), a.lane, CGFloat(rnd(-14, 14)), CGFloat(rnd(40, 75)), 1.3) }
    }

    func endLove() {
        guard let l = love else { return }
        love = nil; loveRest = rnd(16, 32)
        if l.kind == .ride { if l.me.place == .water { l.me.depth = min(l.me.depth, 0); pickTarget(l.me) }; return }
        l.me.pet.y = 0; l.me.pet.restOnLand()
        if let d = l.them.pet as? DogPet { if l.kind == .carry && l.stage == 2 { d.letGo() } } else if l.them.place == .land { l.them.pet.y = 0; l.them.pet.restOnLand() }
    }

    /// True while she (or the one she's with) is being moved by this instead of its own behaviour.
    func loveMoves(_ a: OceanActor) -> Bool {
        guard let l = love else { return false }
        if a === l.me { return l.kind != .ride || l.stage == 2 }
        return a === l.them && l.stage == 2 && l.kind != .ride && l.kind != .fetch && (l.kind == .carry || !(a.pet is DogPet))
    }

    func updateLove(_ dt: Double) {
        guard let p = arpita else { love = nil; loveWish = nil; return }
        if let w = loveWish, p.place == .land, p.pet.activityNow != .arriving { loveWish = nil; startLove(w) }
        guard let l = love else {
            loveRest -= dt
            guard loveRest <= 0, !inCouple(p), !animalBusy(p), p.visit == nil, p.task == nil, party == nil, !(p.place == .land && [.sleeping, .arriving].contains(p.pet.activityNow)) else { return }
            loveRest = 5
            if p.place == .water { if chance(0.3) { for a in actors where canLove(.ride, a) && abs(a.pet.x - p.pet.x) < 400 { startLove(.ride, with: a.pet.info.id); return } }; return }
            guard let f = pick(actors.filter { canLove(.pet, $0) }) else { return }
            let dog = f.pet is DogPet
            let want: [(Love.Kind, Double)] = [(.squish, 3), (.pet, 2), (.carry, 2), (.dance, 1), (.treat, 1.5), (.race, dog ? 1.5 : 0.6), (.fetch, 2), (.deer, 5)]
            let can = want.filter { canLove($0.0, f) }
            var r = rnd(0, can.reduce(0) { $0 + $1.1 })
            for (k, w) in can { r -= w; if r <= 0 { startLove(k, with: f.pet.info.id); return } }
            return
        }
        let f = l.them, d = CGFloat(dt), dog = f.pet as? DogPet
        l.t += dt
        let gone = !actors.contains { $0 === f } || !(l.kind == .ride ? p.place == .water && f.place == .water : p.place == .land && f.place == .land && flood < 0.05 && f.visit == nil)
        if gone || l.t > (l.stage == 2 ? l.kind.seconds : l.stage == 1 ? 16 : 3) { endLove(); return }
        if l.kind == .ride { ride(l); return }

        p.pet.clipTime += dt
        switch l.stage {
        case 0:             // too cute to move
            p.pet.facingRight = f.pet.x > p.pet.x; p.pet.play("love"); p.pet.y = 0
            if chance(dt * 5) { heartsOver(p, 1) }
            if l.t > 1.5 { l.stage = 1; l.t = 0 }
        case 1:             // off she goes
            let side: CGFloat = p.pet.x <= f.pet.x ? -1 : 1, gap = f.body("idle").width * f.pet.scale / 2 + (l.kind == .squish ? 12 : 24)
            let tx = l.kind == .fetch ? p.pet.x : clamp(f.pet.x + side * gap, 40, size.width - 40), dx = tx - p.pet.x
            let v = ([.squish, .race, .deer].contains(l.kind) ? 150 : 80) * d
            p.pet.facingRight = f.pet.x > p.pet.x; p.pet.y = 0
            p.pet.play([.squish, .race, .deer].contains(l.kind) ? "run" : "walk")
            p.pet.x += clamp(dx, -v, v); p.lane += clamp(clamp(f.lane - 1, 0, OceanActor.maxLane) - p.lane, -v, v); p.laneTarget = p.lane
            if abs(dx) < 4 && (l.kind == .fetch || abs(f.lane - 1 - p.lane) < 3 || f.lane < 1) { together(l) }
        default:
            switch l.kind {
            case .squish:
                let calm = l.t > 4
                p.pet.play(calm ? "laugh" : "love"); p.pet.y = calm ? 0 : abs(CGFloat(sin(l.t * 13))) * 4
                if !calm && chance(dt * 9) { heartsOver(f, 1) }
                enjoy(f, dt, wiggle: !calm)
            case .pet, .treat:
                p.pet.play("pet"); if chance(dt * 2.5) { heartsOver(f, 1) }
                enjoy(f, dt, eating: l.kind == .treat)
            case .carry:
                // Off for a little walk, with them in her arms.
                let dx = l.goal - p.pet.x
                if abs(dx) > 3 { p.pet.facingRight = dx > 0; p.pet.x += clamp(dx, -42 * d, 42 * d); p.pet.play("carry") } else { p.pet.play("pet") }
                let s: CGFloat = p.pet.facingRight ? 1 : -1
                f.pet.clipTime += dt; f.pet.play(["pet_up", "sit", "loaf", "happy", "idle"].first { f.pet.sprites.has($0) } ?? "idle")
                f.pet.x = clamp(p.pet.x + s * 24, 20, size.width - 20); f.pet.y = 34; f.lane = max(0, p.lane - 1); f.pet.facingRight = !p.pet.facingRight
                if chance(dt * 1.2) { heartsOver(f, 1) }
            case .dance:
                let beat = voice.beat(elapsed), hop = abs(CGFloat(sin(beat * .pi)))
                p.pet.play("laugh"); p.pet.y = hop * 9; p.pet.facingRight = Int(beat / 2) % 2 == 0
                if dog == nil { enjoy(f, dt); f.pet.y = (1 - hop) * 9; f.pet.facingRight = Int(beat / 2) % 2 != 0 } else if l.t < 5.5 { dog!.boogie(Int(beat / 2) % 2 != 0) }
            case .race:
                // She runs, they run after her, and then the other way.
                let dx = l.goal - p.pet.x
                p.pet.play("run"); p.pet.facingRight = dx > 0; p.pet.x += clamp(dx, -135 * d, 135 * d)
                if abs(dx) < 4 { l.laps += 1; l.goal = p.pet.x < size.width / 2 ? min(size.width - 60, p.pet.x + 420) : max(60, p.pet.x - 420) }
                if let g = dog { g.follow(p.pet.x) } else {
                    let fx = p.pet.x - f.pet.x; f.pet.clipTime += dt; f.pet.facingRight = fx > 0
                    f.pet.play(["run", "scurry", "hop", "belly_slide", "scoot", "waddle", "walk"].first { f.pet.sprites.has($0) } ?? "idle")
                    if abs(fx) > 50 { f.pet.x += clamp(fx, -122 * d, 122 * d) }
                }
            case .fetch: p.pet.play(l.t < 0.8 ? "pet" : "laugh")
            case .ride: break
            case .deer: rideDeer(l, dt)
            }
        }
    }

    private func together(_ l: Love) {
        l.stage = 2; l.t = 0
        let f = l.them
        switch l.kind {
        case .squish: heartsOver(f, 6); line(Bool.random() ? "love_" + f.pet.info.id : "love", or: "love")
        case .pet: line("pet"); if let g = f.pet as? DogPet, chance(0.4) { g.bellyRub() }
        case .carry:
            line("carry"); l.goal = clamp(l.me.pet.x + (Bool.random() ? 1 : -1) * CGFloat(rnd(140, 260)), 60, size.width - 60)
            if let g = f.pet as? DogPet { g.liftedUp() }
        case .dance: line("dance")
        case .treat: line("treat_give")
        case .race: line("race"); l.goal = l.me.pet.x < size.width / 2 ? min(size.width - 60, l.me.pet.x + 420) : max(60, l.me.pet.x - 420)
        case .fetch: line("fetch"); pack.throwNew("ball", at: l.me.pet.x)
        case .ride: line("ride")
        case .deer: l.part = 0; l.partT = 0
        }
    }
    /// The animal's side of it: the dogs lean in and wag, the others look pleased.
    private func enjoy(_ f: OceanActor, _ dt: Double, wiggle: Bool = false, eating: Bool = false) {
        if let g = f.pet as? DogPet { if ![.bellyRub, .scratch].contains(g.mode) { g.pettedBy(love!.me.pet.x) }; return }
        f.pet.clipTime += dt; f.pet.facingRight = love!.me.pet.x > f.pet.x
        f.pet.play((eating ? ["nibble", "snack", "tongue_catch"] : []) .first { f.pet.sprites.has($0) } ?? ["happy", "pet_reaction", "curious", "sit", "idle"].first { f.pet.sprites.has($0) } ?? "idle")
        f.pet.y = wiggle ? abs(CGFloat(sin(love!.t * 17))) * 2 : 0
    }

    /// On Teddy's back: he bows so she can get on, and then they bound across the meadow, every fourth leap a big one.
    /// The same as DeerRide and Carrying in src/Core/Arpita.cs.
    private func rideDeer(_ l: Love, _ dt: Double) {
        let p = l.me, f = l.them, d = CGFloat(dt)
        f.pet.clipTime += dt; l.partT += dt; l.dip = 0
        func part(_ n: Int) { l.part = n; l.partT = 0; l.from = CGPoint(x: p.pet.x, y: p.pet.y) }
        if f.lane < 1.5 { f.lane = 1.5 }; f.laneTarget = f.lane           // room for her in front
        func sit() {                 // "saddle" in teddy.json: 51 up from his feet, and her seat is 33.5 up from hers
            p.pet.x = f.pet.x + (f.pet.facingRight ? -1.5 : 1.5); p.pet.y = f.pet.y + 17.5 - l.dip
            p.pet.facingRight = f.pet.facingRight; p.pet.play("saddle")
        }
        if l.part > 0 { p.lane = f.lane - 1; p.laneTarget = p.lane }
        switch l.part {
        case 0:
            f.pet.play("greet"); f.pet.y = 0; f.pet.facingRight = p.pet.x > f.pet.x
            p.pet.play("laugh"); p.pet.y = 0; p.pet.facingRight = !f.pet.facingRight
            if l.partT > 0.9 { part(1) }
        case 1:
            let k = min(1, l.partT / 0.55), c = CGFloat(k)
            f.pet.play("idle"); f.pet.y = 0
            p.pet.play(k < 0.45 ? "laugh" : "saddle"); if k >= 0.45 { p.pet.facingRight = f.pet.facingRight }
            p.pet.x = l.from.x + (f.pet.x - l.from.x) * c; p.pet.y = 17.5 * c + CGFloat(4 * k * (1 - k)) * 26
            if k >= 1 { part(2); l.rest = 0.4; l.air = 0; l.leaps = 0; l.goal = f.pet.x; line("saddle"); heartsOver(p, 5) }
        case 2:
            let off = l.partT > 20
            if l.partT > 11 && l.partT - dt <= 11 { line("saddle") }
            if l.rest > 0 {
                l.rest -= dt; f.pet.play("happy"); f.pet.y = 0; sit(); return
            }
            let lo: CGFloat = 90, hi = size.width - 90, mid = (lo + hi) / 2
            if abs(l.goal - f.pet.x) < 8 { l.goal = f.pet.x < mid ? CGFloat(rnd(Double(mid), Double(hi))) : CGFloat(rnd(Double(lo), Double(mid))) }
            let big = l.leaps % 4 == 3, k = l.air / 0.6, v: CGFloat = (big ? 190 : 150) * d
            f.pet.facingRight = l.goal > f.pet.x; f.pet.play("hop")
            if k > 0.12 && k < 0.86 { f.pet.x += clamp(l.goal - f.pet.x, -v, v) }
            f.pet.y = CGFloat(Pet.bound(k, big ? 46 : 24)); l.dip = k < 1 / 6.0 ? 4.5 : k > 5 / 6.0 ? 3 : 0
            l.air += dt
            if l.air >= 0.6 {
                l.air -= 0.6; l.leaps += 1
                for _ in 0..<(big ? 4 : 2) { addFx(Personality.isNight ? "firefly" : big ? "heart" : "dust", f.pet.x + CGFloat(rnd(-30, 30)), CGFloat(rnd(0, 6)), f.lane, CGFloat(rnd(-26, 26)), CGFloat(rnd(14, 34)), 0.9) }
                if off { f.pet.y = 0; l.dip = 0; sit(); part(3); return }
                if l.leaps % 9 == 0 { l.rest = 0.9 }
            }
            sit()
        default:
            let k = min(1, l.partT / 0.5), c = CGFloat(k), side: CGFloat = p.pet.facingRight ? -44 : 44
            f.pet.play("happy"); f.pet.y = 0
            p.pet.play(k < 0.5 ? "saddle" : "laugh")
            p.pet.x = clamp(l.from.x + side * c, 30, size.width - 30); p.pet.y = l.from.y * (1 - c) + CGFloat(4 * k * (1 - k)) * 20
            if k >= 1 { heartsOver(f, 3); endLove() }
        }
    }

    private func ride(_ l: Love) {
        let p = l.me, f = l.them
        if l.stage < 2 {
            p.tx = f.pet.x; p.ty = f.depth; p.timer = 3; p.floating = false
            if hypot(p.pet.x - f.pet.x, p.depth - f.depth) < 65 { together(l) }
            return
        }
        p.pet.x = f.pet.x; p.pet.facingRight = f.pet.facingRight
        p.depth = f.depth + f.bodyHeight * 0.35 + p.bodyHeight * 0.35
        p.pet.play("ride")
    }
}
