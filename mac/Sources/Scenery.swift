import AppKit

// Pixel-art scenery for the world: painted once into small bitmaps, then the graphics card moves them.
// One scenery pixel is 2 points, the same size as the animals' pixels.

let scenePx: CGFloat = 2

struct RGB {
    var r: Double, g: Double, b: Double
    init(_ r: Double, _ g: Double, _ b: Double) { self.r = r; self.g = g; self.b = b }
    func mix(_ o: RGB, _ t: Double) -> RGB { RGB(r + (o.r - r) * t, g + (o.g - g) * t, b + (o.b - b) * t) }
}

/// A little RGBA canvas, y down.
final class PixelCanvas {
    let w: Int, h: Int
    private var px: [UInt8]
    init(_ w: Int, _ h: Int) { self.w = max(1, w); self.h = max(1, h); px = [UInt8](repeating: 0, count: max(1, w) * max(1, h) * 4) }

    func set(_ x: Int, _ y: Int, _ c: RGB, _ a: Double = 1) {
        guard x >= 0, y >= 0, x < w, y < h else { return }
        let i = (y * w + x) * 4, k = 1 - a
        px[i] = UInt8(clamp(c.r * a + Double(px[i]) * k, 0, 255))
        px[i + 1] = UInt8(clamp(c.g * a + Double(px[i + 1]) * k, 0, 255))
        px[i + 2] = UInt8(clamp(c.b * a + Double(px[i + 2]) * k, 0, 255))
        px[i + 3] = UInt8(clamp(255 * a + Double(px[i + 3]) * k, 0, 255))
    }
    func rect(_ x: Int, _ y: Int, _ rw: Int, _ rh: Int, _ c: RGB, _ a: Double = 1) {
        guard rw > 0, rh > 0 else { return }
        for yy in y..<(y + rh) { for xx in x..<(x + rw) { set(xx, yy, c, a) } }
    }
    func solid(_ x: Int, _ y: Int) -> Bool { x >= 0 && y >= 0 && x < w && y < h && px[(y * w + x) * 4 + 3] > 200 }

    /// A shaded blob: light on top, dark below, with an outline.
    func blob(_ cx: Int, _ cy: Int, _ rx: Int, _ ry: Int, _ light: RGB, _ mid: RGB, _ dark: RGB, _ line: RGB) {
        for y in -ry - 1...ry + 1 {
            for x in -rx - 1...rx + 1 {
                let d = pow(Double(x) / (Double(rx) + 0.5), 2) + pow(Double(y) / (Double(ry) + 0.5), 2)
                let o = pow(Double(x) / (Double(rx) + 1.5), 2) + pow(Double(y) / (Double(ry) + 1.5), 2)
                if d <= 1 {
                    let v = Double(y) / Double(max(1, ry)) + Double(x) / Double(max(1, rx)) * 0.35 + (hash(cx + x, cy + y) - 0.5) * 0.35
                    set(cx + x, cy + y, v < -0.35 ? light : v < 0.4 ? mid : dark)
                } else if o <= 1 { set(cx + x, cy + y, line) }
            }
        }
    }

    func image() -> CGImage {
        let data = Data(px) as CFData
        return CGImage(width: w, height: h, bitsPerComponent: 8, bitsPerPixel: 32, bytesPerRow: w * 4,
                       space: CGColorSpace(name: CGColorSpace.sRGB)!, bitmapInfo: CGBitmapInfo(rawValue: CGImageAlphaInfo.premultipliedLast.rawValue),
                       provider: CGDataProvider(data: data)!, decode: nil, shouldInterpolate: false, intent: .defaultIntent)!
    }
}

/// Repeatable "random" in 0..<1, so the scenery looks the same every time.
func hash(_ a: Int, _ b: Int = 0) -> Double {
    var n = UInt64(bitPattern: Int64(a &* 374_761_393 &+ b &* 668_265_263 &+ 1_274_126_177))
    n = (n ^ (n >> 13)) &* 1_274_126_177
    n = n ^ (n >> 16)
    return Double(n % 10_007) / 10_007
}

