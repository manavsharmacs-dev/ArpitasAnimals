import AppKit

// The real weather where she is, and the signpost that shows the time and weather. She types her town in; the app
// never looks up where she is. Same rules and words as src/Core/Weather.cs and src/App/SignArt.cs (art/weather.json).

struct Weather {
    /// "clear", "cloud", "fog", "rain", "snow" or "storm".
    var kind = "clear", degrees = 0, town = ""
    /// Hours of the day, e.g. 7.25.
    var sunrise = Weather.sunrise, sunset = Weather.sunset, at = Date()
    static let sunrise = 7.0, sunset = 18.0

    static let data = Res.json("art/weather.json") as? [String: Any] ?? [:]
    static func section(_ k: String) -> [String: Any] { data[k] as? [String: Any] ?? [:] }

    static func kind(of code: Int) -> String {
        code >= 95 ? "storm" : (71...77).contains(code) || code == 85 || code == 86 ? "snow" : code >= 51 ? "rain" : code >= 45 ? "fog" : code >= 2 ? "cloud" : "clear"
    }

    /// Sprout's forecast.
    func say() -> String? {
        (Weather.section("say")[kind] as? [String])?.randomElement()?.replacingOccurrences(of: "{t}", with: "\(degrees)").replacingOccurrences(of: "{town}", with: town)
    }

    struct Place { let name: String, lat: Double, lon: Double }

    /// "DeKalb, IL" is asked as "DeKalb"; the part after the comma picks the right one.
    static func place(_ typed: String, _ json: Data) -> Place? {
        guard let all = (try? JSONSerialization.jsonObject(with: json) as? [String: Any])?["results"] as? [[String: Any]] else { return nil }
        let parts = typed.split(separator: ",").map { $0.trimmingCharacters(in: .whitespaces) }
        var rest = parts.count > 1 ? parts[1] : ""
        if let s = section("states")[rest.uppercased()] as? String { rest = s }
        let hit = rest.isEmpty ? all.first : all.first { d in ["admin1", "country", "country_code", "admin2"].contains { (d[$0] as? String)?.caseInsensitiveCompare(rest) == .orderedSame } }
        guard let h = hit, let name = h["name"] as? String, let lat = num(h["latitude"]), let lon = num(h["longitude"]) else { return nil }
        return Place(name: name, lat: Double(lat), lon: Double(lon))
    }

    static func parse(_ json: Data, town: String) -> Weather? {
        guard let root = try? JSONSerialization.jsonObject(with: json) as? [String: Any], let now = root["current"] as? [String: Any], let t = num(now["temperature_2m"]), let code = num(now["weather_code"]) else { return nil }
        func hour(_ k: String, _ or: Double) -> Double {
            guard let s = ((root["daily"] as? [String: Any])?[k] as? [String])?.first?.suffix(5).split(separator: ":"), s.count == 2, let h = Double(s[0]), let m = Double(s[1]) else { return or }
            return h + m / 60
        }
        var w = Weather(kind: kind(of: Int(code)), degrees: Int(Double(t).rounded()), town: town, sunrise: hour("sunrise", sunrise), sunset: hour("sunset", sunset), at: Date())
        if w.sunset - w.sunrise < 1 { w.sunrise = sunrise; w.sunset = sunset }      // far north: no real sunrise
        return w
    }
}

/// Keeps the weather up to date.
final class Outside {
    static let shared = Outside()
    private let d = UserDefaults.standard
    private var next = Date.distantPast, asking = false
    private(set) var latest: Weather?
    /// For --worldtest.
    var pretend: Weather?

    /// The weather now, or nil when she hasn't said where, or we can't get it.
    var now: Weather? { if let p = pretend { return p }; guard let w = latest, Date().timeIntervalSince(w.at) < 3 * 3600 else { return nil }; return w }
    var town: String? { d.string(forKey: "town") }

    private func get(_ url: String, _ done: @escaping (Data?) -> Void) {
        guard let u = URL(string: url) else { done(nil); return }
        var r = URLRequest(url: u, cachePolicy: .reloadIgnoringLocalCacheData, timeoutInterval: 15)
        r.setValue("ArpitasAnimals/1.0 (https://github.com/manavsharmacs-dev/ArpitasAnimals)", forHTTPHeaderField: "User-Agent")
        URLSession.shared.dataTask(with: r) { data, _, _ in DispatchQueue.main.async { done(data) } }.resume()
    }

    /// Finds the town and remembers it. `done`: nil when it worked, or what to tell her.
    func choose(_ typed: String, _ done: @escaping (String?) -> Void) {
        if typed.isEmpty { for k in ["town", "townLat", "townLon"] { d.removeObject(forKey: k) }; latest = nil; done(nil); return }
        let name = typed.split(separator: ",").first.map { $0.trimmingCharacters(in: .whitespaces) } ?? typed
        let q = name.addingPercentEncoding(withAllowedCharacters: .alphanumerics) ?? ""
        get("https://geocoding-api.open-meteo.com/v1/search?count=10&name=" + q) { data in
            guard let data = data else { done("I couldn't look that up. Are you online?"); return }
            guard let p = Weather.place(typed, data) else { done("I couldn't find “\(typed)”. Try it like DeKalb, IL."); return }
            self.d.set(p.name, forKey: "town"); self.d.set(p.lat, forKey: "townLat"); self.d.set(p.lon, forKey: "townLon")
            self.latest = nil; self.next = .distantPast
            done(nil)
        }
    }

