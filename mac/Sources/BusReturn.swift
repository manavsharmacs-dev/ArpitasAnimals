import AppKit
import AVFoundation

/// When Arpit is called back, his girlfriend comes for him in the flying school bus with her family in the back: down comes the
/// hook, up he goes, and off they fly with him dangling. This is the only time the bus appears. Same numbers as src/Core/BusRide.cs;
/// the pictures come from tools/family_art.py (half a point a pixel).
final class BusReturn {
    static let greeting = "Hi Arpita!"
    private let voice = AVSpeechSynthesizer()
    private var panel: NSPanel?, view: BusScene?, t = 0.0
    private(set) var active = false

    /// `feet`: where he's standing, in screen points.
    func start(feet: CGPoint, scale: CGFloat, line: String?) -> Bool {
        guard let screen = NSScreen.screens.first(where: { $0.frame.contains(feet) }) ?? NSScreen.main else { return false }
        cancel()
        let v = BusScene(size: screen.frame.size, feet: CGPoint(x: feet.x - screen.frame.minX, y: feet.y - screen.frame.minY), scale: scale, line: line)
        guard v.ready else { return false }
        let win = NSPanel(contentRect: screen.frame, styleMask: [.borderless, .nonactivatingPanel], backing: .buffered, defer: false)
        win.isOpaque = false; win.backgroundColor = .clear; win.hasShadow = false; win.ignoresMouseEvents = true; win.level = .floating
        win.collectionBehavior = [.canJoinAllSpaces, .stationary, .ignoresCycle, .fullScreenAuxiliary]
        let host = NSView(frame: CGRect(origin: .zero, size: screen.frame.size)); host.wantsLayer = true; host.layer?.addSublayer(v.root)
        win.contentView = host; panel = win; view = v; t = 0; active = true
        v.pose(0); win.orderFrontRegardless()
        voice.speak(AVSpeechUtterance(string: Self.greeting))
        return true
    }
    func tick(_ dt: Double) { guard active, let v = view else { return }; t += dt; if !v.pose(t) { cancel() } }
    func cancel() { if voice.isSpeaking { voice.stopSpeaking(at: .immediate) }; panel?.orderOut(nil); panel = nil; view = nil; active = false }
}

/// The picture of it, for the panel and for --worldtest.
final class BusScene {
    static let w: CGFloat = 361, h: CGFloat = 154, winchX: CGFloat = 171.5, winchY: CGFloat = 121, hookW: CGFloat = 22, hookH: CGFloat = 31
    private static let handX: CGFloat = 15, handY: CGFloat = 85, arrive = 2.1, lower = 1.0, lift = 1.7
    let root = CALayer(), size: CGSize, feet: CGPoint, scale: CGFloat
    private let bus = CALayer(), hook = CALayer(), rope = CALayer(), him = CALayer(), hi = CALayer(), his = CALayer()
    private let art = Art.get("arpit"), frames: [CGImage]
    var ready: Bool { frames.count == 4 && hook.contents != nil }
    private(set) var left: CGFloat = -1000, feetNow = CGPoint.zero

