import AppKit
import Security

// Talking to the characters. She can ask anything; the answers come from DeepSeek with a key she types in herself.
// How everyone talks is in art/chat.json, shared with src/Core/PetChat.cs (same rules here). Conversations are kept
// only while the app is running.

enum ChatBook {
    private static let book = Res.json("art/chat.json") as? [String: Any] ?? [:]
    /// --chattest points this at a stand-in server.
    static var server = book["url"] as? String ?? "https://api.deepseek.com"
    static let model = book["model"] as? String ?? "deepseek-flash"
    private static func about(_ id: String) -> [String: Any] { (book["characters"] as? [String: Any])?[id] as? [String: Any] ?? book["anyone"] as? [String: Any] ?? [:] }
    static func hello(_ id: String) -> String { about(id)["hello"] as? String ?? "Hi Arpita!" }
    static func starters(_ id: String) -> [String] { about(id)["ask"] as? [String] ?? [] }
    static func problem(_ key: String) -> String { (book["errors"] as? [String: String])?[key] ?? "Something went wrong." }

    static func prompt(_ id: String) -> String {
        let p = Roster.find(id), f = DateFormatter()
        f.locale = Locale(identifier: "en_US_POSIX"); f.dateFormat = "EEEE, MMMM d, yyyy 'at' h:mm a"
        return (book["prompt"] as? [String] ?? []).joined(separator: "\n\n")
            .replacingOccurrences(of: "{name}", with: p?.name ?? id).replacingOccurrences(of: "{species}", with: p?.species ?? "friend").replacingOccurrences(of: "{voice}", with: about(id)["voice"] as? String ?? "friendly")
            + "\n\nRight now it is \(f.string(from: Date())) where Arpita is."
    }
}

/// Her DeepSeek key, in the Mac's Keychain.
enum KeyVault {
    private static let item: [String: Any] = [kSecClass as String: kSecClassGenericPassword, kSecAttrService as String: "Arpita's Animals chat", kSecAttrAccount as String: "DeepSeek"]
    static func load() -> String? {
        var q = item, out: CFTypeRef?
        q[kSecReturnData as String] = true; q[kSecMatchLimit as String] = kSecMatchLimitOne
        guard SecItemCopyMatching(q as CFDictionary, &out) == errSecSuccess, let d = out as? Data else { return nil }
        return String(data: d, encoding: .utf8)
    }
    static func save(_ key: String) -> Bool {
        remove()
        var q = item; q[kSecValueData as String] = Data(key.utf8); q[kSecAttrAccessible as String] = kSecAttrAccessibleWhenUnlockedThisDeviceOnly
        return SecItemAdd(q as CFDictionary, nil) == errSecSuccess
    }
    static func remove() { SecItemDelete(item as CFDictionary) }

    /// What she pasted, without the quotes, spaces or "Bearer" that came along. Nil if it can't be a key.
    static func clean(_ pasted: String) -> String? {
        var k = pasted.trimmingCharacters(in: CharacterSet(charactersIn: " \t\r\n\"'`,;"))
        if k.lowercased().hasPrefix("bearer ") { k = String(k.dropFirst(7)).trimmingCharacters(in: .whitespaces) }
        return k.hasPrefix("sk-") && (20...200).contains(k.count) && k.unicodeScalars.allSatisfy { $0.value > 32 && $0.value < 127 } ? k : nil
    }
}

/// What they can look up.
enum ChatTools {
    static let schema: [[String: Any]] = [
        tool("get_weather", "Current weather and a 4-day forecast for any city or town in the world.", "city", "City or town, like \"DeKalb, IL\""),
        tool("wikipedia_lookup", "Looks up facts about places, people, history, science or anything else on Wikipedia.", "query", "What to look up"),
    ]
    private static func tool(_ name: String, _ about: String, _ arg: String, _ what: String) -> [String: Any] {
        ["type": "function", "function": ["name": name, "description": about, "parameters": ["type": "object", "properties": [arg: ["type": "string", "description": what]], "required": [arg]] as [String: Any]] as [String: Any]]
    }
    static func doing(_ name: String) -> String { name == "get_weather" ? "Checking the weather…" : "Looking it up…" }