/// Smooth 1-D noise in 0..<1.
func noise(_ x: Double, _ seed: Int) -> Double {
    let i = Int(x.rounded(.down)), f = x - x.rounded(.down), s = f * f * (3 - 2 * f)
    return hash(i, seed) * (1 - s) + hash(i + 1, seed) * s
}

private let bayer: [Double] = [0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5].map { ($0 + 0.5) / 16 }

enum Scenery {
    // MARK: the land

    /// Points of land above the waterline, below it (the shore slopes under the water), and room for trees.
    static let landAbove: CGFloat = 116, landBelow: CGFloat = 28, treeRoom: CGFloat = 104

    /// `snow`: 0 (none) to 3 (deep), settling on the grass, bushes and palms.
    static func land(width: CGFloat, snow: Int = 0, look: SeasonLook = .plain, place: WorldPlace = .beach) -> CGImage {
        let white = RGB(255, 255, 255), cold = RGB(222, 235, 248)
        let w = Int(width / scenePx) + 1
        let sky = Int(treeRoom / scenePx), shoreRow = sky + Int(landAbove / scenePx)
        let c = PixelCanvas(w, shoreRow + Int(landBelow / scenePx))
        let here = PlaceLook.of(place), beachy = place == .beach        // the seasons colour the beach; the other worlds keep their own look
        if !beachy, let pic = Art.png("art/places/\(place.rawValue)-land.png"), let p = Pixels(pic) { return painted(c, p, snow: snow, sky: sky) }
        let grass = (beachy ? look.grass : nil) ?? here.grass, edge = grass[0], g1 = grass[1], g2 = grass[2], g3 = grass[3]
        let bush = (beachy ? look.bush : nil) ?? here.bush
        let s1 = here.shore[0], s2 = here.shore[1], wet = here.shore[2]

        func top(_ x: Int) -> Int { sky + 2 + Int(noise(Double(x) / 46, 1) * 6 + noise(Double(x) / 11, 2) * 2) }
        func beach(_ x: Int) -> Int { shoreRow - 17 + Int(noise(Double(x) / 38, 3) * 7 + noise(Double(x) / 9, 4) * 2) }

        // Trees and bushes along the back, behind the animals.
        if beachy { for (i, f) in [0.055, 0.93].enumerated() { palm(c, Int(Double(w) * f), top(Int(Double(w) * f)) + 5, lean: i == 0 ? 1 : -1) } }
        for i in 0..<(beachy ? 9 : 0) {
            let x = Int((Double(i) + 0.25 + hash(i, 7) * 0.5) / 9 * Double(w)), r = 6 + Int(hash(i, 8) * 5)
            c.blob(x, top(x) - 1, r, r * 2 / 3, bush[0], bush[1], bush[2], edge)
            c.blob(x + r, top(x) + 1, r * 2 / 3, r / 2, bush[0], bush[1], bush[2], edge)
        }

        for x in 0..<w {
            let t = top(x), b = beach(x)
            for y in t..<c.h {
                if y < b {
                    let depth = Double(y - t) / Double(max(1, b - t))
                    let v = noise(Double(x) / 17 + Double(y) / 5, 20 + y / 4) + (hash(x, y) - 0.5) * 0.25 + depth * 0.25
                    var k = y == t ? edge : y == t + 1 ? g1 : v > 0.78 ? g1 : v > 0.36 ? g2 : g3
                    if snow > 0 && y > t {
                        let drift = noise(Double(x) / 23 + Double(y) / 7, 60 + y / 5) + (hash(x, y + 99) - 0.5) * 0.3, s = Double(snow) * 0.24
                        if drift > 1 - s { k = drift > 1.12 - s ? white : cold }
                    }
                    c.set(x, y, k)
                } else if y < b + 2 {
                    c.set(x, y, y == b ? g3 : s1)
                } else {
                    let damp = y > shoreRow - 5 + Int(noise(Double(x) / 24, 5) * 3)
                    c.set(x, y, damp ? wet : hash(x, y) > 0.93 ? wet : noise(Double(x) / 13, 30 + y / 3) > 0.6 ? s1 : s2)
                }
            }
            // Blades along the back edge and the beach edge.
            if hash(x, 11) > 0.72 { c.set(x, t - 1, edge); if hash(x, 12) > 0.6 { c.set(x, t - 2, edge) } }
            if hash(x, 13) > 0.7 { c.set(x, b + 1, g3) }
        }
        // Tufts, flowers, pebbles and shells.
        let petals = (beachy ? look.flowers : nil) ?? here.flowers
        let blooms = !beachy ? 0.45 : look.base == "spring" ? 0.65 : look.base == "autumn" || look.id == "holi" ? 0.5 : 0.3
        for i in 0..<(w / 9) {
            let x = Int(hash(i, 40) * Double(w)), t = top(x) + 6, b = beach(x) - 3
            guard b > t else { continue }
            let y = t + Int(hash(i, 41) * Double(b - t))
            if hash(i, 42) < blooms && snow < 2 {
                let p = petals[Int(hash(i, 43) * Double(petals.count)) % petals.count]
                c.set(x, y + 1, p); c.set(x - 1, y, p); c.set(x + 1, y, p); c.set(x, y - 1, p); c.set(x, y, RGB(250, 190, 60)); c.set(x, y + 2, edge)
            } else { c.set(x, y, edge); c.set(x, y - 1, g3); c.set(x - 1, y - 1, edge); c.set(x + 1, y - 2, edge); c.set(x + 1, y - 1, g3) }
        }
        for i in 0..<(beachy ? w / 60 : 0) {
            let x = Int(hash(i, 50) * Double(w)), y = shoreRow - 9 + Int(hash(i, 51) * 4)
            if hash(i, 52) < 0.5 { c.blob(x, y, 2 + Int(hash(i, 53) * 2), 1, RGB(214, 212, 206), RGB(172, 170, 168), RGB(130, 128, 130), RGB(86, 82, 86)) }
            else { c.rect(x, y, 3, 1, RGB(255, 190, 180)); c.set(x + 1, y - 1, RGB(255, 214, 204)); c.rect(x, y + 1, 3, 1, RGB(206, 130, 126)) }
        }
        if snow > 0 {
            // A white cap along every top edge: the back of the grass, the bushes, the palms.
            for x in 0..<w {
                var y = 1
                while y < sky + 14 {
                    if c.solid(x, y) && !c.solid(x, y - 1) { for k in 0..<snow where c.solid(x, y + k) { c.set(x, y + k, k == snow - 1 && snow > 1 ? cold : white) }; y += 4 }
                    y += 1
                }
            }
        }
        // What's lying about at this time of year: pumpkins, diyas, snowmen (homes/out_<id>.png, 30 x 30 each).
        if beachy, !look.id.isEmpty, let strip = Art.png("art/homes/out_\(look.id).png"), let p = Pixels(strip) {
            bigTrees(c, w, look.id, top, beach)
            let kinds = p.w / 30, n = max(3, w / 64)
            for i in 0..<n {
                let x = Int((Double(i) + 0.2 + hash(i, 70) * 0.6) / Double(n) * Double(w)), foot = top(x) + 10 + Int(hash(i, 71) * Double(max(1, beach(x) - top(x) - 12))), k = i % kinds * 30
                if abs(Double(x) - 0.2 * Double(w)) < 78 { continue }      // her cottage stands here
                for yy in 0..<30 { for xx in 0..<30 {
                    let q = (yy * p.w + k + xx) * 4, a = Double(p.px[q + 3]) / 255
                    if a > 0 { c.set(x - 15 + xx, foot - 29 + yy, RGB(Double(p.px[q]) / a, Double(p.px[q + 1]) / a, Double(p.px[q + 2]) / a), a) }
                } }
            }
        }
        return c.image()
    }

