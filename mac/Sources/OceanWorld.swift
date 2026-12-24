import AppKit
import Combine
import SwiftUI

// The world on the desktop. Looking from the front:
//   your desktop   (see-through; wallpaper and icons stay visible)
//   the land       a grassy strip with a beach, where the land animals live
//   the water      a parallel strip in front of the land, right where the Dock is
// The ↓ button makes that water rise until it floods the whole screen and we're underwater at the
// seabed; ↑ drains it again. The land stays behind the water the whole time, so nobody on it gets wet.
//
// Everything is a Core Animation layer: the pictures are painted once and the graphics card moves them.

struct OceanDecoration: Codable, Identifiable {
    var id = UUID()
    var kind: String
    /// x: 0...1 across the screen. y: height above the bottom of the sea, as a share of two screens.
    var x: Double
    var y: Double
}

/// Where each animal may go.
enum Habitat {
    case land      // never goes in the water
    case paddler   // lives on land, sometimes floats on the surface
    case diver     // lives on land, swims on and under the water
    case swimmer   // never leaves the water

    static func of(_ id: String) -> Habitat {
        switch id {
        case "bubbles", "clover", "gilly", "inky": return .swimmer
        case "pebble", "sprout", "pudding", "arpita", "manny", "arpit", "antra", "mama", "papa", "diya", "tierra": return .diver
        case "quacky", "tater": return .paddler
        default: return .land
        }
    }
}

// MARK: - One animal in the world

final class OceanActor {
    enum Place { case land, jumpIn, water, leap, hopOut, ufo }

    let pet: Pet
    let habitat: Habitat
    var place: Place
    /// The same art without the painted-on ripples (the world has real water).
    var dry: SpriteSet
    let layer = CALayer(), shadow = CALayer()

    /// On land: how far back it stands (points above the front of the beach).
    var lane: CGFloat, laneTarget: CGFloat
    /// Where they're drawn, from where they are (OceanWorldModel.settle).
    var slip = CGPoint.zero, seen: CGPoint?
    var lastActivity: Activity = .idle

    /// In the water: the middle of its body, in points above (+) or below (−) the surface.
    var depth: CGFloat = 0
    var vx: CGFloat = 0, vy: CGFloat = 0, tx: CGFloat = 0, ty: CGFloat = 0
    var pitch: CGFloat = 0
    var floating = false
    var timer = 0.0, t = 0.0, react = 0.0
    var untilSwim = 0.0, untilHome = 0.0, outFor = 0.0
    var from = CGPoint.zero, to = CGPoint.zero
    var frameOverride: Int?
    var headingIn = false
    /// How long it's been in the water this time.
    var waterSeconds = 0.0
    /// At home, at a friend's, or on the way there.
    var visit: HomeVisit?
    /// A treat, the parade or playing in the snow (Season.swift).
    var task: LandTask?
    /// Dancing at Club Arpita, or off there as soon as it can be (Club.swift).
    var club: ClubVisit?, wantsClub = false
    /// Where the pond wants it to be right now (Pond.swift).
    var guide: Pond.Part?
    let hat = CALayer()
    let bubble = CALayer()
    var bubbleFor = 0

    static let maxLane: CGFloat = 62

    init(pet: Pet) {
        self.pet = pet
        habitat = Habitat.of(pet.info.id)
        place = habitat == .swimmer ? .water : .land
        dry = Art.dry(pet.info.id)
        pet.sprites = habitat == .swimmer ? dry : Art.get(pet.info.id)
        lane = CGFloat(rnd(0, Double(OceanActor.maxLane)))
        laneTarget = lane
        untilSwim = humans.contains(pet.info.id) ? rnd(60, 150) : rnd(8, 30)
        for l in [layer, shadow] { l.magnificationFilter = .nearest; l.minificationFilter = .nearest }
    }

    var inWater: Bool { place != .land }
    func body(_ clip: String) -> CGRect { dry.body(clip) }
    var bodyHeight: CGFloat { body(pet.clip).height * pet.scale }

    /// Which picture to show for what it's doing in the water.
    func swimClip(under: Bool) -> String {
        if humans.contains(pet.info.id) { return "swim" }
        if react > 0, pet.info.id != "tater", dry.has("happy"), !(under && ["clover", "pebble", "sprout"].contains(pet.info.id)) { return "happy" }
        let moving = !floating || under
        switch pet.info.id {
        case "clover": return under ? "abducted" : moving ? "swim" : "float"   // "abducted" = whole cow, legs paddling
        case "gilly": return moving ? "swim" : "float"
        case "pebble": return moving ? "belly_slide" : "idle"
        case "sprout": return moving ? "hop" : "idle"
        case "pudding": return under ? "idle" : "float"   // "float" is only the half above water
        case "tater": return "soak"
        case "quacky": return "idle"
        default: return "swim"
        }
    }

    /// Height of the body's middle when floating: part of it above the surface, the rest below.
    func floatDepth(_ clip: String) -> CGFloat {
        let sunk: CGFloat
        switch pet.info.id {
        case "clover": sunk = 0.14
        case "inky": sunk = 0.34
        case "quacky": sunk = 0.27
        case "pudding": sunk = 0.24
        case "tater": sunk = 0.34
        default: sunk = 0.45
        }
        return body(clip).height * pet.scale * (0.5 - sunk)
    }
}

// MARK: - The world

final class OceanWorldModel: ObservableObject {
    @Published private(set) var underwater = false
    /// Which world we're in (Places.swift), and the trip to the next one.
    /// The tests start on the beach and don't touch where she really is.
    static var testing = false
    @Published private(set) var place = OceanWorldModel.testing ? .beach : WorldPlace(rawValue: UserDefaults.standard.string(forKey: "worldPlace") ?? "") ?? .beach
    @Published private(set) var travelling = false
    private(set) var shift: CGFloat = 0
    private var travel: (to: WorldPlace, dir: CGFloat, t: Double, swapped: Bool)?, repaintNeeded = false, lastDock: CGFloat = 0
    @Published private(set) var decorationTool: String?
    @Published var isActive = false
    private(set) var decorations: [OceanDecoration] = []
    var onInputModeChange: (() -> Void)?
    var onDiveChange: (() -> Void)?

    private(set) var actors: [OceanActor] = []

