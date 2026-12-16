import AppKit

/// Arpa's UFO: every so often (or with "Beam me up") a little flying saucer glides in, switches on its beam, floats her
/// around above the water and drops her back in. The same as src/App/Ufo.cs and the "ufo" moves in src/Core/GraphPet.cs.
final class UfoVisit {
    enum Stage { case coming, beaming, dropping, leaving }
    let cow: OceanActor
    var stage = Stage.coming
    var t = 0.0, held = 0.0, fall: CGFloat = 0, lift: CGFloat = 0
    let x0: CGFloat, stay = rnd(8, 12)
    var x: CGFloat, y: CGFloat = 2000      // the saucer, above the surface of the water
    var beam = false, noticed = false
    init(_ cow: OceanActor) { self.cow = cow; x0 = cow.pet.x; x = cow.pet.x }
}

extension OceanWorldModel {
    /// Does it come by itself? (The switch is with Arpa's buttons.)
    static var ufoMode: Bool {
        get { UserDefaults.standard.object(forKey: "ufo_mode") as? Bool ?? true }
        set { UserDefaults.standard.set(newValue, forKey: "ufo_mode") }
    }
    private static let hover: CGFloat = 200, rest: CGFloat = 130       // the saucer and Arpa, above the water

    /// She pressed the button. From underwater we go up first, so there's a sky to come out of.
    func callUfo() {
        guard ufo == nil else { return }
        if underwater { toggleDive() }
        ufoWanted = true
    }

    func updateUfo(_ dt: Double) {
        guard let u = ufo else {
            ufoRest -= dt
            guard ufoWanted || ufoRest <= 0 else { return }
            if !ufoWanted && (!OceanWorldModel.ufoMode || underwater || party != nil) { ufoRest = 20; return }
            guard flood == 0, !underwater, let a = actors.first(where: { $0.pet.info.id == "clover" }), a.place == .water else {
                if underwater || !actors.contains(where: { $0.pet.info.id == "clover" }) { ufoWanted = false }
                return
            }
            ufoWanted = false; ufoRest = rnd(240, 480)
            a.club = nil; a.wantsClub = false; a.pitch = 0; a.vx = 0; a.vy = 0
            a.place = .ufo; a.t = 0
            ufo = UfoVisit(a)
            return
        }
        u.t += dt
        let d = CGFloat(dt), top = size.height - waterline + 50, hover = min(OceanWorldModel.hover, top - 80)
        if !actors.contains(where: { $0 === u.cow }) { u.stage = .leaving }          // put away in the middle of it
        else if underwater && (u.stage == .coming || u.stage == .beaming) { u.stage = .dropping; u.fall = 0 }
        let a = u.cow, water = a.floatDepth("float")
        func glide() {
            let k = min(1, u.t / 1.4), e = CGFloat(1 - (1 - k) * (1 - k))
            u.y = top + (hover - top) * e
        }
        switch u.stage {
        case .coming:
            // In it glides; she looks up.
            glide(); u.beam = u.t > 1.1
            a.pet.play("float"); a.depth += (water - a.depth) * min(1, d * 6)
            if u.t > 1.4 { u.stage = .beaming; splash(a.pet.x, 6) }
        case .beaming:
            // Up she floats, drifting about in the beam.
            glide(); u.held += dt
            let k = min(1, u.held / 2.4), e = CGFloat(k * k * (3 - 2 * k)), sway = max(0, u.held - 2.4)
            u.lift = min(OceanWorldModel.rest, hover - 70) * e + (k >= 1 ? CGFloat(sin(u.held * 2.2)) * 3 : 0)
            u.x = clamp(u.x0 + CGFloat(sin(sway * 0.8)) * 70, 60, size.width - 60)
            a.pet.x = u.x
            if sway > 0 { a.pet.facingRight = cos(sway * 0.8) >= 0 }
            a.pet.play("abducted"); a.depth = water + u.lift
            let left = u.stay - u.held
            u.beam = !(left < 0.7 && Int(left * 12) % 2 == 0)           // it flickers before it lets go
            if u.held > 1.2 && !u.noticed { u.noticed = true; someoneSees(a) }
            if left <= 0 { u.stage = .dropping; u.fall = 0 }
        case .dropping:
            u.beam = false; u.fall += 900 * d; u.lift -= u.fall * d
            a.pet.play("drop"); a.depth = water + max(0, u.lift)
            if u.lift <= 0 {
                u.stage = .leaving
                splash(a.pet.x, 12)
                a.place = .water; a.vx = 0; a.vy = -60; a.floating = false; a.react = 1.4; pickTarget(a)
                if a.pet.speech == nil { voice.speak(a.pet, "ufo_back") }
            }
        case .leaving: u.beam = false
        }
        if u.stage == .dropping || u.stage == .leaving { u.x += 260 * d; u.y += 220 * d }
        if u.stage == .leaving && u.y > top + 60 { ufo = nil }
    }