    /// The other worlds' land is painted (tools/place_art.py): repeated across the screen, with the snow settling on it.
    private static func painted(_ c: PixelCanvas, _ p: Pixels, snow: Int, sky: Int) -> CGImage {
        let white = RGB(255, 255, 255), cold = RGB(222, 235, 248)
        for y in 0..<min(c.h, p.h) { for x in 0..<c.w {
            let i = (y * p.w + x % p.w) * 4, a = Double(p.px[i + 3]) / 255
            if a > 0 { c.set(x, y, RGB(Double(p.px[i]) / a, Double(p.px[i + 1]) / a, Double(p.px[i + 2]) / a), a) }
        } }
        if snow > 0 {
            for x in 0..<c.w {
                var y = 1
                while y < sky + 14 {
                    if c.solid(x, y) && !c.solid(x, y - 1) { for k in 0..<snow where c.solid(x, y + k) { c.set(x, y + k, k == snow - 1 && snow > 1 ? cold : white) }; y += 4 }
                    y += 1
                }
            }
        }
        return c.image()
    }

    /// Christmas trees (and snowy firs in winter), taller than anybody (homes/tree_<id>.png).
    private static func bigTrees(_ c: PixelCanvas, _ w: Int, _ id: String, _ top: (Int) -> Int, _ beach: (Int) -> Int) {
        guard let pic = Art.png("art/homes/tree_\(id).png"), let t = Pixels(pic) else { return }
        for at in [0.385, 0.62, 0.9] {
            let x = Int(at * Double(w)), foot = min(max(t.h - 1, top(x) + 10), beach(x) - 3)
            for yy in 0..<t.h { for xx in 0..<t.w {
                let q = (yy * t.w + xx) * 4, a = Double(t.px[q + 3]) / 255
                if a > 0 { c.set(x - t.w / 2 + xx, foot - t.h + 1 + yy, RGB(Double(t.px[q]) / a, Double(t.px[q + 1]) / a, Double(t.px[q + 2]) / a), a) }
            } }
        }
    }

