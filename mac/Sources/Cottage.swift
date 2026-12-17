import CommonCrypto
import Foundation

// What's kept in Arpita's cottage: photos, a letter and the days that matter, locked with a phrase only she knows.
// Same file format and words as src/Core/Cottage.cs (read that for the details). tools/cottage-maker uses this file too.

struct CottagePhoto { var jpeg: Data; var taken: DateComponents? }

/// A day that comes back every year.
struct SpecialDay {
    var kind: String, name: String, date: DateComponents
    private static let cal = Calendar(identifier: .gregorian)
    func next(_ today: Date) -> Date {
        let start = SpecialDay.cal.startOfDay(for: today), year = SpecialDay.cal.component(.year, from: start)
        func on(_ y: Int) -> Date {
            let month = SpecialDay.cal.date(from: DateComponents(year: y, month: date.month))!
            let last = SpecialDay.cal.range(of: .day, in: .month, for: month)!.count
            return SpecialDay.cal.date(from: DateComponents(year: y, month: date.month, day: min(date.day ?? 1, last)))!
        }
        return on(year) < start ? on(year + 1) : on(year)
    }
    func daysLeft(_ today: Date) -> Int { SpecialDay.cal.dateComponents([.day], from: SpecialDay.cal.startOfDay(for: today), to: next(today)).day ?? 0 }
    func years(_ today: Date) -> Int { SpecialDay.cal.component(.year, from: next(today)) - (date.year ?? 0) }
    func greeting(_ today: Date) -> String {
        let n = years(today), count = "\(n) year\(n == 1 ? "" : "s")"
        switch kind {
        case "anniversary": return "Happy anniversary!" + (n > 0 ? " \(count) of us." : "")
        case "met": return n > 0 ? "We met \(count) ago today!" : "We met today!"
        case "birthday-her": return "Happy birthday, Arpita!"
        case "birthday-him": return "It's Manav's birthday today!"
        default: return "\(name) is today!"
        }
    }
}

struct CottagePack {
    var photos: [CottagePhoto] = [], days: [SpecialDay] = [], letter = ""
    /// Lines only she should see, by who says them (Quacky's, from his first app).
    var lines: [String: [String]] = [:]

    static let magic = Data("AACOTT1\n".utf8), rounds = 600_000

    /// Capitals, extra spaces and punctuation don't matter.
    static func tidy(_ phrase: String) -> String {
        let s = phrase.lowercased().unicodeScalars.reduce(into: "") { out, c in
            if ("a"..."z").contains(c) || ("0"..."9").contains(c) { out.unicodeScalars.append(c) } else if c != "'" && c != "\u{2019}" { out += " " }
        }
        return s.split(separator: " ").joined(separator: " ")
    }

    // MARK: the lock

    private static func mac(_ key: Data, _ data: Data) -> Data {
        var out = [UInt8](repeating: 0, count: 32)
        let k = [UInt8](key), d = [UInt8](data)
        CCHmac(CCHmacAlgorithm(kCCHmacAlgSHA256), k, k.count, d, d.count, &out)
        return Data(out)
    }
    private static func aes(_ op: Int, _ key: Data, _ iv: Data, _ data: Data) -> Data? {
        var out = [UInt8](repeating: 0, count: data.count + 16), n = 0
        let k = [UInt8](key), i = [UInt8](iv), d = [UInt8](data)
        guard CCCrypt(CCOperation(op), CCAlgorithm(kCCAlgorithmAES), CCOptions(kCCOptionPKCS7Padding), k, k.count, i, d, d.count, &out, out.count, &n) == kCCSuccess else { return nil }
        return Data(out.prefix(n))
    }
    private static func stretch(_ phrase: String, _ salt: Data, _ rounds: Int) -> Data? {
        var out = [UInt8](repeating: 0, count: 32)
        let p = tidy(phrase), s = [UInt8](salt)
        guard CCKeyDerivationPBKDF(CCPBKDFAlgorithm(kCCPBKDF2), p, p.utf8.count, s, s.count, CCPseudoRandomAlgorithm(kCCPRFHmacAlgSHA256), UInt32(rounds), &out, 32) == kCCSuccess else { return nil }
        return Data(out)
    }
    private static func int(_ d: Data, _ at: Int) -> Int { d.dropFirst(at).prefix(4).reduce(0) { $0 << 8 | Int($1) } }
    private static func bytes(_ n: Int) -> Data { Data([24, 16, 8, 0].map { UInt8(truncatingIfNeeded: n >> $0) }) }
    private static func part(_ d: Data, _ at: Int, _ n: Int) -> Data { Data(d.dropFirst(at).prefix(n)) }
    private static func isPack(_ d: Data) -> Bool { d.count > 92 && d.prefix(8) == magic }

