import AppKit

// The animals' behaviour. A Swift port of the Windows app's engine (src/Core/GraphPet.cs and
// StandInPet in Pets.cs): the 11 newer animals follow their behaviour graph from characters.json
// (states, how long, how likely, how they move); Olly, Quacky, Zorro, Bruno and Atlas use the
// simpler shared behaviour (wander, sit, nap, run). In the desktop world Zorro and Bruno are `DogPet`s (Dogs.swift).
// Units: points, y up, origin at the bottom-left of the main screen — same as macOS.

struct World {
    var minX: CGFloat, maxX: CGFloat, maxY: CGFloat
    /// Where feet rest: just above the Dock.
    var floorY: CGFloat
    var cursor: CGPoint
    var now: Double
    var pets: [Pet]
}

enum Activity { case arriving, idle, walking, sitting, sleeping, chasing, fleeing, coming, leaving }

func rnd(_ a: Double, _ b: Double) -> Double { a + Double.random(in: 0...1) * (b - a) }
func chance(_ p: Double) -> Bool { Double.random(in: 0..<1) < p }
func clamp<T: Comparable>(_ v: T, _ lo: T, _ hi: T) -> T { max(lo, min(hi, v)) }

class Pet {
    let info: PetInfo
    var sprites: SpriteSet
    let spec: Spec?
    var size: () -> CGFloat = { 1 }
    var x: CGFloat, y: CGFloat = 0
    var facingRight = Bool.random()
    var done = false
    var setting: (String, String) -> String = { _, d in d }
    /// In the desktop world this engine only runs animals that are on the land, so anything their
    /// behaviour graph does in water (or up the screen edge) is skipped. The world does the swimming.
    var landOnly = false

    private(set) var clip = "idle"
    var clipTime = 0.0

    var scale: CGFloat { info.scale * size() }
    var widthPt: CGFloat { CGFloat(sprites.cellW) * scale }
    var heightPt: CGFloat { CGFloat(sprites.cellH) * scale }
    var currentFrame: CGImage { let c = sprites.get(clip); return c.frames[c.at(clipTime)] }

    // shared
    private var arriveT = 0.0, hopT = -1.0
    private var leaving = false
    private var targetX: CGFloat = .nan

    // graph animals
    private let graph: Graph?
    private let aquatic: Bool, amphibious: Bool
    private var node: GraphNode!
    private var left = 0.0, clipLen = 0.5, motionT = 0.0, slideSpeed: CGFloat = 0
    private(set) var stateTime = 0.0
    private var startleCooldown = 0.0, friendCooldown = 0.0, nextBlink = 3.0
    private var targetY: CGFloat = .nan

    // simple animals
    private var activity: Activity = .arriving
    private var timer = 1.0
    private weak var prey_: Pet?
    var chaseTarget: Pet? { prey_ }
    private var chaseRest = 0.0

    init(info: PetInfo, sprites: SpriteSet, x: CGFloat) {
        self.info = info
        self.sprites = sprites
        self.x = x
        spec = Registry.all[info.id]
        graph = spec?.graph
        aquatic = spec?.controllers.contains("aquatic") ?? false
        amphibious = aquatic && (spec?.controllers.contains("ground") ?? false)
        if graph != nil { enter(graph!.start) }
        timer = rnd(0.5, 1.5)
    }

    // Speech: a little bubble over its head.
    struct Speech { let text: String, head: String?, id: Int; var left: Double }
    private(set) var speech: Speech?
    private static var spoken = 0
    func say(_ text: String, _ seconds: Double = 1.6, head: String? = nil) { Pet.spoken += 1; speech = Speech(text: text, head: head, id: Pet.spoken, left: seconds) }
    func hush() { speech = nil }
    func tickSpeech(_ dt: Double) { if speech != nil { speech!.left -= dt; if speech!.left <= 0 { speech = nil } } }

    var state: String { node?.name ?? "" }
    var swims: Bool { aquatic && !amphibious }

