import SwiftUI

/// The character select screen: every animal as a card; click to meet them, bring them out or put them away
/// (up to 5 at once), pick their look, and give them things to do. Zorro and Bruno have their personality sliders here.
struct PickerView: View {
    @ObservedObject var app: AppModel
    @State private var tab: String
    @State private var traitsVersion = 0
    /// Which page is open: the animals, or the people (Arpita, and whoever joins her).
    @State private var people: Bool
    init(app: AppModel, tab: String = "About") { self.app = app; _tab = State(initialValue: tab); _people = State(initialValue: Roster.find(app.selected)?.isPerson ?? false) }

    // Every colour is written out (nothing follows the Mac's dark mode): the background is always cream,
    // so text in the system's dark-mode colours would be washed out.
    private let crimson = Color(red: 0.6, green: 0.09, blue: 0.16), red = Color(red: 0.8, green: 0.12, blue: 0.2)
    private let cream = Color(red: 1.0, green: 0.97, blue: 0.94), muted = Color(red: 0.92, green: 0.86, blue: 0.83)
    private let ink = Color(red: 0.24, green: 0.15, blue: 0.16), soft = Color(red: 0.45, green: 0.34, blue: 0.34)

    var body: some View {
        HStack(spacing: 0) {
            detail.frame(width: 350)
            Rectangle().fill(muted).frame(width: 1)
            VStack(alignment: .leading, spacing: 10) {
                HStack {
                    Text(people ? "Choose your people" : "Choose your animals").font(.system(size: 22, weight: .bold)).foregroundColor(crimson)
                    pill("Animals", on: !people) { people = false }
                    pill("People", on: people) { people = true }
                    Spacer()
                    pill(app.ocean.isActive ? "Close the island" : "Open the island", on: true) { app.menuOcean(nil) }
                    Text("\(app.out.count) out").font(.system(size: 13, weight: .semibold)).foregroundColor(soft)
                }
                HStack(spacing: 6) {
                    Text("Click someone to meet them. Double-click to bring them out or put them away.").foregroundColor(soft)
                    if !people { Button { app.selected = "arpita"; people = true } label: { Text("Looking for Arpita?").bold().underline().foregroundColor(crimson) }.buttonStyle(.plain) }
                }.font(.system(size: 12))
                if let m = app.message { Text(m).font(.system(size: 12, weight: .semibold)).foregroundColor(crimson) }
                ScrollView {
                    LazyVGrid(columns: Array(repeating: GridItem(.flexible(), spacing: 12), count: 4), spacing: 12) {
                        ForEach(page, id: \.id) { p in card(p) }
                        // Always at least four free places for whoever comes next (exactly four for people), and no ragged last row.
                        ForEach(0..<PickerView.openSlots(page.count, people), id: \.self) { _ in soonCard }
                    }.padding(.vertical, 4)
                }
                HStack {
                    pill("Put everyone away", on: false) { app.putEveryoneAway() }
                    Spacer()
                    Toggle("Keep animals on top of apps", isOn: Binding(get: { app.onTop }, set: { app.setOnTop($0) })).foregroundColor(ink).toggleStyle(.checkbox)
                }
            }
            .padding(18)
        }
        .background(cream)
        .foregroundColor(ink)
        .onChange(of: app.selected) { id in if let p = Roster.find(id) { people = p.isPerson } }
        .environment(\.colorScheme, .light)
        .frame(minWidth: 1000, minHeight: 680)
    }

    private var page: [PetInfo] { Roster.all.filter { $0.isPerson == people } }
    static func openSlots(_ n: Int, _ people: Bool) -> Int { people ? 4 : 4 + (4 - (n + 4) % 4) % 4 }

    private func pill(_ title: String, on: Bool, _ action: @escaping () -> Void) -> some View {
        Button(action: action) {
            Text(title).font(.system(size: 12, weight: .semibold)).foregroundColor(on ? .white : ink).lineLimit(1)
                .padding(.horizontal, 12).padding(.vertical, 6).background(Capsule().fill(on ? crimson : muted))
        }.buttonStyle(.plain)
    }