    // Life on the land (WorldLife.swift)
    let pack = Pack(), voice = Personality(), club = ClubLights(), animalPlay = AnimalPlay(), family = FamilyLife()
    var homes: [Home] = [], fx: [LandFx] = [], leashes: [String: CAShapeLayer] = [:]
    let overlay = CALayer(), cloud = CALayer()
    // Sky and seasons (Season.swift)
    let sky = CALayer(), snowfall = Snowfall(), rainfall = Snowfall(), driftfall = Snowfall()
    /// She clicked the signpost.
    var onSign: (() -> Void)?
    /// She clicked her cottage (nil: there's nothing in it yet).
    var onCottage: (() -> Void)?
    /// The chat button.
    var onChat: (() -> Void)?
    var landPicture = CALayer(), skyKey = "", landLook = "", snowLevel = 0, snowDepth = 0.0, treats: [Treat] = [], party: Party?
    var cursorNow = CGPoint.zero
    var pressed: Target?, pressPoint = CGPoint.zero, grabOffset = CGPoint.zero, dragging = false
    var samples: [(CGPoint, Double)] = []
    let root = CALayer()
    private(set) var size = CGSize.zero
    var elapsed = 0.0
    var loveWish: Love.Kind?      // asked for while she was swimming: she comes ashore first
    var couple: CoupleScene?, coupleRest = 18.0, sweetRest = 14.0, sweetReply = -1.0
    var ufo: UfoVisit?, ufoRest = rnd(90, 200), ufoWanted = false      // Arpa's UFO (Ufo.swift)
    let ufoLayer = CALayer()
    var love: Love?, loveRest = 6.0          // what Arpita is up to with someone (ArpitaLife.swift)
    private let defaults = UserDefaults.standard

    /// 0 = looking at the land, 1 = fully underwater.
    private(set) var flood: CGFloat = 0
    /// Height of the water strip above the bottom of the screen when looking at the land.
    private(set) var surfaceY: CGFloat = 84
    /// We look down on the water a little, so its top shows between the beach and the front edge.
    private let waterTop: CGFloat = 30
    var seaDepth: CGFloat { size.height + 30 }
    var waterline: CGFloat = 84

    let wonders = Wonders()
    let landGroup = CALayer(), landPets = CALayer(), waterGroup = CALayer(), bed = CALayer()
    let swimLayer = CALayer(), tint = CALayer(), backCrest = CALayer(), topFace = CALayer(), frontCrest = CALayer(), bubbleLayer = CALayer()
    private struct Weed { let layer: CALayer; let frames: [CGImage]; let offset: Int }
    private var weeds: [Weed] = [], decorWeeds: [Weed] = [], decorLayers: [CALayer] = []
    private struct Fish { let layer: CALayer; var x: CGFloat; let y: CGFloat; let speed: CGFloat }
    private var fish: [Fish] = []
    /// Whales a long way off in the Arctic, koi near the top of the garden's pond (seen from the land too).
    private struct Distant { let layer: CALayer, frames: [CGImage], whale: Bool, i: Int }
    private var distant: [Distant] = []
    private struct Bit { let layer: CALayer; var x: CGFloat, y: CGFloat, vx: CGFloat, vy: CGFloat; var age: Double; let life: Double; let drop: Bool }
    private var bits: [Bit] = []
    private lazy var shadowImage = Scenery.shadow()
    private lazy var bubbleImages = [3, 4, 6].map { Scenery.bubble($0) }
    private lazy var dropImage: CGImage = { let c = PixelCanvas(2, 2); c.rect(0, 0, 2, 2, RGB(226, 249, 255)); return c.image() }()

    init() {
        if let data = defaults.data(forKey: "oceanDecorations"), let saved = try? JSONDecoder().decode([OceanDecoration].self, from: data) { decorations = saved }
        root.masksToBounds = true
        for l in [sky, landGroup, waterGroup, overlay] { root.addSublayer(l) }
        sky.bounds = CGRect(x: 0, y: 0, width: 90, height: 90); sky.magnificationFilter = .nearest
        pack.puff = { [weak self] k, x, y, lane, vx, vy, life in self?.addFx(k, x, y, lane, vx, vy, life) }
        pack.bedSpot = { [weak self] d in self?.home("dog_bed").map { CGPoint(x: $0.slot(d.info.id), y: $0.perch) } }
        pack.bedLane = Home.lane - 1
        for l in [swimLayer, tint, backCrest, frontCrest, bubbleLayer, bed, landPets] { l.anchorPoint = .zero }
    }

    var flooding: Bool { flood > 0.001 && flood < 0.999 }
    private var target: CGFloat { underwater ? 1 : 0 }
    /// Smooth movement needs 30 fps; a quiet beach doesn't.
    var wantsFast: Bool {
        flood != target || flood > 0 || ufo != nil || ufoWanted || family.active || !animalPlay.shots.isEmpty || animalPlay.trimmer != nil || !bits.isEmpty || !fx.isEmpty || pack.busy || party != nil || !treats.isEmpty || actors.contains { $0.task != nil } || pressed != nil || actors.contains { $0.visit != nil && !($0.visit!.there && $0.visit!.hop < 0) } || actors.contains { $0.place == .land ? $0.pet.wantsFast || abs($0.lane - $0.laneTarget) > 1 : !$0.floating || $0.place != .water }
    }

    // MARK: who's here

    func sync(ids: [String], size petSize: @escaping (String) -> CGFloat) {
        for a in actors where !ids.contains(a.pet.info.id) { a.layer.removeFromSuperlayer(); a.shadow.removeFromSuperlayer(); a.bubble.removeFromSuperlayer() }
        actors.removeAll { !ids.contains($0.pet.info.id) }
        // Only newcomers are placed; everyone already here carries on with what they were doing.
        for id in ids where !actors.contains(where: { $0.pet.info.id == id }) {
            guard let info = Roster.find(id) else { continue }
            let w = max(900, size.width)
            let x = CGFloat(rnd(140, Double(w) - 140))
            let pet = id == "zorro" || id == "bruno" ? DogPet(info: info, sprites: Art.get(id), x: x, pack: pack) : Pet(info: info, sprites: Art.get(id), x: x)
            pet.landOnly = true
            pet.size = { petSize(id) }
            let a = OceanActor(pet: pet)
            if a.habitat != .land, underwater { a.place = .water; pet.sprites = a.dry; a.depth = -120 }
            if a.place == .water { a.tx = pet.x; pickTarget(a); if !underwater { a.depth = a.floatDepth(a.swimClip(under: false)) } }
            a.shadow.contents = shadowImage
            actors.append(a)
        }
        layoutHomes()
    }

    func reloadArt(_ id: String) {
        for a in actors where a.pet.info.id == id { a.dry = Art.dry(id); a.pet.sprites = a.inWater ? a.dry : Art.get(id) }
    }

    // MARK: buttons

    func toggleDive() {
        endFamily(); endCouple(); love = nil; loveRest = 5
        party = nil; for a in actors { endTask(a) }
        underwater.toggle()
        if underwater {
            for a in actors { endVisit(a) }
            // Everyone who can swim underwater comes along.
            for a in actors where a.habitat == .diver && a.place == .hopOut {
                // Caught halfway out: turn round and drop back in.
                a.from = CGPoint(x: a.pet.x, y: a.depth); a.to = CGPoint(x: a.pet.x, y: a.floatDepth(a.swimClip(under: false)))
                a.place = .jumpIn; a.t = 0
            }
            for a in actors where a.habitat == .diver && a.place == .land { a.headingIn = true; a.untilSwim = 0; a.laneTarget = 0; a.lane = min(a.lane, 14) }
        } else if decorationTool != nil { chooseDecoration(nil) }
        for a in actors where a.place == .water { pickTarget(a) }
        onDiveChange?()
    }

