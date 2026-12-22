import AppKit

// Inside the big Club Arpita on the seabed. The pictures are art/homes/club_big.png (the shell and the room) and
// club_front.png (the rim, the DJ desk and the ropes, in front of whoever's inside), from tools/homes_art.py.
// Same numbers as src/Core/ClubRoom.cs; the dancing matches Swim.AtClub in src/Core/Shore.cs.

enum ClubRoom {
    static let w = 270, h = 158, left = 36, top = 46, right = 233, floor = 139
    static let scale: CGFloat = 2, up: CGFloat = 66
    /// How far from the middle, and how high above the floor. The first is behind the DJ desk; the last two float.
    static let spots: [CGPoint] = [CGPoint(x: 0, y: 0), CGPoint(x: -112, y: 0), CGPoint(x: 112, y: 0), CGPoint(x: -64, y: 66), CGPoint(x: 66, y: 72)]
    static func x(_ width: CGFloat) -> CGFloat { max(CGFloat(w) * scale / 2 + 16, width * 0.37) }

    /// Inky's cave: past the end of the club, or as near to it as the screen allows. And how far up it stands.
    static func caveX(_ width: CGFloat) -> CGFloat { min(width - 100, x(width) + CGFloat(w) * scale / 2 + 110) }
    static let caveUp = Scenery.seabed - 26

    /// Is this pixel of the picture inside the room?
    static func open(_ x: Double, _ y: Double) -> Bool {
        if x < Double(left) || x > Double(right) || y > Double(floor) { return false }
        if y >= Double(top) + 60 { return true }
        let dx = (x - Double(left + right) / 2) / (Double(right - left) / 2), dy = (y - Double(top) - 60) / 60
        return dx * dx + dy * dy <= 1
    }
    /// Where the middle of this body goes on a spot: x, and height above the surface (negative).
    static func place(_ spot: Int, clubX: CGFloat, seaDepth: CGFloat, body: CGFloat) -> CGPoint {
        let feet = spot == 0 ? max(0, 38 - min(body * 0.42, 40)) : spots[spot].y      // the short ones stand on a box to see over the desk
        return CGPoint(x: clubX + spots[spot].x, y: -seaDepth + up + CGFloat(h - 136) * scale + feet + body / 2)
    }
}

/// An animal's night out: on its way in, dancing, or on its way out.
final class ClubVisit {
    let spot: Int
    var inside = false, stay: Double
    /// On its spot (it sways about, so it isn't told to go back to it).
    var dancing = false
    func settled(_ dist: CGFloat) -> Bool { dancing && dist < 60 }
    init(_ spot: Int, _ stay: Double) { self.spot = spot; self.stay = stay }
}

extension OceanWorldModel {
    /// Off to the club, if there's a free spot (the tall ones never get the floating ones).
    @discardableResult func goClub(_ a: OceanActor) -> Bool {
        guard underwater, flood == 1, place == .beach, a.place == .water, a.habitat != .paddler, a.habitat != .land, a.club == nil else { return false }
        let taken = Set(actors.compactMap { $0.club?.spot })
        var can = [0, 1, 2].filter { !taken.contains($0) }
        if can.isEmpty && a.body("idle").height * a.pet.scale <= 80 { can = [3, 4].filter { !taken.contains($0) } }
        guard let s = can.randomElement() else { return false }
        a.wantsClub = false; a.club = ClubVisit(s, rnd(25, 55)); a.floating = false; a.frameOverride = nil
        return true
    }

    func stepClub(_ a: OceanActor, _ c: ClubVisit, _ dt: Double) {
        let p = a.pet, d = CGFloat(dt)
        let dance = ["dance", "laugh", "happy", "flap", "clap", "idle"].first { a.dry.has($0) } ?? "idle", swim = a.swimClip(under: true)
        a.frameOverride = nil
        let at = ClubRoom.place(c.spot, clubX: ClubRoom.x(size.width), seaDepth: seaDepth, body: a.body(c.inside ? dance : swim).height * p.scale)
        // In over the top of the desk and the ropes, then down onto the spot.
        let leaving = c.stay <= 0, g = CGPoint(x: at.x, y: at.y + (!c.inside || leaving ? (c.spot == 0 ? 46 : 14) : 0))
        let dx = g.x - p.x, dy = g.y - a.depth, dist = hypot(dx, dy)
        if dist > 3 && !c.settled(dist) {
            let go = min(dist, min(c.inside ? 70 : 150, 24 + dist * 1.6) * d)
            p.x += dx / dist * go; a.depth += dy / dist * go
            if abs(dx) > 6 { p.facingRight = dx > 0 }
            p.play(c.inside ? dance : swim)
            let want = c.inside ? 0 : clamp(atan2(dy, max(24, abs(dx))), -0.5, 0.5)
            a.pitch += (want - a.pitch) * min(1, d * 4)
            return
        }
        if !c.inside { c.inside = true; return }
        if leaving { a.club = nil; a.vx = 0; a.vy = 0; pickTarget(a); return }
        c.stay -= dt; c.dancing = true
        // On the beat: a step each way, a hop, a turn every other bar.
        let beat = (club.music.playing ? club.music.beat(at: elapsed) : 0) + Double(c.spot) * 0.5, hop = CGFloat(abs(sin(beat * .pi)))
        p.play(dance)
        p.facingRight = Int((beat / (c.spot == 0 ? 8 : 4)).rounded(.down)) % 2 == 0
        a.pitch = c.spot == 0 ? 0 : CGFloat(sin(beat * .pi)) * 0.1
        p.x = g.x + (c.spot == 0 ? 0 : CGFloat(sin(beat * .pi / 2)) * 8)
        a.depth = at.y + hop * (c.spot == 0 ? 3 : 7)
        if c.stay <= 0 { c.dancing = false }
    }

    /// Everyone who can: to the club. False if there's nobody to go.
    func everyoneToClub() -> Bool {
        guard place == .beach else { return false }
        let who = actors.filter { $0.place == .water && $0.habitat != .paddler }
        for a in who { a.wantsClub = true }
        return !who.isEmpty
    }
}