    private static func get(_ url: String) async -> Data? {
        guard let u = URL(string: url) else { return nil }
        var r = URLRequest(url: u, timeoutInterval: 15)
        r.setValue("ArpitasAnimals/1.0 (https://github.com/manavsharmacs-dev/ArpitasAnimals)", forHTTPHeaderField: "User-Agent")
        guard let (d, resp) = try? await URLSession.shared.data(for: r), (resp as? HTTPURLResponse)?.statusCode == 200 else { return nil }
        return d
    }
    private static func escape(_ s: String) -> String { s.addingPercentEncoding(withAllowedCharacters: .alphanumerics) ?? "" }

    static func run(_ name: String, _ args: String) async -> String {
        let a = (try? JSONSerialization.jsonObject(with: Data(args.utf8))) as? [String: Any] ?? [:]
        switch name {
        case "get_weather":
            let city = a["city"] as? String ?? "", first = city.split(separator: ",").first.map(String.init) ?? city
            guard let d = await get("https://geocoding-api.open-meteo.com/v1/search?count=10&name=" + escape(first.trimmingCharacters(in: .whitespaces))), let p = Weather.place(city, d) ?? Weather.place(first, d) else { return "Couldn't find \(city)." }
            let us = Locale.current.measurementSystem == .us
            guard let w = await get("https://api.open-meteo.com/v1/forecast?latitude=\(p.lat)&longitude=\(p.lon)&current=temperature_2m,apparent_temperature,weather_code,wind_speed_10m&daily=weather_code,temperature_2m_max,temperature_2m_min,precipitation_probability_max,sunrise,sunset&timezone=auto&forecast_days=4" + (us ? "&temperature_unit=fahrenheit&wind_speed_unit=mph" : "")) else { return "The weather service didn't answer." }
            return "Weather for \(p.name) from Open-Meteo (weather_code is the WMO code): " + String(decoding: w, as: UTF8.self)
        case "wikipedia_lookup":
            guard let d = await get("https://en.wikipedia.org/w/api.php?action=query&generator=search&gsrlimit=3&prop=extracts&exintro=1&explaintext=1&exlimit=3&format=json&gsrsearch=" + escape(a["query"] as? String ?? "")),
                  let pages = (((try? JSONSerialization.jsonObject(with: d)) as? [String: Any])?["query"] as? [String: Any])?["pages"] as? [String: [String: Any]] else { return "Nothing found." }
            return pages.values.sorted { (num($0["index"]) ?? 9) < (num($1["index"]) ?? 9) }.map { "\($0["title"] as? String ?? ""): \(($0["extract"] as? String ?? "").prefix(1500))" }.joined(separator: "\n\n")
        default: return "There is no tool called \(name)."
        }
    }
}

struct ChatLine: Identifiable {
    let id = UUID()
    let hers: Bool
    var text: String
    /// It didn't work (no internet, wrong key...): shown, but not part of the conversation.
    var failed = false
}

@MainActor final class PetChat: ObservableObject {
    @Published private(set) var chats: [String: [ChatLine]] = [:]
    /// Who's busy answering, and what they're doing while they think.
    @Published private(set) var who: String?
    @Published private(set) var doing: String?
    @Published private(set) var key: String?
    private var loaded = false
    private var task: Task<Void, Never>?

    func with(_ id: String) -> [ChatLine] { chats[id] ?? [] }
    func clear(_ id: String) { if who != id { chats[id] = [] } }
    func stop() { task?.cancel() }
    /// Reads the key the first time the chat opens (the Mac may ask her about it after an update).
    func loadKey() { if !loaded { loaded = true; key = KeyVault.load() } }
    func useKey(_ k: String?) { loaded = true; key = k }

    func ask(_ id: String, _ said: String) {
        let text = said.trimmingCharacters(in: .whitespacesAndNewlines)
        guard !text.isEmpty, who == nil, let key = key else { return }
        var chat = with(id)
        // A question that failed goes away with its apology when she tries again.
        while chat.last?.failed == true { chat.removeLast() }
        chat.append(ChatLine(hers: true, text: text))
        chats[id] = chat; who = id; doing = nil
        task = Task {
            let problem = await run(id, key)
            var now = with(id)
            let answered = now.last?.hers == false
            if answered { now[now.count - 1].text = now[now.count - 1].text.trimmingCharacters(in: .whitespacesAndNewlines) }
            else { now[now.count - 1].failed = true }
            if let p = problem { now.append(ChatLine(hers: false, text: p, failed: true)) }
            chats[id] = now; who = nil; doing = nil; task = nil
        }
    }

