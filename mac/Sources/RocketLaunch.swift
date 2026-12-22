import AppKit

/// When Tierra is put away, a rocketship comes down for her; she waves from the window, it counts down, and off she goes.
/// Same numbers as src/Core/RocketRide.cs; the picture comes from tools/extras_art.py (a point a pixel).
final class RocketLaunch {
    private var panel: NSPanel?, view: RocketScene?, t = 0.0
    private(set) var active = false

    /// `feet`: where she's standing, in screen points.
    func start(feet: CGPoint, scale: CGFloat, line: String?) {
        guard let screen = NSScreen.screens.first(where: { $0.frame.contains(feet) }) ?? NSScreen.main else { return }
        cancel()
        let v = RocketScene(size: screen.frame.size, feet: CGPoint(x: feet.x - screen.frame.minX, y: feet.y - screen.frame.minY), scale: scale, line: line)
        guard v.ready else { return }
        let win = NSPanel(contentRect: screen.frame, styleMask: [.borderless, .nonactivatingPanel], backing: .buffered, defer: false)
        win.isOpaque = false; win.backgroundColor = .clear; win.hasShadow = false; win.ignoresMouseEvents = true; win.level = .floating
        win.collectionBehavior = [.canJoinAllSpaces, .stationary, .ignoresCycle, .fullScreenAuxiliary]
        let host = NSView(frame: CGRect(origin: .zero, size: screen.frame.size)); host.wantsLayer = true; host.layer?.addSublayer(v.root)
        win.contentView = host; panel = win; view = v; t = 0; active = true
        v.pose(0); win.orderFrontRegardless()
    }
    func tick(_ dt: Double) { guard active, let v = view else { return }; t += dt; if !v.pose(t) { cancel() } }
    func cancel() { panel?.orderOut(nil); panel = nil; view = nil; active = false }
}

/// The picture of it, for the panel and for --worldtest.
final class RocketScene {
    static let w: CGFloat = 96, h: CGFloat = 220, body: CGFloat = 160, land = 1.5, fire = 4.3
    let root = CALayer(), size: CGSize, feet: CGPoint
    private let ship = CALayer(), her = CALayer(), say = CALayer(), art = Art.get("tierra"), frames: [CGImage], line: CGImage?, calls: [CGImage?]
    private var smoke: [(layer: CALayer, born: Double, x: CGFloat, y: CGFloat, vx: CGFloat, vy: CGFloat)] = [], nextSmoke = 0.0
    var ready: Bool { frames.count == 4 }
    private(set) var bottom: CGFloat = 0

    init(size: CGSize, feet: CGPoint, scale: CGFloat, line: String?) {
        self.size = size; self.feet = feet
        if let s = Art.png("art/bus/rocket.png") { let w = s.width / 4; frames = (0..<4).compactMap { s.cropping(to: CGRect(x: $0 * w, y: 0, width: w, height: s.height)) } } else { frames = [] }
        self.line = line.flatMap { SpeechBubble.image($0, head: nil) }; calls = ["3...", "2...", "1...", "BLAST OFF!"].map { SpeechBubble.image($0, head: nil) }
        root.frame = CGRect(origin: .zero, size: size)
        for l in [her, ship, say] { l.magnificationFilter = .nearest; root.addSublayer(l) }
        ship.anchorPoint = CGPoint(x: 0.5, y: 0); ship.bounds = CGRect(x: 0, y: 0, width: Self.w, height: Self.h)
        her.anchorPoint = CGPoint(x: art.anchorX / CGFloat(art.cellW), y: 1 - CGFloat(art.groundRow + 1) / CGFloat(art.cellH)); her.bounds = CGRect(x: 0, y: 0, width: CGFloat(art.cellW) * scale, height: CGFloat(art.cellH) * scale)
        her.position = feet; say.anchorPoint = CGPoint(x: 0.5, y: 0); say.contentsScale = 2
    }
    /// How high it is above where she stood: down it comes, slower and slower; then up, faster and faster.
    static func height(_ t: Double, _ screen: CGFloat) -> CGFloat { t < land ? (screen + 40) * CGFloat(pow(1 - t / land, 2.4)) : t < fire ? 0 : CGFloat(26 * (t - fire) + 210 * pow(t - fire, 2.3)) }

    @discardableResult func pose(_ t: Double) -> Bool {
        bottom = feet.y + Self.height(t, size.height)
        guard t < Self.fire || bottom < size.height + 80, ready else { return false }
        CATransaction.begin(); CATransaction.setDisableActions(true)
        ship.contents = frames[t < Self.land || t > Self.fire - 0.5 ? 1 + Int(t * 14) % 3 : 0]
        ship.position = CGPoint(x: feet.x.rounded(), y: (bottom + Self.body - Self.h).rounded())
        let c = art.get("laugh"); her.contents = c.frames[c.at(t)]; her.isHidden = t > Self.land - 0.12
        let pic = t < Self.land ? line : t < Self.land + 0.9 ? calls[0] : t < Self.land + 1.8 ? calls[1] : t < Self.fire ? calls[2] : t < Self.fire + 1.4 ? calls[3] : nil
        say.contents = pic; say.isHidden = pic == nil
        if let p = pic {
            say.bounds = CGRect(x: 0, y: 0, width: CGFloat(p.width) / 2, height: CGFloat(p.height) / 2); let half = say.bounds.width / 2 + 4
            say.position = CGPoint(x: clamp(feet.x, half, size.width - half), y: min(size.height - say.bounds.height, t < Self.land ? feet.y + 106 * her.bounds.height / 112 : bottom + Self.body + 2))
        }
        if t >= nextSmoke, t > Self.land - 0.45 && t < Self.land + 0.35 || t > Self.fire - 0.5 && t < Self.fire + 0.9, let img = Props.image("dust") {
            nextSmoke = t + 0.05
            for side in [-1.0, 1.0] {
                let l = CALayer(); l.contents = img; l.magnificationFilter = .nearest; l.bounds = CGRect(x: 0, y: 0, width: CGFloat(img.width) * 2.4, height: CGFloat(img.height) * 2.4); root.addSublayer(l)
                smoke.append((l, t, feet.x + CGFloat(side * rnd(4, 34)), feet.y + CGFloat(rnd(0, 12)), CGFloat(side * rnd(20, 80)), CGFloat(rnd(4, 26))))
            }
        }
        for s in smoke { let a = t - s.born; s.layer.position = CGPoint(x: s.x + s.vx * CGFloat(a), y: s.y + s.vy * CGFloat(a)); s.layer.opacity = Float(max(0, 1 - a / 0.9)); if a > 0.9 { s.layer.removeFromSuperlayer() } }
        smoke.removeAll { t - $0.born > 0.9 }
        CATransaction.commit()
        return true
    }
}
