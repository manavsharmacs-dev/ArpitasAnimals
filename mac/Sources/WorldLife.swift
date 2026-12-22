import AppKit

// Life in the desktop world beyond walking and swimming: homes, visits, the dogs' toys and mischief,
// little effects, speech, and everything she does with the mouse. (OceanWorld.swift has the land, water and swimming.)

/// Points per pixel for toys, poops, hearts and the fight cloud.
let thingPx: CGFloat = 1.6

/// A small picture that floats off: a heart, dust, a drop of drool...
struct LandFx { let kind: String, layer: CALayer, lane: CGFloat; var x: CGFloat, y: CGFloat, vx: CGFloat, vy: CGFloat, age = 0.0, life: Double }

extension OceanWorldModel {
    /// Feet-on-the-ground height of a lane, on screen.
    func ground(_ lane: CGFloat) -> CGFloat { landBase + lane }

    // MARK: homes

    var birdhouseSide: String {
        get { UserDefaults.standard.string(forKey: "birdhouse") ?? "right" }
        set { UserDefaults.standard.set(newValue, forKey: "birdhouse"); layoutHomes() }
    }
    func home(_ kind: String) -> Home? { homes.first { $0.kind.kind == kind } }
    func homeKind(of id: String) -> HomeKind? { id == "quacky" && birdhouseSide != "off" ? HomeKind.find("birdhouse") : HomeKind.of(id) }

    /// Puts out a home for everyone who's out; homes that are already there stay where they are.
    func layoutHomes() {
        guard size.width > 0 else { return }
        let w = size.width
        var needed = place == .beach ? ["cottage"] : []      // in the other worlds only the signpost comes along
        if SignArt.on { needed.append("sign") }      // before the homes, so they keep clear of it
        if birdhouseSide != "off" && place == .beach { needed.append("birdhouse") }
        for a in actors where place == .beach { if let k = homeKind(of: a.pet.info.id)?.kind, !needed.contains(k) { needed.append(k) } }
        for h in homes where !needed.contains(h.kind.kind) { h.layer.removeFromSuperlayer() }
        homes.removeAll { !needed.contains($0.kind.kind) }
        for k in needed where home(k) == nil {
            let h = Home(HomeKind.find(k)), half = h.footprint / 2
            if k == "cottage" { h.x = max(half, w * 0.2) }
            else if k == "sign" { h.x = w * 0.86 }
            else if k == "dog_bed", let f = UserDefaults.standard.object(forKey: "bedX") as? Double { h.x = CGFloat(f) * w }
            else if k != "birdhouse" {
                // Spread out, keeping clear of each other.
                let spots: [CGFloat] = [0.48, 0.64, 0.80, 0.40, 0.56, 0.72, 0.88, 0.35, 0.06, 0.95]
                func gap(_ x: CGFloat) -> CGFloat { homes.filter { $0.kind.kind != "birdhouse" }.map { abs($0.x - x) - ($0.footprint + h.footprint) / 2 }.min() ?? 999 }
                let xs = spots.map { clamp($0 * w, half, w - half) }
                h.x = xs.first { gap($0) > 14 } ?? xs.max { gap($0) < gap($1) }!
            }
            homes.append(h)
            landPets.addSublayer(h.layer)
        }
        for h in homes where h.kind.kind != "birdhouse" { h.x = clamp(h.x, h.footprint / 2, w - h.footprint / 2) }
        if let b = home("birdhouse"), let c = home("cottage") { b.flip = birdhouseSide == "left"; b.lift = Home.birdhouseLift; b.x = c.x + (b.flip ? -1 : 1) * Home.birdhouseOut }
        CATransaction.begin(); CATransaction.setDisableActions(true); defer { CATransaction.commit() }
        for h in homes {
            h.layer.position = CGPoint(x: h.x.rounded(), y: 16 + h.lane + h.lift)
            h.layer.zPosition = 100 - h.lane - (h.kind.kind == "cottage" ? 0.9 : 0.5)
            h.layer.transform = CATransform3DMakeScale(h.flip ? -1 : 1, 1, 1)
        }
    }

