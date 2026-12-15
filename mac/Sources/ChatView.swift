import SwiftUI

// What the chat looks like: everyone's faces down the side, the one she's talking to on a little stage on top
// (thinking, talking, loving it), and the conversation in pixel speech bubbles. Same design as src/App/ChatUi.cs.

/// A box with stepped pixel corners.
struct PixelBox: Shape {
    var s: CGFloat = 4
    func path(in r: CGRect) -> Path {
        var p = Path()
        p.addRect(r.insetBy(dx: 2 * s, dy: 0)); p.addRect(r.insetBy(dx: s, dy: s)); p.addRect(r.insetBy(dx: 0, dy: 2 * s))
        return p
    }
}

private extension Color {
    init(_ c: RGB) { self.init(red: c.r / 255, green: c.g / 255, blue: c.b / 255) }
}
private func rgb(_ c: NSColor) -> RGB { let s = c.usingColorSpace(.sRGB) ?? .white; return RGB(Double(s.redComponent) * 255, Double(s.greenComponent) * 255, Double(s.blueComponent) * 255) }

private let crimson = RGB(150, 24, 40), dark = RGB(98, 12, 24), red = RGB(214, 40, 58), page = RGB(255, 249, 241), inkC = RGB(70, 50, 45), softC = RGB(140, 100, 90), white = RGB(255, 255, 255)

private extension View {
    func pixelBox(_ fill: RGB, _ line: RGB, s: CGFloat = 4) -> some View {
        background(ZStack { PixelBox(s: s).fill(Color(line), style: FillStyle(eoFill: false, antialiased: false)); PixelBox(s: s).fill(Color(fill), style: FillStyle(eoFill: false, antialiased: false)).padding(s * 0.75) })
    }
}

struct Paw: View {
    var size: CGFloat = 2, color = red
    private static let rows = [".XX.XX.", ".XX.XX.", "X.....X", "X.XXX.X", ".XXXXX.", ".XXXXX."]
    static func draw(_ c: GraphicsContext, _ x: CGFloat, _ y: CGFloat, _ s: CGFloat, _ color: Color) {
        for (r, row) in rows.enumerated() { for (q, ch) in row.enumerated() where ch == "X" { c.fill(Path(CGRect(x: x + CGFloat(q) * s, y: y + CGFloat(r) * s, width: s, height: s)), with: .color(color)) } }
    }
    var body: some View { Canvas { c, _ in Paw.draw(c, 0, 0, size, Color(color)) }.frame(width: 7 * size, height: 6 * size) }
}

struct ChatView: View {
    @ObservedObject var chat: PetChat
    @ObservedObject var app: AppModel
    @State private var said = ""
    @State private var keyText = ""
    @State private var keyMessage: String?
    @State private var changingKey = false
    @State private var checking = false
    @State private var loveUntil = Date.distantPast
    @FocusState private var typing: Bool

    private var pet: PetInfo { Roster.find(app.chatWith) ?? Roster.all[0] }
    private var accent: RGB { rgb(pet.accent) }
    private var busy: Bool { chat.who == pet.id }
    private var keyPage: Bool { changingKey || chat.key == nil }

    var body: some View {
        HStack(spacing: 0) {
            rail
            VStack(spacing: 0) {
                stage.frame(height: 196)
                if keyPage { keyCard } else { talk; input }
            }
        }
        .frame(width: 720, height: 740).background(Color(page)).foregroundColor(Color(inkC)).environment(\.colorScheme, .light)
        .onAppear { typing = true }
    }

    // MARK: the faces