    /// Everyone at the same scale (`k` times their size on the island), so a duck never looks bigger than a Great Dane.
    private func portrait(_ p: PetInfo, _ set: SpriteSet, k: CGFloat) -> some View {
        let img = set.get("idle").frames.first
        return Group {
            if let img = img { Image(decorative: img, scale: 1).interpolation(.none).resizable() } else { Color.clear }
        }.frame(width: CGFloat(set.cellW) * p.scale * k, height: CGFloat(set.cellH) * p.scale * k)
    }

    private func card(_ p: PetInfo) -> some View {
        let isOut = app.isOut(p.id), sel = app.selected == p.id
        return VStack(spacing: 4) {
            ZStack(alignment: .topTrailing) {
                RoundedRectangle(cornerRadius: 10).fill(Color(p.accent))
                portrait(p, Art.get(p.id), k: p.isPerson ? 0.92 : 1.02).frame(maxWidth: .infinity, maxHeight: .infinity, alignment: .bottom).padding(.bottom, 2)
                if isOut {
                    Text("OUT").font(.system(size: 10, weight: .bold)).foregroundColor(.white)
                        .padding(.horizontal, 6).padding(.vertical, 2).background(Capsule().fill(Color(red: 0.27, green: 0.6, blue: 0.3))).padding(6)
                }
            }.frame(height: 106).clipShape(RoundedRectangle(cornerRadius: 10))
            Text(p.name).font(.system(size: 14, weight: .bold)).foregroundColor(ink)
        }
        .padding(8)
        .background(RoundedRectangle(cornerRadius: 14).fill(Color.white))
        .overlay(RoundedRectangle(cornerRadius: 14).stroke(sel ? red : muted, lineWidth: sel ? 3 : 1.5))
        .contentShape(Rectangle())
        .onTapGesture(count: 2) { app.selected = p.id; app.toggle(p.id) }
        .onTapGesture { app.selected = p.id }
    }

    private var soonCard: some View {
        VStack(spacing: 4) {
            ZStack { RoundedRectangle(cornerRadius: 10).fill(muted.opacity(0.5)); Text("?").font(.system(size: 38, weight: .heavy)).foregroundColor(soft.opacity(0.45)) }.frame(height: 106)
            Text("Coming soon").font(.system(size: 12, weight: .semibold)).foregroundColor(soft.opacity(0.8))
        }
        .padding(8)
        .background(RoundedRectangle(cornerRadius: 14).fill(Color.white.opacity(0.5)))
        .overlay(RoundedRectangle(cornerRadius: 14).stroke(muted, style: StrokeStyle(lineWidth: 1.5, dash: [5, 4])))
    }

    // MARK: the animal on the left