    /// A trip home. Atlas prefers the cottage roof.
    func homeVisit(_ a: OceanActor, night: Bool) -> HomeVisit? {
        guard place == .beach else { return nil }      // the homes are at the beach
        let id = a.pet.info.id, secs = night ? rnd(60, 140) : rnd(15, 32)
        if id == "atlas" {
            guard let c = home("cottage") else { return nil }
            return HomeVisit(x: c.x + (Bool.random() ? -40 : 30), lane: Home.cottageLane - 1, perch: 92 * 2, clips: night ? ["sleep"] : ["idle"], seconds: secs)
        }
        guard let k = homeKind(of: id), let h = home(k.kind) else { return nil }
        if humans.contains(id) { return HomeVisit(x: h.x, lane: h.lane - 2, clips: ["idle"], seconds: secs, inside: true) }
        return HomeVisit(x: h.slot(id), lane: h.lane - 1, perch: h.perch, clips: night ? k.night : k.day, seconds: secs)
    }

    /// Now and then someone heads home, or over to see their best friend. True if they set off.
    func maybeVisit(_ a: OceanActor, _ dt: Double) -> Bool {
        guard !(a.pet is DogPet), !underwater, flood == 0, !a.headingIn, [.idle, .sitting, .walking].contains(a.pet.activityNow), !inSocial(a), party == nil, !Season.snowing else { return false }
        let night = Personality.isNight, person = a.pet.info.isPerson
        // People stay out a while after they're brought out (Director.PeopleSettle on Windows), then go in a quarter as often.
        if (!person || a.outFor > 180) && chance(dt / (night ? 70 : 200) * (person ? 0.25 : 1)), let v = homeVisit(a, night: night) { a.visit = v; return true }
        if !night && chance(dt / 260), let f = actors.first(where: { $0.pet.info.id == Personality.all[a.pet.info.id]?.friend }), f.place == .land, f.visit == nil, f.pet.activityNow != .leaving {
            let side: CGFloat = a.pet.x < f.pet.x ? -1 : 1, gap = (a.body("idle").width * a.pet.scale + f.body("idle").width * f.pet.scale) * 0.55
            a.visit = HomeVisit(x: clamp(f.pet.x + side * gap, 50, size.width - 50), lane: f.lane, clips: ["sit", "loaf", "lounge", "idle"], seconds: rnd(8, 18), faceRight: side < 0)
            return true
        }
        return false
    }

    func stepVisit(_ a: OceanActor, _ v: HomeVisit, _ dt: Double) {
        let p = a.pet, d = CGFloat(dt)
        p.clipTime += dt
        if !v.there {
            p.play(["walk", "waddle", "scoot", "scurry", "slither", "hop"].first { p.sprites.has($0) } ?? "idle")
            let speed = max(p.info.walk * 1.4, 40), dx = v.x - p.x
            if abs(dx) > 2 { p.facingRight = dx > 0; p.x += clamp(dx, -speed * d, speed * d) }
            a.lane += clamp(v.lane - a.lane, -40 * d, 40 * d); a.laneTarget = v.lane
            p.y = 0
            if abs(v.x - p.x) <= 2 && abs(v.lane - a.lane) < 1 { v.there = true; v.hop = v.perch > 0 ? 0 : -1; if let f = v.faceRight { p.facingRight = f } }
            return
        }
        if v.hop >= 0 {
            v.hop += dt / (0.45 + Double(v.perch) / 260)
            let k = CGFloat(min(1, v.hop)), arc = 4 * k * (1 - k) * (v.leaving ? 10 : 16)
            v.lift = (v.leaving ? v.perch * (1 - k) : v.perch * k) + arc
            p.play(["fly", "hop", "walk"].first { p.sprites.has($0) } ?? "idle")
            p.y = v.lift
            if k >= 1 { v.hop = -1; if v.leaving { endVisit(a) } }
            return
        }
        p.play(v.clips.first { p.sprites.has($0) } ?? "idle")
        p.y = v.perch
        v.left -= dt
        if v.left <= 0 { if v.perch > 0 { v.leaving = true; v.hop = 0 } else { endVisit(a) } }
    }
    func endVisit(_ a: OceanActor) { guard a.visit != nil else { return }; a.visit = nil; a.pet.y = 0; a.pet.restOnLand() }

