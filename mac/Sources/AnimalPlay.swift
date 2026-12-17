import AppKit

/// Shared activities for Inky, Boop and Teddy. Sprite variants are cached by Art.
final class AnimalPlay {
    final class Shot {
        let target: OceanActor, start: CGPoint, layer = CALayer()
        var age = 0.0
        init(_ target: OceanActor, _ start: CGPoint) { self.target = target; self.start = start }
    }
    var shots: [Shot] = []
    let cave = CALayer()
    var inkWait = 10.0, hideLeft = 0.0, hideWait = 18.0, rideLeft = 0.0, caveLeft = 0.0, caveWait = 55.0
    weak var mount: OceanActor?
    var camo = "default", trimTime = 0.0, trimStage = 0, flyWait = 0.0, inkPose = 0.0
    var flies: [CALayer] = []
    var cutAt: TimeInterval = UserDefaults.standard.double(forKey: "boopCutAt")
    weak var trimmer: OceanActor?
    weak var sheep: OceanActor?

    func busy(_ a: OceanActor) -> Bool { trimmer === a || sheep === a }
    var wool: String {
        guard cutAt > 0 else { return "default" }
        let age = max(0, Date().timeIntervalSince1970 - cutAt)
        if age >= 240 { return "default" }
        return "wool_\(min(4, Int(age / 60) + 1))"
    }
    func cut() {
        cutAt = Date().timeIntervalSince1970
        UserDefaults.standard.set(cutAt, forKey: "boopCutAt")
    }
}

extension OceanWorldModel {
    private func animal(_ id: String) -> OceanActor? { actors.first { $0.pet.info.id == id } }
    var controlsInky: Bool {
        animalPlay.hideLeft > 0 || animalPlay.rideLeft > 0 || animalPlay.caveLeft > 0 || animalPlay.inkPose > 0
    }
    func animalBusy(_ a: OceanActor) -> Bool { animalPlay.busy(a) || family.has(a) }

    @discardableResult func requestTrim() -> Bool {
        guard let b = animal("boop"), let a = animal("arpita"), !animalPlay.busy(a),
              a.place == .land, b.place == .land, flood == 0, party == nil,
              a.task == nil, b.task == nil, a.visit?.inside != true, b.visit?.inside != true,
              !a.headingIn, !b.headingIn, a.pet.activityNow != .leaving, b.pet.activityNow != .leaving else { return false }
        if inCouple(a) || inCouple(b) { endCouple() }
        if let l = love, l.me === a || l.them === a || l.them === b { endLove() }
        endVisit(a); endVisit(b)
        animalPlay.trimmer = a; animalPlay.sheep = b
        animalPlay.trimStage = 0; animalPlay.trimTime = 0
        return true
    }

    private func finishTrim() {
        if let a = animalPlay.trimmer { a.pet.y = 0; a.pet.restOnLand() }
        if let b = animalPlay.sheep { b.pet.y = 0; b.pet.restOnLand() }
        animalPlay.trimmer = nil; animalPlay.sheep = nil
    }

    func animalClick(_ a: OceanActor) -> Bool {
        if a.pet.info.id == "inky", animalPlay.hideLeft > 0 {
            animalPlay.hideLeft = 0; a.pet.say("Peek!", 1.5); return true
        }
        if a.pet.info.id == "teddy", Personality.isNight, a.place == .land {
            fireflies(a, 9); animalPlay.flyWait = 10; return true
        }
        return false
    }