    private func face(_ p: PetInfo, _ size: CGFloat) -> some View {
        let set = Art.get(p.id), img = set.get("idle").frames.first.flatMap(ChatView.trimmed)
        return Group { if let i = img { Image(decorative: i, scale: 1).interpolation(.none).resizable().aspectRatio(contentMode: .fit) } else { Color.clear } }
            .padding(size * 0.12).frame(width: size, height: size, alignment: .bottom)
    }
    private static var trims: [ObjectIdentifier: (CGImage, CGImage)] = [:]
    /// The picture without the empty space around it.
    static func trimmed(_ img: CGImage) -> CGImage? {
        if let t = trims[ObjectIdentifier(img)] { return t.1 }
        guard let p = Pixels(img) else { return img }
        var x0 = p.w, y0 = p.h, x1 = -1, y1 = -1
        for y in 0..<p.h { for x in 0..<p.w where p.px[(y * p.w + x) * 4 + 3] > 20 { x0 = min(x0, x); x1 = max(x1, x); y0 = min(y0, y); y1 = max(y1, y) } }
        let out = x1 < 0 ? img : img.cropping(to: CGRect(x: x0, y: y0, width: x1 - x0 + 1, height: y1 - y0 + 1)) ?? img
        if trims.count > 600 { trims.removeAll() }
        trims[ObjectIdentifier(img)] = (img, out)
        return out
    }

    private var rail: some View {
        ScrollViewReader { to in
            ScrollView(showsIndicators: false) {
                VStack(spacing: 0) {
                    ForEach(Roster.all, id: \.id) { p in
                        let on = p.id == pet.id
                        Button { app.chatWith = p.id; changingKey = false; keyMessage = nil } label: {
                            face(p, 52).pixelBox(rgb(p.accent), on ? crimson : dark)
                                .overlay(alignment: .bottomTrailing) {
                                    if chat.who == p.id { Paw(size: 2, color: red) } else if !chat.with(p.id).isEmpty { Rectangle().fill(Color(RGB(246, 196, 64))).frame(width: 8, height: 8) }
                                }
                                .frame(width: 88, height: 62)
                                .background(Rectangle().fill(on ? Color(page) : .clear).padding(.leading, 6))
                                .contentShape(Rectangle())
                        }.buttonStyle(.plain).help(p.name).id(p.id)
                    }
                }.padding(.vertical, 8)
            }
            .onAppear { to.scrollTo(pet.id) }.onChange(of: app.chatWith) { id in withAnimation { to.scrollTo(id) } }
        }
        .frame(width: 88).background(LinearGradient(colors: [Color(crimson), Color(dark)], startPoint: .top, endPoint: .bottom))
    }

    // MARK: the stage

    private var stage: some View {
        ZStack(alignment: .topLeading) {
            TimelineView(.animation(minimumInterval: busy || loveUntil > Date() ? 1 / 24 : 1 / 8)) { t in
                Canvas(rendersAsynchronously: false) { c, size in draw(c, size, t.date.timeIntervalSinceReferenceDate.truncatingRemainder(dividingBy: 10000), t.date) }
            }
            VStack(alignment: .leading, spacing: 4) {
                Text(pet.name.uppercased()).font(.system(size: 40, weight: .heavy)).foregroundColor(.white).shadow(color: Color(dark).opacity(0.6), radius: 0, x: 3, y: 3)
                HStack(spacing: 8) { Paw(size: 2, color: RGB(255, 190, 200)); Text(status).font(.system(size: 14, weight: .bold)).foregroundColor(.white) }
                    .padding(.horizontal, 12).padding(.vertical, 7).pixelBox(dark, dark)
            }.padding(.leading, 232).padding(.top, 50)
            HStack(spacing: 8) {
                Spacer()
                if !keyPage && !busy && !chat.with(pet.id).isEmpty { tool("plus", "Start over") { chat.clear(pet.id) } }
                if chat.key != nil { tool("key.fill", "Your DeepSeek key") { changingKey.toggle(); keyMessage = nil } }
            }.padding(12)
        }.clipped()
    }
    private var status: String {
        if busy { return chat.doing ?? (chat.with(pet.id).last?.hers == false ? "Talking…" : "Thinking…") }
        if let w = chat.who { return "\(Roster.find(w)?.name ?? "") is answering" }
        return "Ask me anything"
    }
    private func tool(_ icon: String, _ tip: String, _ act: @escaping () -> Void) -> some View {
        Button(action: act) { Image(systemName: icon).font(.system(size: 13, weight: .heavy)).foregroundColor(.white).frame(width: 32, height: 32).pixelBox(dark, dark).contentShape(Rectangle()) }.buttonStyle(.plain).help(tip)
    }

