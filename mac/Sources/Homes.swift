import AppKit

// Where everyone lives: Arpita's cottage with the birdhouse on its wall, the dogs' bed, Twix's cat tree...
// and Club Arpita on the seabed with its lights. Same art and numbers as the Windows app (HomeKinds in
// src/Core/World.cs). The animals' homes are drawn at their scale, the cottage at Arpita's.

struct HomeKind {
    let kind: String, scale: CGFloat
    let w: CGFloat, h: CGFloat, perch: CGFloat
    let slots: [CGFloat], members: [String], day: [String], night: [String]

    static let all: [HomeKind] = [
        HomeKind(kind: "cottage", scale: 2, w: 132, h: 104, perch: 0, slots: [0], members: ["arpita"], day: ["idle"], night: ["idle"]),
        HomeKind(kind: "birdhouse", scale: 1.5, w: 30, h: 34, perch: 8, slots: [4], members: [], day: ["sit", "idle"], night: ["sleep"]),
        HomeKind(kind: "dog_bed", scale: 1.5, w: 76, h: 16, perch: 4, slots: [-19, 19], members: ["zorro", "bruno"], day: ["lie"], night: ["sleep"]),
        HomeKind(kind: "cat_tree", scale: 1.5, w: 34, h: 60, perch: 52, slots: [3], members: ["mochi"], day: ["loaf", "sit"], night: ["sleep", "loaf"]),
        HomeKind(kind: "hot_spring", scale: 1.5, w: 56, h: 16, perch: 0, slots: [0], members: ["tater"], day: ["soak"], night: ["soak"]),
        HomeKind(kind: "igloo", scale: 1.5, w: 46, h: 28, perch: 0, slots: [17], members: ["pebble"], day: ["flap", "idle"], night: ["sleep"]),
        HomeKind(kind: "sunny_rock", scale: 1.5, w: 50, h: 13, perch: 11, slots: [-9, 9], members: ["sheldon", "noodle"], day: ["coil", "idle"], night: ["sleep", "hidden"]),
        HomeKind(kind: "lily_pond", scale: 1.5, w: 42, h: 9, perch: 3, slots: [0], members: ["sprout"], day: ["croak", "idle"], night: ["sleep"]),
        HomeKind(kind: "trash_can", scale: 1.5, w: 24, h: 30, perch: 29, slots: [0], members: ["bandit"], day: ["peek", "idle"], night: ["sleep"]),
        HomeKind(kind: "hammock", scale: 1.5, w: 66, h: 36, perch: 10, slots: [0], members: ["olly"], day: ["sit", "idle"], night: ["sleep"]),
        HomeKind(kind: "nest", scale: 1.5, w: 32, h: 10, perch: 4, slots: [0], members: ["quacky"], day: ["sit", "idle"], night: ["sleep"]),
    ]
    static func find(_ k: String) -> HomeKind { all.first { $0.kind == k }! }
    static func of(_ pet: String) -> HomeKind? { all.first { $0.members.contains(pet) } }
}

final class Home {
    static let lane: CGFloat = 34, cottageLane: CGFloat = 58
    /// From the middle of the cottage to the birdhouse on its side wall, and how high it hangs.
    static let birdhouseOut: CGFloat = 118, birdhouseLift: CGFloat = 66

    let kind: HomeKind
    var x: CGFloat = 0, lift: CGFloat = 0, flip = false
    let layer = CALayer()
    var dressed = "", looks: [String: CGImage] = [:]      // with snow or Christmas lights (Season.swift)

    init(_ kind: HomeKind) {
        self.kind = kind
        layer.contents = Art.png("art/homes/\(kind.kind).png")
        layer.magnificationFilter = .nearest; layer.minificationFilter = .nearest
        layer.anchorPoint = CGPoint(x: 0.5, y: 0)
        layer.bounds = CGRect(x: 0, y: 0, width: kind.w * kind.scale, height: kind.h * kind.scale)
    }
    var back: Bool { kind.kind == "cottage" || kind.kind == "birdhouse" }
    var lane: CGFloat { back ? Home.cottageLane : Home.lane }
    /// Room it needs, including its residents' spots.
    var footprint: CGFloat {
        if kind.kind == "cottage" { return kind.w * kind.scale + 68 }
        return max(kind.w, 2 * (kind.slots.map(abs).max() ?? 0) + 44) * kind.scale
    }
    func slot(_ pet: String) -> CGFloat {
        let i = kind.members.firstIndex(of: pet) ?? 0
        return x + (flip ? -1 : 1) * kind.slots[i % kind.slots.count] * kind.scale
    }
    var perch: CGFloat { kind.perch * kind.scale + lift }
}