    var activityNow: Activity {
        if leaving { return .leaving }
        if graph != nil {
            if arriveT < 0.35 { return .arriving }
            if node.move != nil { return .walking }
            return node.clip == "sleep" ? .sleeping : .idle
        }
        return activity
    }

    var wantsFast: Bool {
        if leaving || hopT >= 0 || arriveT < 0.35 { return true }
        if graph != nil { return node.move != nil }
        return [.walking, .chasing, .fleeing, .coming].contains(activity)
    }

    func play(_ c: String) { if clip != c { clip = c; clipTime = 0 } }

    /// How high a leap is: they crouch, push off, and land before the clip is over (see "hop" in tools/new_animals.py).
    static func bound(_ k: Double, _ peak: Double) -> Double { let u = min(1, max(0, (k - 0.15) / 0.68)); return 4 * u * (1 - u) * peak }

    // MARK: commands

    func hop() {
        if leaving { return }
        if graph != nil, fire("click") { return }
        if hopT < 0 { hopT = 0 }
        if activity == .sleeping { activity = .idle; timer = 1 }
    }

    func callTo(_ tx: CGFloat) {
        if leaving { return }
        targetX = tx
        if let g = graph {
            if let n = g.nodes.values.first(where: { $0.move == "wander" || ($0.move == "swim" && !landOnly) }) { enter(n.name, keepTarget: true, secs: 60) }
            return
        }
        activity = .coming
        timer = Double(abs(tx - x) / max(1, info.run)) + 2
    }

    func leave(_ w: World) {
        leaving = true
        targetX = x < (w.minX + w.maxX) / 2 ? w.minX - widthPt : w.maxX + widthPt
    }

    @discardableResult func trigger(_ s: String) -> Bool {
        guard let g = graph, !leaving, g.nodes[s] != nil else { return false }
        if landOnly && Pet.needsMoreThanLand(g.nodes[s]!) { return false }
        enter(s); return true
    }

    @discardableResult func fire(_ evt: String) -> Bool {
        guard let g = graph, !leaving, let to = g.onEvent(evt, node.name) else { return false }
        if landOnly, let n = g.nodes[to], Pet.needsMoreThanLand(n) { return false }
        if to != node.name { enter(to) }
        return true
    }

    // MARK: graph states

    private func enter(_ name: String, keepTarget: Bool = false, secs: Double = -1) {
        guard let g = graph else { return }
        let n = g.nodes[name] ?? g.nodes[g.start]!
        node = n
        stateTime = 0
        play(n.clip); clipTime = 0
        motionT = 0
        clipLen = sprites.has(n.clip) ? sprites.get(n.clip).length : 0.5
        left = secs > 0 ? secs : n.once ? clipLen : rnd(n.minS, max(n.minS, n.maxS))
        if !keepTarget { targetX = .nan; targetY = .nan }
        nextBlink = rnd(2.5, 6)
    }

    private func advance() {
        guard let g = graph else { return }
        // States behind a switched-off toggle (e.g. UFO mode — not on the Mac yet) are skipped.
        let allowed = node.next.filter { k, _ in
            guard let t = g.nodes[k] else { return false }
            if landOnly && Pet.needsMoreThanLand(t) { return false }
            return t.requires == nil || setting(t.requires!, "off") != "off"
        }
        let total = allowed.reduce(0) { $0 + max(0, $1.1) }
        if total <= 0 { enter(g.start); return }
        var r = Double.random(in: 0..<1) * total
        for (k, w) in allowed { r -= max(0, w); if r <= 0 { enter(k); return } }
        enter(allowed.last!.0)
    }

    private func step(_ tx: CGFloat, _ speed: CGFloat, _ dt: Double, near: CGFloat = 1.5) -> Bool {
        let d = tx - x
        if abs(d) <= near { return true }
        facingRight = d > 0
        x += (d > 0 ? 1 : -1) * min(abs(d), speed * CGFloat(dt))
        return abs(tx - x) <= near
    }