    /// Off to the world on the left (-1) or right (+1). Everyone comes along. False (and nothing happens) when it can't be now.
    @discardableResult func go(_ dir: Int) -> Bool {
        guard travel == nil, !underwater, flood == 0, size.width > 0, ufo == nil, let to = place.next(dir) else { return false }
        endFamily(); endCouple(); love = nil; loveRest = 5; party = nil; pack.endFight()
        for a in actors { endTask(a); endVisit(a) }
        for d in pack.dogs { if d.leashed { d.toggleLeash() }; d.letOut() }
        for t in treats { t.layer.removeFromSuperlayer() }; treats = []
        travel = (to, CGFloat(dir), 0, false); travelling = true
        return true
    }

    /// For --worldtest: straight there, without the trip, and without remembering it.
    func teleport(_ p: WorldPlace) { place = p; repaintNeeded = true; layout(size: size, dock: lastDock); layoutHomes() }

    /// One step of the trip: the old world slides away, the new one slides in. True while it's going.
    private func stepTravel(_ dt: Double) -> Bool {
        guard var tr = travel else { return false }
        let leg = 1.4
        tr.t += dt
        if tr.t >= leg && !tr.swapped {
            tr.swapped = true; place = tr.to; if !OceanWorldModel.testing { UserDefaults.standard.set(place.rawValue, forKey: "worldPlace") }
            repaintNeeded = true; layout(size: size, dock: lastDock); layoutHomes()
        }
        travel = tr
        if tr.t >= leg * 2 {
            travel = nil; travelling = false; shift = 0
            for a in actors where a.place == .land { a.pet.y = 0; a.pet.restOnLand() }
            for a in actors where a.place == .water { pickTarget(a) }
            return false
        }
        let k = tr.t < leg ? tr.t / leg : (tr.t - leg) / leg, ease = CGFloat(k * k * (3 - 2 * k))
        shift = tr.t < leg ? -tr.dir * size.width * ease : tr.dir * size.width * (1 - ease)
        for a in actors {
            a.pet.clipTime += dt; a.pet.facingRight = tr.dir > 0
            switch a.place {
            case .land: a.pet.y = 0; a.pet.play(["run", "scurry", "hop", "waddle", "slither", "walk"].first { a.pet.sprites.has($0) } ?? "idle")
            case .water: a.pet.play(a.swimClip(under: false))
            default: break
            }
        }
        return true
    }

    func chooseDecoration(_ kind: String?) {
        if kind != nil && place != .beach { return }
        decorationTool = kind
        if kind != nil && !underwater { toggleDive() }   // decorations live on the seabed
        onInputModeChange?()
    }

    /// `p`: points, from the bottom-left of the screen.
    func placeDecoration(at p: CGPoint) {
        guard let kind = decorationTool, size.width > 0, flood > 0.95 else { return }
        decorations.append(OceanDecoration(kind: kind, x: Double(clamp(p.x / size.width, 0, 1)), y: Double(clamp(p.y, 8, Scenery.seabed - 14) / (2 * size.height))))
        if let data = try? JSONEncoder().encode(decorations) { defaults.set(data, forKey: "oceanDecorations") }
        chooseDecoration(nil)
        layoutDecorations()
    }

    func callTo(_ id: String, x: CGFloat) {
        for a in actors where a.pet.info.id == id {
            if a.place == .land { if inCouple(a) { endCouple() }; endVisit(a); a.pet.callTo(x) } else { a.tx = clamp(x, 50, size.width - 50); a.floating = false; a.timer = 12 }
        }
    }

    func actor(at p: CGPoint) -> OceanActor? {
        actors.sorted { $0.layer.zPosition > $1.layer.zPosition }.first { a in
            if a.place == .land && flood > 0.3 { return false }
            if a.visit?.inside == true && a.visit?.there == true || (a.pet as? DogPet)?.hidden == true || family.hides(a) { return false }
            let b = a.body(a.pet.clip), s = a.pet.scale, c = center(a)
            return abs(p.x - c.x) < b.width * s / 2 + 4 && abs(p.y - c.y) < b.height * s / 2 + 4
        }
    }

    func click(_ a: OceanActor) {
        voice.clicked(a.pet)
        if a.pet.info.id == "boop", requestTrim() { return }
        if animalClick(a) { return }
        switch a.place {
        case .land: if a.task != nil { break } else if a.visit != nil { endVisit(a) } else { a.pet.hop() }
        case .water:
            if canLeap(a) && flood == 0 { startLeap(a) } else { a.react = 1.1; puff(a, 5) }
        case .ufo: if a.pet.speech == nil { a.pet.say("MOOOO?!") }
        default: break
        }
    }


    // MARK: building the scene