    // MARK: every tick

    func updateLife(_ dt: Double, _ land: World) {
        pack.update(dt, land)
        for a in actors { a.pet.tickSpeech(dt) }
        let seen = actors.filter { a in a.place != .land || flood < 0.5 && !(a.visit?.inside == true && a.visit?.there == true) }.map(\.pet)
        voice.update(dt, seen)
        voice.feeds.update(dt, out: actors.map(\.pet.info.id))
        for i in fx.indices {
            fx[i].age += dt
            if fx[i].kind == "drop" { fx[i].vy -= 500 * CGFloat(dt) } else if fx[i].kind == "snowball" { fx[i].vy -= 543 * CGFloat(dt) } else if fx[i].kind == "splash" { fx[i].vy -= 330 * CGFloat(dt) } else if fx[i].kind == "coin" { fx[i].vy -= 230 * CGFloat(dt) } else if fx[i].kind.hasPrefix("confetti") { fx[i].vy -= 45 * CGFloat(dt) }
            fx[i].x += fx[i].vx * CGFloat(dt) + (fx[i].kind == "z" ? CGFloat(sin(fx[i].age * 4)) * 0.4 : 0)
            fx[i].y += fx[i].vy * CGFloat(dt)
        }
        for f in fx where f.kind == "drop" && f.y <= 0 { addFx("puddle", f.x, 1, f.lane, 0, 0, 7) }
        fx.removeAll { f in
            let gone = f.age > f.life || f.kind == "drop" && f.y <= 0
            if gone { f.layer.removeFromSuperlayer() }
            return gone
        }
    }

    func addFx(_ kind: String, _ x: CGFloat, _ y: CGFloat, _ lane: CGFloat, _ vx: CGFloat, _ vy: CGFloat, _ life: Double) {
        guard fx.count < 240, let img = kind.hasPrefix("confetti") ? confetti(kind) : Props.image(["coin", "tussle"].contains(kind) ? kind + "_0" : kind) else { return }
        let l = CALayer()
        l.contents = img; l.magnificationFilter = .nearest
        l.bounds = CGRect(x: 0, y: 0, width: CGFloat(img.width) * thingPx, height: CGFloat(img.height) * thingPx)
        l.zPosition = kind == "puddle" ? 100 - lane - 0.2 : 180
        landPets.addSublayer(l)
        fx.append(LandFx(kind: kind, layer: l, lane: lane, x: x, y: y, vx: vx, vy: vy, life: life))
    }

    private func confetti(_ kind: String) -> CGImage? {
        let colors = [RGB(255, 95, 162), RGB(255, 211, 74), RGB(95, 200, 255), RGB(124, 220, 106), RGB(255, 255, 255)], c = PixelCanvas(2, 3)
        c.rect(0, 0, 2, 3, colors[(Int(kind.suffix(1)) ?? 0) % 5])
        return c.image()
    }