    private func draw(_ c: GraphicsContext, _ size: CGSize, _ time: Double, _ now: Date) {
        let px: CGFloat = 4, cols = Int(size.width / px) + 1, rows = Int(size.height / px), id = pet.id
        let sea = Habitat.of(id) == .swimmer, night = Season.moonUp || id == "atlas", ice = id == "pebble"
        func dot(_ x: Double, _ y: Double, _ w: Double, _ h: Double, _ k: RGB, _ a: Double = 1) {
            c.fill(Path(CGRect(x: x.rounded(.down) * 4, y: y.rounded(.down) * 4, width: w * 4, height: h * 4)), with: .color(Color(k).opacity(a)))
        }
        let top = sea ? RGB(64, 176, 206) : night ? RGB(38, 34, 84) : RGB(126, 200, 240), low = sea ? RGB(22, 92, 150) : night ? RGB(110, 78, 140) : RGB(255, 226, 206)
        for y in stride(from: 0, to: rows, by: 3) { dot(0, Double(y), Double(cols), 3, top.mix(low, Double(y) / Double(rows))) }
        if sea {
            for i in 0..<5 { for y in 0..<rows { dot(20 + Double(i) * 31 - Double(y) * 0.35 + sin(time * 0.4 + Double(i)) * 2, Double(y), 6, 1, white, max(0, 34 - Double(y) / 2) / 255) } }
            for i in 0..<14 {
                let rise = (time * Double(3 + i % 4) + Double(i) * 17).truncatingRemainder(dividingBy: Double(rows + 6)), s = i % 3 == 0 ? 2.0 : 1
                dot(hash(i, 5) * Double(cols) + sin(time + Double(i)) * 1.5, Double(rows) - rise, s, s, RGB(214, 246, 255), 0.6)
            }
        } else if night {
            for i in 0..<46 where (Int(time * 1.5) + i) % 9 != 0 { dot(hash(i, 1) * Double(cols), hash(i, 2) * Double(rows) * 0.7, 1, 1, RGB(255, 244, 200), i % 4 == 0 ? 1 : 0.6) }
            for y in -6...6 { for x in -6...6 where x * x + y * y <= 40 && (x + 3) * (x + 3) + (y + 2) * (y + 2) > 28 { dot(Double(cols - 40 + x), Double(12 + y), 1, 1, RGB(255, 244, 196)) } }
        } else {
            for y in -6...6 { for x in -6...6 where x * x + y * y <= 40 { dot(Double(cols - 40 + x), Double(13 + y), 1, 1, x + y < -4 ? RGB(255, 246, 190) : RGB(255, 216, 90)) } }
            for i in 0..<4 {
                let x = (Double(i) * 47 + time * (0.7 + Double(i) * 0.2)).truncatingRemainder(dividingBy: Double(cols + 24)) - 18, y = Double(7 + i * 5 % 13)
                dot(x, y, 14, 3, white, 0.86); dot(x + 3, y - 2, 7, 2, white, 0.86)
            }
        }
        let g1 = sea ? RGB(226, 206, 156) : ice ? RGB(240, 248, 255) : night ? RGB(58, 98, 92) : RGB(124, 190, 92), g2 = sea ? RGB(198, 172, 122) : ice ? RGB(206, 226, 244) : night ? RGB(42, 74, 78) : RGB(92, 160, 72)
        for x in 0..<cols {
            let up = Double(Int(sin(Double(x) * 0.07) * 1.6 + sin(Double(x) * 0.19 + 2))), X = Double(x), R = Double(rows)
            dot(X, R - 10 - up, 1, 1, g1.mix(white, 0.35)); dot(X, R - 9 - up, 1, 12, g1)
            if hash(x, 7) < 0.22 { dot(X, R - 11 - up, 1, 1, g1) }
            if hash(x, 9) < 0.4 { dot(X, R - 6 + hash(x, 3) * 5, 2, 1, g2) }
            if !sea && !ice && hash(x, 11) < 0.05 { dot(X, R - 7, 1, 1, RGB(255, 180, 205)) }
        }
        // The one she's talking to.
        let set = Art.get(id), writing = busy && chat.with(id).last?.hers == false, love = loveUntil.timeIntervalSince(now)
        func first(_ want: [String]) -> String { want.first { set.has($0) } ?? "idle" }
        let clipName = love > 0 ? first(["love", "laugh", "happy", "wag", "flap", "clap"]) : writing ? first(["talk", "happy", "laugh", "wag", "flap", "croak"]) : busy ? first(["think", "read", "sit", "loaf"]) : "idle"
        let clip = set.get(clipName), bob = writing ? abs(sin(time * 7)) * 4 : sea ? sin(time * 2) * 4 : 0, box = CGRect(x: 22, y: 34, width: 178, height: sea ? 120 : 138)
        if !sea { c.fill(Path(ellipseIn: CGRect(x: box.minX + 34, y: box.maxY - 6, width: box.width - 68, height: 12)), with: .color(.black.opacity(0.22))) }
        if !clip.frames.isEmpty, let idle = set.get("idle").frames.first.flatMap(ChatView.trimmed) {
            // Scaled by how big it is standing still, so it doesn't grow and shrink as it moves.
            let img = clip.frames[clip.at(time)], body = ChatView.trimmed(img) ?? img
            let fit = min(box.width / CGFloat(idle.width), box.height / CGFloat(idle.height)), k = min(5, fit >= 2 ? fit.rounded(.down) : fit)
            let w = CGFloat(body.width) * k, h = CGFloat(body.height) * k
            c.draw(Image(decorative: body, scale: 1).interpolation(.none), in: CGRect(x: (box.midX - w / 2).rounded(), y: (box.maxY - h - bob).rounded(), width: w, height: h))
        }
        func pixelBox(_ r: CGRect, _ s: CGFloat) { c.fill(PixelBox(s: s).path(in: r), with: .color(Color(inkC))); c.fill(PixelBox(s: s).path(in: r.insetBy(dx: s * 0.75, dy: s * 0.75)), with: .color(.white)) }
        if busy && !writing {
            let b = CGRect(x: box.maxX - 18, y: 14, width: 66, height: 38)
            pixelBox(b, 4); pixelBox(CGRect(x: b.minX - 8, y: b.maxY + 2, width: 14, height: 12), 2)
            for i in 0..<3 { c.fill(Path(CGRect(x: b.minX + 16 + CGFloat(i) * 13, y: b.minY + 15 - max(0, sin(time * 6 - Double(i) * 0.9)) * 6, width: 8, height: 8)), with: .color(Color(red))) }
        }
        if love > 0 {
            for i in 0..<9 {
                let life = 2.6 - love - Double(i) * 0.12
                if life > 0 && life < 2, let h = Props.image("heart") { c.draw(Image(decorative: h, scale: 1).interpolation(.none), in: CGRect(x: box.minX + 30 + hash(i, 21) * 130 + sin(time * 3 + Double(i)) * 5, y: box.minY + 80 - life * 62, width: CGFloat(h.width) * 3, height: CGFloat(h.height) * 3)) }
            }
        }
    }