    /// (Re)paints the scenery for this screen. `dock` = height of the Dock if it's always showing, else 0.
    func layout(size s: CGSize, dock: CGFloat) {
        let surface = max(84, dock + 34)
        lastDock = dock
        guard s.width > 0, s.height > 0, s != size || abs(surface - surfaceY) > 1 || repaintNeeded else { return }
        let repaint = s != size || repaintNeeded
        repaintNeeded = false
        size = s
        surfaceY = surface
        CATransaction.begin(); CATransaction.setDisableActions(true); defer { CATransaction.commit() }
        root.frame = CGRect(origin: .zero, size: s)
        guard repaint else { return }
        defer { layoutHomes() }

        landGroup.sublayers = nil; waterGroup.sublayers = nil; (weeds.map(\.layer) + fish.map(\.layer) + distant.map(\.layer)).forEach { $0.removeFromSuperlayer() }; weeds = []; fish = []; distant = []          // the last world's stay behind
        let landH = Scenery.treeRoom + Scenery.landAbove + Scenery.landBelow
        let land = picture(Scenery.land(width: s.width, snow: place.snows ? snowLevel : 0, look: Season.look, place: place))
        landPicture = land
        snowfall.removeFromSuperlayer(); rainfall.removeFromSuperlayer(); driftfall.removeFromSuperlayer(); driftfall.kind = ""; landLook = Season.look.key
        land.frame = CGRect(x: 0, y: -Scenery.landBelow, width: land.bounds.width, height: landH)
        landGroup.addSublayer(land); landGroup.addSublayer(landPets)

        let sea = picture(Scenery.water(width: s.width, depth: seaDepth, place: place))
        sea.anchorPoint = CGPoint(x: 0, y: 1); sea.position = .zero
        backCrest.contents = Scenery.crest(width: s.width, front: false, place: place)
        frontCrest.contents = Scenery.crest(width: s.width, front: true, place: place)
        for l in [backCrest, frontCrest] { l.magnificationFilter = .nearest; l.bounds = CGRect(x: 0, y: 0, width: s.width + Scenery.waveLoop + scenePx, height: 20) }
        tint.backgroundColor = PlaceLook.of(place).tint
        tint.frame = CGRect(x: 0, y: -seaDepth, width: s.width, height: seaDepth - 12)
        let top = picture(Scenery.waterTop(width: s.width, height: waterTop + 4, place: place))
        topFace.contents = top.contents; topFace.magnificationFilter = .nearest; topFace.anchorPoint = .zero; topFace.bounds = top.bounds
        for l in [backCrest, topFace, sea, bed, swimLayer, tint, frontCrest, bubbleLayer] { waterGroup.addSublayer(l) }

        let n = max(4, Int(s.width / 150))
        for i in 0..<n {
            let thin = hash(i, 91) < 0.4, tall = thin ? 20 : 46 + Int(hash(i, 92) * 60)
            let frames = Scenery.weed(height: tall, thin: thin, seed: i, place: place)
            let l = picture(frames[0])
            l.anchorPoint = CGPoint(x: 0.5, y: 0)
            l.position = CGPoint(x: (CGFloat(i) + 0.15 + CGFloat(hash(i, 93)) * 0.7) / CGFloat(n) * s.width, y: -seaDepth + Scenery.seabed - 26 - CGFloat(hash(i, 94)) * 22)
            bed.addSublayer(l)
            weeds.append(Weed(layer: l, frames: frames, offset: i))
        }
        for i in 0..<9 {
            let l = picture(Scenery.fish(place == .garden ? i : i / 3 + (i == 8 ? 1 : 0), place: place))
            let school = i / 3
            fish.append(Fish(layer: l, x: CGFloat(hash(school, 95)) * s.width + CGFloat(i % 3) * (place == .garden ? 62 : 38), y: -s.height * (0.3 + 0.19 * CGFloat(school)) - CGFloat((i * 7) % 3) * 17, speed: (school % 2 == 0 ? 1 : -1) * (24 + CGFloat(school) * 7)))
            bed.addSublayer(l)
        }
        if place != .beach {
            for i in 0..<2 {
                let whale = place == .arctic, frames = whale ? (0..<6).compactMap { Scenery.cell("whale", 230, $0) } : [Scenery.cell("koi", 30, i * 2 + 1)].compactMap { $0 }
                guard let f = frames.first else { continue }
                let l = picture(f); distant.append(Distant(layer: l, frames: frames, whale: whale, i: i)); if whale { bed.insertSublayer(l, at: 0) } else { waterGroup.insertSublayer(l, below: bed) }          // the sea floor is hidden from the land, the koi aren't
            }
        }
        if place == .beach { bed.addSublayer(club.layer); swimLayer.addSublayer(club.front) } else { club.layer.removeFromSuperlayer(); club.front.removeFromSuperlayer() }      // the club is at the beach
        layoutDecorations()
    }

    private func picture(_ img: CGImage) -> CALayer {
        let l = CALayer()
        l.contents = img
        l.magnificationFilter = .nearest
        l.bounds = CGRect(x: 0, y: 0, width: CGFloat(img.width) * scenePx, height: CGFloat(img.height) * scenePx)
        return l
    }

    private func layoutDecorations() {
        for l in decorLayers { l.removeFromSuperlayer() }
        decorLayers = []; decorWeeds = []
        for (i, d) in decorations.enumerated() where place == .beach {      // her decorations are on the beach's seabed
            let l: CALayer
            if d.kind == "coral" { l = picture(Scenery.coral(i)) } else {
                let frames = Scenery.weed(height: d.kind == "seaweed" ? 62 : 22, thin: d.kind != "seaweed", seed: 200 + i)
                l = picture(frames[0])
                decorWeeds.append(Weed(layer: l, frames: frames, offset: i))
            }
            let up = clamp(CGFloat(d.y) * 2 * size.height, 8, Scenery.seabed - 14)
            l.anchorPoint = CGPoint(x: 0.5, y: 0)
            l.position = CGPoint(x: CGFloat(d.x) * size.width, y: -seaDepth + up)
            l.zPosition = 1 - up / 1000
            bed.addSublayer(l)
            decorLayers.append(l)
        }
    }

    // MARK: the tick

    func tick(dt: Double, cursor: CGPoint) {
        guard size.width > 0 else { return }
        elapsed += dt
        cursorNow = cursor
        let step = CGFloat(dt / 1.9)
        let before = flood
        flood = underwater ? min(1, flood + step) : max(0, flood - step)
        let e = flood * flood * (3 - 2 * flood)
        let slosh = sin(flood * .pi)
        waterline = min(seaDepth, surfaceY + e * (seaDepth - surfaceY) + CGFloat(sin(elapsed * 5)) * 7 * slosh)
        if flooding && before != flood && chance(dt * 45) {
            addBubble(x: CGFloat(rnd(0, Double(size.width))), y: -CGFloat(rnd(30, Double(max(60, waterline)))), fast: true)
        }
        if stepTravel(dt) { updateBits(dt); render(e: e, slosh: slosh, dt: dt); return }

        let landPetList = actors.filter { $0.place == .land }.map(\.pet)
        let land = World(minX: 14, maxX: size.width - 14, maxY: size.height, floorY: 0, cursor: cursor, now: elapsed, pets: landPetList)
        updateCouple(dt)
        updateSweet(dt)
        updateLove(dt)
        updateFamily(dt)
        updateWonders(dt)
        keepOff(dt)
        for a in actors { a.outFor += dt }
        for a in actors where !loveMoves(a) && !inCouple(a) && !animalBusy(a) && !(a.pet.info.id == "inky" && a.place == .water && controlsInky) { update(a, dt, land) }
        updateAnimalPlay(dt)
        updateUfo(dt)
        updateSeason(dt)
        updateLife(dt, land)
        updateBits(dt)
        render(e: e, slosh: slosh, dt: dt)
    }

    private func update(_ a: OceanActor, _ dt: Double, _ land: World) {
        a.t += dt
        a.react -= dt
        switch a.place {
        case .land: if let k = a.task { stepTask(a, k, dt) } else { updateLand(a, dt, land) }
        case .water: a.pet.clipTime += dt; updateWater(a, dt)
        case .jumpIn, .hopOut: a.pet.clipTime += dt; updateJump(a)
        case .leap: updateLeap(a)
        case .ufo: a.pet.clipTime += dt; a.frameOverride = nil       // moved by updateUfo
        }
    }

    // MARK: on the land

