import Foundation

// What the animals say, to her and to each other, and the things they look up online.
// The words are in src/App/Art/personality.json and the services in src/App/Art/feeds.json; the Windows app
// reads the same two files (src/Core/Personality.cs). Nothing here needs changing to add a line or a service.

struct Persona { let friend: String, chatty: Double, lines: [String: [String]] }

final class Personality {
    static let options = ["Quiet", "Sometimes", "Chatty"]
    static let all: [String: Persona] = {
        guard let root = Res.json("art/personality.json") as? [String: Any], let a = root["animals"] as? [String: [String: Any]] else { return [:] }
        return a.mapValues { d in Persona(friend: d["friend"] as? String ?? "", chatty: num(d["chatty"]) ?? 0.5, lines: d.compactMapValues { $0 as? [String] }) }
    }()
    static let talks: [[(String, String)]] = {
        guard let root = Res.json("art/personality.json") as? [String: Any], let t = root["talks"] as? [[String]] else { return [] }
        return t.map { $0.compactMap { l in l.range(of: ": ").map { (String(l[..<$0.lowerBound]), String(l[$0.upperBound...])) } } }
    }()
    /// The extra buttons (see 'tricks' in personality.json).
    struct Trick { let key: String, title: String, lines: [String], steps: [(String, Double)], minutes: Double, again: Bool, start: String, end: String, stop: String, hearts: Bool, hush: Bool }
    static let tricks: [String: [Trick]] = {
        guard let root = Res.json("art/personality.json") as? [String: Any], let t = root["tricks"] as? [String: [[String: Any]]] else { return [:] }
        return t.mapValues { $0.map { d in
            func s(_ k: String) -> String { d[k] as? String ?? "" }
            return Trick(key: s("key"), title: s("title"), lines: d["lines"] as? [String] ?? [], steps: (d["steps"] as? [[Any]] ?? []).compactMap { $0.count == 2 ? ($0[0] as? String ?? "", num($0[1]) ?? 3) : nil },
                         minutes: num(d["minutes"]) ?? 0, again: d["repeat"] as? Bool ?? false, start: s("start"), end: s("end"), stop: s("stop"), hearts: d["hearts"] as? Bool ?? false, hush: d["hush"] as? Bool ?? false)
        } }
    }()
    private var steps: (id: String, rest: [(String, Double)], t: Double)?
    private var timers: [String: (trick: Trick, left: Double)] = [:]
    /// True if it has a trick by that name. `hearts`: the caller should add some.
    func runTrick(_ p: Pet, _ key: String) -> Trick? {
        let id = p.info.id
        guard let t = Personality.tricks[id]?.first(where: { $0.key == key }) else { return nil }
        if t.minutes > 0 {
            let line = timers[id] == nil ? t.start : t.stop
            if timers[id] == nil { timers[id] = (t, t.minutes * 60) } else { timers[id] = nil }
            p.say(line, Personality.seconds(line))
        } else if !t.steps.isEmpty { steps = (id, t.steps, 0) }
        else if var l = t.lines.filter({ t.lines.count == 1 || $0 != last[id + key] }).randomElement() {
            last[id + key] = l
            let cal = Calendar.current, now = cal.startOfDay(for: Date()), y = cal.component(.year, from: now)
            var x = cal.date(from: DateComponents(year: y, month: 12, day: 25))!
            if x < now { x = cal.date(from: DateComponents(year: y + 1, month: 12, day: 25))! }
            let days = cal.dateComponents([.day], from: now, to: x).day ?? 0
            l = l.replacingOccurrences(of: "{christmas}", with: days == 0 ? "It's CHRISTMAS TODAY" : days == 1 ? "ONE more sleep" : "\(days) more sleeps")
            p.say(l, Personality.seconds(l) + 1)
        }
        hush = max(hush, 8)
        return t
    }
    private func updateTricks(_ dt: Double, _ pets: [Pet]) {
        if var s = steps {
            s.t -= dt
            if s.t <= 0 { if let n = s.rest.first, let p = pets.first(where: { $0.info.id == s.id }) { p.say(n.0, n.1); s.rest.removeFirst(); s.t = n.1 + 0.15; steps = s } else { steps = nil } } else { steps = s }
            hush = max(hush, 3)
        }
        for (id, t) in timers {
            let left = t.left - dt
            if left > 0 { timers[id]!.left = left; continue }
            guard let p = pets.first(where: { $0.info.id == id }) else { timers[id]!.left = 1; continue }
            p.say(t.trick.end, 14); hush = max(hush, 15)
            timers[id] = t.trick.again ? (t.trick, t.trick.minutes * 60) : nil
        }
    }
    /// Someone's keeping quiet so she can study.
    private var quiet: Bool { timers.values.contains { $0.trick.hush } }