    func animalCommand(_ id: String, _ key: String) -> Bool {
        if id == "boop" && key == "trim" {
            if !requestTrim() { animal(id)?.pet.say("Where's Arpita?", 2) }
            return true
        }
        if id == "inky", let a = animal(id) {
            switch key {
            case "ink":
                if !shootInk(a) { a.pet.say("Nobody close enough!", 2) }
            case "camouflage": hideInky(a)
            case "latch":
                if !latchInky(a, within: .infinity) { a.pet.say("No swimmer nearby!", 2) }
            case "cave": if !underwater { toggleDive() }; animalPlay.caveLeft = 14; animalPlay.hideLeft = 0; animalPlay.rideLeft = 0; animalPlay.mount = nil
            default: return false
            }
            return true
        }
        if id == "teddy", key == "ride" {
            if !startLove(.deer, with: "teddy") { animal(id)?.pet.say("Where's Arpita?", 2) }
            return true
        }
        if id == "teddy", key == "greet" {
            if let t = animal(id) { _ = t.pet.trigger("greet"); t.pet.say("Oh, hello!", 2) }; return true
        }
        if id == "teddy", key == "fireflies" {
            if let t = animal(id) { fireflies(t, 9); animalPlay.flyWait = 10 }
            return true
        }
        return false
    }

    private func hideInky(_ a: OceanActor) {
        guard a.place == .water else { return }
        let x = a.pet.x, y = waterline + a.depth
        let near = decorations.min {
            hypot(CGFloat($0.x) * size.width - x, waterline - seaDepth + CGFloat($0.y) * 2 * size.height - y) <
            hypot(CGFloat($1.x) * size.width - x, waterline - seaDepth + CGFloat($1.y) * 2 * size.height - y)
        }
        if let n = near, hypot(CGFloat(n.x) * size.width - x, waterline - seaDepth + CGFloat(n.y) * 2 * size.height - y) < 180 {
            animalPlay.camo = ["camo_coral", "camo_kelp", "camo_sand", "camo_rock"].first { n.kind.lowercased().contains(String($0.dropFirst(5))) } ?? "camo_kelp"
        } else { animalPlay.camo = a.depth < -seaDepth + Scenery.seabed + 130 ? "camo_sand" : "camo_rock" }
        animalPlay.hideLeft = 10; animalPlay.rideLeft = 0; animalPlay.mount = nil
        animalPlay.caveLeft = 0; a.floating = true
    }

    private func latchInky(_ a: OceanActor, within: CGFloat = 240) -> Bool {
        guard a.place == .water, let m = actors.filter({
            $0 !== a && $0.place == .water && $0.habitat == .swimmer && $0.club == nil && abs($0.pet.x - a.pet.x) < within
        }).min(by: { abs($0.pet.x - a.pet.x) < abs($1.pet.x - a.pet.x) }) else { return false }
        animalPlay.mount = m; animalPlay.rideLeft = 9; animalPlay.hideLeft = 0; animalPlay.caveLeft = 0
        return true
    }

    private func shootInk(_ a: OceanActor) -> Bool {
        guard a.place == .water, animalPlay.shots.count < 5, flood < 0.3 else { return false }
        let start = CGPoint(x: a.pet.x, y: waterline + a.depth)
        let targets = actors.filter { t in
            t !== a && t.place == .land && t.visit?.inside != true && !t.headingIn &&
            hypot(t.pet.x - start.x, landBase + t.lane + t.bodyHeight / 2 - start.y) < 320 &&
            !animalPlay.shots.contains(where: { $0.target === t })
        }
        guard let t = targets.randomElement() else { return false }
        let s = AnimalPlay.Shot(t, start)
        s.layer.contents = Props.image("ink_splat"); s.layer.magnificationFilter = .nearest
        s.layer.minificationFilter = .nearest; s.layer.zPosition = 1000
        root.addSublayer(s.layer); animalPlay.shots.append(s)
        animalPlay.inkWait = rnd(14, 30); animalPlay.hideLeft = 0; animalPlay.inkPose = 1.8
        return true
    }

    private func fireflies(_ t: OceanActor, _ count: Int) {
        guard t.place == .land else { return }
        for _ in 0..<count {
            addFx("firefly", t.pet.x + (t.pet.facingRight ? 36 : -36) + CGFloat(rnd(-18, 18)), CGFloat(rnd(78, 102)), t.lane,
                  CGFloat(rnd(-35, 35)), CGFloat(rnd(12, 38)), rnd(2, 4))
        }
    }