    // MARK: the conversation

    private var talk: some View {
        let lines = chat.with(pet.id), waiting = busy && lines.last?.hers == true
        return ScrollViewReader { to in
            ScrollView {
                VStack(alignment: .leading, spacing: 14) {
                    bubble(ChatLine(hers: false, text: ChatBook.hello(pet.id)))
                    ForEach(lines) { bubble($0) }
                    if lines.isEmpty {
                        Text("Anything at all. Or try one of these:").font(.system(size: 13, weight: .semibold)).foregroundColor(Color(softC)).padding(.leading, 54)
                        ForEach(ChatBook.starters(pet.id), id: \.self) { s in
                            Button { send(s) } label: {
                                HStack(spacing: 10) { Paw(size: 2); Text(s).font(.system(size: 15, weight: .bold)).foregroundColor(Color(crimson)) }
                                    .padding(.horizontal, 15).padding(.vertical, 10).pixelBox(white, crimson).contentShape(Rectangle())
                            }.buttonStyle(.plain).padding(.leading, 54)
                        }
                    }
                    if waiting {
                        // Paw prints walking along while they think.
                        TimelineView(.animation(minimumInterval: 1 / 15)) { t in
                            Canvas { c, _ in
                                let time = t.date.timeIntervalSinceReferenceDate
                                for i in 0..<5 { let at = (time * 3).truncatingRemainder(dividingBy: 6) - Double(i); if at > 0 { Paw.draw(c, CGFloat(i) * 30, i % 2 == 0 ? 2 : 12, 3, Color(accent.mix(inkC, 0.35)).opacity(max(0.2, 1 - at / 6))) } }
                            }
                        }.frame(width: 180, height: 34).padding(.leading, 60)
                    }
                    Color.clear.frame(height: 1).id("end")
                }.padding(18).frame(maxWidth: .infinity, alignment: .leading)
            }
            .onChange(of: lines.last?.text) { _ in to.scrollTo("end", anchor: .bottom) }
            .onChange(of: lines.count) { _ in to.scrollTo("end", anchor: .bottom) }
            .onChange(of: pet.id) { _ in DispatchQueue.main.async { to.scrollTo("end", anchor: .bottom) } }
            .onAppear { to.scrollTo("end", anchor: .bottom) }
        }
    }