    private static func needsMoreThanLand(_ n: GraphNode) -> Bool { isAquaticMove(n.move) || n.move == "climb" || ["splash", "float", "surface"].contains(n.clip) }

    /// Back on land after a swim: start again from standing still.
    func restOnLand() {
        if let g = graph { enter(g.start) } else { activity = .idle; timer = rnd(1, 2.5); play("idle") }
    }

    private static func isAquaticMove(_ m: String?) -> Bool { ["swim", "leap", "flip", "dive", "surface"].contains(m ?? "") }

    // MARK: the loop

    func update(_ dt: Double, _ w: World) {
        if done { return }
        clipTime += dt
        let half = widthPt / 2
        let minX = w.minX + half, maxX = max(minX, w.maxX - half)
        var lift: CGFloat = 0
        if arriveT < 0.35 {
            arriveT += dt
            let fall = max(0, 1 - arriveT / 0.35)
            lift = CGFloat(60 * fall * fall)
        }
        if hopT >= 0 {
            hopT += dt
            let k = hopT / 0.4
            if k >= 1 { hopT = -1 } else { lift += CGFloat(4 * k * (1 - k)) * 11 * scale }
        }
        if graph != nil { updateGraph(dt, w, minX, maxX, lift) } else { updateSimple(dt, w, minX, maxX, lift) }
    }