    /// Draws the toys, poops, cloud, effects, leashes, club lights and speech (inside render's transaction).
    func renderLife() {
        for f in fx {
            f.layer.position = CGPoint(x: f.x, y: 16 + f.lane + f.y)
            let t = f.age / f.life
            if f.kind == "coin" { f.layer.contents = Props.image("coin_\(Int(f.age * 14) % 4)") }
            if f.kind == "tussle" { f.layer.contents = Props.image("tussle_\(Int(f.age * 11) % 4)"); f.layer.position.x += CGFloat(sin(f.age * 31)) * 2; continue }
            f.layer.opacity = Float(f.kind == "dust" ? 0.9 * (1 - t) : t < 0.7 ? 1 : max(0, (1 - t) / 0.3))
        }
        for t in pack.toys {
            if t.layer.superlayer == nil { landPets.addSublayer(t.layer) }
            t.layer.isHidden = t.hidden
            t.layer.position = CGPoint(x: t.x.rounded(), y: (16 + t.lane + t.y).rounded())
            t.layer.zPosition = 100 - t.lane + 0.4
            t.layer.transform = t.carrier != nil ? CATransform3DMakeScale(t.carrier!.facingRight ? 1 : -1, 1, 1) : CATransform3DMakeRotation(t.angle, 0, 0, 1)
        }
        for p in pack.poops {
            for l in [p.layer, p.stink] where l.superlayer == nil { landPets.addSublayer(l) }
            p.layer.position = CGPoint(x: p.x.rounded(), y: 16 + p.lane); p.layer.zPosition = 100 - p.lane - 0.1
            p.stink.position = CGPoint(x: p.x.rounded(), y: 16 + p.lane + p.layer.bounds.height); p.stink.zPosition = p.layer.zPosition
            p.stink.contents = Props.image("stink_\(Int(elapsed * 2) % 2)")
        }
        if let f = pack.fight {
            if cloud.superlayer == nil { cloud.magnificationFilter = .nearest; cloud.anchorPoint = CGPoint(x: 0.5, y: 0); cloud.bounds = CGRect(x: 0, y: 0, width: 76 * thingPx, height: 50 * thingPx); landPets.addSublayer(cloud) }
            cloud.isHidden = false
            cloud.contents = Props.image("cloud_\(Int(elapsed * 12) % 4)")
            cloud.position = CGPoint(x: f.x + f.jitter.x, y: 16 + f.lane - 6 + f.jitter.y); cloud.zPosition = 100 - f.lane + 1
        } else { cloud.isHidden = true }

        // Leashes: from the collar to the pointer, sagging when it's slack.
        for d in pack.dogs {
            let id = d.info.id
            guard d.leashed, !d.hidden, flood < 0.3 else { leashes[id]?.isHidden = true; continue }
            let l = leashes[id] ?? { let n = CAShapeLayer(); n.fillColor = nil; n.lineWidth = 2.6; n.lineCap = .round
                n.strokeColor = d.isZorro ? CGColor(srgbRed: 0.9, green: 0.22, blue: 0.3, alpha: 1) : CGColor(srgbRed: 0.2, green: 0.52, blue: 0.92, alpha: 1)
                n.shadowColor = CGColor(srgbRed: 0.42, green: 0.06, blue: 0.1, alpha: 1); n.shadowOpacity = 0.8; n.shadowRadius = 0.6; n.shadowOffset = .zero
                overlay.addSublayer(n); leashes[id] = n; return n }()
            let c = d.collar, a = CGPoint(x: c.x, y: ground(d.lane) + c.y), b = cursorNow
            let sag = max(0, 1 - hypot(a.x - b.x, a.y - b.y) / DogPet.leashLength) * 80
            let path = CGMutablePath(); path.move(to: a); path.addQuadCurve(to: b, control: CGPoint(x: (a.x + b.x) / 2, y: (a.y + b.y) / 2 - sag))
            path.addEllipse(in: CGRect(x: b.x - 5, y: b.y - 5, width: 10, height: 10))
            l.path = path; l.isHidden = false
        }
        for (id, l) in leashes where !pack.dogs.contains(where: { $0.info.id == id }) { l.isHidden = true }

        if flood > 0 && place == .beach { let at = CGPoint(x: ClubRoom.x(size.width).rounded(), y: -seaDepth + ClubRoom.up); club.layer.position = at; club.front.position = at; club.update(elapsed) }
        club.front.isHidden = flood == 0

        for a in actors { bubble(a) }
    }