/// Going home for a while (or over to a friend): stroll there, hop up, stay, hop down.
final class HomeVisit {
    let x: CGFloat, lane: CGFloat, perch: CGFloat, clips: [String], faceRight: Bool?
    /// Goes in through the door and comes out again later (Arpita's cottage).
    let inside: Bool
    /// Waiting out the snow (until it stops).
    var shelter = false
    var left: Double, there = false, hop = -1.0, leaving = false, lift: CGFloat = 0
    init(x: CGFloat, lane: CGFloat, perch: CGFloat = 0, clips: [String], seconds: Double, faceRight: Bool? = nil, inside: Bool = false) {
        self.x = x; self.lane = lane; self.perch = perch; self.clips = clips; left = seconds; self.faceRight = faceRight; self.inside = inside
    }
}

// MARK: - Club Arpita's lights

/// What the club dances to. The lights only ask for this, so connecting Spotify later is one new class that
/// answers these from "currently playing", set as `ClubLights.music`. Same as IMusic on Windows.
protocol ClubMusic {
    var playing: Bool { get }
    /// Song and artist, or nil.
    var track: String? { get }
    var bpm: Double { get }
    /// 0 (calm) to 1 (wild).
    var energy: Double { get }
    /// Beats since the music began (the fraction is how far into the beat).
    func beat(at now: Double) -> Double
}

/// The club's own steady groove, for when nothing is connected.
struct HouseGroove: ClubMusic {
    let playing = true, track: String? = nil, bpm = 108.0, energy = 0.6
    func beat(at now: Double) -> Double { now * bpm / 60 }
}

/// Bulbs chasing round the sign, portholes and the door pulsing on the beat, beams sweeping the water.
final class ClubLights {
    var music: ClubMusic = HouseGroove()
    let layer = CALayer()
    private let beams = CALayer(), glows = CALayer()
    private let padX = 34, padTop = 46, w = 70, h = 50
    private var lastDrawn = -1.0
    private static let colors: [RGB] = [RGB(255, 95, 162), RGB(95, 200, 255), RGB(255, 211, 74), RGB(124, 255, 178), RGB(185, 140, 255)]
    private static func color(_ beat: Double, _ offset: Int) -> RGB { let n = colors.count; return colors[((Int(beat.rounded(.down)) + offset) % n + n) % n] }

    init() {
        let size = CGSize(width: CGFloat(w + 2 * padX) * 2, height: CGFloat(h + padTop) * 2), club = CALayer()
        layer.bounds = CGRect(origin: .zero, size: size); layer.anchorPoint = CGPoint(x: 0.5, y: 0)
        club.contents = Art.png("art/homes/club.png")
        for l in [beams, club, glows] { l.magnificationFilter = .nearest; l.anchorPoint = .zero; layer.addSublayer(l) }
        for l in [beams, glows] { l.bounds = layer.bounds }
        club.bounds = CGRect(x: 0, y: 0, width: w * 2, height: h * 2); club.position = CGPoint(x: padX * 2, y: 0)
    }