    /// Somebody on the land can't believe their eyes (Arpita or Manav first).
    private func someoneSees(_ cow: OceanActor) {
        let can = actors.filter { $0 !== cow && $0.pet.speech == nil && $0.visit?.inside != true && ![.sleeping, .arriving, .leaving].contains($0.pet.activityNow) }
        for a in can.shuffled().sorted(by: { $0.pet.info.isPerson && !$1.pet.info.isPerson }) where voice.speak(a.pet, "ufo") {
            if a.place == .land && a.pet.activityNow == .idle { a.pet.facingRight = cow.pet.x > a.pet.x }
            return
        }
    }

    func renderUfo() {
        guard let u = ufo else { if ufoLayer.superlayer != nil { ufoLayer.removeFromSuperlayer() }; return }
        if ufoLayer.superlayer == nil {
            ufoLayer.magnificationFilter = .nearest; ufoLayer.zPosition = 19       // just behind Arpa
            swimLayer.addSublayer(ufoLayer)
        }
        // The beam ends at her feet, or at the water while she's still in it.
        let k = UfoArt.scale, under = u.cow.depth - u.cow.bodyHeight / 2
        let beam = u.beam ? max(0, Int((u.y - max(0, under)) / k) - (UfoArt.h - UfoArt.middle)) : 0
        let img = UfoArt.image(beam: beam, time: u.t)
        ufoLayer.contents = img
        ufoLayer.anchorPoint = CGPoint(x: 0.5, y: 1 - CGFloat(UfoArt.middle) / CGFloat(img.height))
        ufoLayer.bounds = CGRect(x: 0, y: 0, width: CGFloat(img.width) * k, height: CGFloat(img.height) * k)
        ufoLayer.position = CGPoint(x: u.x.rounded(), y: u.y.rounded())
    }
}

/// The saucer (a glass dome with a tiny green alien, blinking lights round the rim) and its see-through beam.
enum UfoArt {
    static let scale: CGFloat = 3, w = 30, h = 13, middle = 8
    static func image(beam: Int, time: Double) -> CGImage {
        let wide = beam > 0 ? min(40, 10 + beam / 5) : 0, W = max(w, wide + 2), c = PixelCanvas(W, h + beam), ox = (W - w) / 2, mid = Double(W) / 2
        if beam > 0 {
            for y in 0..<beam {
                let half = 4 + (Double(wide) / 2 - 4) * Double(y) / Double(max(1, beam - 1))
                for x in 0..<W {
                    let d = abs(Double(x) + 0.5 - mid)
                    if d <= half { c.set(x, h - 2 + y, RGB(196, 255, 176), d > half - 1 ? 0.47 : 0.24 + 0.07 * sin(time * 6 + Double(y) * 0.35)) }
                }
            }
            for i in 0..<6 {          // sparkles drifting up
                let p = (time * 0.45 + Double(i) / 6).truncatingRemainder(dividingBy: 1)
                c.set(W / 2 + Int(sin(Double(i) * 2.1 + time * 1.7) * (3 + Double(wide) / 4 * (1 - p))), h + Int((1 - p) * Double(max(0, beam - 2))), RGB(255, 255, 230), 0.9)
            }
        }
        let lights = [RGB(255, 214, 74), RGB(255, 96, 110), RGB(120, 230, 255)]
        func inside(_ x: Double, _ y: Double, _ cx: Double, _ cy: Double, _ rx: Double, _ ry: Double) -> Bool { pow((x - cx) / rx, 2) + pow((y - cy) / ry, 2) <= 1 }
        var solid = Set<Int>()
        for y in 0..<h { for x in 0..<w {
            let fx = Double(x) + 0.5, fy = Double(y) + 0.5
            var col: RGB?, a = 1.0
            if fy <= 6.5 && inside(fx, fy, 15, 6, 6, 5.5) {
                col = RGB(172, 230, 242); a = 0.8
                if inside(fx, fy, 15, 5.2, 2.6, 2.4) { col = RGB(128, 208, 108); a = 1 }             // the little alien
                if (x == 14 || x == 16) && y == 5 { col = RGB(20, 24, 20) }
                if (x == 11 && y == 3) || (x == 12 && y == 2) { col = RGB(236, 252, 255); a = 0.92 }
            }
            if inside(fx, fy, 15, 8.2, 14.5, 3.3) {
                a = 1; col = fy < 7.6 ? RGB(216, 222, 234) : fy > 9.4 ? RGB(112, 116, 134) : RGB(168, 174, 190)
                if y == 8 && x % 4 == 2 { col = lights[(x / 4 + Int(time * 4)) % 3] }
            }
            if y == 11 && (12...17).contains(x) { col = RGB(210, 255, 190); a = 1 }
            if let col = col { c.set(x + ox, y, col, a); solid.insert(y * 1000 + x + ox) }
        } }
        for y in 0..<h { for x in 0..<W where !solid.contains(y * 1000 + x) {
            let near = solid.contains(y * 1000 + x - 1) || solid.contains(y * 1000 + x + 1) || solid.contains((y - 1) * 1000 + x) || solid.contains((y + 1) * 1000 + x)
            if near && !(y >= h - 2 && x >= ox + 11 && x <= ox + 18) { c.set(x, y, RGB(38, 36, 52)) }
        } }
        return c.image()
    }
}