    func updateAnimalPlay(_ dt: Double) {
        let f = animalPlay
        if let b = animal("boop") {
            let wanted = Art.get("boop", as: f.wool == "default" ? Art.skinOf("boop") : Art.skinOf("boop") + "+" + f.wool)
            if b.pet.sprites !== wanted { b.pet.sprites = wanted; b.dry = wanted }
        }
        if (f.trimmer == nil) != (f.sheep == nil) { finishTrim() }
        if let a = f.trimmer, let b = f.sheep {
            if !actors.contains(where: { $0 === a }) || !actors.contains(where: { $0 === b }) ||
                a.place != .land || b.place != .land || flood > 0 || a.task != nil || b.task != nil || party != nil {
                finishTrim()
            } else {
                f.trimTime += dt
                let dx = b.pet.x + (a.pet.x < b.pet.x ? -56 : 56) - a.pet.x
                let dl = b.lane - a.lane
                a.pet.y = 0; a.pet.facingRight = dx > 0
                if f.trimStage == 0 {
                    a.pet.play("walk"); a.pet.clipTime += dt
                    a.pet.x += clamp(dx, -75 * CGFloat(dt), 75 * CGFloat(dt))
                    a.lane += clamp(dl, -50 * CGFloat(dt), 50 * CGFloat(dt)); a.laneTarget = a.lane
                    if abs(dx) < 4 && abs(dl) < 3 { f.trimStage = 1; f.trimTime = 0 }
                    else if f.trimTime > 25 { finishTrim() }
                } else {
                    a.pet.facingRight = b.pet.x > a.pet.x; a.pet.play("pet"); a.pet.clipTime += dt
                    b.pet.play("trim"); b.pet.clipTime += dt; b.pet.y = 0
                    if f.trimTime >= 3 { f.cut(); b.react = 1.5; finishTrim() }
                }
            }
        }
        if let a = animal("inky") {
            let caveX = ClubRoom.caveX(size.width)
            f.cave.isHidden = flood == 0
            if f.cave.contents == nil { f.cave.contents = Art.png("art/homes/inky_cave.png") }
            f.cave.magnificationFilter = .nearest; f.cave.minificationFilter = .nearest
            f.cave.bounds = CGRect(x: 0, y: 0, width: 184, height: 112)
            f.cave.anchorPoint = CGPoint(x: 0.5, y: 0)
            if f.cave.superlayer !== bed { bed.addSublayer(f.cave) }
            f.cave.position = CGPoint(x: caveX, y: -seaDepth + ClubRoom.caveUp)
            f.cave.zPosition = 2
            if a.place == .water {
                let atIt = f.rideLeft > 0 || f.caveLeft > 0 || a.club != nil        // one thing at a time
                if atIt { f.inkWait = max(f.inkWait, 2); f.hideWait = max(f.hideWait, 4) }
                f.inkWait -= dt; f.hideWait -= dt; f.caveWait -= dt
                if f.inkWait <= 0 { if !shootInk(a) { f.inkWait = 3 } }
                if f.hideWait <= 0 { hideInky(a); f.hideWait = rnd(22, 45) }
                if !atIt && f.hideLeft <= 0 && chance(dt / 80) { _ = latchInky(a) }
                if f.caveWait <= 0 && underwater && flood > 0.99 && !atIt {
                    f.caveLeft = 14; f.caveWait = rnd(65, 110)
                }
                f.hideLeft = max(0, f.hideLeft - dt); f.rideLeft = max(0, f.rideLeft - dt); f.caveLeft = max(0, f.caveLeft - dt)
                let wanted = Art.get("inky", as: f.hideLeft > 0 ? f.camo : Art.skinOf("inky"))
                if a.pet.sprites !== wanted {
                    a.pet.sprites = wanted; a.dry = wanted
                    if f.hideLeft <= 0 { a.floating = false; pickTarget(a) }
                }
                f.inkPose = max(0, f.inkPose - dt)
                if f.rideLeft > 0, let m = f.mount, actors.contains(where: { $0 === m }), m.place == .water {
                    // Over to them, and then he holds on to their back.
                    a.club = nil; a.pitch = 0
                    let dx = m.pet.x - (m.pet.facingRight ? 12 : -12) - a.pet.x, dy = m.depth + 26 - a.depth, far = hypot(dx, dy), on = far < 26
                    let go = on ? 1 : min(1, 280 * CGFloat(dt) / far)
                    a.pet.x += dx * go; a.depth += dy * go
                    if !on { f.rideLeft = max(f.rideLeft, 7) }
                    a.pet.facingRight = on ? m.pet.facingRight : dx > 0; a.pet.play(on ? "latch" : "swim"); a.pet.clipTime += dt
                } else if f.caveLeft > 0 && underwater {
                    let k = min(1, CGFloat(dt) * 1.8), depth = -seaDepth + ClubRoom.caveUp + 26
                    a.pet.x += (caveX - a.pet.x) * k; a.depth += (depth - a.depth) * k
                    let home = abs(caveX - a.pet.x) + abs(depth - a.depth) < 12
                    a.club = nil; a.pitch = 0; if !home { a.pet.facingRight = caveX > a.pet.x }
                    a.pet.play(home ? "sleep" : "swim"); a.pet.clipTime += dt
                } else if f.hideLeft > 0 {
                    a.pet.play("camouflage"); a.pet.clipTime += dt; a.floating = true
                } else if f.inkPose > 0 {
                    a.pet.play("ink"); a.pet.clipTime += dt
                }
            } else { f.hideLeft = 0; f.rideLeft = 0; f.caveLeft = 0; f.mount = nil }
        } else { f.cave.removeFromSuperlayer(); f.hideLeft = 0; f.rideLeft = 0; f.caveLeft = 0; f.mount = nil }
        for s in f.shots {
            s.age += dt
            let t = s.target
            guard actors.contains(where: { $0 === t }), t.place == .land, flood < 0.3 else { s.layer.removeFromSuperlayer(); continue }
            let end = CGPoint(x: t.pet.x, y: landBase + t.lane + t.pet.y + t.bodyHeight * 0.55)
            let k = min(1, CGFloat(s.age / 0.65)), hit = s.age >= 0.65
            let pos = CGPoint(x: s.start.x + (end.x - s.start.x) * k,
                              y: s.start.y + (end.y - s.start.y) * k + sin(k * .pi) * 30)
            let side: CGFloat = hit ? 42 : 16
            s.layer.bounds = CGRect(x: 0, y: 0, width: side, height: side); s.layer.position = pos
            s.layer.opacity = Float(s.age < 2.7 ? 1 : max(0, (3.65 - s.age) / 0.95))
            if hit && s.age < 0.65 + dt {
                t.react = 1.1
                if !inSocial(t) && t.task == nil { t.pet.hop() }
                if t.pet.info.isPerson { t.pet.say("Hey, Inky!", 1.6) }
            }
        }
        f.shots.removeAll { s in
            let gone = s.age >= 3.65 || flood >= 0.3 || !actors.contains(where: { $0 === s.target }) || s.target.place != .land
            if gone { s.layer.removeFromSuperlayer() }; return gone
        }
        f.flyWait = max(0, f.flyWait - dt)
        if let t = animal("teddy"), t.place == .land, flood < 0.1, Personality.isNight, f.flyWait == 0 {
            if f.flies.isEmpty {
                for _ in 0..<3 {
                    let l = CALayer()
                    l.contents = Props.image("firefly"); l.magnificationFilter = .nearest
                    l.bounds = CGRect(x: 0, y: 0, width: 18, height: 18); l.zPosition = 1000
                    root.addSublayer(l); f.flies.append(l)
                }
            }
            for (i, l) in f.flies.enumerated() {
                let phase = elapsed * 2 + Double(i) * 2.1
                l.position = CGPoint(x: (t.pet.x + (t.pet.facingRight ? 36 : -36) + CGFloat(i - 1) * 20 + CGFloat(sin(phase)) * 7).rounded(),
                                     y: (landBase + t.lane + t.pet.y + 100 + CGFloat(cos(phase)) * 6).rounded())
                l.opacity = Float(0.65 + 0.35 * sin(phase))
            }
        } else {
            for l in f.flies { l.removeFromSuperlayer() }; f.flies = []
        }
    }
}
