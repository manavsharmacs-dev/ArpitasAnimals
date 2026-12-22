import AppKit

// The other worlds beside the beach: the Arctic, under the northern lights, to the left, a cherry blossom garden to the right. Everyone travels
// together (the arrows in the control bar), and each world has its own land, shore, water and fish. Her cottage, Club Arpita and
// the seabed decorations stay on the beach. The Windows app has the same in src/App/Places.cs and src/Core/Places.cs.

enum WorldPlace: String, CaseIterable {
    case arctic, beach, garden
    var title: String { ["arctic": "the Arctic", "beach": "the beach", "garden": "the cherry blossom garden"][rawValue]! }
    /// The world to the left (-1) or right (+1) of this one.
    func next(_ dir: Int) -> WorldPlace? { let all = WorldPlace.allCases, i = all.firstIndex(of: self)! + dir; return all.indices.contains(i) ? all[i] : nil }
    var snows: Bool { true }
    /// Light snow is always falling there.
    var alwaysSnowing: Bool { self == .arctic }
}

/// What a world's land and water are made of.
struct PlaceLook {
    var grass: [RGB], bush: [RGB], flowers: [RGB], shore: [RGB]      // shore: light, mid, wet
    var sea: [(Double, RGB)], bed: (RGB, RGB), far: RGB, beam: Double
    var top: (RGB, RGB), tint: CGColor, weed: [RGB], fish: [(RGB, RGB)]      // fish: body, markings
    static func of(_ p: WorldPlace) -> PlaceLook {
        switch p {
        case .beach:
            return PlaceLook(grass: [RGB(38, 84, 44), RGB(138, 190, 84), RGB(108, 168, 72), RGB(86, 146, 62)], bush: [RGB(126, 184, 86), RGB(86, 146, 66), RGB(58, 112, 54)],
                             flowers: [RGB(255, 255, 255), RGB(255, 160, 188), RGB(255, 214, 92), RGB(190, 150, 236)], shore: [RGB(244, 220, 160), RGB(230, 200, 138), RGB(196, 160, 104)],
                             sea: [(0, RGB(86, 196, 214)), (0.14, RGB(54, 166, 200)), (0.45, RGB(30, 116, 170)), (0.8, RGB(18, 76, 132)), (1, RGB(14, 58, 108))], bed: (RGB(214, 196, 146), RGB(236, 224, 178)), far: RGB(30, 92, 132), beam: 0.17,
                             top: (RGB(96, 204, 218), RGB(120, 218, 226)), tint: CGColor(srgbRed: 0.2, green: 0.66, blue: 0.76, alpha: 1), weed: [RGB(20, 78, 66), RGB(38, 130, 84), RGB(96, 184, 104)],
                             fish: [(RGB(255, 170, 70), RGB(255, 255, 255)), (RGB(250, 226, 96), RGB(255, 255, 255)), (RGB(130, 214, 236), RGB(255, 255, 255)), (RGB(244, 130, 160), RGB(255, 255, 255))])
        case .arctic:
            // A dark, icy sea along the edge of the ice.
            return PlaceLook(grass: [RGB(160, 182, 214), RGB(255, 255, 255), RGB(236, 244, 252), RGB(214, 228, 244)], bush: [RGB(44, 84, 70), RGB(30, 64, 56), RGB(20, 46, 42)],
                             flowers: [RGB(255, 255, 255), RGB(214, 228, 244), RGB(190, 208, 232), RGB(236, 244, 252)], shore: [RGB(196, 232, 248), RGB(160, 212, 238), RGB(124, 186, 224)],
                             sea: [(0, RGB(150, 206, 226)), (0.14, RGB(96, 164, 204)), (0.45, RGB(56, 112, 166)), (0.8, RGB(30, 70, 124)), (1, RGB(18, 44, 88))], bed: (RGB(120, 128, 140), RGB(160, 170, 184)), far: RGB(30, 64, 110), beam: 0.14,
                             top: (RGB(150, 206, 226), RGB(178, 224, 238)), tint: CGColor(srgbRed: 0.36, green: 0.6, blue: 0.76, alpha: 1), weed: [RGB(40, 56, 36), RGB(86, 100, 48), RGB(134, 140, 70)],
                             fish: [(RGB(176, 190, 200), RGB(246, 130, 100)), (RGB(130, 140, 110), RGB(200, 210, 170)), (RGB(110, 150, 200), RGB(230, 240, 255)), (RGB(196, 206, 214), RGB(246, 150, 120))])
        case .garden:
            // A clear jade koi pond with a pebble edge.
            return PlaceLook(grass: [RGB(46, 98, 54), RGB(156, 206, 108), RGB(126, 186, 92), RGB(100, 162, 78)], bush: [RGB(110, 170, 92), RGB(70, 132, 74), RGB(44, 96, 58)],
                             flowers: [RGB(255, 190, 210), RGB(255, 150, 186), RGB(255, 255, 255), RGB(186, 160, 236)], shore: [RGB(214, 212, 204), RGB(186, 184, 176), RGB(150, 150, 146)],
                             sea: [(0, RGB(110, 206, 184)), (0.14, RGB(76, 178, 162)), (0.45, RGB(46, 136, 132)), (0.8, RGB(28, 96, 104)), (1, RGB(20, 72, 86))], bed: (RGB(170, 168, 156), RGB(204, 202, 190)), far: RGB(34, 104, 110), beam: 0.2,
                             top: (RGB(112, 208, 188), RGB(138, 222, 202)), tint: CGColor(srgbRed: 0.26, green: 0.66, blue: 0.6, alpha: 1), weed: [RGB(26, 86, 58), RGB(52, 140, 80), RGB(120, 196, 110)],
                             fish: [(RGB(255, 140, 40), RGB(255, 255, 255)), (RGB(255, 255, 255), RGB(230, 60, 50)), (RGB(255, 200, 60), RGB(255, 150, 40)), (RGB(250, 250, 250), RGB(40, 40, 50))])
        }
    }
}