    private func updateGraph(_ dt: Double, _ w: World, _ minX: CGFloat, _ maxX: CGFloat, _ lift: CGFloat) {
        let inWater = aquatic && (!amphibious || Pet.isAquaticMove(node.move) || node.clip == "splash")
        let floorY = inWater ? w.floorY + 34 : w.floorY

        if leaving {
            play(sprites.has("walk") ? "walk" : sprites.has("swim") ? "swim" : "idle")
            if step(targetX, info.run, dt) { done = true }
            y = floorY
            return
        }
        stateTime += dt

        // Leap together with a swimming friend (Arpa and Manny).
        friendCooldown -= dt
        if aquatic, friendCooldown <= 0, graph!.events["friend_leap"] != nil {
            for p in w.pets where p !== self && !p.done && p.info.has("aquatic") {
                if (p.state == "leap" || p.state == "flip") && p.stateTime < 0.25 && abs(p.x - x) < 320 {
                    if fire("friend_leap") { targetX = p.x + (x < p.x ? -50 : 50); friendCooldown = 3 }
                    break
                }
            }
        }
        // Startled when someone races past.
        startleCooldown -= dt
        if startleCooldown <= 0 {
            for p in w.pets where p !== self && !p.done {
                let a = p.activityNow
                if (a == .chasing || a == .fleeing) && abs(p.x - x) < 110 { fire("startled"); startleCooldown = 6; break }
            }
        }

        left -= dt
        var motionLift: CGFloat = 0
        let move = node.move
        if aquatic && move == "swim" {
            if targetX.isNaN {
                let span = CGFloat(120 + 260 * Double(info.stats.first ?? 3) / 5)
                targetX = clamp(x + CGFloat(rnd(-Double(span), Double(span))), minX, maxX)
                if let f = node.follow, chance(0.7), let friend = w.pets.first(where: { $0 !== self && !$0.done && $0.info.has(f) }) {
                    targetX = clamp(friend.x + CGFloat(rnd(-90, 90)), minX, maxX)
                }
            }
            motionLift = CGFloat(sin(w.now * 4) * 2)
            if step(clamp(targetX, minX, maxX), info.walk, dt) || left <= 0 { targetX = .nan; advance() }
        } else if aquatic && (move == "leap" || move == "flip") {
            if targetX.isNaN {
                let span = CGFloat(100 + 180 * Double(info.stats.first ?? 3) / 5)
                targetX = clamp(x + CGFloat(rnd(-Double(span), Double(span))), minX, maxX)
            }
            motionT += dt
            let k = min(1, motionT / max(0.35, clipLen))
            motionLift = CGFloat(4 * k * (1 - k) * 28 + (move == "flip" ? sin(k * .pi) * 4 : 0))
            _ = step(clamp(targetX, minX, maxX), info.run * 0.55, dt)
            if k >= 1 || left <= 0 { targetX = .nan; advance() }
        } else if aquatic && (move == "dive" || move == "surface") {
            motionT += dt
            let k = min(1, motionT / max(0.3, clipLen))
            motionLift = CGFloat(move == "dive" ? 10 * (1 - k) : -10 * (1 - k))
            if k >= 1 || left <= 0 { advance() }
        } else if !aquatic && move == "climb" {
            if targetX.isNaN { targetX = x < (w.minX + w.maxX) / 2 ? minX : maxX }
            if targetY.isNaN { targetY = max(floorY + 70, w.maxY - heightPt - 34) }
            if step(targetX, info.run, dt) { y = min(targetY, y + max(24, info.walk * 1.2) * CGFloat(dt)) }
            if left <= 0 { advance() }
        } else if !aquatic && move == "hop" {
            let bounder = info.id == "boop" || info.id == "teddy"
            if targetX.isNaN {
                let way: CGFloat = x < minX + 60 ? 1 : x > maxX - 60 ? -1 : (facingRight ? 1 : -1) * (chance(0.9) ? 1 : -1)       // they keep going the way they were
                targetX = clamp(x + (bounder ? way * 120 : CGFloat(rnd(-120, 120))), minX, maxX)
            }
            motionT += dt
            let k = min(1, motionT / max(0.35, clipLen))
            motionLift = CGFloat(bounder ? Pet.bound(k, info.id == "teddy" ? 24 : 15) : 4 * k * (1 - k) * 22)
            _ = step(targetX, info.run * 0.55, dt)
            if k >= 1 || left <= 0 { targetX = .nan; advance() }
        } else if !aquatic && move == "slide" {
            if targetX.isNaN {
                let span = CGFloat(180 + 140 * Double(info.stats.first ?? 3) / 5)
                targetX = clamp(x + (Bool.random() ? span : -span), minX, maxX)
                slideSpeed = max(info.run * 1.55, 52)
            }
            let arrived = step(targetX, max(8, slideSpeed), dt)
            slideSpeed = max(0, slideSpeed - 70 * CGFloat(dt))
            if arrived || slideSpeed <= 8 || left <= 0 { targetX = .nan; advance() }
        } else if move == "wander" {
            if targetX.isNaN {
                let span = CGFloat(80 + 220 * Double(info.stats.first ?? 3) / 5)
                targetX = clamp(x + CGFloat(rnd(-Double(span), Double(span))), minX, maxX)
            }
            if step(clamp(targetX, minX, maxX), info.walk, dt) || left <= 0 { targetX = .nan; advance() }
        } else if left <= 0 {
            advance()
        }

        // Blinking while idle.
        if node.blink, sprites.has("blink") {
            nextBlink -= dt
            if nextBlink <= 0 {
                if clip != "blink" { play("blink") }
                if nextBlink <= -sprites.get("blink").length { play(node.clip); nextBlink = rnd(2.5, 6) }
            }
        }

        var nextY = floorY + lift + motionLift
        if !aquatic && move == "climb" { nextY = max(floorY, min(targetY.isNaN ? floorY : targetY, y)) }
        x = clamp(x, minX, maxX)
        y = nextY
    }

    // MARK: simple animals (Olly, Quacky, Zorro, Bruno, Atlas)

    private var energy: Double { Double(info.stats.first ?? 3) / 5 }
    private var sleepy: Double { Double(info.stats.count > 4 ? info.stats[4] : 3) / 5 }