    private var detail: some View {
        let p = Roster.find(app.selected) ?? Roster.all.first!
        let isOut = app.isOut(p.id), dog = p.id == "zorro" || p.id == "bruno"
        let tabs = ["About", "Things to do"] + (dog ? ["Personality"] : []) + (p.isPerson ? [Wonders.hereName] : []) + ["Looks"]
        let now = tabs.contains(tab) ? tab : p.isPerson && ["In the pond", "In the Arctic", "In the garden", "On the beach"].contains(tab) ? Wonders.hereName : "About"
        return VStack(alignment: .leading, spacing: 9) {
            ZStack {
                RoundedRectangle(cornerRadius: 14).fill(Color(p.accent).opacity(0.7))
                portrait(p, Art.get(p.id), k: p.isPerson ? 1.36 : 1.5).frame(maxHeight: .infinity, alignment: .bottom).padding(.bottom, 4)
            }.frame(height: 158).clipShape(RoundedRectangle(cornerRadius: 14))
            HStack(alignment: .firstTextBaseline) {
                Text(p.name.uppercased()).font(.system(size: 28, weight: .heavy)).foregroundColor(crimson)
                Text(p.species).font(.system(size: 13)).foregroundColor(soft)
            }
            HStack(spacing: 5) { ForEach(tabs, id: \.self) { t in tabButton(t, on: t == now) } }
            Group {
                switch now {
                case "Things to do": doTab(p, isOut)
                case "Personality": traitsTab(p)
                case "Looks": looksTab(p)
                case Wonders.hereName:
                    VStack(alignment: .leading, spacing: 7) {
                        if !isOut { Text("Bring \(p.name) out first.").font(.system(size: 12)).foregroundColor(soft) }
                        buttons(p, isOut, Wonders.toDo())
                    }
                default: aboutTab(p, dog)
                }
            }
            Spacer(minLength: 0)
            Button { app.showChat(p.id) } label: {
                Text("Chat with \(p.name)").font(.system(size: 14, weight: .bold)).foregroundColor(crimson).frame(maxWidth: .infinity).padding(.vertical, 8)
                    .background(RoundedRectangle(cornerRadius: 10).stroke(crimson, lineWidth: 2)).contentShape(Rectangle())
            }.buttonStyle(.plain)
            Button(action: { app.toggle(p.id) }) {
                Text(isOut ? "Put away" : "▶  Bring out").font(.system(size: 16, weight: .bold)).foregroundColor(isOut ? ink : .white)
                    .frame(maxWidth: .infinity).padding(.vertical, 10).background(RoundedRectangle(cornerRadius: 10).fill(isOut ? muted : crimson))
            }.buttonStyle(.plain)
        }
        .padding(18)
    }

    private func tabButton(_ t: String, on: Bool) -> some View {
        Button { tab = t } label: {
            Text(t).font(.system(size: 11.5, weight: .bold)).foregroundColor(on ? .white : ink).lineLimit(1).fixedSize()
                .padding(.horizontal, 9).padding(.vertical, 5).background(Capsule().fill(on ? crimson : muted))
        }.buttonStyle(.plain)
    }

    private func aboutTab(_ p: PetInfo, _ dog: Bool) -> some View {
        VStack(alignment: .leading, spacing: 9) {
            Text(p.bio).font(.system(size: 13)).foregroundColor(ink).fixedSize(horizontal: false, vertical: true)
            ForEach(Array(["Energy", "Cuddles", "Mischief", "Chatty", "Sleepy"].enumerated()), id: \.offset) { i, name in
                HStack {
                    Text(name).font(.system(size: 12.5, weight: .bold)).foregroundColor(ink).frame(width: 70, alignment: .leading)
                    ForEach(0..<5, id: \.self) { k in
                        RoundedRectangle(cornerRadius: 3).fill(k < (i < p.stats.count ? p.stats[i] : 0) ? red : muted).frame(width: 30, height: 13)
                    }
                }
            }
            HStack {
                Text("Size").font(.system(size: 12.5, weight: .bold)).foregroundColor(ink)
                Slider(value: Binding(get: { app.size(p.id) }, set: { app.setSize(p.id, $0) }), in: 0.6...1.8, step: 0.1).tint(red)
                Text("\(Int((app.size(p.id) * 100).rounded()))%").font(.system(size: 12, weight: .semibold)).foregroundColor(ink).frame(width: 42)
            }
            if !dog && p.id != "arpita" {
                HStack(spacing: 5) {
                    Text("Talks").font(.system(size: 12.5, weight: .bold)).foregroundColor(ink).frame(width: 46, alignment: .leading)
                    ForEach(Personality.options, id: \.self) { o in pill(o, on: traitsVersion >= 0 && Personality.setting(p.id) == o) { Personality.set(p.id, o); traitsVersion += 1 } }
                }
            }
        }
    }

    private func doTab(_ p: PetInfo, _ isOut: Bool) -> some View {
        let _ = traitsVersion        // a button's title can change (Arpa's UFO switch)
        return VStack(alignment: .leading, spacing: 7) {
            if !isOut { Text("Bring \(p.name) out first.").font(.system(size: 12)).foregroundColor(soft) }
            else if !app.ocean.isActive { Text("Open the island first.").font(.system(size: 12)).foregroundColor(soft) }
            buttons(p, isOut, OceanWorldModel.actions(p.id))
            if p.id == "zorro" || p.id == "bruno" {
                Text("On the desktop: click to pet, double-click for \(p.id == "zorro" ? "belly rubs" : "scratches"), drag to pick him up. Fling his toys!")
                    .font(.system(size: 11)).foregroundColor(soft).fixedSize(horizontal: false, vertical: true)
            }
        }
    }