    static func setting(_ id: String) -> String { UserDefaults.standard.string(forKey: "chatty.\(id)") ?? "Sometimes" }
    static func set(_ id: String, _ v: String) { UserDefaults.standard.set(v, forKey: "chatty.\(id)") }
    private static func level(_ id: String) -> Double { let s = setting(id); return s == "Quiet" ? 0 : s == "Chatty" ? 2 : 1 }

    let feeds = Feeds()
    var remarkEvery = 80.0, talkEvery = 240.0
    private var hush = 5.0, greeted: Set<String> = [], last: [String: String] = [:]
    private var wasNight = Personality.isNight, wasSnowing = Season.snowing
    private var talk: [(String, String)]?, at = 0, talkT = 0.0
    static var isNight: Bool { Season.isNight }

    static func seconds(_ line: String) -> Double { clamp(1.2 + Double(line.count) * 0.055, 2.2, 11) }
    /// Lines that aren't in the app's files: they come out of the cottage when it's unlocked.
    static var own: [String: [String]] = [:], bags: [String: [String]] = [:]
    /// The next of them, in a shuffled order that goes through every one before it starts again.
    static func nextOwn(_ id: String) -> String? {
        guard let lines = own[id], !lines.isEmpty else { return nil }
        var bag = bags[id] ?? []
        if bag.isEmpty { bag = lines.shuffled(); if lines.count > 1, bag[0] == lastOwn[id] { bag.append(bag.removeFirst()) } }
        let l = bag.removeFirst(); bags[id] = bag; lastOwn[id] = l
        return l
    }
    private static var lastOwn: [String: String] = [:]
    private func pick(_ id: String, _ kind: String) -> String? {
        if kind == "idle", chance(0.75), let mine = Personality.nextOwn(id) { return mine }
        guard let lines = Personality.all[id]?.lines[kind], !lines.isEmpty else { return nil }
        let l = lines.filter { lines.count == 1 || $0 != last[id + kind] }.randomElement()!
        last[id + kind] = l
        return l
    }
    @discardableResult func speak(_ p: Pet, _ kind: String) -> Bool {
        guard Personality.level(p.info.id) > 0, let l = pick(p.info.id, kind) else { return false }
        let s = Personality.seconds(l); p.say(l, s); hush = max(hush, s + 3); return true
    }
    /// What they dance to (the club's beat).
    /// The record player changes it.
    var bpm = 108.0
    func beat(_ now: Double) -> Double { now * bpm / 60 }
    /// She clicked it (the dogs have their own answers).
    func clicked(_ p: Pet) { if !(p is DogPet) && p.speech == nil && chance(0.6) { speak(p, "click") } }
    /// Something it found online, or a remark of its own if there's nothing yet.
    func tellFound(_ p: Pet) {
        if let mine = Personality.nextOwn(p.info.id) { let s = Personality.seconds(mine); p.say(mine, s); hush = max(hush, s + 3); return }
        let f = p.info.id == "sprout" ? Outside.shared.now?.say().map { (text: $0, head: Optional("Frog forecast:")) } : feeds.take(p.info.id), text = f?.text ?? pick(p.info.id, "idle") ?? "…", s = Personality.seconds(text) + 2
        p.say(text, s, head: f?.head); hush = max(hush, s + 4)
    }

    private func awake(_ p: Pet) -> Bool { !p.done && p.speech == nil && ![.sleeping, .leaving, .arriving, .fleeing].contains(p.activityNow) }