    private func updateSimple(_ dt: Double, _ w: World, _ minX: CGFloat, _ maxX: CGFloat, _ liftIn: CGFloat) {
        timer -= dt
        var lift = liftIn
        switch activity {
        case .arriving:
            play("idle")
            if arriveT >= 0.35 { activity = .idle; timer = rnd(1, 2.5) }
        case .idle, .sitting:
            play(activity == .sitting && sprites.has("sit") ? "sit" : "idle")
            if reactToOthers(w, dt) { break }
            if timer <= 0 { chooseNext(minX, maxX) }
        case .sleeping:
            play("sleep")
            if timer <= 0 { activity = .idle; timer = rnd(1, 3) }
        case .walking:
            play("walk")
            if reactToOthers(w, dt) { break }
            if step(targetX, info.walk, dt, near: 2) || timer <= 0 { activity = .idle; timer = rnd(1.5, 4) }
        case .coming:
            play("run")
            if step(clamp(targetX, minX, maxX), info.run, dt, near: 2) || timer <= 0 {
                activity = sprites.has("sit") ? .sitting : .idle
                timer = rnd(3, 5)
                facingRight = w.cursor.x >= x
            }
        case .chasing:
            play("run")
            guard let t = prey_, !t.done, timer > 0 else { activity = .idle; timer = rnd(2, 4); prey_ = nil; break }
            if step(t.x, info.run, dt, near: 12) { activity = .idle; timer = rnd(2, 4); prey_ = nil }
        case .fleeing:
            play(sprites.has("fly") ? "fly" : "run")
            if sprites.has("fly") { lift += CGFloat(sin(min(1, (3 - timer) / 3) * .pi)) * 40 }
            if step(targetX, info.run, dt, near: 2) || timer <= 0 { activity = .idle; timer = rnd(1, 2) }
        case .leaving:
            break
        }
        if leaving {
            play("run")
            if step(targetX, info.run * 1.2, dt, near: 2) { done = true }
        } else {
            x = clamp(x, minX, max(minX, maxX))
        }
        y = w.floorY + lift
    }

    private func chooseNext(_ minX: CGFloat, _ maxX: CGFloat) {
        let r = Double.random(in: 0..<1)
        if r < 0.15 + 0.35 * sleepy && sprites.has("sleep") {
            activity = .sleeping; timer = rnd(8, 20) * (0.5 + sleepy)
        } else if r < 0.75 {
            activity = .walking
            let span = 150 + 350 * energy
            targetX = clamp(x + CGFloat(rnd(-span, span)), minX, max(minX, maxX))
            timer = 12
        } else {
            activity = sprites.has("sit") ? .sitting : .idle; timer = rnd(2, 6)
        }
    }

    /// Run from whoever is chasing; chase prey (Zorro chases nearly everyone, with a breather in between).
    private func reactToOthers(_ w: World, _ dt: Double) -> Bool {
        for p in w.pets where p !== self && p.activityNow == .chasing && p.chaseTarget === self && abs(p.x - x) < 260 {
            activity = .fleeing
            let away: CGFloat = x >= p.x ? 1 : -1
            let half = widthPt / 2
            targetX = clamp(x + away * 320, w.minX + half, w.maxX - half)
            if abs(targetX - x) < 40 { targetX = clamp(x - away * 320, w.minX + half, w.maxX - half) }
            timer = 3
            return true
        }
        chaseRest -= dt
        if !info.chases.isEmpty && chaseRest <= 0 && chance((0.03 + 0.12 * energy) * dt) {
            var best: Pet? = nil
            var bestD: CGFloat = 500
            for p in w.pets where p !== self && !p.done && !p.leaving && p.info.tags.contains(where: { info.chases.contains($0) }) {
                let d = abs(p.x - x)
                if d < bestD { bestD = d; best = p }
            }
            if let prey = best {
                activity = .chasing
                prey_ = prey
                timer = 2.5 + 2 * energy
                chaseRest = info.chases.count > 2 ? rnd(14, 30) : 0
                // Graph animals react in their own way (Sheldon hides, swimmers dive...).
                prey.fire("startled")
                return true
            }
        }
        return false
    }
}