    /// Part of one of the painted strips in places/ (the koi, the whales).
    static func cell(_ name: String, _ w: Int, _ i: Int) -> CGImage? { Art.png("art/places/\(name).png").flatMap { $0.cropping(to: CGRect(x: i * w, y: 0, width: w, height: $0.height)) } }

    private static func palm(_ c: PixelCanvas, _ x: Int, _ base: Int, lean: Int) {
        let line = RGB(74, 48, 34), bark = RGB(168, 118, 74), bark2 = RGB(134, 90, 56)
        let height = 36
        var tip = (x, base)
        for k in 0..<height {
            let t = Double(k) / Double(height)
            let cx = x + lean * Int(t * t * 9), y = base - k
            c.set(cx - 2, y, line); c.set(cx + 2, y, line)
            for d in -1...1 { c.set(cx + d, y, k % 5 == 0 ? line : d == 1 ? bark2 : bark) }
            tip = (cx, y)
        }
        let dark = RGB(34, 92, 50), mid = RGB(70, 146, 66), light = RGB(126, 192, 84)
        for (dx, rise) in [(-19, 1.0), (19, 1.0), (-15, 6.0), (15, 6.0), (-8, 9.0), (9, 9.0)] {
            let n = abs(dx)
            for k in 0...n {
                let t = Double(k) / Double(n)
                let px = tip.0 + (dx > 0 ? k : -k)
                let py = tip.1 - Int(rise * sin(t * .pi * 0.75) * 1.2) + Int(t * t * (13 - rise * 0.6))
                let hang = 1 + Int(4 * sin(t * .pi))
                c.set(px, py - 1, dark)
                c.set(px, py, light)
                for d in 1...max(1, hang) { c.set(px, py + d, d == hang ? dark : mid) }
            }
        }
        for (dx, dy) in [(-2, 2), (2, 3)] { c.blob(tip.0 + dx, tip.1 + dy, 2, 2, RGB(170, 110, 66), RGB(130, 80, 48), RGB(96, 58, 38), line) }
    }

    // MARK: the sea