    private func updateLand(_ a: OceanActor, _ dt: Double, _ land: World) {
        if let v = a.visit { stepVisit(a, v, dt); return }
        if maybeVisit(a, dt) { return }
        if let d = a.pet as? DogPet {
            // The dogs know where the pointer is above the ground they stand on, and how far back they are.
            var w = land; w.cursor.y -= ground(a.lane)
            d.lane = a.lane
            d.update(dt, w)
            a.lane = clamp(d.lane, 0, OceanActor.maxLane)
            if let l = d.laneWish { a.laneTarget = l; a.lane += clamp(l - a.lane, -70 * CGFloat(dt), 70 * CGFloat(dt)) }
        } else { a.pet.update(dt, land) }
        // She laughs when she talks.
        if a.pet.info.id == "arpita" && a.pet.speech != nil && [.idle, .sitting].contains(a.pet.activityNow) { a.pet.play("laugh") }
        if a.pet.info.id == "manny" && a.pet.speech != nil && [.idle, .sitting].contains(a.pet.activityNow) { a.pet.play("love") }
        let now = a.pet.activityNow
        if now == .walking && a.lastActivity != .walking && !a.headingIn { a.laneTarget = CGFloat(rnd(0, Double(OceanActor.maxLane))) }
        if now == .chasing, let prey = a.pet.chaseTarget, let p = actors.first(where: { $0.pet === prey }) { a.laneTarget = p.lane }
        a.lastActivity = now
        let moving = [.walking, .chasing, .fleeing, .coming].contains(now)
        if moving || a.headingIn {
            let d = a.laneTarget - a.lane, v = CGFloat(dt) * (a.headingIn ? 60 : now == .walking ? 16 : 60)
            a.lane += clamp(d, -v, v)
        }
        guard a.habitat != .land else { return }
        a.untilSwim -= dt
        if a.untilSwim <= 0 && !a.headingIn && flood == 0 && now != .sleeping && now != .fleeing { a.headingIn = true; a.laneTarget = 0 }
        if a.headingIn && a.lane < 1 {
            a.headingIn = false
            a.from = CGPoint(x: a.pet.x, y: landBase + a.lane + a.bodyHeight / 2 - waterline)
            a.to = CGPoint(x: clamp(a.pet.x + (a.pet.facingRight ? 46 : -46), 50, size.width - 50), y: a.floatDepth(a.swimClip(under: false)))
            a.pet.facingRight = a.to.x >= a.from.x
            a.place = .jumpIn; a.t = 0; a.depth = a.from.y
            a.pet.sprites = a.dry
        }
    }

    /// Screen height of the front of the beach. The land is further away than the water, so it rises
    /// more slowly as we sink, and the water comes up in front of it.
    var landBase: CGFloat { surfaceY + waterTop + 16 + landRise }
    private var landRise: CGFloat { flood * flood * (3 - 2 * flood) * size.height * 0.12 }

    // MARK: in the water

    func canLeap(_ a: OceanActor) -> Bool { (a.pet.info.id == "bubbles" || a.pet.info.id == "clover") && a.place == .water }

    func pickTarget(_ a: OceanActor) {
        a.floating = false
        a.timer = rnd(5, 11)
        let w = Double(max(size.width, 400))
        a.tx = CGFloat(clamp(Double(a.pet.x) + rnd(-420, 420), 70, w - 70))
        if abs(a.tx - a.pet.x) < 90 { a.tx = clamp(a.pet.x + (a.pet.x < size.width / 2 ? 200 : -200), 70, CGFloat(w) - 70) }
        if underwater && a.habitat != .paddler { a.ty = -CGFloat(rnd(150, max(160, Double(seaDepth - Scenery.seabed - 40)))) }
    }

    private func updateWater(_ a: OceanActor, _ dt: Double) {
        let p = a.pet
        let below = underwater && a.habitat != .paddler
        if let g = a.guide { if below, flood >= 1 { stepGuide(a, g, dt); return }; wonders.pond.release(g) }
        if let c = a.club { if underwater { stepClub(a, c, dt); return }; a.club = nil }
        if !underwater { a.wantsClub = false } else if a.wantsClub && goClub(a) { return }
        let under = a.depth < -a.bodyHeight * 0.7
        let clip = a.swimClip(under: under || below)
        p.play(clip)
        // Pebble's slide starts by tipping over; while swimming, keep to the frames where he's flat.
        if p.info.id == "pebble" && clip == "belly_slide" { let c = a.dry.get(clip); a.frameOverride = 1 + Int(p.clipTime / c.seconds) % max(1, c.frames.count - 1) } else { a.frameOverride = nil }

        let surface = a.floatDepth(clip)
        if !below { a.ty = surface }
        a.untilHome -= dt
        a.waterSeconds += dt
        a.timer -= dt
        let dx = a.tx - p.x, dy = a.ty - a.depth
        var speed = max(p.info.walk * 1.5, 40) * (p.info.id == "pebble" ? 2.2 : p.info.id == "sprout" ? 1.5 : 1) * (below ? 1.35 : 1)
        // Catch up with the view while it's sinking or rising.
        let hurry = (!below && dy > 40) || (below && a.depth > -110)
        if hurry { speed = below ? 170 : 460 }
        let dist = max(1, hypot(dx, dy)), want = a.floating && !hurry ? 0 : min(speed, dist * 1.4)
        let k = min(1, CGFloat(dt) * 3)
        a.vx += (dx / dist * want - a.vx) * k
        a.vy += (dy / dist * want - a.vy) * k
        p.x = clamp(p.x + a.vx * CGFloat(dt), 40, size.width - 40)
        a.depth += a.vy * CGFloat(dt)
        if !below && a.depth > surface - 6 { a.depth += (surface - a.depth) * min(1, CGFloat(dt) * 6); a.vy *= 0.8 }
        if abs(a.vx) > 5 { p.facingRight = a.vx > 0 }
        let maxPitch: CGFloat = p.info.id == "clover" ? 0.2 : 0.6
        let wantPitch = under || below ? clamp(atan2(a.vy, max(24, abs(a.vx))), -maxPitch, maxPitch) : 0
        a.pitch += (wantPitch - a.pitch) * min(1, CGFloat(dt) * 4)
        if under && chance(dt * 0.9) { puff(a, 1) }

        if a.timer <= 0 || (dist < 14 && !a.floating) {
            if below && chance(0.4) && goClub(a) { return }
            if a.floating || below { pickTarget(a) }
            else if flood == 0 && a.habitat != .swimmer && a.untilHome <= 0 && a.waterSeconds > 14 { startHopOut(a) }
            else if flood == 0 && canLeap(a) && chance(0.45) { startLeap(a) }
            else { a.floating = true; a.timer = rnd(2, 6) }
        }
    }

    private func updateJump(_ a: OceanActor) {
        let inward = a.place == .jumpIn, k = CGFloat(min(1, a.t / 0.65)), p = a.pet
        p.play(humans.contains(p.info.id) ? "swim" : p.info.id == "pebble" && inward ? "belly_slide" : p.info.id == "sprout" ? "hop" : p.info.id == "quacky" ? "fly" : "idle")
        a.frameOverride = p.info.id == "pebble" && inward ? 0 : nil
        p.x = a.from.x + (a.to.x - a.from.x) * k
        a.depth = a.from.y + (a.to.y - a.from.y) * k + 4 * k * (1 - k) * 44
        a.pitch = (p.info.id == "pudding" && inward) ? -0.5 * k : 0
        guard k >= 1 else { return }
        a.frameOverride = nil
        if inward {
            splash(p.x, 9)
            a.place = .water; a.waterSeconds = 0; a.untilHome = rnd(16, 34); a.vx = 0; a.vy = -40
            pickTarget(a)
        } else {
            a.place = .land; a.lane = 4; a.laneTarget = 4; a.pitch = 0
            a.untilSwim = humans.contains(p.info.id) ? rnd(90, 200) : rnd(22, 60)      // she'd rather be with the animals
            p.sprites = Art.get(p.info.id)
            p.restOnLand()
        }
    }