    private func bubble(_ l: ChatLine) -> some View {
        let line = l.hers ? crimson : l.failed ? RGB(214, 160, 70) : accent.mix(inkC, 0.45), fill = l.hers ? red : l.failed ? RGB(255, 240, 214) : accent.mix(white, 0.62)
        return HStack(alignment: .bottom, spacing: 12) {
            if l.hers { Spacer(minLength: 90) } else { face(pet, 40).pixelBox(accent, line, s: 3) }
            Text(l.text).font(.system(size: 15)).foregroundColor(l.hers ? .white : Color(inkC)).lineSpacing(2).textSelection(.enabled).fixedSize(horizontal: false, vertical: true)
                .padding(.horizontal, 17).padding(.vertical, 12).pixelBox(fill, line)
                .background(alignment: l.hers ? .bottomTrailing : .bottomLeading) { Rectangle().fill(Color(line)).frame(width: 12, height: 12).offset(x: l.hers ? 8 : -8, y: -12) }
            if !l.hers { Spacer(minLength: 60) }
        }
    }

    private var input: some View {
        HStack(spacing: 12) {
            TextField("Ask \(pet.name) anything…", text: $said, axis: .vertical).textFieldStyle(.plain).font(.system(size: 15)).lineLimit(1...4).focused($typing)
                .onSubmit { send(said) }.padding(.horizontal, 18).padding(.vertical, 14).frame(minHeight: 50).pixelBox(white, crimson)
            let can = chat.who != nil || !said.trimmingCharacters(in: .whitespacesAndNewlines).isEmpty
            Button { if chat.who != nil { chat.stop() } else { send(said) } } label: {
                Group { if chat.who != nil { Rectangle().fill(.white).frame(width: 16, height: 16) } else { Paw(size: 4, color: white) } }
                    .frame(width: 54, height: 50).pixelBox(can ? RGB(200, 30, 50) : RGB(222, 170, 174), can ? dark : RGB(200, 140, 146)).contentShape(Rectangle())
            }.buttonStyle(.plain).disabled(!can).help(chat.who != nil ? "Stop" : "Send")
        }.padding(14).background(Color(accent.mix(white, 0.4)))
    }

    private func send(_ text: String) {
        let t = text.trimmingCharacters(in: .whitespacesAndNewlines)
        guard !t.isEmpty, chat.who == nil, chat.key != nil else { return }
        let low = t.lowercased()
        if ["thank", "love you", "love u", "good boy", "good girl", "cute", "<3"].contains(where: low.contains) { loveUntil = Date().addingTimeInterval(2.6) }
        said = ""; typing = true
        chat.ask(pet.id, t)
    }