    /// Redraws the lights (12 times a second is plenty).
    func update(_ now: Double) {
        guard now - lastDrawn > 1 / 12.0 || now < lastDrawn else { return }
        lastDrawn = now
        let on = music.playing, beat = on ? music.beat(at: now) : now * 0.4, lively = on ? 0.35 + 0.65 * music.energy : 0.25
        let f = beat - beat.rounded(.down), pulse = (1 - f) * (1 - f)
        let W = w + 2 * padX, H = h + padTop
        let b = PixelCanvas(W, H), strength = on ? 0.16 + 0.2 * music.energy : 0.08
        for i in 0..<4 {
            let ox = Double(padX) + 16 + Double(i) * 12.6, oy = Double(padTop) + 1
            let angle = Double.pi / 2 + sin(beat * 0.4 + Double(i) * 1.7) * 0.62 + (1.5 - Double(i)) * 0.16, c = ClubLights.color(beat / 4, i)
            for y in 0..<Int(oy) { for x in 0..<W {
                let dx = Double(x) + 0.5 - ox, dy = oy - Double(y), r = (dx * dx + dy * dy).squareRoot()
                if r > 46 || r < 2 || abs(atan2(dy, dx) - angle) >= 0.11 { continue }
                b.set(x, y, c, strength * (1 - r / 46))
            } }
        }
        let g = PixelCanvas(W, H)
        func glow(_ x: Double, _ y: Double, _ r: Double, _ s: Double, _ c: RGB) {
            let n = Int(r.rounded(.up))
            for yy in -n...n { for xx in -n...n {
                let d = Double(xx * xx + yy * yy).squareRoot() / r
                if d < 1 { g.set(padX + Int(x) + xx, padTop + Int(y) + yy, c, s * (1 - d) * (1 - d * 0.3)) }
            } }
        }
        let step = Int((beat * 2).rounded(.down))
        for i in 0..<18 {
            let top = i < 9, lit = ((i - step) % 3 + 3) % 3 == 0
            glow(14 + Double(top ? i : 17 - i) * 5.2, top ? 0 : 11, lit ? 3.2 : 1.2, lit ? 0.95 : 0.4, ClubLights.color(0, i))
        }
        glow(35, 5.5, 22, 0.22 + 0.25 * pulse * lively, RGB(255, 95, 162))                 // the neon sign
        glow(18, 31, 11, 0.3 + 0.5 * pulse * lively, ClubLights.color(beat, 0))             // portholes
        glow(52, 31, 11, 0.3 + 0.5 * pulse * lively, ClubLights.color(beat, 2))
        glow(35, 37, 14, 0.25 + 0.55 * pulse * lively, ClubLights.color(beat, 1))           // the door
        beams.contents = b.image(); glows.contents = g.image()
    }
}

// MARK: - Speech bubbles

enum SpeechBubble {
    /// A cream card with a red border and a little tail underneath; `head` is a heading in red.
    static func image(_ text: String, head: String?) -> CGImage? {
        let style = NSMutableParagraphStyle(); style.lineBreakMode = .byWordWrapping
        let s = NSMutableAttributedString()
        if let h = head { s.append(NSAttributedString(string: h + "\n", attributes: [.font: NSFont.systemFont(ofSize: 12, weight: .bold), .foregroundColor: NSColor(srgbRed: 0.6, green: 0.09, blue: 0.16, alpha: 1), .paragraphStyle: style])) }
        s.append(NSAttributedString(string: text, attributes: [.font: NSFont.systemFont(ofSize: 13, weight: .medium), .foregroundColor: NSColor(srgbRed: 0.24, green: 0.15, blue: 0.16, alpha: 1), .paragraphStyle: style]))
        let box = s.boundingRect(with: NSSize(width: 240, height: 600), options: [.usesLineFragmentOrigin, .usesFontLeading])
        let w = max(44, box.width.rounded(.up) + 22), h = box.height.rounded(.up) + 14, tail: CGFloat = 9, k: CGFloat = 2
        guard let c = CGContext(data: nil, width: Int((w + 4) * k), height: Int((h + tail + 4) * k), bitsPerComponent: 8, bytesPerRow: 0, space: CGColorSpace(name: CGColorSpace.sRGB)!, bitmapInfo: CGImageAlphaInfo.premultipliedLast.rawValue) else { return nil }
        c.scaleBy(x: k, y: k)
        let old = NSGraphicsContext.current
        NSGraphicsContext.current = NSGraphicsContext(cgContext: c, flipped: false)
        let card = NSBezierPath(roundedRect: NSRect(x: 2, y: tail + 2, width: w, height: h), xRadius: 10, yRadius: 10)
        let t = NSBezierPath(); t.move(to: NSPoint(x: w / 2 - 5, y: tail + 3)); t.line(to: NSPoint(x: w / 2 + 2, y: 3)); t.line(to: NSPoint(x: w / 2 + 9, y: tail + 3))
        let line = NSColor(srgbRed: 0.6, green: 0.09, blue: 0.16, alpha: 1), fill = NSColor(srgbRed: 1, green: 0.97, blue: 0.94, alpha: 1)
        line.setStroke(); fill.setFill()
        card.lineWidth = 2; card.fill(); card.stroke()
        t.lineWidth = 2; t.lineJoinStyle = .round; t.stroke()
        let patch = NSBezierPath(); patch.move(to: NSPoint(x: w / 2 - 4, y: tail + 4.5)); patch.line(to: NSPoint(x: w / 2 + 2, y: 4.5)); patch.line(to: NSPoint(x: w / 2 + 8, y: tail + 4.5)); patch.close(); patch.fill()
        s.draw(with: NSRect(x: 13, y: tail + 9, width: 240, height: box.height.rounded(.up)), options: [.usesLineFragmentOrigin, .usesFontLeading])
        NSGraphicsContext.current = old
        return c.makeImage()
    }
}