    static let seaTop = RGB(86, 196, 214)

    private static func seaColor(_ t: Double, _ sea: [(Double, RGB)]) -> RGB {
        for i in 1..<sea.count where t <= sea[i].0 { return sea[i - 1].1.mix(sea[i].1, (t - sea[i - 1].0) / (sea[i].0 - sea[i - 1].0)) }
        return sea.last!.1
    }

    /// Height of the seabed (points) at the bottom of the sea.
    static let seabed: CGFloat = 112

    /// The whole sea, surface at the top and seabed at the bottom.
    static func water(width: CGFloat, depth: CGFloat, place: WorldPlace = .beach) -> CGImage {
        let here = PlaceLook.of(place)
        let w = Int(width / scenePx) + 1, h = Int(depth / scenePx)
        let c = PixelCanvas(w, h)
        let bands = 18.0, bedH = Int(seabed / scenePx)
        var colors: [RGB] = []
        for i in 0...Int(bands) { colors.append(seaColor(Double(i) / bands, here.sea)) }
        for y in 0..<h {
            let v = Double(y) / Double(h) * bands
            for x in 0..<w {
                let d = bayer[(y & 3) * 4 + (x & 3)]
                c.set(x, y, colors[min(Int(bands), Int(v + d))])
            }
        }
        // Sunbeams slanting down, fading with depth.
        for r in 0..<9 {
            let x0 = (Double(r) + hash(r, 60) * 0.8) / 9 * Double(w) * 1.15 - 10, wide = 7 + hash(r, 61) * 16, len = Double(h) * (0.4 + hash(r, 62) * 0.35)
            for y in 0..<Int(len) {
                let a = here.beam * (1 - Double(y) / len)
                let left = Int(x0 - Double(y) * 0.28), span = Int(wide + Double(y) * 0.09)
                for x in left..<(left + span) where a * 6 > bayer[(y & 3) * 4 + (x & 3)] * 0.55 { c.set(x, y, RGB(210, 246, 250), a) }
            }
        }
        // Far dunes, then the sandy seabed.
        for x in 0..<w {
            let far = h - bedH - 8 - Int(noise(Double(x) / 70, 70) * 18)
            for y in far..<h { c.set(x, y, here.far) }
            let near = h - bedH + Int(noise(Double(x) / 52, 71) * 9)
            for y in near..<h {
                let t = Double(y - near) / Double(bedH)
                let ripple = sin(Double(y) * 0.9 + noise(Double(x) / 16, 72) * 7) > 0.72
                let sand = here.bed.0.mix(here.far.mix(RGB(112, 132, 140), 0.5), 0.25 + t * 0.4)
                c.set(x, y, y == near ? here.bed.1 : ripple ? sand.mix(here.far, 0.22) : sand)
            }
        }
        paintBed(c, place, w, h, bedH: bedH)
        for i in 0..<(place == .beach ? w / 46 : 0) {
            let x = Int((Double(i) + hash(i, 80)) * 46), y = h - bedH + 8 + Int(hash(i, 81) * 12), r = 4 + Int(hash(i, 82) * 9)
            let k = hash(i, 83)
            if k < 0.42 { c.blob(x, y, r, r * 2 / 3, RGB(120, 140, 152), RGB(86, 106, 122), RGB(60, 78, 96), RGB(34, 48, 66)) }
            else if k < 0.85 { paintCoral(c, x, y + 4, 9 + r, kind: Int(hash(i, 84) * 3)) }
            else { star(c, x, y + 6) }
        }
        return c.image()
    }

    private static func star(_ c: PixelCanvas, _ x: Int, _ y: Int) {
        let a = RGB(250, 150, 84), b = RGB(190, 92, 58)
        for (dx, dy) in [(0, -3), (0, -2), (-3, -1), (-2, -1), (2, -1), (3, -1), (-2, 2), (2, 2), (-1, 1), (1, 1)] { c.set(x + dx, y + dy, b) }
        for (dx, dy) in [(0, -1), (-1, -1), (1, -1), (-1, 0), (0, 0), (1, 0), (0, 1)] { c.set(x + dx, y + dy, a) }
    }