    /// Call often: asks when it's due.
    func update() {
        guard !asking, Date() >= next, let t = town, d.object(forKey: "townLat") != nil else { return }
        next = Date().addingTimeInterval(30 * 60); asking = true
        let unit = Locale.current.measurementSystem == .us ? "fahrenheit" : "celsius"
        let lat = String(format: "%.4f", d.double(forKey: "townLat")), lon = String(format: "%.4f", d.double(forKey: "townLon"))
        get("https://api.open-meteo.com/v1/forecast?latitude=\(lat)&longitude=\(lon)&current=temperature_2m,weather_code&daily=sunrise,sunset&timezone=auto&forecast_days=1&temperature_unit=\(unit)") { data in
            self.asking = false
            guard self.town == t else { self.next = .distantPast; return }      // she changed it meanwhile
            if let w = data.flatMap({ Weather.parse($0, town: t) }) { self.latest = w } else { self.next = Date().addingTimeInterval(5 * 60) }
        }
    }
}

enum SignArt {
    private static let hours24 = !(DateFormatter.dateFormat(fromTemplate: "j", options: 0, locale: .current) ?? "h").contains("a")
    static var on: Bool { get { UserDefaults.standard.object(forKey: "sign") as? Bool ?? true } set { UserDefaults.standard.set(newValue, forKey: "sign") } }

    /// Changes whenever the sign needs repainting.
    static func key(_ t: Date) -> String { let w = Outside.shared.now; return "\(Int(t.timeIntervalSince1970 / 60))\(w?.kind ?? "")\(w?.degrees ?? 0)\(Season.moonUp)" }

    private static func wide(_ s: String, _ k: Int) -> Int { s.reduce(0) { $0 + ($1 == " " || $1 == ":" ? 3 : 4) * k } - k }
    @discardableResult private static func text(_ c: PixelCanvas, _ s: String, _ x0: Int, _ y: Int, _ k: Int, _ color: RGB) -> Int {
        var x = x0
        for ch in s {
            if let rows = Weather.section("glyphs")[String(ch)] as? [String] { for (r, row) in rows.enumerated() { for (q, b) in row.enumerated() where b == "1" { c.rect(x + q * k, y + r * k, k, k, color) } } }
            x += (ch == " " || ch == ":" ? 3 : 4) * k
        }
        return x
    }

    /// Writes the time and the weather on the board.
    static func write(on c: PixelCanvas, top: Int, _ t: Date) {
        let ink = RGB(90, 42, 53), soft = RGB(154, 23, 48), W = c.w, p = Calendar.current.dateComponents([.hour, .minute], from: t), h = p.hour ?? 0
        let time = "\(hours24 ? h : (h + 11) % 12 + 1):" + String(format: "%02d", p.minute ?? 0), half = hours24 ? "" : h < 12 ? "AM" : "PM"
        let x = text(c, time, (W - wide(time, 2) - (half.isEmpty ? 0 : 2 + wide(half, 1))) / 2, top + 6, 2, ink)
        text(c, half, x, top + 11, 1, soft)
        guard let o = Outside.shared.now else {
            let f = DateFormatter(); f.locale = Locale(identifier: "en_US_POSIX"); f.dateFormat = "MMM d"
            let day = f.string(from: t).uppercased()
            text(c, day, (W - wide(day, 2)) / 2, top + 19, 2, soft)
            return
        }
        let temp = "\(o.degrees)°", x1 = (W - 13 - wide(temp, 2)) / 2, colors = Weather.section("colors")
        for (r, row) in (Weather.section("icons")[o.kind == "clear" && Season.moonUp ? "night" : o.kind] as? [String] ?? []).enumerated() {
            for (q, ch) in row.enumerated() { if let hex = (colors[String(ch)] as? String).flatMap({ Int($0, radix: 16) }) { c.set(x1 + q, top + 19 + r, RGB(Double(hex >> 16 & 255), Double(hex >> 8 & 255), Double(hex & 255))) } }
        }
        text(c, temp, x1 + 13, top + 19, 2, ink)
    }

    /// Asks which town. Nil if she changed her mind.
    static func askTown() -> String? {
        let a = NSAlert(); a.messageText = "Which town should the island's sign show the weather for?"
        a.informativeText = "Like DeKalb, IL. Leave it empty for just the time."
        a.addButton(withTitle: "OK"); a.addButton(withTitle: "Cancel")
        let f = NSTextField(frame: NSRect(x: 0, y: 0, width: 260, height: 24)); f.stringValue = Outside.shared.town ?? ""
        a.accessoryView = f; a.window.initialFirstResponder = f
        a.window.level = NSWindow.Level(rawValue: NSWindow.Level.floating.rawValue + 2)
        NSApp.activate(ignoringOtherApps: true)
        return a.runModal() == .alertFirstButtonReturn ? f.stringValue.trimmingCharacters(in: .whitespaces) : nil
    }
}
