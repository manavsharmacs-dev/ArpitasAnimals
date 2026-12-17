import AppKit

/// Arpita herself. Every outfit and pose is made by tools/arpita_art.py from the drawings in mac/tools/arpita-art/, so her face, hair,
/// height and build are identical in all of them (the tool fails if they aren't). Don't load the drawings directly, and don't
/// paint on her here: change the tool instead.
enum ArpitaArt {
    /// Look name -> file name in art/arpita-fine/.
    static let files = ["default": "red-heart", "denim_tank": "denim-tank", "slate_hoodie": "slate-hoodie", "charcoal_hoodie": "charcoal-hoodie", "gray_sweats": "gray-sweats", "lavender_hoodie": "lavender-hoodie", "traditional": "traditional"]
    static let looks = ["default", "denim_tank", "slate_hoodie", "charcoal_hoodie", "gray_sweats", "lavender_hoodie", "traditional"]
    private static let clips: [(name: String, frames: Int, seconds: Double)] = [("idle", 10, 0.35), ("walk", 4, 0.15), ("pet", 2, 0.3), ("carry", 4, 0.15), ("love", 4, 0.07), ("laugh", 4, 0.14), ("swim", 4, 0.17), ("ride", 1, 0.3), ("saddle", 2, 0.3)]

    /// The pictures are 240×200 on a 60×50 canvas: as fine as Manav's, at the same size as always.
    static func make(_ skin: String) -> SpriteSet {
        let set = SpriteSet(), file = files[skin] ?? files["default"]!
        for c in clips {
            guard let strip = Art.png("art/arpita-fine/\(file)-\(c.name).png") else { continue }
            let w = strip.width / c.frames
            let frames = (0..<c.frames).compactMap { strip.cropping(to: CGRect(x: $0 * w, y: 0, width: w, height: strip.height)) }
            set.clips[c.name] = Clip(frames: frames, seconds: c.seconds)
            // The same body box in every outfit, so she stands and swims at the same height whatever she wears.
            set.bodies[c.name] = CGRect(x: 19, y: 2, width: 22, height: 46)
        }
        if let walk = set.clips["walk"] { set.clips["run"] = Clip(frames: walk.frames, seconds: 0.09); set.bodies["run"] = set.bodies["walk"] }
        return set
    }
}