    static func paintCoral(_ c: PixelCanvas, _ x: Int, _ y: Int, _ size: Int, kind: Int) {
        let sets = [(RGB(255, 160, 168), RGB(238, 96, 116), RGB(140, 44, 76)), (RGB(255, 208, 130), RGB(244, 152, 74), RGB(150, 78, 48)), (RGB(220, 176, 250), RGB(170, 116, 220), RGB(88, 54, 136))]
        let (hi, mid, line) = sets[kind % 3]
        func branch(_ x: Double, _ y: Double, _ ang: Double, _ len: Double, _ fat: Int, _ depth: Int) {
            var px = x, py = y
            for _ in 0..<Int(len) {
                px += cos(ang); py -= sin(ang)
                c.rect(Int(px) - fat, Int(py), fat * 2 + 1, 1, line)
            }
            if depth > 0 {
                branch(px, py, ang + 0.5 + hash(Int(x), depth) * 0.3, len * 0.72, max(1, fat - 1), depth - 1)
                branch(px, py, ang - 0.5 - hash(Int(y), depth) * 0.3, len * 0.72, max(1, fat - 1), depth - 1)
            }
            var qx = x, qy = y
            for _ in 0..<Int(len) { qx += cos(ang); qy -= sin(ang); c.set(Int(qx), Int(qy), mid); if fat > 1 { c.set(Int(qx) - 1, Int(qy), hi) } }
            if depth == 0 { c.set(Int(px), Int(py), hi) }
        }
        branch(Double(x), Double(y), .pi / 2, Double(size) * 0.42, 2, 2)
    }

    static func coral(_ kind: Int) -> CGImage { let c = PixelCanvas(34, 32); paintCoral(c, 17, 31, 26, kind: kind); return c.image() }

    /// Seaweed, four frames of gentle sway. `thin` = a clump of sea grass.
    static func weed(height: Int, thin: Bool, seed: Int, place: WorldPlace = .beach) -> [CGImage] {
        let k = PlaceLook.of(place).weed, dark = k[0], mid = k[1], hi = k[2]
        return (0..<4).map { f in
            let c = PixelCanvas(30, height + 2)
            for s in 0..<(thin ? 6 : 3) {
                let tall = Int(Double(height) * (0.6 + hash(s, seed) * 0.4)), root = thin ? 8 + s * 3 : 9 + s * 6
                for k in 0..<tall {
                    let t = Double(k) / Double(height)
                    let x = root + Int((sin(Double(k) * 0.16 + Double(f) * .pi / 2 + Double(s)) * 3.2 * t).rounded()), y = height + 1 - k
                    if thin { c.set(x, y, k > tall - 4 ? hi : mid); c.set(x + 1, y, dark) }
                    else {
                        c.set(x - 1, y, dark); c.set(x, y, k % 6 < 3 ? mid : hi); c.set(x + 1, y, mid); c.set(x + 2, y, dark)
                        if k % 7 == 3 && k < tall - 3 { let d = (k / 7) % 2 == 0 ? -1 : 1, e = d < 0 ? x - 2 : x + 3; c.set(e, y, mid); c.set(e + d, y - 1, mid); c.set(e, y - 1, hi); c.set(e + d, y, dark) }
                    }
                }
            }
            return c.image()
        }
    }

    /// The top of the water, seen at a shallow angle, with glints. Repeats like the waves do.
    static func waterTop(width: CGFloat, height: CGFloat, place: WorldPlace = .beach) -> CGImage {
        let c = PixelCanvas(Int((width + waveLoop) / scenePx) + 1, Int(height / scenePx)), top = PlaceLook.of(place).top
        for y in 0..<c.h { for x in 0..<c.w {
            let t = Double(y) / Double(c.h), d = bayer[(y & 3) * 4 + (x & 3)]
            c.set(x, y, t + d * 0.3 > 0.7 ? top.0 : top.1)
        } }
        for i in 0..<14 {
            let x = Int(hash(i, 100) * 64), y = 4 + Int(hash(i, 101) * Double(max(1, c.h - 7))), n = 3 + Int(hash(i, 102) * 6)
            for k in stride(from: 0, to: c.w, by: 64) { c.rect(k + x, y, n, 1, i % 3 == 0 ? RGB(232, 251, 253) : place == .beach ? RGB(160, 234, 238) : top.1.mix(RGB(255, 255, 255), 0.35)) }
        }
        paintPads(c, place)
        return c.image()
    }