    private func buttons(_ p: PetInfo, _ isOut: Bool, _ all: [(key: String, title: String)]) -> some View {
            LazyVGrid(columns: [GridItem(.flexible(), spacing: 7), GridItem(.flexible(), spacing: 7)], spacing: 7) {
                ForEach(all, id: \.key) { a in
                    Button { app.ocean.act(p.id, a.key); traitsVersion += 1 } label: {
                        Text(a.title).font(.system(size: 12, weight: .semibold)).foregroundColor(ink).lineLimit(1).minimumScaleFactor(0.8)
                            .frame(maxWidth: .infinity).padding(.vertical, 8)
                            .background(RoundedRectangle(cornerRadius: 9).fill(Color(red: 1, green: 0.93, blue: 0.92)))
                            .overlay(RoundedRectangle(cornerRadius: 9).stroke(crimson.opacity(0.45), lineWidth: 1.2))
                    }.buttonStyle(.plain).disabled(!isOut || !app.ocean.isActive).opacity(isOut && app.ocean.isActive ? 1 : 0.45)
                }
            }
    }

    private func traitsTab(_ p: PetInfo) -> some View {
        VStack(alignment: .leading, spacing: 3) {
            ForEach(Trait.all, id: \.key) { t in
                HStack(spacing: 5) {
                    Text(t.title).font(.system(size: 11.5, weight: .bold)).foregroundColor(ink).frame(width: 84, alignment: .leading).lineLimit(1).minimumScaleFactor(0.85)
                    Text(t.lo).font(.system(size: 9.5)).foregroundColor(soft).frame(width: 60, alignment: .trailing).lineLimit(1).minimumScaleFactor(0.8)
                    Slider(value: Binding(get: { traitsVersion >= 0 ? Trait.value(p.id, t.key) : 0 }, set: { Trait.set(p.id, t.key, $0); traitsVersion += 1 }), in: 0...1).tint(red).controlSize(.mini)
                    Text(t.hi).font(.system(size: 9.5)).foregroundColor(soft).frame(width: 62, alignment: .leading).lineLimit(1).minimumScaleFactor(0.8)
                }.frame(height: 22)
            }
            pill("Reset to his real personality", on: false) { Trait.reset(p.id); traitsVersion += 1 }.padding(.top, 5)
        }
    }

    private func looksTab(_ p: PetInfo) -> some View {
        LazyVGrid(columns: Array(repeating: GridItem(.flexible(), spacing: 8), count: 3), spacing: 8) {
            ForEach(Art.skins(p.id), id: \.self) { s in
                let on = app.skin(p.id) == s
                Button { app.setSkin(p.id, s) } label: {
                    VStack(spacing: 3) {
                        // A person's picture has empty room at the sides for their arms: trim it, or the cards overlap.
                        portrait(p, Art.get(p.id, as: s), k: p.scale >= 2 ? 0.76 : 0.95).frame(width: p.isPerson ? 84 : nil).clipped()
                        Text(s == "default" ? (p.id == "teddy" ? "Spotted" : "Original") : Art.skinLabel(s)).font(.system(size: 10.5, weight: .bold)).foregroundColor(ink).lineLimit(1).minimumScaleFactor(0.7)
                    }.frame(maxWidth: .infinity).padding(6)
                    .background(RoundedRectangle(cornerRadius: 10).fill(Color.white))
                    .overlay(RoundedRectangle(cornerRadius: 10).stroke(on ? red : muted, lineWidth: on ? 3 : 1.5))
                    .contentShape(Rectangle())
                }.buttonStyle(.plain)
            }
        }
    }
}
