import AppKit

/// Manav (id "manny"). His pictures are made by tools/manav_art.py, twice as fine as this 120×112 canvas.
enum MannyArt {
    static let looks = ["default", "casual", "blue_zip", "black_zip"]
    private static let clips: [(String, Int, Double)] = [
        ("idle", 10, 0.35), ("walk", 4, 0.15), ("run", 4, 0.09),
        ("pet", 2, 0.3), ("hug", 1, 0.3), ("laugh", 4, 0.16), ("love", 2, 0.45), ("swim", 4, 0.17), ("ride", 1, 0.3)
    ]
    static func make(_ skin: String) -> SpriteSet {
        let set = SpriteSet()
        set.cellW = 120; set.cellH = 112; set.groundRow = 107; set.anchorX = 60
        let outfit = ["casual": "casual", "blue_zip": "blue-zip", "black_zip": "black-zip"][skin] ?? "kurta"
        for (name, count, seconds) in clips {
            guard let strip = Art.png("art/manny/\(outfit)-\(name).png") else { continue }
            let frames = (0..<count).compactMap {
                strip.cropping(to: CGRect(x: $0 * 240, y: 0, width: 240, height: 224))
            }
            if !frames.isEmpty {
                set.clips[name] = Clip(frames: frames, seconds: seconds)
                set.bodies[name] = CGRect(x: 41, y: 4, width: 38, height: 104)
            }
        }
        return set
    }
}
