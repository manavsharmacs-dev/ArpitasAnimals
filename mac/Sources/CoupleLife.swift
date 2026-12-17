import AppKit

/// Small shared activities for Arpita and Manav on the beach.
final class CoupleScene {
    enum Kind: String, CaseIterable {
        case hug, dance, stroll
        var title: String {
            switch self {
            case .hug: return "Share a hug"
            case .dance: return "Dance together"
            case .stroll: return "Take a walk together"
            }
        }
    }
    let kind: Kind, arpita: OceanActor, manav: OceanActor
    let center: CGFloat, lane: CGFloat, right: Bool
    var together = false, time = 0.0
    init(_ kind: Kind, _ a: OceanActor, _ m: OceanActor, _ center: CGFloat, _ lane: CGFloat) {
        self.kind = kind; arpita = a; manav = m; self.center = center; self.lane = lane
        right = center < (a.pet.x + m.pet.x) / 2 + 1
    }
}

extension OceanWorldModel {
    private var couplePair: (OceanActor, OceanActor)? {
        guard let a = actors.first(where: { $0.pet.info.id == "arpita" }),
              let m = actors.first(where: { $0.pet.info.id == "manny" }) else { return nil }
        return (a, m)
    }
    var canCouple: Bool {
        guard let (a, m) = couplePair, flood < 0.05, party == nil else { return false }
        return [a, m].allSatisfy {
            $0.place == .land && !animalBusy($0) && !$0.headingIn && $0.task == nil && $0.visit?.inside != true &&
            ![.leaving, .arriving, .sleeping].contains($0.pet.activityNow)
        }
    }
    func inCouple(_ a: OceanActor) -> Bool {
        guard let c = couple else { return false }
        return c.arpita === a || c.manav === a
    }
    @discardableResult func startCouple(_ kind: CoupleScene.Kind) -> Bool {
        guard canCouple, let (a, m) = couplePair else { return false }
        endCouple()
        if inSocial(a) || inSocial(m) { endLove() }
        endVisit(a); endVisit(m)
        let x = clamp((a.pet.x + m.pet.x) / 2, 75, max(75, size.width - 75))
        couple = CoupleScene(kind, a, m, x, (a.lane + m.lane) / 2)
        return true
    }
    func endCouple() {
        guard let c = couple else { return }
        couple = nil; coupleRest = rnd(35, 65)
        for a in [c.arpita, c.manav] where a.place == .land {
            a.pet.y = 0; a.pet.restOnLand(); a.laneTarget = a.lane
        }
    }
    /// Manav tells Arpita he loves her, now and then or when asked, and she answers.
    @discardableResult func saySweet(asked: Bool = false) -> Bool {
        guard let m = actors.first(where: { $0.pet.info.id == "manny" }), asked || !family.has(m), m.pet.speech == nil, m.visit?.inside != true,
              ![.leaving, .arriving, .sleeping].contains(m.pet.activityNow), voice.speak(m.pet, "sweet") else { return false }
        sweetRest = rnd(45, 100); sweetReply = -1
        guard let (a, _) = couplePair, a.visit?.inside != true, ![.leaving, .arriving, .sleeping].contains(a.pet.activityNow) else { return true }
        sweetReply = (m.pet.speech?.left ?? 3) + 0.4
        if m.place == .land, a.place == .land, flood == 0 {
            if !inCouple(m), [.idle, .sitting].contains(m.pet.activityNow) { m.pet.facingRight = a.pet.x > m.pet.x }
            for _ in 0..<5 { addFx("heart", m.pet.x + CGFloat(rnd(-14, 14)), m.bodyHeight * 0.9, m.lane, CGFloat(rnd(-18, 18)), CGFloat(rnd(40, 75)), 1.4) }
        }
        return true
    }
    func updateSweet(_ dt: Double) {
        if sweetReply > 0 {
            sweetReply -= dt
            if sweetReply <= 0, let (a, _) = couplePair, a.pet.speech == nil, a.visit?.inside != true { voice.speak(a.pet, "sweet_reply") }
        }
        sweetRest -= dt
        guard sweetRest <= 0, party == nil else { return }
        if let (a, _) = couplePair, a.pet.speech == nil, saySweet() { return }
        sweetRest = 6
    }
    func updateCouple(_ dt: Double) {
        guard let c = couple else {
            coupleRest -= dt
            if coupleRest <= 0, canCouple, love == nil, let (a, m) = couplePair,
               a.visit == nil, m.visit == nil {
                _ = startCouple([CoupleScene.Kind.hug, .dance, .stroll].randomElement()!)
            }
            return
        }
        guard canCouple, actors.contains(where: { $0 === c.arpita }),
              actors.contains(where: { $0 === c.manav }) else { endCouple(); return }
        c.time += dt
        let a = c.arpita, m = c.manav, d = CGFloat(dt)
        // Side by side, or close enough for his arm to go around her.
        let gap = max(c.kind == .hug ? 12 : 22, (a.body("idle").width * a.pet.scale + m.body("idle").width * m.pet.scale) * (c.kind == .hug ? 0.17 : c.kind == .dance ? 0.36 : 0.26))
        for actor in [a, m] { actor.pet.clipTime += dt }
        if !c.together {
            // Keep their initial left/right ordering while approaching.
            let aLeft = a.pet.x <= m.pet.x
            let center = c.center
            var ready = true
            for (actor, side) in [(a, aLeft ? CGFloat(-1) : 1), (m, aLeft ? CGFloat(1) : -1)] {
                let target = clamp(center + side * gap, 30, max(30, size.width - 30))
                let dx = target - actor.pet.x
                actor.pet.facingRight = dx > 0
                actor.pet.play("walk"); actor.pet.y = 0
                actor.pet.x += clamp(dx, -75 * d, 75 * d)
                actor.lane += clamp(c.lane - actor.lane, -35 * d, 35 * d)
                actor.laneTarget = actor.lane
                if abs(dx) > 3 || abs(c.lane - actor.lane) > 2 { ready = false }
            }
            if ready { c.together = true; c.time = 0; if m.pet.speech == nil { voice.speak(m.pet, c.kind.rawValue) } }
            else if c.time > 30 { endCouple() }
            return
        }
        let aRight = a.pet.x < m.pet.x
        switch c.kind {
        case .hug:
            a.pet.facingRight = aRight; m.pet.facingRight = !aRight
            a.pet.play("pet"); m.pet.play("hug")
            a.pet.y = 0; m.pet.y = 0
            m.lane = c.lane - 0.5; m.laneTarget = m.lane   // just in front, so his arm shows around her
            if chance(dt * 3) {
                addFx("heart", (a.pet.x + m.pet.x) / 2, max(a.bodyHeight, m.bodyHeight) * 0.9,
                      c.lane, CGFloat(rnd(-15, 15)), CGFloat(rnd(45, 75)), 1.4)
            }
        case .dance:
            let beat = voice.beat(elapsed), hop = abs(CGFloat(sin(beat * .pi)))
            a.pet.play("laugh"); m.pet.play("laugh")
            a.pet.y = hop * 8; m.pet.y = (1 - hop) * 8
            a.pet.facingRight = Int(beat / 2) % 2 == 0
            m.pet.facingRight = !a.pet.facingRight
        case .stroll:
            let direction: CGFloat = c.center < size.width / 2 ? 1 : -1
            let dx = direction * 36 * d
            if min(a.pet.x, m.pet.x) + dx < 35 || max(a.pet.x, m.pet.x) + dx > size.width - 35 { endCouple(); return }
            for actor in [a, m] {
                actor.pet.x += dx; actor.pet.facingRight = direction > 0
                actor.pet.play("walk"); actor.pet.y = 0
            }
        }
        if c.time > (c.kind == .hug ? 5 : c.kind == .dance ? 8 : 10) { endCouple() }
    }
}