    private func bubble(_ a: OceanActor) {
        let b = a.bubble, insideNow = a.visit?.inside == true && a.visit?.there == true
        guard let s = a.pet.speech, a.place != .land || flood < 0.5, !insideNow else { b.isHidden = true; return }
        if a.bubbleFor != s.id {
            a.bubbleFor = s.id
            let img = SpeechBubble.image(s.text, head: s.head)
            b.contents = img; b.contentsScale = 2; b.anchorPoint = CGPoint(x: 0.5, y: 0)
            b.bounds = CGRect(x: 0, y: 0, width: CGFloat(img?.width ?? 2) / 2, height: CGFloat(img?.height ?? 2) / 2)
        }
        if b.superlayer == nil { overlay.addSublayer(b) }
        b.isHidden = false
        let c = center(a), half = b.bounds.width / 2
        let fighting = (a.pet as? DogPet)?.hidden == true
        let top = fighting ? ground(a.lane) + 50 * thingPx : c.y + a.body(a.pet.clip).height * a.pet.scale / 2
        b.position = CGPoint(x: clamp(c.x + (fighting ? ((a.pet as? DogPet)?.isZorro == true ? 50 : -50) : 0), half + 4, max(half + 5, size.width - half - 4)).rounded(), y: min(top + 2, size.height - b.bounds.height - 26).rounded())
    }

    // MARK: the mouse

    enum Target { case actor(OceanActor), toy(Toy), poop(Poop), cloud, bed(Home), sign, cottage, wonder(String) }

    func target(at p: CGPoint) -> Target? {
        if flood < 0.3 {
            if let f = pack.fight, abs(p.x - f.x) < 34 * thingPx, p.y > ground(f.lane), p.y < ground(f.lane) + 46 * thingPx { return .cloud }
            for t in pack.toys where !t.hidden && abs(p.x - t.x) < t.w / 2 + 6 && abs(p.y - ground(t.lane) - t.y) < t.h / 2 + 6 { return .toy(t) }
        }
        if let a = actor(at: p) { return .actor(a) }
        if flood < 0.3 {
            for o in pack.poops where abs(p.x - o.x) < o.layer.bounds.width / 2 + 4 && p.y > ground(o.lane) - 4 && p.y < ground(o.lane) + o.layer.bounds.height + 4 { return .poop(o) }
            if let b = home("sign"), abs(p.x - b.x) < 56, p.y > ground(b.lane) + 26, p.y < ground(b.lane) + 92 { return .sign }
            if let b = home("dog_bed"), abs(p.x - b.x) < b.kind.w * b.kind.scale / 2, p.y > ground(b.lane) - 3, p.y < ground(b.lane) + b.kind.h * b.kind.scale { return .bed(b) }
            if onCottage != nil, let b = home("cottage"), abs(p.x - b.x) < b.kind.w * b.kind.scale / 2, p.y > ground(b.lane), p.y < ground(b.lane) + b.kind.h * b.kind.scale { return .cottage }
        }
        if let what = wonderAt(p) { return .wonder(what) }
        return nil
    }
    func wantsMouse(at p: CGPoint) -> Bool { pressed != nil || target(at: p) != nil }