    private func startHopOut(_ a: OceanActor) {
        splash(a.pet.x, 5)
        a.from = CGPoint(x: a.pet.x, y: a.depth)
        a.to = CGPoint(x: clamp(a.pet.x + (a.pet.facingRight ? 40 : -40), 50, size.width - 50), y: landBase + 4 + a.body("idle").height * a.pet.scale / 2 - waterline)
        a.place = .hopOut; a.t = 0
    }

    func startLeap(_ a: OceanActor, alongside: Bool = false) {
        a.place = .leap; a.t = 0; a.pitch = 0
        a.from = CGPoint(x: a.pet.x, y: a.depth)
        let dir: CGFloat = a.pet.x < 220 ? 1 : a.pet.x > size.width - 220 ? -1 : a.pet.facingRight ? 1 : -1
        a.pet.facingRight = dir > 0
        a.to = CGPoint(x: a.pet.x + dir * 150, y: a.depth)
        a.pet.play("leap")
        splash(a.pet.x, 8)
        // Manny and Arpa like to jump together.
        if !alongside { for b in actors where b !== a && canLeap(b) && abs(b.pet.x - a.pet.x) < 340 { b.pet.facingRight = a.pet.facingRight; startLeap(b, alongside: true) } }
    }

    private func updateLeap(_ a: OceanActor) {
        let k = CGFloat(min(1, a.t / 1.0)), n = a.dry.get("leap").frames.count
        a.frameOverride = min(n - 1, Int(k * CGFloat(n)))
        a.pet.x = clamp(a.from.x + (a.to.x - a.from.x) * k, 40, size.width - 40)
        a.depth = a.from.y + 4 * k * (1 - k) * 118
        guard k >= 1 else { return }
        a.frameOverride = nil
        splash(a.pet.x, 10)
        a.place = .water; a.vx = (a.pet.facingRight ? 1 : -1) * 50; a.vy = -30
        a.floating = false; a.timer = rnd(3, 7); a.tx = clamp(a.pet.x + a.vx * 4, 70, size.width - 70)
    }

    // MARK: bubbles and splashes (positions relative to the surface)

    private func addBit(_ img: CGImage, x: CGFloat, y: CGFloat, vx: CGFloat, vy: CGFloat, life: Double, drop: Bool) {
        guard bits.count < 90 else { return }
        let l = picture(img)
        l.position = CGPoint(x: x, y: y)
        bubbleLayer.addSublayer(l)
        bits.append(Bit(layer: l, x: x, y: y, vx: vx, vy: vy, age: 0, life: life, drop: drop))
    }
    private func addBubble(x: CGFloat, y: CGFloat, fast: Bool = false) {
        addBit(bubbleImages.randomElement()!, x: x, y: y, vx: 0, vy: CGFloat(rnd(34, 62)) * (fast ? 4 : 1), life: 16, drop: false)
    }
    func puff(_ a: OceanActor, _ n: Int) {
        for _ in 0..<n { addBubble(x: a.pet.x + (a.pet.facingRight ? 1 : -1) * a.body(a.pet.clip).width * a.pet.scale * 0.4 + CGFloat(rnd(-6, 6)), y: min(-6, a.depth + CGFloat(rnd(0, 12)))) }
    }
    func splash(_ x: CGFloat, _ n: Int) {
        for _ in 0..<n { addBit(dropImage, x: x + CGFloat(rnd(-16, 16)), y: 2, vx: CGFloat(rnd(-70, 70)), vy: CGFloat(rnd(90, 190)), life: 1.2, drop: true) }
    }
    private func updateBits(_ dt: Double) {
        if flood > 0.9 && chance(dt * 2.2) { addBubble(x: CGFloat(rnd(20, Double(size.width - 20))), y: -seaDepth + 40) }
        for i in bits.indices {
            bits[i].age += dt
            if bits[i].drop { bits[i].vy -= 420 * CGFloat(dt) }
            bits[i].x += (bits[i].vx + (bits[i].drop ? 0 : CGFloat(sin(bits[i].age * 3 + Double(i))) * 9)) * CGFloat(dt)
            bits[i].y += bits[i].vy * CGFloat(dt)
        }
        bits.removeAll { b in
            let gone = b.age > b.life || (b.drop ? b.y < -2 && b.age > 0.1 : b.y > -4)
            if gone { b.layer.removeFromSuperlayer() }
            return gone
        }
    }

    // MARK: drawing

    /// The middle of an animal's body on screen.
    func center(_ a: OceanActor) -> CGPoint { let c = whereIs(a); return CGPoint(x: c.x + a.slip.x, y: c.y + a.slip.y) }
    /// When something puts somebody somewhere else at once they glide there, so nobody ever jumps on screen.
    func settle(_ dt: Double) {
        for a in actors {
            let c = whereIs(a), hid = family.hides(a) || (a.visit?.inside == true && a.visit?.there == true), dx = c.x - (a.seen?.x ?? c.x), dy = c.y - (a.seen?.y ?? c.y), far = hypot(dx, dy), k = CGFloat(exp(-dt * 11))
            if hid || a.place != .land || far > 700 { a.slip = .zero } else if far > max(20, 1300 * CGFloat(dt)) { a.slip.x -= dx; a.slip.y -= dy } else { a.slip.x = abs(a.slip.x) < 0.5 ? 0 : a.slip.x * k; a.slip.y = abs(a.slip.y) < 0.5 ? 0 : a.slip.y * k }
            a.seen = hid || a.place != .land ? nil : c
        }
    }
    private func whereIs(_ a: OceanActor) -> CGPoint {
        a.place == .land ? CGPoint(x: a.pet.x, y: landBase + a.lane + a.pet.y + a.bodyHeight / 2) : CGPoint(x: a.pet.x, y: waterline + a.depth)
    }