extension Scenery {
    /// On the riverbed or the bottom of the pond.
    static func paintBed(_ c: PixelCanvas, _ place: WorldPlace, _ w: Int, _ h: Int, bedH: Int) {
        switch place {
        case .beach: break
        case .arctic:
            // Blue-grey boulders and chunks of sunken ice.
            for i in 0..<(w / 40) {
                let x = Int((Double(i) + hash(i, 380)) * 40), y = h - bedH + 10 + Int(hash(i, 381) * 16), r = 3 + Int(hash(i, 382) * 6)
                if hash(i, 383) < 0.7 { c.blob(x, y, r, r * 2 / 3, RGB(140, 150, 166), RGB(104, 114, 132), RGB(76, 84, 104), RGB(44, 50, 70)) }
                else { c.blob(x, y, r, r / 2, RGB(230, 246, 255), RGB(180, 220, 240), RGB(130, 186, 222), RGB(90, 140, 190)) }
            }
        case .garden:
            // Round white and grey pebbles, and lotus stems rising.
            for i in 0..<(w / 9) {
                let x = Int(hash(i, 390) * Double(w)), y = h - bedH + 6 + Int(hash(i, 391) * Double(bedH - 10)), r = 1 + Int(hash(i, 392) * 3)
                let light = hash(i, 393) < 0.5
                c.blob(x, y, r + 1, r, light ? RGB(236, 234, 226) : RGB(170, 170, 166), light ? RGB(206, 204, 196) : RGB(140, 140, 138), light ? RGB(170, 168, 160) : RGB(110, 110, 110), RGB(90, 96, 96))
            }
            for i in 0..<(w / 90) {
                let x = Int((Double(i) + hash(i, 394)) * 90)
                for y in 0..<(h - bedH + 6) { c.set(x + Int(sin(Double(y) * 0.05 + Double(i)) * 2), y, RGB(70, 140, 90), 0.4 + 0.4 * Double(y) / Double(h)) }      // up to the pads on top
            }
        }
    }

    /// Lily pads and lotus flowers in the garden, ice floes in the Arctic, floating on the top of the water. Repeats every 64 pixels, like the top itself.
    static func paintPads(_ c: PixelCanvas, _ place: WorldPlace) {
        guard place != .beach else { return }
        if place == .arctic {
            for i in 0..<2 {
                let x0 = Int(hash(i, 403) * 44) + 10, y = 3 + Int(hash(i, 404) * Double(max(1, c.h - 8))), r = 7 + Int(hash(i, 405) * 4)
                for k in stride(from: 0, to: c.w, by: 64) { c.blob(k + x0, y, r, max(1, r / 4), RGB(255, 255, 255), RGB(236, 246, 252), RGB(190, 220, 240), RGB(120, 170, 210)) }
            }
            return
        }
        let pad = [RGB(60, 120, 56), RGB(90, 156, 70), RGB(36, 84, 40)]
        for i in 0..<(place == .garden ? 3 : 2) {
            let x0 = Int(hash(i, 400) * 50) + 6, y = 3 + Int(hash(i, 401) * Double(max(1, c.h - 8))), r = 4 + Int(hash(i, 402) * 2)
            for k in stride(from: 0, to: c.w, by: 64) {
                c.blob(k + x0, y, r, max(1, r / 3), pad[1], pad[0], pad[2], pad[2])
                c.set(k + x0 + r / 2, y, RGB(20, 40, 24))       // the notch
                if place == .garden && i == 0 { c.blob(k + x0 - 1, y - 2, 2, 1, RGB(255, 226, 236), RGB(250, 170, 200), RGB(220, 110, 150), RGB(160, 70, 100)) }
            }
        }
    }
}