    private func messages(_ id: String) -> [[String: Any]] {
        var said = with(id).filter { !$0.failed && !$0.text.isEmpty }.suffix(24)
        while said.first?.hers == false { said.removeFirst() }
        return [["role": "system", "content": ChatBook.prompt(id)]] + said.map { ["role": $0.hers ? "user" : "assistant", "content": $0.text] }
    }

    /// Nil when it worked (or she pressed stop), or what to tell her.
    private func run(_ id: String, _ key: String) async -> String? {
        var all = messages(id)
        for _ in 0..<5 {
            guard let url = URL(string: ChatBook.server + "/chat/completions") else { return ChatBook.problem("other") }
            var r = URLRequest(url: url, timeoutInterval: 120)
            r.httpMethod = "POST"
            r.setValue("Bearer " + key, forHTTPHeaderField: "Authorization"); r.setValue("application/json", forHTTPHeaderField: "Content-Type")
            // Straight to the answer; DeepSeek thinks out loud first unless told otherwise.
            r.httpBody = try? JSONSerialization.data(withJSONObject: ["model": ChatBook.model, "messages": all, "stream": true, "max_tokens": 1600, "temperature": 0.7, "thinking": ["type": "disabled"], "tools": ChatTools.schema, "tool_choice": "auto"] as [String: Any])
            var text = "", calls: [Int: (id: String, name: String, args: String)] = [:]
            do {
                let (bytes, resp) = try await URLSession.shared.bytes(for: r)
                let status = (resp as? HTTPURLResponse)?.statusCode ?? 0
                if status != 200 { return ChatBook.problem(status == 401 ? "key" : status == 402 ? "money" : status == 429 || status == 503 ? "busy" : "other") }
                for try await line in bytes.lines {
                    guard line.hasPrefix("data:"), let d = (try? JSONSerialization.jsonObject(with: Data(line.dropFirst(5).utf8))) as? [String: Any] else { continue }
                    if d["error"] != nil { return ChatBook.problem("other") }
                    guard let delta = (d["choices"] as? [[String: Any]])?.first?["delta"] as? [String: Any] else { continue }
                    for c in delta["tool_calls"] as? [[String: Any]] ?? [] {
                        let i = Int(num(c["index"]) ?? 0), f = c["function"] as? [String: Any]
                        var now = calls[i] ?? ("", "", "")
                        if let s = c["id"] as? String, !s.isEmpty { now.id = s }
                        now.name += f?["name"] as? String ?? ""; now.args += f?["arguments"] as? String ?? ""
                        calls[i] = now
                    }
                    if let more = delta["content"] as? String, !more.isEmpty { text += more; write(id, more) }
                }
            } catch { return Task.isCancelled ? nil : ChatBook.problem("offline") }
            if Task.isCancelled { return nil }
            let wanted = calls.sorted { $0.key < $1.key }.map(\.value).filter { !$0.name.isEmpty }
            if wanted.isEmpty { return with(id).last?.hers == false ? nil : ChatBook.problem("other") }
            // They want to look something up first.
            all.append(["role": "assistant", "content": text, "tool_calls": wanted.map { ["id": $0.id, "type": "function", "function": ["name": $0.name, "arguments": $0.args]] as [String: Any] }])
            if !text.isEmpty { write(id, "\n\n") }
            for c in wanted {
                doing = ChatTools.doing(c.name)
                let found = await ChatTools.run(c.name, c.args)
                if Task.isCancelled { return nil }
                all.append(["role": "tool", "tool_call_id": c.id, "content": found])
            }
        }
        return ChatBook.problem("lost")
    }

    private func write(_ id: String, _ more: String) {
        var chat = with(id); doing = nil
        if chat.last?.hers == false { chat[chat.count - 1].text += more }
        else { let start = String(more.drop(while: \.isWhitespace)); if start.isEmpty { return }; chat.append(ChatLine(hers: false, text: start)) }
        chats[id] = chat
    }

    /// Asks DeepSeek whether the key works. Nil when it does, or what to tell her. Costs nothing.
    static func check(_ key: String) async -> String? {
        guard let u = URL(string: ChatBook.server + "/user/balance") else { return nil }
        var r = URLRequest(url: u, timeoutInterval: 20); r.setValue("Bearer " + key, forHTTPHeaderField: "Authorization")
        guard let (_, resp) = try? await URLSession.shared.data(for: r) else { return "I couldn't reach DeepSeek to check it. Are you online?" }
        return (resp as? HTTPURLResponse)?.statusCode == 401 ? "DeepSeek says that key isn't right. Was all of it copied?" : nil
    }
}