    // MARK: the key

    private var keyCard: some View {
        VStack(alignment: .leading, spacing: 14) {
            Text(changingKey ? "Your DeepSeek key" : "Give everyone a voice!").font(.system(size: 26, weight: .heavy)).foregroundColor(Color(crimson))
            Text(changingKey ? "It's saved in this Mac's Keychain. Paste a new one to swap it, or remove it." : "\(pet.name) and all the others can answer anything you ask. They just need a key from DeepSeek, the service that does the thinking.")
                .font(.system(size: 15)).fixedSize(horizontal: false, vertical: true)
            Text("Paste the key here").font(.system(size: 13, weight: .bold)).foregroundColor(Color(softC)).padding(.top, 8)
            SecureField("", text: $keyText).textFieldStyle(.plain).font(.system(size: 15)).onSubmit(saveKey).padding(.horizontal, 14).padding(.vertical, 12).pixelBox(page, RGB(150, 90, 90))
            Text(keyMessage ?? " ").font(.system(size: 13, weight: .semibold)).foregroundColor(Color(red)).fixedSize(horizontal: false, vertical: true)
            HStack(spacing: 10) {
                button(checking ? "Checking…" : "Save the key", true, saveKey)
                if changingKey {
                    button("Remove it", false) { KeyVault.remove(); chat.useKey(nil); changingKey = false }
                    button("Back", false) { changingKey = false; keyMessage = nil }
                } else { button("Get one at DeepSeek", false) { NSWorkspace.shared.open(URL(string: "https://platform.deepseek.com/api_keys")!) } }
            }
            Text("What you type in the chat goes to DeepSeek to be answered. Chats aren't kept after you quit the app.").font(.system(size: 12)).foregroundColor(Color(softC)).fixedSize(horizontal: false, vertical: true)
        }
        .padding(34).pixelBox(white, crimson, s: 5).padding(32).frame(maxHeight: .infinity, alignment: .top)
    }
    private func button(_ t: String, _ main: Bool, _ act: @escaping () -> Void) -> some View {
        Button(action: act) { Text(t).font(.system(size: 15, weight: .bold)).foregroundColor(main ? .white : Color(inkC)).padding(.horizontal, 18).padding(.vertical, 12).pixelBox(main ? RGB(200, 30, 50) : RGB(236, 220, 214), main ? dark : RGB(150, 90, 90)).contentShape(Rectangle()) }.buttonStyle(.plain)
    }
    private func saveKey() {
        guard !checking else { return }
        guard let k = KeyVault.clean(keyText) else { keyMessage = "That doesn't look like a DeepSeek key. They start with sk- and have no spaces."; return }
        checking = true; keyMessage = nil
        Task {
            let problem = await PetChat.check(k)
            checking = false
            if let p = problem { keyMessage = p; return }
            guard KeyVault.save(k) else { keyMessage = "I couldn't save it in the Keychain. Try again?"; return }
            keyText = ""; changingKey = false; loveUntil = Date().addingTimeInterval(2.6); chat.useKey(k)
        }
    }
}

extension AppModel {
    /// The chat window, with this one (or whoever she talked to last).
    func showChat(_ id: String?) {
        if let i = id { chatWith = i } else if Roster.find(chatWith) == nil { chatWith = out.first ?? selected }
        MainActor.assumeIsolated { chat.loadKey() }
        if chatWindow == nil {
            let w = NSWindow(contentRect: NSRect(x: 0, y: 0, width: 720, height: 740), styleMask: [.titled, .closable, .miniaturizable], backing: .buffered, defer: false)
            w.title = "Chat"; w.isReleasedWhenClosed = false; w.appearance = NSAppearance(named: .aqua)
            w.contentView = NSHostingView(rootView: ChatView(chat: chat, app: self))
            w.center()
            chatWindow = w
        }
        NSApp.activate(ignoringOtherApps: true)
        chatWindow?.makeKeyAndOrderFront(nil)
    }
    @objc func menuChat(_ s: NSMenuItem) { showChat(s.representedObject as? String) }
}