    /// `pets`: everyone who can be seen right now.
    func update(_ dt: Double, _ pets: [Pet]) {
        hush -= dt
        updateTricks(dt, pets)
        if quiet && talk == nil { return }
        greeted.formIntersection(pets.map(\.info.id))
        if var t = talk.map({ _ in talkT }) {
            t -= dt; talkT = t
            if t > 0 { return }
            guard let lines = talk, at < lines.count, let p = pets.first(where: { $0.info.id == lines[at].0 }), p.activityNow != .sleeping else { talk = nil; hush = 8; return }
            if p.activityNow == .idle, let o = pets.first(where: { q in q !== p && lines.contains { $0.0 == q.info.id } }) { p.facingRight = o.x > p.x }
            let s = Personality.seconds(lines[at].1)
            p.say(lines[at].1, s); talkT = s + 0.35; at += 1
            return
        }
        guard hush <= 0 else { return }
        for p in pets where !greeted.contains(p.info.id) && awake(p) { greeted.insert(p.info.id); if chance(0.75) && speak(p, "hello") { return } }
        if Personality.isNight != wasNight { wasNight.toggle(); if let p = someone(pets) { speak(p, wasNight ? "night" : "morning"); return } }
        if Season.snowing != wasSnowing { wasSnowing.toggle(); if wasSnowing, let p = someone(pets) { speak(p, "snow"); return } }
        if chance(dt / talkEvery) { startTalk(pets); return }
        let n = Double(pets.filter { Personality.level($0.info.id) > 0 }.count)
        guard n > 0, chance(dt / remarkEvery * min(1.6, 0.6 + n * 0.2)), let p = someone(pets) else { return }
        if feeds.has(p.info.id) && chance(0.3) { tellFound(p); return }
        if p is DogPet { return }          // they bark when they feel like it (their own sliders)
        speak(p, Season.snowing && chance(0.4) ? "snow" : Personality.isNight && chance(0.3) ? "night" : "idle")
    }
    @discardableResult func startTalk(_ pets: [Pet]) -> Bool {
        let can = Personality.talks.filter { t in t.allSatisfy { l in pets.contains { $0.info.id == l.0 && awake($0) && !(($0 as? DogPet)?.busy ?? false) } && Personality.level(l.0) > 0 } }
        guard let t = can.randomElement() else { return false }
        talk = t; at = 0; talkT = 0.5
        return true
    }
    private func someone(_ pets: [Pet]) -> Pet? {
        let can = pets.filter(awake).map { ($0, (Personality.all[$0.info.id]?.chatty ?? 0) * Personality.level($0.info.id)) }.filter { $0.1 > 0 }
        var r = rnd(0, can.reduce(0) { $0 + $1.1 })
        for (p, w) in can { r -= w; if r <= 0 { return p } }
        return can.last?.0
    }
}

/// The online services in feeds.json. Replies are kept for later and for offline, filtered, and asked for rarely.
final class Feeds {
    struct Feed { let id: String, pet: String, url: String, say: String, head: String?, hours: Double, count: Int, keep: Bool }
    static let all: [Feed] = {
        guard let root = Res.json("art/feeds.json") as? [String: Any], let f = root["feeds"] as? [[String: Any]] else { return [] }
        return f.compactMap { d in
            guard d["on"] as? Bool ?? true, let id = d["id"] as? String, let pet = d["pet"] as? String, let url = d["url"] as? String, url.hasPrefix("https://"), let say = d["say"] as? String else { return nil }
            return Feed(id: id, pet: pet, url: url, say: say, head: d["lead"] as? String, hours: num(d["hours"]) ?? 24, count: Int(num(d["count"]) ?? 1), keep: d["keep"] as? Bool ?? true)
        }
    }()
    /// Atlas's own facts (from src/Core/FactLibrary.cs), so he always has one offline.
    private static let library = Res.json("art/facts.json") as? [String] ?? []
    static func works(for pet: String) -> Bool { pet == "atlas" || pet == "sprout" || all.contains { $0.pet == pet } }

    private let d = UserDefaults.standard
    private var asking = false, nextAsk = 8.0, clock = 0.0
    private func kept(_ id: String) -> [String] { d.stringArray(forKey: "feed." + id) ?? [] }