    /// The waves along the surface. It repeats every 128 points, so sliding it loops forever.
    static let waveLoop: CGFloat = 128
    static func crest(width: CGFloat, front: Bool, place: WorldPlace = .beach) -> CGImage {
        let seaTop = PlaceLook.of(place).sea[0].1
        let c = PixelCanvas(Int((width + waveLoop) / scenePx) + 1, 10)
        for x in 0..<c.w {
            let a = Double(x) / 64 * 2 * .pi
            let t = 3 + Int((sin(a * 2 + (front ? 0 : 2)) * 1.3 + sin(a * 3) * 0.8).rounded())
            for y in t..<c.h {
                let k = y - t
                c.set(x, y, k == 0 ? RGB(244, 253, 255) : k == 1 ? (place == .beach ? RGB(170, 232, 240) : seaTop.mix(RGB(255, 255, 255), 0.4)) : seaTop, k < 2 ? (front ? 0.95 : 0.9) : front ? 0.55 : 1)
            }
        }
        return c.image()
    }

    static func fish(_ i: Int, place: WorldPlace = .beach) -> CGImage {
        if place == .garden, let k = cell("koi", 30, i % 4) { return k }
        let kinds = PlaceLook.of(place).fish, body = kinds[i % 4].0, mark = kinds[i % 4].1
        let line = body.mix(RGB(30, 40, 80), 0.6), c = PixelCanvas(15, 9)
        for (y, (a, b)) in [(7, 9), (5, 11), (4, 12), (4, 13), (4, 12), (5, 11), (7, 9)].enumerated() {
            for x in a...b { c.set(x, y + 1, x == a || x == b || y == 0 || y == 6 ? line : y < 3 ? body : body.mix(RGB(255, 255, 255), 0.35)) }
        }
        for (x, y) in [(3, 4), (2, 3), (2, 5), (1, 2), (1, 6), (1, 3), (1, 5)] { c.set(x, y, line) }
        c.set(11, 3, RGB(20, 24, 40))
        switch place {
        case .beach: if i % 2 == 0 { c.rect(8, 2, 1, 5, RGB(255, 255, 255)) }
        case .arctic: if i % 2 == 0 { c.rect(6, 5, 6, 2, mark) } else { c.rect(5, 3, 7, 1, mark) }      // an Arctic char's red belly; a stripe
        case .garden: c.rect(5 + i % 3, 2, 3, 3, mark); if i % 2 == 1 { c.rect(9, 5, 2, 2, mark) }      // koi patches
        }
        return c.image()
    }

    static func bubble(_ d: Int) -> CGImage {
        let c = PixelCanvas(d, d), r = Double(d) / 2
        for y in 0..<d { for x in 0..<d {
            let q = hypot(Double(x) + 0.5 - r, Double(y) + 0.5 - r)
            if q <= r { c.set(x, y, RGB(224, 248, 255), q > r - 1.1 ? 0.85 : 0.14) }
        } }
        c.set(max(1, d / 3), max(1, d / 3), RGB(255, 255, 255))
        return c.image()
    }

    static func shadow() -> CGImage {
        let c = PixelCanvas(24, 6)
        for y in 0..<6 { for x in 0..<24 where pow((Double(x) - 11.5) / 12, 2) + pow((Double(y) - 2.5) / 3, 2) <= 1 { c.set(x, y, RGB(20, 40, 20), 0.26) } }
        return c.image()
    }
}