    init(size: CGSize, feet: CGPoint, scale: CGFloat, line: String?) {
        self.size = size; self.feet = feet; self.scale = scale
        if let s = Art.png("art/bus/body.png") { let w = s.width / 4; frames = (0..<4).compactMap { s.cropping(to: CGRect(x: $0 * w, y: 0, width: w, height: s.height)) } } else { frames = [] }
        root.frame = CGRect(origin: .zero, size: size)
        for l in [rope, bus, him, hook, hi, his] { l.magnificationFilter = .nearest; l.anchorPoint = .zero; root.addSublayer(l) }
        hook.contents = Art.png("art/bus/hook.png"); rope.backgroundColor = CGColor(srgbRed: 0.19, green: 0.14, blue: 0.16, alpha: 1)
        bus.bounds = CGRect(x: 0, y: 0, width: Self.w, height: Self.h); hook.bounds = CGRect(x: 0, y: 0, width: Self.hookW, height: Self.hookH)
        him.anchorPoint = CGPoint(x: art.anchorX / CGFloat(art.cellW), y: 1 - CGFloat(art.groundRow + 1) / CGFloat(art.cellH)); him.bounds = CGRect(x: 0, y: 0, width: CGFloat(art.cellW) * scale, height: CGFloat(art.cellH) * scale)
        bubble(hi, BusReturn.greeting); if let l = line { bubble(his, l) } else { his.isHidden = true }
    }
    private func bubble(_ l: CALayer, _ text: String) {
        let img = SpeechBubble.image(text, head: nil); l.contents = img; l.contentsScale = 2; l.anchorPoint = CGPoint(x: 0.5, y: 0)
        l.bounds = CGRect(x: 0, y: 0, width: CGFloat(img?.width ?? 2) / 2, height: CGFloat(img?.height ?? 2) / 2)
    }

    @discardableResult func pose(_ t: Double) -> Bool {
        func smooth(_ k: Double) -> CGFloat { let k = clamp(k, 0, 1); return CGFloat(k * k * (3 - 2 * k)) }
        let hand = Self.handY * scale, stop = feet.x + Self.handX * scale - Self.winchX, held = Self.arrive + Self.lower, away = max(0, t - held - Self.lift), a = CGFloat(away)
        let top = min(size.height - 8, feet.y + hand + Self.hookH - 5 + 46 + Self.winchY) + CGFloat(sin(t * 2.6)) * 3, reach = max(4, top - Self.winchY - (feet.y + hand + Self.hookH - 5))
        left = t < Self.arrive ? stop - (stop + Self.w + 30) * CGFloat(pow(1 - t / Self.arrive, 2.2)) : stop + 60 * a + 420 * a * a
        guard left <= size.width + 30 else { return false }
        let down = t < Self.arrive ? 3 : t < held ? 3 + (reach - 3) * smooth((t - Self.arrive) / Self.lower) : reach + (8 - reach) * smooth((t - held) / Self.lift)
        let clip: String
        if t < held { feetNow = feet; clip = t < Self.arrive ? "laugh" : "idle" } else {
            let sway = min(26, a * 30); clip = "hang"          // he trails behind as it speeds up
            feetNow = CGPoint(x: left + Self.winchX - Self.handX * scale - sway * 0.5, y: top - Self.winchY - down - Self.hookH + 5 - hand + sway * 0.25)
        }
        let right = t >= held || t >= Self.arrive - 0.5 || left + Self.w / 2 > feet.x, c = art.get(clip)
        CATransaction.begin(); CATransaction.setDisableActions(true)
        bus.contents = frames[Int(t * 9) % 4]; bus.position = CGPoint(x: left.rounded(), y: (top - Self.h).rounded())
        let wx = (left + Self.winchX).rounded(), wy = (top - Self.winchY).rounded()
        rope.frame = CGRect(x: wx - 1, y: wy - down, width: 2, height: down + 2); hook.position = CGPoint(x: wx - Self.hookW / 2, y: wy - down - Self.hookH + 1)
        him.contents = c.frames[c.at(t)]; him.position = CGPoint(x: feetNow.x.rounded(), y: feetNow.y.rounded()); him.transform = CATransform3DMakeScale(right ? 1 : -1, 1, 1)
        let half = hi.bounds.width / 2
        hi.isHidden = left + Self.w < 60; hi.position = CGPoint(x: clamp(left + 290, half + 4, size.width - half - 4), y: min(size.height - hi.bounds.height, top - 18))
        his.isHidden = his.contents == nil || t > 2.4; his.position = CGPoint(x: clamp(feet.x, his.bounds.width / 2 + 4, size.width - his.bounds.width / 2 - 4), y: feet.y + 106 * scale)
        CATransaction.commit()
        return true
    }
}