    /// Returns the animal to open the picker for (a double click on anyone but the dogs).
    func press(_ p: CGPoint, clicks: Int) -> String? {
        pressed = target(at: p); pressPoint = p; dragging = false; samples = [(p, CACurrentMediaTime())]
        if clicks >= 2, case .actor(let a)? = pressed {
            pressed = nil
            if let d = a.pet as? DogPet { d.bellyRub(); return nil }
            return a.pet.info.id
        }
        return nil
    }
    func drag(_ p: CGPoint) {
        guard let t = pressed else { return }
        if !dragging, hypot(p.x - pressPoint.x, p.y - pressPoint.y) > 5 {
            dragging = true
            switch t {
            case .actor(let a): if let d = a.pet as? DogPet { if a.task != nil { endTask(a) }; d.pickUp(CGPoint(x: p.x, y: p.y - ground(d.lane))) }
            case .toy(let t): grabOffset = CGPoint(x: t.x - p.x, y: ground(t.lane) + t.y - p.y); pack.grab(t)
            case .bed(let b): grabOffset = CGPoint(x: b.x - p.x, y: 0)
            default: break
            }
        }
        guard dragging else { return }
        samples.append((p, CACurrentMediaTime())); if samples.count > 8 { samples.removeFirst() }
        switch t {
        case .toy(let t): t.x = clamp(p.x + grabOffset.x, 10, size.width - 10); t.y = max(t.h / 2, p.y + grabOffset.y - ground(t.lane))
        case .bed(let b):
            b.x = clamp(p.x + grabOffset.x, b.footprint / 2, size.width - b.footprint / 2)
            CATransaction.begin(); CATransaction.setDisableActions(true); b.layer.position.x = b.x.rounded(); CATransaction.commit()
        default: break
        }
    }
    func release(_ p: CGPoint) {
        defer { pressed = nil; dragging = false }
        guard let t = pressed else { return }
        if dragging {
            switch t {
            case .actor(let a):
                guard let d = a.pet as? DogPet else { break }
                if let b = home("dog_bed"), abs(d.x - b.x) < b.kind.w * b.kind.scale / 2 + 14, p.y < ground(b.lane) + 90 { d.putInBed() } else { d.letGo() }
            case .toy(let t):
                var v = CGPoint.zero
                if let last = samples.last, let first = samples.first(where: { last.1 - $0.1 <= 0.1 }), last.1 - first.1 > 0.005 {
                    let s = CGFloat(1 / (last.1 - first.1)); v = CGPoint(x: (last.0.x - first.0.x) * s, y: (last.0.y - first.0.y) * s)
                    let m = hypot(v.x, v.y); if m > 1900 { v.x *= 1900 / m; v.y *= 1900 / m }
                }
                pack.toss(t, vx: v.x, vy: v.y, origin: p.x)
            case .bed(let b): UserDefaults.standard.set(Double(b.x / size.width), forKey: "bedX")
            default: break
            }
            return
        }
        switch t {
        case .actor(let a): click(a)
        case .toy(let t): pack.click(t)
        case .poop(let o): pack.scoop(o)
        case .cloud: pack.endFight()
        case .bed: break
        case .sign: onSign?()
        case .cottage: onCottage?()
        case .wonder(let what): wonder(what)
        }
    }

    // MARK: things to do (the picker's buttons and the right-click menu)

    static func actions(_ id: String) -> [(key: String, title: String)] {
        if id == "arpita" { return [("call", "Come here!")] + Love.Kind.allCases.map { ($0.rawValue, $0.title) } + [("home", "Go home for a bit"), ("club", "Go to the club")] }
        if id == "zorro" || id == "bruno" {
            let z = id == "zorro"
            return [("call", "Come here!"), ("pet", "Pet him"), ("belly", z ? "Belly rubs" : "Scratches"), ("zoomies", z ? "Zoomies!" : "Zoomies (rare!)"), ("ball", "Throw the ball"), ("stick", "Throw a stick"),
                    ("toy", "Rope toy"), ("fight", "Play fight"), ("leash", "Leash on / off"), ("bed", "In bed / out of bed"), ("potty", "Potty break"), ("scoop", "Scoop it all up")]
        }
        var out = [("call", "Come here!"), ("hop", "Say hi")]
        if id == "manny" { out = [("call", "Come here!"), ("sweet", "Say something sweet")] + CoupleScene.Kind.allCases.map { ("couple:" + $0.rawValue, $0.title) } }
        if Family.ids.contains(id) { out = [("call", "Come here!")] + Family.actions(id) }
        if Feeds.works(for: id) { out.append(("found", ["quacky": "Say something nice", "bubbles": "Tell me a joke", "atlas": "Tell me a fun fact", "sprout": "What's the weather?"][id] ?? "Tell me something")) }
        if [.swimmer, .diver].contains(Habitat.of(id)) { out.append(("club", "Go to the club")) }
        for t in Personality.tricks[id] ?? [] { out.append(("trick:" + t.key, t.title)) }
        // Climbing the screen edge is only on Windows.
        for a in Registry.all[id]?.actions ?? [] where a.0 != "climb" { out.append(a) }
        if id == "clover" { out.append(("ufo_mode", ufoMode ? "UFO visits: on" : "UFO visits: off")) }
        if Habitat.of(id) != .swimmer { out.append(("home", id == "atlas" ? "Sit on the roof" : "Go home for a bit")) }
        return out
    }