    private func render(e: CGFloat, slosh: CGFloat, dt: Double) {
        settle(dt)
        CATransaction.begin(); CATransaction.setDisableActions(true); defer { CATransaction.commit() }
        // On the way to another world the scenery slides past, and everyone stays with us.
        landGroup.position = CGPoint(x: shift.rounded(), y: (surfaceY + waterTop + landRise).rounded())
        landPets.position = CGPoint(x: -shift.rounded(), y: 0); swimLayer.position = CGPoint(x: -shift.rounded(), y: 0)
        for h in homes { h.layer.position.x = (h.x + shift).rounded() }
        landGroup.isHidden = flood > 0.97
        bed.isHidden = flood == 0
        waterGroup.position = CGPoint(x: shift.rounded(), y: waterline.rounded())
        tint.opacity = Float(0.46 * (1 - e) + 0.07 * e)

        // Waves slide in whole scenery pixels, so they stay crisp. They swell while the water is moving.
        func slide(_ speed: Double) -> CGFloat {
            let x = CGFloat((elapsed * speed).truncatingRemainder(dividingBy: Double(Scenery.waveLoop)))
            return (x / scenePx).rounded(.down) * scenePx
        }
        backCrest.position = CGPoint(x: -slide(13), y: waterTop - 10 + (CGFloat(sin(elapsed * 1.3)) * 1.5).rounded())
        topFace.position = CGPoint(x: -slide(8), y: -4)
        frontCrest.position = CGPoint(x: slide(19) - Scenery.waveLoop, y: -14)
        for l in [backCrest, frontCrest] { l.transform = CATransform3DMakeScale(1, 1 + 0.7 * slosh, 1) }

        for d in distant where flood > 0 || !d.whale {
            let k = Double(d.i), right = d.i % 2 == 0, wide: CGFloat = d.whale ? 460 : 60, span = size.width + 2 * wide + (d.whale ? 260 : 0)
            let at = (CGFloat(hash(d.i, d.whale ? 197 : 198)) * size.width + CGFloat(elapsed * (d.whale ? 13 + k * 5 : 16 + k * 6))).truncatingRemainder(dividingBy: span) - wide / 2
            if d.whale { d.layer.contents = d.frames[Int(elapsed * 3 + k * 2.5) % d.frames.count] }
            let y = d.whale ? -size.height * (0.25 + 0.36 * CGFloat(d.i)) + CGFloat(sin(elapsed * 0.5 + k * 2)) * 9 : -24 - 7 * CGFloat(d.i) + CGFloat(sin(elapsed * 1.2 + k * 2)) * 2
            d.layer.position = CGPoint(x: (right ? at : size.width - at).rounded(), y: y.rounded()); d.layer.transform = CATransform3DMakeScale(right ? 1 : -1, 1, 1)
        }
        if flood > 0 {
            for w in weeds + decorWeeds { w.layer.contents = w.frames[(Int(elapsed * 2.2) + w.offset) % w.frames.count] }
            for i in fish.indices {
                let f = fish[i]
                var x = f.x + f.speed * CGFloat(dt)
                if x > size.width + 40 { x = -40 } else if x < -40 { x = size.width + 40 }
                fish[i].x = x
                f.layer.position = CGPoint(x: x.rounded(), y: (f.y + CGFloat(sin(elapsed * 1.4 + Double(i))) * 5).rounded())
                f.layer.transform = CATransform3DMakeScale(f.speed < 0 ? -1 : 1, 1, 1)
            }
        }
        for a in actors { draw(a) }
        renderLife()
        renderWonders()
        renderSeason()
        renderUfo()
        for b in bits { b.layer.position = CGPoint(x: b.x.rounded(), y: b.y.rounded()) }
    }

    private func draw(_ a: OceanActor) {
        let p = a.pet, s = p.sprites, scale = p.scale
        let parent = a.place == .land ? landPets : swimLayer
        if a.layer.superlayer !== parent { a.layer.removeFromSuperlayer(); parent.addSublayer(a.layer) }
        let clip = s.get(p.clip)
        let img = clip.frames[min(clip.frames.count - 1, a.frameOverride ?? clip.at(p.clipTime))]
        a.layer.contents = img
        hat(a, img)
        a.layer.isHidden = (p as? DogPet)?.hidden == true || family.hides(a) || a.visit?.inside == true && a.visit?.there == true
        a.shadow.isHidden = a.layer.isHidden || (a.visit?.lift ?? 0) > 6 || (p as? DogPet)?.inBed == true || (p as? DogPet)?.mode == .nap
        a.layer.bounds = CGRect(x: 0, y: 0, width: CGFloat(s.cellW) * scale, height: CGFloat(s.cellH) * scale)
        let flip = CATransform3DMakeScale(p.facingRight ? 1 : -1, 1, 1)
        if a.place == .land {
            // Standing: pinned by its feet.
            a.layer.anchorPoint = CGPoint(x: s.anchorX / CGFloat(s.cellW), y: 1 - CGFloat(s.groundRow + 1) / CGFloat(s.cellH))
            a.layer.position = CGPoint(x: p.x.rounded(), y: (16 + a.lane + p.y).rounded())
            a.layer.zPosition = 100 - a.lane
            a.layer.transform = flip
            if a.shadow.superlayer !== landPets { landPets.addSublayer(a.shadow) }
            let b = a.body("idle")
            a.shadow.bounds = CGRect(x: 0, y: 0, width: max(30, b.width * scale * 0.95), height: 12)
            a.shadow.position = CGPoint(x: (p.x + (b.midX - s.anchorX) * scale * (p.facingRight ? 1 : -1)).rounded(), y: (16 + a.lane + 2).rounded())
            a.shadow.opacity = Float(clamp(1 - p.y / 120, 0.25, 1))
        } else {
            // Swimming: pinned by the middle of its body, so it can tilt up and down.
            a.shadow.removeFromSuperlayer()
            let b = a.dry.body(p.clip)
            a.layer.anchorPoint = CGPoint(x: s.anchorX / CGFloat(s.cellW), y: 1 - b.midY / CGFloat(s.cellH))
            let bob = a.place == .water && a.club?.inside != true ? CGFloat(sin(elapsed * 2.1 + Double(p.info.id.count))) * 2 : 0
            a.layer.position = CGPoint(x: p.x.rounded(), y: (a.depth + bob).rounded())
            a.layer.zPosition = a.club?.inside == true ? 5 : 20      // the club's arch is at 10
            let tilt: CGFloat = humans.contains(p.info.id) && p.clip == "swim" ? -0.85 : 0
            a.layer.transform = CATransform3DConcat(CATransform3DMakeRotation(a.pitch + tilt, 0, 0, 1), flip)
        }
    }

    // MARK: checking (used by --worldtest)

    /// Anything an animal is doing that it shouldn't be, in words.
    func problems() -> [String] {
        actors.compactMap { a in
            let id = a.pet.info.id
            if a.habitat == .land && a.place != .land { return "\(id) is in the water" }
            if a.habitat == .swimmer && (a.place == .land || a.place == .hopOut) { return "\(id) is on land" }
            if a.place == .land && (a.lane < 0 || a.lane > OceanActor.maxLane + 0.5 || a.pet.y < 0) { return "\(id) is off the land (lane \(a.lane), y \(a.pet.y))" }
            if a.place == .land && ["swim", "float", "surface", "splash", "climb"].contains(a.pet.clip) { return "\(id) plays \(a.pet.clip) on land" }
            if a.place == .water && ["walk", "run", "waddle", "scoot", "scurry", "slither"].contains(a.pet.clip) { return "\(id) plays \(a.pet.clip) in the water" }
            if a.place == .water && a.depth > a.bodyHeight { return "\(id) hovers over the water (\(a.depth))" }
            if a.place == .water && a.depth < -seaDepth + 40 { return "\(id) is under the seabed (\(a.depth))" }
            if let c = a.club, c.inside, !ClubRoom.open(135 + Double(a.pet.x - ClubRoom.x(size.width)) / 2, Double(ClubRoom.h) - Double(a.depth + seaDepth - ClubRoom.up) / 2) { return "\(id) is in the club's wall" }
            if a.pet.x < 0 || a.pet.x > size.width, a.guide?.held != true, !(family.gathering?.what.move == "sled" && family.has(a)) { return "\(id) is off screen (\(a.pet.x))" }
            return nil
        }
    }
}

