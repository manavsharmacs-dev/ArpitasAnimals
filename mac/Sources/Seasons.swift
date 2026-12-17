import Foundation

// The seasons and holidays, the same as src/Core/Seasons.cs. They follow the Mac's date by themselves; the dates (the Hindu
// festivals move with the moon) are worked out to 2060 in art/seasons.json, made by tools/seasons.py.

/// How the island and the cottage look at one time of year. Id "" = plain. Base is the season a holiday falls in.
struct SeasonLook {
    var id = "", base = "", hat = "", fall = ""
    var grass: [RGB]?, bush: [RGB]?, flowers: [RGB]?, string: [RGB] = [], fallColors: [RGB] = []
    var hill = RGB(124, 190, 92), twinkle = false, snow = 0.0
    var key: String { id + "." + base }
    static let plain = SeasonLook()
}

struct Holiday { let id: String, say: String, before: Int, after: Int, party: Bool, days: [Date] }

enum Seasons {
    private static let root = Res.json("art/seasons.json") as? [String: Any] ?? [:]
    private static let months = root["months"] as? [String] ?? []
    private static let looks = root["looks"] as? [String: [String: Any]] ?? [:]
    private static let cal = Calendar.current
    static let holidays: [Holiday] = (root["holidays"] as? [[String: Any]] ?? []).map { h in
        Holiday(id: h["id"] as? String ?? "", say: h["say"] as? String ?? "", before: h["before"] as? Int ?? 0, after: h["after"] as? Int ?? 0, party: h["party"] as? Bool ?? false,
                days: (h["days"] as? [String] ?? []).compactMap { CottagePack.day($0).flatMap { cal.date(from: $0) } })
    }
    /// For the menu, in the year's order.
    static let names: [(String, String)] = [("winter", "winter"), ("newyear", "New Year"), ("lohri", "Lohri and Makar Sankranti"), ("valentine", "Valentine's Day"), ("shivaratri", "Maha Shivaratri"), ("spring", "spring"), ("holi", "Holi"),
        ("stpatrick", "St. Patrick's Day"), ("easter", "Easter"), ("summer", "summer"), ("july4", "Fourth of July"), ("rakhi", "Raksha Bandhan"), ("janmashtami", "Janmashtami"), ("ganesh", "Ganesh Chaturthi"), ("autumn", "autumn"),
        ("dussehra", "Navratri and Dussehra"), ("karva", "Karva Chauth"), ("diwali", "Diwali"), ("halloween", "Halloween"), ("thanksgiving", "Thanksgiving"), ("on", "Christmas")]

    /// The holiday that's up now: the one whose day is nearest.
    static func up(_ t: Date) -> Holiday? {
        let day = cal.startOfDay(for: t); var best: Holiday?, near = Int.max
        for h in holidays { for d in h.days where abs(d.timeIntervalSince(day)) < 40 * 86400 {
            let left = cal.dateComponents([.day], from: day, to: d).day ?? 999
            if left <= h.before, -left <= h.after, abs(left) < near { best = h; near = abs(left) }
        } }
        return best
    }
    static func today(_ t: Date) -> Holiday? { up(t).flatMap { $0.days.contains(cal.startOfDay(for: t)) ? $0 : nil } }

    static func at(_ mode: String, _ t: Date) -> SeasonLook {
        if mode == "off" { return .plain }
        let season = months.count == 12 ? months[cal.component(.month, from: t) - 1] : ""
        return of(mode == "on" ? "christmas" : looks[mode] != nil ? mode : up(t)?.id ?? season, season)
    }
    /// Whatever a holiday doesn't say for itself comes from the season around it.
    static func of(_ id: String, _ around: String) -> SeasonLook {
        let season = months.contains(id) ? id : around
        var l = SeasonLook(); l.id = id; l.base = season
        func rgb(_ s: String) -> RGB { let v = Int(s, radix: 16) ?? 0; return RGB(Double(v >> 16 & 255), Double(v >> 8 & 255), Double(v & 255)) }
        for n in [season, id] {
            guard let o = looks[n] else { continue }
            func colors(_ k: String) -> [RGB]? { (o[k] as? [String])?.map(rgb) }
            l.grass = colors("grass") ?? l.grass; l.bush = colors("bush") ?? l.bush; l.flowers = colors("flowers") ?? l.flowers
            l.string = colors("string") ?? l.string; l.fallColors = colors("fallColors") ?? l.fallColors
            l.fall = o["fall"] as? String ?? l.fall; l.hat = o["hat"] as? String ?? l.hat; l.twinkle = o["twinkle"] as? Bool ?? l.twinkle
            l.snow = (o["snow"] as? NSNumber)?.doubleValue ?? l.snow
            if let h = o["hill"] as? String { l.hill = rgb(h) }
        }
        return l
    }
}