    func act(_ id: String, _ key: String) {
        if Wonders.has(key), humans.contains(id), let a = actors.first(where: { $0.pet.info.id == id }) { wonder(key, asked: a); return }
        if animalCommand(id, key) || familyCommand(id, key) { return }
        guard let a = actors.first(where: { $0.pet.info.id == id }) else { return }
        if a.task?.inParade == true { return }          // not in the middle of the party
        if a.task != nil, key != "found", !key.hasPrefix("trick:") { endTask(a) }
        if let d = a.pet as? DogPet { if key == "call" { d.callTo(cursorNow.x) } else { _ = d.action(key) }; return }
        if key.hasPrefix("trick:") { if voice.runTrick(a.pet, String(key.dropFirst(6)))?.hearts == true, a.place == .land { for _ in 0..<6 { addFx("heart", a.pet.x + CGFloat(rnd(-16, 16)), a.bodyHeight, a.lane, CGFloat(rnd(-20, 20)), CGFloat(rnd(40, 80)), 1.4) } } else { a.react = 1.1 }; return }
        if let k = Love.Kind(rawValue: key), id == "arpita" { startLove(k); return }
        if inCouple(a) { endCouple() }
        if let l = love, l.me === a || l.them === a { endLove() }
        switch key {
        case "call": callTo(id, x: cursorNow.x)
        case "hop": click(a)
        case "sweet": a.pet.hush(); saySweet(asked: true)
        case let k where k.hasPrefix("couple:"):
            if let kind = CoupleScene.Kind(rawValue: String(k.dropFirst(7))), !startCouple(kind) { a.pet.say(underwater || flood > 0 ? "When we're back on land!" : actors.contains { $0.pet.info.id == "arpita" } ? "In a minute, she's busy!" : "Where's Arpita?", 2.5) }
        case "club":
            // Down we go; they're off to dance as soon as they're in the water.
            if place != .beach { a.pet.say("The club's back at the beach!", 2.5); return }
            if !underwater { toggleDive() }
            a.club = nil; a.wantsClub = true
        case "found": voice.tellFound(a.pet)
        case "home": if a.place == .land, flood == 0 { endVisit(a); a.visit = homeVisit(a, night: Personality.isNight) } else { a.pet.say("after my swim!") }
        case "ufo": callUfo()
        case "ufo_mode": OceanWorldModel.ufoMode.toggle(); a.pet.say(OceanWorldModel.ufoMode ? "They may come and get me!" : "No more UFOs. Phew.", 2.5)
        case "moo": a.pet.say("MOOOO!"); a.react = 1.1
        default:
            if a.place == .land && key == "float" && a.habitat != .land { endVisit(a); a.headingIn = true; a.laneTarget = 0 }       // off for a swim
            else if a.place == .land { endVisit(a); if !a.pet.trigger(key) { a.pet.hop() } }
            else if ["leap", "flip", "splash"].contains(key), canLeap(a), flood == 0 { startLeap(a) }
            else if key == "float" { a.floating = true; a.timer = 10 }
            else { a.react = 1.4; puff(a, 6) }
        }
    }
}