    func has(_ pet: String) -> Bool { pet == "atlas" && !Feeds.library.isEmpty || Feeds.all.contains { $0.pet == pet && !kept($0.id).isEmpty } }
    func take(_ pet: String) -> (text: String, head: String?)? {
        if pet == "atlas", !Feeds.library.isEmpty, chance(0.7) || !Feeds.all.contains(where: { $0.pet == pet && !kept($0.id).isEmpty }) {
            return (Feeds.library.randomElement()!, ["Did you know?", "Fun fact!", "I read that..."].randomElement()!)
        }
        guard let f = Feeds.all.filter({ $0.pet == pet && !kept($0.id).isEmpty }).randomElement() else { return nil }
        var k = kept(f.id); let t = k.removeFirst()
        if f.keep { k.append(t) }          // to the back, so there's always something offline
        d.set(k, forKey: "feed." + f.id)
        return (t, f.head)
    }

    /// Call every tick: asks one service when it's due for an animal that's out.
    func update(_ dt: Double, out: [String]) {
        clock += dt
        guard clock >= nextAsk, !asking else { return }
        nextAsk = clock + 60
        let now = Date().timeIntervalSince1970
        guard let f = Feeds.all.first(where: { out.contains($0.pet) && now - d.double(forKey: "feedAt." + $0.id) > $0.hours * 3600 }), let url = URL(string: f.url) else { return }
        asking = true
        var req = URLRequest(url: url, cachePolicy: .reloadIgnoringLocalCacheData, timeoutInterval: 15)
        req.setValue("ArpitasAnimals/1.0 (https://github.com/manavsharmacs-dev/ArpitasAnimals)", forHTTPHeaderField: "User-Agent")
        req.setValue("application/json", forHTTPHeaderField: "Accept")
        var got: [String] = []
        func ask(_ left: Int) {
            URLSession.shared.dataTask(with: req) { data, _, _ in
                DispatchQueue.main.async {
                    if let data = data, let l = Feeds.fill(f.say, data), !got.contains(l) { got.append(l) }
                    if left > 1 { ask(left - 1); return }
                    self.asking = false; self.nextAsk = self.clock + 5
                    // Nothing (offline): try again in half an hour.
                    self.d.set(got.isEmpty ? now - f.hours * 3600 + 1800 : now, forKey: "feedAt." + f.id)
                    if !got.isEmpty { self.d.set(Array((got + (f.keep ? self.kept(f.id).filter { !got.contains($0) } : [])).prefix(12)), forKey: "feed." + f.id) }
                }
            }.resume()
        }
        ask(clamp(f.count, 1, 5))
    }

    /// Puts the reply's fields into the line: "{results.0.title}". Nil if one is missing or it isn't cheerful.
    static func fill(_ say: String, _ data: Data) -> String? {
        guard let root = try? JSONSerialization.jsonObject(with: data) else { return nil }
        var out = say
        while let a = out.range(of: "{"), let b = out.range(of: "}", range: a.upperBound..<out.endIndex) {
            var o: Any? = root
            for part in out[a.upperBound..<b.lowerBound].split(separator: ".") {
                if let l = o as? [Any] { o = Int(part).flatMap { $0 < l.count ? l[$0] : nil } } else { o = (o as? [String: Any])?[String(part)] }
            }
            let text: String
            if let s = o as? String { text = s.replacingOccurrences(of: "{", with: "(").replacingOccurrences(of: "}", with: ")") }
            else if let n = num(o) { text = String(Int(n.rounded())) } else { return nil }
            out.replaceSubrange(a.lowerBound..<b.upperBound, with: text)
        }
        out = out.split(whereSeparator: \.isWhitespace).joined(separator: " ")
        return out.count > 2 && out.count <= 190 && gentle(out) ? out : nil
    }
    /// Skips anything sad, political or crude (a short version of the Windows list; over-cautious on purpose).
    static func gentle(_ s: String) -> Bool {
        let bad = "kill|dead|death|die|dying|murder|shoot|shot|gun|war|bomb|attack|terror|crash|disaster|earthquake|explo|invad|invasion|battle|army|military|abuse|sex|nude|naked|slave|nazi|prison|arrest|injur|victim|fatal|suicid|drown|poison|drug|alcohol|beer|drunk|blood|corpse|cancer|disease|weapon|nuclear|missile|crime|criminal|police|violen|fire|burn|accident|president|election|minister|parliament|senate|congress|protest|politic|god|church|porn|fart|toilet|urine|vomit|cigarette|smok|fight|hate|racis|hang|kidnap|soldier|defen[cs]e|tortur"
        return s.range(of: "\\b(\(bad))", options: [.regularExpression, .caseInsensitive]) == nil
    }
}
