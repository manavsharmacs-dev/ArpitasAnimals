import AppKit

/// `--worldtest [folder]`: see main.swift.
enum WorldTest {
    static func run(folder: String?) -> Int32 {
        let screen = CGSize(width: 1470, height: 956)
        var problems: [String: Int] = [:]
        func play(_ w: OceanWorldModel, _ seconds: Double) {
            for _ in 0..<Int(seconds * 30) { w.tick(dt: 1.0 / 30, cursor: .zero); for p in w.problems() { problems[p.replacingOccurrences(of: #"\(.*\)"#, with: "", options: .regularExpression), default: 0] += 1 } }
        }
        OceanWorldModel.testing = true
        Season.pretendSnow = false
        let visits = OceanWorldModel.ufoMode; defer { OceanWorldModel.ufoMode = visits }       // her switch stays as she left it
        // Every animal, in groups like the app allows, through day on land, flood, underwater and back.
        let ids = Roster.all.map(\.id)
        var swam: Set<String> = [], returned: Set<String> = []
        for dock in [CGFloat(0), 78] {
            for start in stride(from: 0, to: ids.count, by: 4) {
                let w = OceanWorldModel()
                w.layout(size: screen, dock: dock)
                w.sync(ids: Array(ids[start..<min(ids.count, start + 4)]), size: { _ in 1 })
                for _ in 0..<150 {
                    play(w, 1)
                    for a in w.actors where a.habitat != .swimmer { if a.place == .water { swam.insert(a.pet.info.id) } else if a.place == .land && swam.contains(a.pet.info.id) { returned.insert(a.pet.info.id) } }
                }
                // Every button for every animal, one after another and then all at once.
                for a in w.actors { for x in OceanWorldModel.actions(a.pet.info.id) { w.act(a.pet.info.id, x.key); play(w, 2.5) } }
                for _ in 0..<4 { for a in w.actors { if let x = OceanWorldModel.actions(a.pet.info.id).randomElement() { w.act(a.pet.info.id, x.key) } }; play(w, 4) }
                for d in w.pack.dogs where d.leashed { d.toggleLeash() }
                for d in w.pack.dogs where d.inBed { d.letOut() }
                w.voice.startTalk(w.actors.map(\.pet)); play(w, 12)
                if w.underwater { w.toggleDive(); play(w, 50) }      // the club button went down there
                w.toggleDive(); play(w, 25)
                for a in w.actors where (a.habitat == .diver || a.habitat == .swimmer) && a.place != .water { problems["\(a.pet.info.id) didn't come underwater (\(a.place))", default: 0] += 1 }
                w.toggleDive(); play(w, 70)
                // Changing your mind halfway, over and over.
                for _ in 0..<30 { w.toggleDive(); play(w, Double.random(in: 0.2...3)) }
                if w.underwater { w.toggleDive() }
                play(w, 10)
            }
        }
        print("went swimming: \(swam.sorted()), came back out: \(returned.sorted())")
        for (p, n) in problems.sorted(by: { $0.key < $1.key }) { print("PROBLEM \(p) ×\(n)") }

        if let folder = folder {
            try? FileManager.default.createDirectory(atPath: folder, withIntermediateDirectories: true)
            for (name, cast) in [("a", ["zorro", "bubbles", "clover", "pebble", "tater"]), ("b", ["bruno", "mochi", "quacky", "gilly", "sprout"]), ("c", ["olly", "atlas", "bandit", "pudding", "sheldon"]), ("d", ["arpita", "zorro", "bruno", "bubbles", "quacky"])] {
                let w = OceanWorldModel()
                w.layout(size: screen, dock: 0)
                w.sync(ids: cast, size: { _ in 1 })
                w.tick(dt: 1.0 / 30, cursor: .zero)
                play(w, 4); save(w, "\(folder)/\(name)1-land.png")
                play(w, 34); save(w, "\(folder)/\(name)2-later.png")
                if name == "d" {
                    // Arpita and the dogs: petting, leash, toys, a play fight and a nap in their bed.
                    w.cursorNow = CGPoint(x: 900, y: 260)
                    for k in [Love.Kind.squish, .carry, .dance, .race] {
                        for _ in 0..<60 where w.love == nil || w.love!.kind != k { w.startLove(k); play(w, 1) }
                        if k == .squish { play(w, 0.8); save(w, "\(folder)/love-eyes.png") }
                        for _ in 0..<200 where w.love != nil && w.love!.stage < 2 { play(w, 0.1) }
                        play(w, 1.6); save(w, "\(folder)/love-\(k.rawValue).png"); play(w, 9)
                    }
                     w.act("zorro", "ball"); w.act("zorro", "toy")
                    play(w, 6); w.act("bruno", "potty"); w.voice.tellFound(w.actors.first { $0.pet.info.id == "quacky" }!.pet); play(w, 2.4); save(w, "\(folder)/d7-dogs.png")
                    w.act("zorro", "fight"); play(w, 5); save(w, "\(folder)/d8-fight.png")
                    play(w, 6); w.act("bruno", "bed"); w.act("zorro", "leash"); play(w, 3); save(w, "\(folder)/d9-bed-leash.png")
                }
                w.toggleDive()
                play(w, 0.6); save(w, "\(folder)/\(name)3-flooding.png")
                play(w, 0.5); save(w, "\(folder)/\(name)4-flooding.png")
                play(w, 6); save(w, "\(folder)/\(name)5-underwater.png")
                w.toggleDive(); play(w, 5); save(w, "\(folder)/\(name)6-back.png")
            }
        }
        // The seasons: treats, the party, a snow shower and the sky, for every group.
        func at(_ clock: Double) -> Date { Date(timeIntervalSinceNow: clock - Season.clock) }
        func note(_ p: String) { problems[p, default: 0] += 1 }
        Season.pretendSnow = false; Season.pretendNow = nil; Season.pretendSky = "fast"
        for (n, cast) in [["arpita", "zorro", "bruno", "pebble", "clover"], ["bubbles", "mochi", "quacky", "gilly", "sprout"], ["olly", "atlas", "bandit", "pudding", "tater"], ["noodle", "sheldon", "zorro", "bubbles", "arpita"]].enumerated() {
            Season.pretendNow = nil; Season.pretendNow = at(600)
            let w = OceanWorldModel()
            w.layout(size: screen, dock: 0); w.sync(ids: cast, size: { _ in 1 }); play(w, 8)
            for f in TreatBook.foods { if !w.dropTreat(f) { note("couldn't drop a treat") } }
            play(w, 2.6); if let folder = folder { save(w, "\(folder)/s\(n)-treats.png") }
            play(w, 45); if !w.treats.isEmpty { note("treats left uneaten after 45 s: \(w.treats.map(\.food))") }
            play(w, 10)
            if !w.startParty() { note("the party didn't start") }
            play(w, 14); if let folder = folder { save(w, "\(folder)/s\(n)-party.png") }
            play(w, 48); if w.party != nil || w.actors.contains(where: { $0.task != nil }) { note("the party didn't end") }
            Season.pretendSnow = true
            play(w, 45)
            // Out for two looks in a row (someone may just have come out of the sea).
            func out() -> Set<String> { Set(w.actors.filter { $0.place == .land && $0.visit?.shelter != true && $0.task == nil && !($0.pet is DogPet) && !$0.pet.info.isPerson }.map(\.pet.info.id)) }
            let early = out(); play(w, 12); let late = out()
            for id in early.intersection(late) { note("\(id) is out in the snow") }
            for d in w.pack.dogs where ![.goNap, .nap, .bed].contains(d.mode) { note("\(d.info.id) is out in the snow (\(d.mode))") }
            play(w, 110); Season.pretendNow = nil; Season.pretendNow = at(1800); play(w, 0.5); if let folder = folder { save(w, "\(folder)/s\(n)-snow-night.png") }
            // Flooding in the middle of it all, and back.
            w.toggleDive(); play(w, 8); w.toggleDive(); play(w, 30)
            Season.pretendSnow = false; play(w, 40)
            if w.actors.contains(where: { $0.visit?.shelter == true }) { note("still sheltering after the snow") }
            w.dropTreat("bone"); w.startParty(); play(w, 3); w.toggleDive(); play(w, 8)
            if w.party != nil || w.actors.contains(where: { $0.task != nil }) { note("the party went on underwater") }
            w.toggleDive(); play(w, 20)
        }
        // Arpita rides Teddy, and hops off again; Boop gets her trim; Inky visits his cave.
        do {
            Season.pretendSnow = false; Season.pretendNow = nil; Season.pretendNow = at(600)
            let cutBefore = UserDefaults.standard.double(forKey: "boopCutAt"); defer { UserDefaults.standard.set(cutBefore, forKey: "boopCutAt") }
            let w = OceanWorldModel(); w.layout(size: screen, dock: 0); w.sync(ids: ["arpita", "teddy", "boop", "inky", "bubbles"], size: { _ in 1 }); play(w, 6)
            func a(_ id: String) -> OceanActor { w.actors.first { $0.pet.info.id == id }! }
            if !a("arpita").pet.sprites.has("saddle") { note("no picture of her riding") }
            func away() -> Double { Double(abs(a("arpita").pet.x - a("teddy").pet.x)) }
            for _ in 0..<60 where w.love?.kind != .deer { w.startLove(.deer); play(w, 1) }
            if w.love?.kind != .deer { note("she never got on the deer") }
            var high: CGFloat = 0, lo = CGFloat.infinity, hi: CGFloat = 0, shots = 0
            for _ in 0..<1200 where w.love?.kind == .deer {
                play(w, 1.0 / 30)
                guard let l = w.love, l.kind == .deer, l.stage == 2, l.part == 2 else { continue }
                high = max(high, l.them.pet.y); lo = min(lo, l.them.pet.x); hi = max(hi, l.them.pet.x); shots += 1
                if away() > 4 || l.me.lane >= l.them.lane { note("she slid off the deer") }
                if let folder = folder, [30, 45, 52, 59].contains(shots) { save(w, "\(folder)/deer-\(shots).png") }
            }
            if high < 40 || hi - lo < 250 { note("the deer ride was dull (\(high) up, \(hi - lo) along)") }
            if a("arpita").pet.y != 0 || a("teddy").pet.y != 0 { note("left in the air after the ride") }
            play(w, 2); w.act("boop", "trim"); play(w, 4); if let folder = folder { save(w, "\(folder)/deer-trim.png") }
            play(w, 22); if w.animalPlay.wool != "wool_1" { note("Boop didn't get her trim (\(w.animalPlay.wool))") }
            if let folder = folder { save(w, "\(folder)/deer-shorn.png") }
            if !w.underwater { w.toggleDive() }; play(w, 6); w.act("inky", "cave"); play(w, 8)
            if abs(a("inky").pet.x - ClubRoom.caveX(screen.width)) > 8 { note("Inky didn't get to his cave") }
            if let folder = folder { save(w, "\(folder)/deer-cave.png") }
            play(w, 8); w.act("inky", "latch"); play(w, 5); if let folder = folder { save(w, "\(folder)/deer-latch.png") }
        }
        // Club Arpita: everyone who can goes in and dances, in their own spot, and comes out again.
        Season.pretendSnow = false; Season.pretendNow = nil
        for (n, cast) in [["arpita", "bubbles", "clover", "pebble", "gilly"], ["sprout", "pudding", "arpita", "clover", "quacky"]].enumerated() {
            Outside.shared.pretend = Weather(kind: n == 0 ? "rain" : "cloud", degrees: n == 0 ? 54 : 31, town: "DeKalb")
            let w = OceanWorldModel()
            w.layout(size: screen, dock: 0); w.sync(ids: cast, size: { _ in 1 }); play(w, 8)
            if let folder = folder { save(w, "\(folder)/t\(n)-weather.png") }
            w.act(cast[0], "club"); play(w, 14)
            if w.actors[0].club == nil { note("\(cast[0]) didn't go to the club") }
            w.startParty(); var most = 0
            for _ in 0..<15 { play(w, 1); most = max(most, w.actors.filter { $0.club?.inside == true }.count) }
            if most < (n == 0 ? 4 : 3) { note("only \(most) got into the club") }
            if let folder = folder { save(w, "\(folder)/t\(n)-club.png") }
            let spots = w.actors.compactMap { $0.club?.spot }; if Set(spots).count != spots.count { note("two on one spot at the club") }
            play(w, 70); w.toggleDive(); play(w, 40)
            if w.actors.contains(where: { $0.club != nil }) { note("left behind in the club") }
        }
        Outside.shared.pretend = nil
        // The worlds beside the beach: there and back, on the land and under the water, with everyone coming along.
        do {
            let was = UserDefaults.standard.string(forKey: "worldPlace")
            let w = OceanWorldModel(); w.layout(size: screen, dock: 0); w.teleport(.beach)
            let cast = ["arpita", "manny", "mama", "zorro", "bruno", "quacky", "clover", "bubbles", "gilly", "olly"]
            w.sync(ids: cast, size: { _ in 1 }); play(w, 8)
            for (dir, to) in [(-1, WorldPlace.arctic), (1, .beach), (1, .garden)] {
                guard w.go(dir) else { note("can't go \(dir) from \(w.place)"); continue }
                play(w, 1.1); if let folder = folder, to != .beach { save(w, "\(folder)/w-\(to.rawValue)-trip.png") }
                play(w, 2); if w.place != to || w.travelling { note("didn't get to \(to.rawValue)") }
                if Set(w.actors.map(\.pet.info.id)) != Set(cast) { note("somebody got left behind on the way to \(to.rawValue)") }
                play(w, 10); if let folder = folder { save(w, "\(folder)/w-\(to.rawValue).png") }
                if to != .beach && w.homes.contains(where: { $0.kind.kind != "sign" }) { note("a home came along to \(to.rawValue)") }
                w.toggleDive(); play(w, 8); if let folder = folder { save(w, "\(folder)/w-\(to.rawValue)-under.png") }
                if w.go(-dir) { note("travelled while under water") }
                w.toggleDive(); play(w, 8)
            }
            if w.go(1) { note("there's a world right of the garden") }
            if was != nil { UserDefaults.standard.set(was, forKey: "worldPlace") } else { UserDefaults.standard.removeObject(forKey: "worldPlace") }
        }
        // The family: everything they do together, with a dive halfway through some of it; and the bus.
        do {
            let all = ["arpita", "manny", "arpit", "antra", "mama", "papa", "diya", "tierra"], extra = ["zorro", "bruno", "quacky"]
            for id in Family.ids { for look in Art.skins(id) { let s = Family.art(id, look); for c in ["idle", "walk", "run", "pet", "hug", "laugh", "smile", "swim"] + (id == "arpit" ? ["hang"] : id == "mama" ? ["mad", "swing"] : []) where !s.has(c) { note("\(id) (\(look)) has no \(c)") } } }
            func fresh(_ ids: [String]) -> OceanWorldModel { let w = OceanWorldModel(); w.layout(size: screen, dock: 0); w.sync(ids: ids, size: { _ in 1 }); w.family.rest = 1e9; w.teleport(.beach); play(w, 6); return w }
            for d in Family.together where d.at == nil { for dive in [false, true] {
                let w = fresh(all + extra), who = d.lead ?? d.buttons.first ?? "papa"
                for _ in 0..<90 where w.family.gathering == nil { w.act(who, d.key); play(w, 0.5) }
                guard let g = w.family.gathering, g.what.key == d.key else { note("\(d.key) never starts"); continue }
                for _ in 0..<300 where w.family.gathering === g && g.t < 0 { play(w, 0.1) }
                if g.t < 0 { note("\(d.key): they never get there") }
                if dive { play(w, 1.5); w.toggleDive(); play(w, 4); if w.family.active { note("\(d.key) goes on under water") }; continue }
                let moments: [String: Double] = ["photo": 4.2, "tussle": 6.5, "coin": 4.2, "group_hug": 4], moment = moments[d.key] ?? 3.2
                play(w, moment); if let folder = folder { save(w, "\(folder)/f-\(d.key).png") }
                play(w, 40); if w.family.gathering === g { note("\(d.key) never ends") }
                if w.actors.contains(where: { w.family.hides($0) }) { note("somebody is still hidden after \(d.key)") }
            } }
            // The little wonders, for just the two of them; then with Papa.
            let place0 = UserDefaults.standard.string(forKey: "worldPlace"), real0 = Season.pretendNow
            func sky(_ night: Bool) { Season.pretendNow = nil; Season.pretendNow = at(night ? 1500 : 300) }; let sky0 = Season.pretendSky; Season.pretendSky = "fast"
            for d in Family.together where d.at != nil { for dive in [false, true] {
                sky(d.night)
                let w = fresh(["arpita", "manny", "zorro", "bruno"]); w.teleport(Wonders.place(d.place)); play(w, 1); if d.when == "puddles" { w.wonders.now("rainbow") }
                for i in 0..<120 where w.family.gathering == nil { if d.when == "music" { if i % 40 == 0 { w.wonder("record") } } else { w.wonder(d.key) }; play(w, 0.5) }
                guard let g = w.family.gathering, g.what.key == d.key else { note("\(d.key) never starts"); continue }
                for _ in 0..<400 where w.family.gathering === g && g.t < 0 { play(w, 0.1) }
                if g.t < 0 { note("\(d.key): they never get there"); continue }
                if dive { play(w, 3); w.toggleDive(); play(w, 5); if w.family.active || w.wonders.plan != nil { note("\(d.key) goes on under water") }; continue }
                play(w, d.special == "castle" ? 11 : d.key == "snowman" ? 12.2 : d.move == "sled" ? 5 : d.when != nil ? 4 : 8.4)
                if w.wonders.sprites.filter({ $0.id.hasPrefix("set_") }).count != d.set.count { note("\(d.key) is missing its things") }
                if d.dogs && !w.actors.contains(where: { w.family.hides($0) }) { note("nobody pulls the sled") }
                if d.move == "balloon" && g.row[0].pet.y < 150 { note("the balloon never goes up") }
                if d.move != "sled", g.row.contains(where: { $0.pet.x < 0 || $0.pet.x > screen.width }) { note("\(d.key): somebody left the screen") }
                if d.move == "bridge", let a = g.row.first, abs(a.lane + a.pet.y - 106) > 8 { note("not on the deck: \(a.lane + a.pet.y)") }
                if let folder = folder { save(w, "\(folder)/o-\(d.key).png") }
                play(w, d.seconds); if w.family.gathering === g { note("\(d.key) never ends") }
                if d.special == "castle" && !g.wrecked { note("nothing got the sandcastle") }
                if w.wonders.remains.isEmpty != !d.set.contains(where: { $0.left != nil }) { note("\(d.key) leaves the wrong things") }
                play(w, 3); if w.actors.contains(where: { w.family.hides($0) }) || g.row.contains(where: { $0.pet.y > 60 && !w.family.has($0) }) { note("somebody is stuck after \(d.key)") }
            } }
            do {
                sky(false)
                let w = fresh(["arpita", "manny", "zorro", "sheldon", "clover"]); w.teleport(.arctic); play(w, 1); let g = Wonders.thing("igloo")!; var over = 0, near = 0
                for i in 0..<900 {
                    if i % 90 == 0 { for a in w.actors { a.laneTarget = OceanActor.maxLane } }
                    play(w, 0.1); for a in w.actors where a.place == .land && abs(a.pet.x - CGFloat(g.at) * screen.width) < g.wide { near += 1; if a.lane >= g.lane { over += 1 } }
                }
                w.teleport(.garden); play(w, 2); let b = Wonders.thing("bridge")!; var through = 0, by = 0
                for i in 0..<900 {
                    if i % 90 == 0 { for a in w.actors { a.laneTarget = OceanActor.maxLane } }
                    play(w, 0.1); for a in w.actors where a.place == .land && !w.family.has(a) && abs(a.pet.x - CGFloat(b.at) * screen.width) < 104 { by += 1; if a.lane > 28 { through += 1 } }
                }
                if through > 0 || by == 0 { note("through the bridge \(through) of \(by)") }
                w.teleport(.arctic); play(w, 1)
                if over > 0 || near == 0 { note("on the igloo \(over) of \(near)") }
                if !Wonders.toDo().contains(where: { $0.key == "skating" }) { note("no button for skating") }
                w.act("manny", "cocoa"); play(w, 1); w.act("manny", "skating"); if w.family.gathering?.what.key != "skating" { note("Manny can't go skating") }
            }
            do {
                sky(true)
                var w = fresh(["arpita", "papa", "zorro", "bruno"]), saves = 0, day = Date(); w.wonders.changed = { saves += 1 }; w.wonders.clock = { day }
                w.wonder("garden"); w.wonder("garden"); if w.wonders.garden != 1 || saves != 1 { note("the garden isn't once a day") }
                day.addTimeInterval(9 * 86400); play(w, 0.5); if w.wonders.garden != 1 { note("the garden didn't wait") }
                for _ in 0..<9 { day.addTimeInterval(86400); w.wonder("garden") }; if w.wonders.garden != Wonders.bloom { note("the garden never blooms") }
                if w.wonders.bottleOut { note("an empty bottle") }; w.wonders.notes = { ["a test note"] }; w.wonders.bottleIn = 0; play(w, 0.5); w.wonder("bottle"); if w.wonders.bottleOut || w.actors.first(where: { $0.pet.info.id == "arpita" })?.pet.speech == nil { note("the bottle has no note") }
                w.wonders.now("star"); w.wonders.fireworks(6); play(w, 2.2); if w.wonders.star < 0 || !w.wonders.sprites.contains(where: { $0.art.hasPrefix("firework") }) { note("nothing in the sky") }
                if let folder = folder { save(w, "\(folder)/o-sky.png") }; w.wonder("star"); if w.wonders.star >= 0 { note("she can't wish on the star") }
                if let s = w.wonders.sprites.first(where: { $0.id == "record" }), w.wonderAt(CGPoint(x: s.x, y: w.ground(s.y) + 30)) != "record" { note("the record player can't be clicked") }
                w = fresh(["arpita", "papa"]); for _ in 0..<120 where w.family.gathering == nil { w.wonder("sandcastle"); play(w, 0.5) }
                if let g = w.family.gathering { for _ in 0..<600 where g.t < 13.4 && w.family.gathering === g { play(w, 0.1) }; play(w, 0.5); if !g.wrecked || abs(g.one("papa")!.pet.x - g.center) > 4 { note("Papa left the sandcastle alone") }; if let folder = folder { save(w, "\(folder)/o-papa.png") } } else { note("Papa won't build") }
                w = fresh(["arpita"]); w.teleport(.garden); play(w, 1); if w.wonders.sprites.filter({ $0.art == "lantern" }).count != 7 { note("no lanterns") }; if let folder = folder { save(w, "\(folder)/o-lanterns.png") }
                w = fresh(["arpita", "bubbles"]); w.teleport(.arctic); w.toggleDive(); play(w, 8); w.wonder("chest"); play(w, 0.4); if w.wonders.chest <= 0 || w.wonders.sprites.filter({ $0.art.hasPrefix("jelly") }).count != 6 { note("no treasure") }; if let folder = folder { save(w, "\(folder)/o-under.png") }
                // The bottom of the koi pond.
                for who in [["arpita"], ["arpita", "manny", "diya", "tierra", "mama", "pebble"]] {
                    for what in Pond.toDo.map(\.key) where !["pond_pearl", "pond_lamp"].contains(what) {
                        w = fresh(who); w.teleport(.garden); w.toggleDive(); play(w, 12); let o = w.wonders.pond, at = "\(what) with \(who.count)"
                        w.wonder(what); if o.now != what { note("\(at) doesn't start"); continue }
                        for _ in 0..<200 where o.t < 0 { play(w, 0.1) }
                        if o.t < 0 || !o.cast.allSatisfy({ $0.there }) { note("\(at): they never get there") }
                        play(w, what == "pond_race" ? 9 : what == "pond_turtle" ? 22 : 6); if let folder = folder, who.count > 1 { save(w, "\(folder)/\(what).png") }
                        for _ in 0..<700 where o.now == what { play(w, 0.1); if o.cast.contains(where: { $0.who.pet.x.isNaN || $0.who.depth > -30 }) { note("\(at): somebody is out of the water"); break } }
                        if o.now == what { note("\(at) never ends") }
                        play(w, 3); if w.actors.contains(where: { $0.guide != nil }) && o.now == nil && o.diver == nil { note("\(at): somebody is held on to") }
                        if w.actors.contains(where: { humans.contains($0.pet.info.id) && ($0.pet.x < 20 || $0.pet.x > w.size.width - 20) }) { note("\(at): off the screen") }
                        w.wonder(what); play(w, 9); w.toggleDive(); play(w, 0.3); if o.now != nil || w.actors.contains(where: { $0.guide != nil }) { note("\(at) goes on after coming up") }
                        play(w, 14); if w.wonders.sprites.contains(where: { $0.id.hasPrefix("p_") }) { note("the pond is on the land") }
                    }
                }
                w = fresh(["arpita"]); w.teleport(.garden); w.toggleDive(); play(w, 12); let o = w.wonders.pond
                if Wonders.toDo().count != 8 || Wonders.hereName != "In the pond" || !Wonders.toDo().allSatisfy({ Wonders.has($0.key) }) { note("the pond has no buttons") }
                w.wonder("pond_pearl1"); for _ in 0..<160 where o.pearls == 0 { play(w, 0.1) }; if o.pearls != 1 { note("no pearl") }
                for i in 0..<7 { w.wonder("pond_lamp\(i)") }; play(w, 1); if o.lamps != Pond.allLamps { note("the lanterns don't light") }; if let folder = folder { save(w, "\(folder)/pond_lamps.png") }
                if let s = w.wonders.sprites.first(where: { $0.id == "p_table" }), w.wonderAt(CGPoint(x: s.x, y: w.waterline + s.y + 30)) == nil { note("the tea table can't be clicked") }
                let kept = Pond(); kept.saved = o.saved; if kept.pearls != 1 || kept.lamps != Pond.allLamps { note("her pearls aren't kept") }; kept.saved = "junk"
            }
            Season.pretendNow = real0; Season.pretendSky = sky0; if let p = place0 { UserDefaults.standard.set(p, forKey: "worldPlace") }
            var w = fresh(all + extra); w.act("mama", "rage"); play(w, 5); if let folder = folder { save(w, "\(folder)/f-rage.png") }
            if w.family.velna == nil || w.family.dodging.isEmpty { note("nobody runs from Mama") }; if w.family.dodging.contains(where: { $0.who.pet is DogPet }) { note("a dog runs from Mama") }
            play(w, 14); if w.family.velna != nil || !w.family.dodging.isEmpty { note("Mama never calms down") }
            w = fresh(["papa", "arpit", "manny"]); w.act("papa", "prank"); if w.family.boo == nil { note("Papa doesn't prank") }
            for _ in 0..<300 where (w.family.boo?.part ?? 2) < 2 { play(w, 0.1) }; play(w, 0.8); if let folder = folder { save(w, "\(folder)/f-prank.png") }; play(w, 12); if w.family.boo != nil { note("the prank never ends") }
            w = fresh(all + ["zorro"]); w.act("mama", "doggies"); if w.family.doting.isEmpty { note("Mama can't pet the dogs") }; play(w, 25); if !w.family.doting.isEmpty { note("Mama never lets go of the dog") }
            w.act("papa", "outfit")
            // Left alone, things happen by themselves, but not all the time.
            w = fresh(all + ["zorro"]); w.family.rest = 10; var began = 0, was = false; for _ in 0..<1800 { play(w, 0.5); let now = w.family.active; if now && !was { began += 1 }; was = now }
            print("in 15 minutes the family did \(began) things"); if began < 6 || began > 40 { note("the family did \(began) things in 15 minutes") }
            for wet in [false, true] {
                w = fresh(all + extra); if wet { w.toggleDive(); play(w, 12) }
                guard let a = w.actors.first(where: { $0.pet.info.id == "arpit" }) else { continue }
                let y = a.place == .land ? w.ground(a.lane) : w.center(a).y - 54, bus = BusScene(size: screen, feet: CGPoint(x: a.pet.x, y: y), scale: 1, line: "Coming!")
                if !bus.ready { note("the bus has no pictures") }
                w.goodbye(x: a.pet.x); w.sync(ids: (all + extra).filter { $0 != "arpit" }, size: { _ in 1 }); w.root.addSublayer(bus.root)
                var t = 0.0, n = 0; while bus.pose(t) && t < 20 { play(w, 0.1); t += 0.1; n += 1; if let folder = folder, [25, 41, 55].contains(n) { save(w, "\(folder)/f-bus\(wet ? "-wet" : "")\(n).png") } }
                if t < 4 || t > 9 { note("the bus took \(Int(t)) s") }; play(w, 5); if w.family.active { note("they never stop waving") }
            }
            for wet in [false, true] {
                w = fresh(all + extra); if wet { w.toggleDive(); play(w, 12) }
                guard let a = w.actors.first(where: { $0.pet.info.id == "tierra" }) else { note("no Tierra"); continue }
                let y = a.place == .land ? w.ground(a.lane) : w.center(a).y - 54, rocket = RocketScene(size: screen, feet: CGPoint(x: a.pet.x, y: y), scale: 1, line: "My ride!")
                if !rocket.ready { note("the rocket has no pictures") }
                w.goodbye(x: a.pet.x, leaving: "tierra"); w.sync(ids: (all + extra).filter { $0 != "tierra" }, size: { _ in 1 }); w.root.addSublayer(rocket.root)
                var t = 0.0, n = 0; while rocket.pose(t) && t < 20 { play(w, 0.1); t += 0.1; n += 1; if !wet, let folder = folder, [11, 30, 48].contains(n) { save(w, "\(folder)/f-rocket\(n).png") } }
                if t < 5 || t > 9 { note("the rocket took \(Int(t)) s") }
            }
        }
        // Arpa's UFO: called from the land and from underwater, left alone, or with a dive in the middle of it.
        for (n, below) in [(0, false), (1, true)] { for dive in [false, true] {
            let w = OceanWorldModel(), at = "UFO (\(below ? "from underwater" : "from the land")\(dive ? ", diving halfway" : ""))"
            w.layout(size: screen, dock: 0); w.sync(ids: ["clover", "arpita", "manny", "bubbles", "zorro"], size: { _ in 1 }); play(w, 6)
            if below { w.toggleDive(); play(w, 8) }
            w.act("clover", "ufo"); var t = 0.0, high: CGFloat = 0, beam = false
            while w.ufo == nil && t < 40 { play(w, 0.2); t += 0.2 }
            if w.ufo == nil { note("\(at) never came") }
            if dive { play(w, 5); w.toggleDive() }
            t = 0; while w.ufo != nil && t < 30 { play(w, 0.1); t += 0.1; high = max(high, w.ufo?.lift ?? 0); beam = beam || w.ufo?.beam == true
                if let folder = folder, !dive, abs(t - 5.5) < 0.05 { save(w, "\(folder)/u\(n)-ufo.png") } }
            if w.ufo != nil { note("\(at) never left") }
            if !dive && !beam || high < 100 { note("\(at) didn't beam her up (\(Int(high)))") }
            let cow = w.actors.first(where: { $0.pet.info.id == "clover" })?.place; if cow != .water && cow != .leap { note("\(at) didn't put her back") }      // she may be jumping for joy
            play(w, 3)
        } }
        if Weather.parse(Data("{\"current\":{\"temperature_2m\":30.5,\"weather_code\":73},\"daily\":{\"sunrise\":[\"2026-12-15T07:15\"],\"sunset\":[\"2026-12-15T16:24\"]}}".utf8), town: "x")?.sunrise != 7.25 { note("can't read the weather") }
        // Every season and holiday has its pictures, and the year follows the calendar.
        Season.pretendSnow = false; Season.pretendNow = nil
        for (id, name) in Seasons.names {
            let l = Seasons.at(id, Date()), n = l.id
            if Art.png("art/homes/cottage_\(n).png") == nil || Art.png("art/homes/out_\(n).png") == nil || l.grass?.count != 4 || l.string.isEmpty { note("\(name) has something missing") }
            guard ["diwali", "holi", "halloween", "july4", "spring"].contains(n) else { continue }
            Season.pretendLook = id; Season.pretendNow = Calendar.current.date(bySettingHour: n == "diwali" || n == "july4" ? 21 : 13, minute: 1, second: 0, of: Date()); Season.pretendSky = "real"
            let w = OceanWorldModel()
            w.layout(size: screen, dock: 0); w.sync(ids: ["arpita", "manny", "zorro"], size: { _ in 1 }); play(w, 8)
            if w.driftfall.kind.isEmpty != l.fall.isEmpty { note("nothing is falling for \(name)") }
            if let folder = folder { save(w, "\(folder)/season-\(n).png") }
        }
        Season.pretendLook = nil
        for (d, id) in [("2026-12-25", "christmas"), ("2027-01-01", "newyear"), ("2027-02-10", "valentine"), ("2027-03-22", "holi"), ("2027-10-29", "diwali"), ("2027-10-31", "halloween"), ("2027-11-25", "thanksgiving"), ("2027-05-01", "spring")] {
            if Seasons.at("auto", Calendar.current.date(from: CottagePack.day(d)!)!).id != id { note("\(d) isn't \(id)") }
        }
        Season.pretendSnow = nil; Season.pretendNow = nil; Season.pretendSky = nil
        for (p, n) in problems.sorted(by: { $0.key < $1.key }) { print("PROBLEM \(p) ×\(n)") }
        print(problems.isEmpty ? "WORLDTEST PASSED" : "WORLDTEST FAILED")
        return problems.isEmpty ? 0 : 1
    }

    private static func save(_ w: OceanWorldModel, _ path: String) {
        let s = w.size
        guard let c = CGContext(data: nil, width: Int(s.width), height: Int(s.height), bitsPerComponent: 8, bytesPerRow: 0, space: CGColorSpace(name: CGColorSpace.sRGB)!, bitmapInfo: CGImageAlphaInfo.premultipliedLast.rawValue) else { return }
        // A stand-in wallpaper and app window, to show what stays visible.
        c.setFillColor(CGColor(srgbRed: 0.55, green: 0.5, blue: 0.68, alpha: 1)); c.fill(CGRect(origin: .zero, size: s))
        c.setFillColor(CGColor(srgbRed: 0.95, green: 0.95, blue: 0.96, alpha: 1)); c.fill(CGRect(x: 380, y: 330, width: 700, height: 500))
        c.interpolationQuality = .none
        // The screen goes by zPosition; a picture goes by the order things were added.
        for l in [w.landPets, w.swimLayer] { l.sublayers = l.sublayers?.enumerated().sorted { ($0.element.zPosition, $0.offset) < ($1.element.zPosition, $1.offset) }.map(\.element) }
        w.root.render(in: c)
        if let img = c.makeImage(), let d = NSBitmapImageRep(cgImage: img).representation(using: .png, properties: [:]) { try? d.write(to: URL(fileURLWithPath: path)) }
    }
}
