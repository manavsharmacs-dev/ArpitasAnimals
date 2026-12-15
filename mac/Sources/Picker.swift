import SwiftUI

/// The character select screen: every animal as a card; click to bring them out or put them away
/// (up to 5 at once), pick their look, and read about them.
struct PickerView: View {
    @ObservedObject var app: AppModel
    private let crimson = Color(red: 0.6, green: 0.09, blue: 0.16)
    private let cream = Color(red: 1.0, green: 0.97, blue: 0.94)

    var body: some View {
        HStack(spacing: 0) {
            detail.frame(width: 330)
            Divider()
            VStack(alignment: .leading, spacing: 10) {
                HStack {
                    Text("Choose your animals").font(.system(size: 22, weight: .bold)).foregroundColor(crimson)
                    Spacer()
                    Button("Open Ocean World") { app.showOceanWorld() }.buttonStyle(.borderedProminent).tint(crimson)
                    Text("\(app.out.count) / \(AppModel.maxOut) out").font(.system(size: 13, weight: .semibold)).foregroundColor(.secondary)
                }
                Text("Click an animal to meet them. Double-click to bring them out or put them away.")
                    .font(.system(size: 12)).foregroundColor(.secondary)
                if let m = app.message { Text(m).font(.system(size: 12, weight: .semibold)).foregroundColor(crimson) }
                ScrollView {
                    LazyVGrid(columns: Array(repeating: GridItem(.flexible(), spacing: 12), count: 4), spacing: 12) {
                        ForEach(Roster.all, id: \.id) { p in card(p) }
                    }.padding(.vertical, 4)
                }
                HStack {
                    Button("Put everyone away") { app.putEveryoneAway() }
                    Spacer()
                    Toggle("Keep animals on top of apps", isOn: Binding(get: { app.onTop }, set: { app.setOnTop($0) }))
                }
            }
            .padding(18)
        }
        .background(cream)
        .frame(minWidth: 980, minHeight: 640)
    }

    private func portrait(_ id: String, size: CGFloat) -> some View {
        let set = Art.get(id)
        let img = set.get("idle").frames.first
        return Group {
            if let img = img {
                Image(decorative: img, scale: 1).interpolation(.none).resizable().aspectRatio(contentMode: .fit)
            } else { Color.clear }
        }.frame(width: size, height: size * 0.8)
    }

    private func card(_ p: PetInfo) -> some View {
        let isOut = app.isOut(p.id)
        let sel = app.selected == p.id
        return VStack(spacing: 4) {
            ZStack(alignment: .topTrailing) {
                RoundedRectangle(cornerRadius: 10).fill(Color(p.accent))
                portrait(p.id, size: 110).padding(6)
                if isOut {
                    Text("OUT").font(.system(size: 10, weight: .bold)).foregroundColor(.white)
                        .padding(.horizontal, 6).padding(.vertical, 2).background(Capsule().fill(Color.green)).padding(6)
                }
            }.frame(height: 96)
            Text(p.name).font(.system(size: 14, weight: .bold)).foregroundColor(Color(white: 0.25))
        }
        .padding(8)
        .background(RoundedRectangle(cornerRadius: 14).fill(Color.white))
        .overlay(RoundedRectangle(cornerRadius: 14).stroke(sel ? Color.red : Color(white: 0.75), lineWidth: sel ? 3 : 1.5))
        .contentShape(Rectangle())
        .onTapGesture(count: 2) { app.selected = p.id; app.toggle(p.id) }
        .onTapGesture { app.selected = p.id }
    }

    private var detail: some View {
        let p = Roster.find(app.selected) ?? Roster.all.first!
        let isOut = app.isOut(p.id)
        let skins = Art.skins(p.id)
        return VStack(alignment: .leading, spacing: 10) {
            ZStack {
                RoundedRectangle(cornerRadius: 14).fill(Color(red: 0.86, green: 0.93, blue: 0.98))
                portrait(p.id, size: 220)
            }.frame(height: 200)
            Text(p.name.uppercased()).font(.system(size: 30, weight: .heavy)).foregroundColor(crimson)
            Text(p.species).font(.system(size: 14)).foregroundColor(.secondary)
            Text(p.bio).font(.system(size: 13)).fixedSize(horizontal: false, vertical: true)
            ForEach(Array(["Energy", "Cuddles", "Mischief", "Chatty", "Sleepy"].enumerated()), id: \.offset) { i, name in
                HStack {
                    Text(name).font(.system(size: 12, weight: .semibold)).frame(width: 70, alignment: .leading)
                    ForEach(0..<5, id: \.self) { k in
                        RoundedRectangle(cornerRadius: 3).fill(k < (i < p.stats.count ? p.stats[i] : 0) ? Color.red : Color(white: 0.88)).frame(width: 28, height: 12)
                    }
                }
            }
            if skins.count > 1 {
                Picker("Look", selection: Binding(get: { app.skin(p.id) }, set: { app.setSkin(p.id, $0) })) {
                    ForEach(skins, id: \.self) { Text(Art.skinLabel($0)).tag($0) }
                }.pickerStyle(.menu)
            }
            VStack(alignment: .leading, spacing: 4) {
                HStack { Text("Size"); Spacer(); Text("\(Int(app.size(p.id) * 100))%") }
                    .font(.system(size: 12, weight: .semibold))
                Slider(value: Binding(get: { app.size(p.id) }, set: { app.setSize(p.id, $0) }), in: 0.6...1.8, step: 0.1)
            }
            Spacer()
            Button(action: { app.toggle(p.id) }) {
                Text(isOut ? "Put away" : "▶  Bring out").font(.system(size: 16, weight: .bold)).frame(maxWidth: .infinity).padding(.vertical, 8)
            }
            .buttonStyle(.borderedProminent).tint(isOut ? .gray : crimson)
        }
        .padding(18)
    }
}