// MARK: - Windows

/// The whole-screen, see-through window the world is drawn in. Normally it sits on the desktop, behind
/// the apps, and only the animals take clicks. While flooded it comes to the front of the apps.
final class OceanWorldPanel: NSPanel {
    init(screen: NSScreen, world: OceanWorldModel, app: AppModel) {
        super.init(contentRect: screen.frame, styleMask: [.borderless, .nonactivatingPanel], backing: .buffered, defer: false)
        isOpaque = false
        backgroundColor = .clear
        hasShadow = false
        hidesOnDeactivate = false
        becomesKeyOnlyIfNeeded = true
        collectionBehavior = [.canJoinAllSpaces, .stationary, .ignoresCycle]
        ignoresMouseEvents = true
        contentView = OceanWorldNSView(world: world, app: app)
        setFrame(screen.frame, display: true)
        place(front: false)
    }

    private var front: Bool?
    func place(front f: Bool) {
        guard f != front else { return }
        front = f
        level = f ? .floating : NSWindow.Level(rawValue: Int(CGWindowLevelForKey(.desktopIconWindow)) + 1)
        if isVisible { orderFrontRegardless() }
    }

    override var canBecomeKey: Bool { false }
    override var canBecomeMain: Bool { false }
}

final class OceanWorldNSView: NSView {
    private let world: OceanWorldModel
    private weak var app: AppModel?

    init(world: OceanWorldModel, app: AppModel) {
        self.world = world
        self.app = app
        super.init(frame: .zero)
        layer = world.root
        wantsLayer = true
    }
    required init?(coder: NSCoder) { fatalError() }

    override func acceptsFirstMouse(for event: NSEvent?) -> Bool { true }

    override func mouseDown(with event: NSEvent) {
        let p = convert(event.locationInWindow, from: nil)
        if world.decorationTool != nil { world.placeDecoration(at: p); return }
        if let id = world.press(p, clicks: event.clickCount) { app?.showPicker(select: id) }
    }
    override func mouseDragged(with event: NSEvent) { world.drag(convert(event.locationInWindow, from: nil)) }
    override func mouseUp(with event: NSEvent) { world.release(convert(event.locationInWindow, from: nil)) }

    override func rightMouseDown(with event: NSEvent) {
        guard let app = app, let a = world.actor(at: convert(event.locationInWindow, from: nil)) else { return }
        NSMenu.popUpContextMenu(app.petMenu(a.pet), with: event, for: self)
    }
}

final class OceanControlPanel: NSPanel {
    init(screen: NSScreen, world: OceanWorldModel, stop: @escaping () -> Void) {
        super.init(contentRect: OceanControlPanel.frame(on: screen), styleMask: [.borderless, .nonactivatingPanel], backing: .buffered, defer: false)
        isOpaque = false
        backgroundColor = .clear
        hasShadow = true
        hidesOnDeactivate = false
        becomesKeyOnlyIfNeeded = true
        collectionBehavior = [.canJoinAllSpaces, .stationary, .ignoresCycle]
        level = NSWindow.Level(rawValue: NSWindow.Level.floating.rawValue + 1)   // stays reachable while flooded
        contentView = NSHostingView(rootView: OceanControlBar(world: world, stop: stop))
    }

    static func frame(on screen: NSScreen) -> NSRect { NSRect(x: screen.visibleFrame.maxX - 316, y: screen.visibleFrame.minY + 18, width: 300, height: 44) }

    override var canBecomeKey: Bool { false }
    override var canBecomeMain: Bool { false }
}

private struct OceanControlBar: View {
    @ObservedObject var world: OceanWorldModel
    let stop: () -> Void
    @State private var showTreats = false

    var body: some View {
        HStack(spacing: 8) {
            Button { world.onChat?() } label: { Image(systemName: "bubble.left.fill").font(.system(size: 13, weight: .heavy)).frame(width: 16, height: 22) }
                .tint(.purple).help("Chat with your animals")
            Button { showTreats.toggle() } label: { Image(systemName: "carrot.fill").font(.system(size: 13, weight: .heavy)).frame(width: 16, height: 22) }
                .tint(.orange).help("Drop a treat").disabled(world.underwater)
                .popover(isPresented: $showTreats, arrowEdge: .top) {
                    HStack(spacing: 6) {
                        ForEach(TreatBook.foods, id: \.self) { f in
                            Button { world.dropTreat(f) } label: {
                                if let i = Art.png("art/things/\(f).png") { Image(decorative: i, scale: 1).interpolation(.none).resizable().frame(width: CGFloat(i.width) * 2.4, height: CGFloat(i.height) * 2.4).frame(width: 38, height: 34) }
                            }.buttonStyle(.plain).help(f.capitalized)
                        }
                    }.padding(10)
                }
            Button { world.startParty() } label: { Image(systemName: "party.popper.fill").font(.system(size: 13, weight: .heavy)).frame(width: 16, height: 22) }
                .tint(.pink).help(world.underwater ? "Everyone to the club!" : "Party!")
            // To the worlds on either side (Places.swift).
            ForEach([-1, 1], id: \.self) { dir in
                Button { world.go(dir) } label: { Image(systemName: dir < 0 ? "arrow.left" : "arrow.right").font(.system(size: 14, weight: .heavy)).frame(width: 16, height: 22) }
                    .tint(.green).disabled(world.underwater || world.travelling || world.place.next(dir) == nil)
                    .help(world.place.next(dir).map { "To " + $0.title } ?? "")
            }
            Button { world.toggleDive() } label: {
                Image(systemName: world.underwater ? "arrow.up" : "arrow.down").font(.system(size: 14, weight: .heavy)).frame(width: 16, height: 22)
            }
            .tint(.blue).help(world.underwater ? "Back up to the land" : "Go underwater")
            Button(action: stop) { Image(systemName: "stop.fill").font(.system(size: 12, weight: .heavy)).frame(width: 16, height: 22) }
                .tint(.red).help("Stop Arpita’s Animals")
        }
        .buttonStyle(.borderedProminent)
        .padding(6)
        .background(.regularMaterial, in: RoundedRectangle(cornerRadius: 11))
    }
}