    /// The key for this pack from her phrase. Slow on purpose.
    static func key(_ pack: Data, _ phrase: String) -> Data? {
        guard isPack(pack) else { return nil }
        let r = int(pack, 8)
        return (1...5_000_000).contains(r) ? stretch(phrase, part(pack, 12, 16), r) : nil
    }

    /// What's inside, or nil if that's not the key.
    static func open(_ pack: Data, _ key: Data?) -> CottagePack? {
        guard isPack(pack), let key, key.count == 32 else { return nil }
        let sealed = part(pack, 0, pack.count - 32), seal = mac(mac(key, Data("mac".utf8)), sealed)
        guard zip(seal, pack.suffix(32)).reduce(UInt8(0), { $0 | ($1.0 ^ $1.1) }) == 0,
              let data = aes(kCCDecrypt, mac(key, Data("enc".utf8)), part(pack, 28, 16), part(pack, 44, pack.count - 76)) else { return nil }
        let n = int(data, 0)
        guard let o = try? JSONSerialization.jsonObject(with: part(data, 4, n)) as? [String: Any] else { return nil }
        var p = CottagePack(), at = 4 + n
        p.letter = o["letter"] as? String ?? ""
        p.lines = o["lines"] as? [String: [String]] ?? [:]
        for d in o["days"] as? [[String: Any]] ?? [] { if let when = day(d["date"] as? String) { p.days.append(SpecialDay(kind: d["kind"] as? String ?? "", name: d["name"] as? String ?? "", date: when)) } }
        for f in o["photos"] as? [[String: Any]] ?? [] {
            let size = (f["size"] as? NSNumber)?.intValue ?? 0
            p.photos.append(CottagePhoto(jpeg: part(data, at, size), taken: day(f["taken"] as? String))); at += size
        }
        return p
    }

    /// Locks it with the phrase.
    func sealed(_ phrase: String) -> Data? {
        let o: [String: Any] = ["letter": letter, "lines": lines, "days": days.map { ["kind": $0.kind, "name": $0.name, "date": CottagePack.text($0.date)] },
                                "photos": photos.map { p -> [String: Any] in var f: [String: Any] = ["size": p.jpeg.count]; if let t = p.taken { f["taken"] = CottagePack.text(t) }; return f }]
        guard let json = try? JSONSerialization.data(withJSONObject: o) else { return nil }
        var data = CottagePack.bytes(json.count) + json
        for p in photos { data += p.jpeg }
        var fresh = [UInt8](repeating: 0, count: 32)
        guard SecRandomCopyBytes(kSecRandomDefault, 32, &fresh) == errSecSuccess else { return nil }
        let salt = Data(fresh.prefix(16)), iv = Data(fresh.suffix(16))
        guard let key = CottagePack.stretch(phrase, salt, CottagePack.rounds), let hidden = CottagePack.aes(kCCEncrypt, CottagePack.mac(key, Data("enc".utf8)), iv, data) else { return nil }
        let out = CottagePack.magic + CottagePack.bytes(CottagePack.rounds) + salt + iv + hidden
        return out + CottagePack.mac(CottagePack.mac(key, Data("mac".utf8)), out)
    }

    // MARK: days

    static func day(_ s: String?) -> DateComponents? {
        let n = (s ?? "").split(separator: "-").compactMap { Int($0) }
        return n.count == 3 && (1...12).contains(n[1]) && (1...31).contains(n[2]) ? DateComponents(year: n[0], month: n[1], day: n[2]) : nil
    }
    static func text(_ d: DateComponents) -> String { String(format: "%04d-%02d-%02d", d.year ?? 0, d.month ?? 1, d.day ?? 1) }
    /// "August 21, 2025", for the plate under the photo.
    static func label(_ d: DateComponents?) -> String {
        guard let d, let m = d.month, let day = d.day, let y = d.year else { return "" }
        return "\(["January", "February", "March", "April", "May", "June", "July", "August", "September", "October", "November", "December"][m - 1]) \(day), \(y)"
    }
    /// The days, the soonest first.
    func coming(_ today: Date) -> [SpecialDay] { days.enumerated().sorted { ($0.element.daysLeft(today), $0.offset) < ($1.element.daysLeft(today), $1.offset) }.map(\.element) }
    func on(_ today: Date) -> [SpecialDay] { days.filter { $0.daysLeft(today) == 0 } }
}
