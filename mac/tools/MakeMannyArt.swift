import AppKit
import CoreGraphics

// Run with swift MakeMannyArt.swift <source directory> <output directory>.
// Sources are generated artwork; the output is the game's 120×112 pixel strips.
let W = 120, H = 112
struct Canvas {
    var p = [UInt8](repeating: 0, count: 120 * 112 * 4)
    mutating func dot(_ x: Int, _ y: Int, _ color: UInt32) {
        guard x >= 0, x < W, y >= 0, y < H else { return }
        let i = (y * W + x) * 4
        p[i] = UInt8((color >> 16) & 255); p[i+1] = UInt8((color >> 8) & 255)
        p[i+2] = UInt8(color & 255); p[i+3] = 255
    }
    mutating func rect(_ x: Int, _ y: Int, _ w: Int, _ h: Int, _ c: UInt32) {
        for yy in y..<(y+h) { for xx in x..<(x+w) { dot(xx, yy, c) } }
    }
    func image() -> CGImage {
        let data = CGDataProvider(data: Data(p) as CFData)!
        return CGImage(width: W, height: H, bitsPerComponent: 8, bitsPerPixel: 32, bytesPerRow: W*4,
                       space: CGColorSpace(name: CGColorSpace.sRGB)!,
                       bitmapInfo: CGBitmapInfo(rawValue: CGImageAlphaInfo.premultipliedLast.rawValue),
                       provider: data, decode: nil, shouldInterpolate: false, intent: .defaultIntent)!
    }
    mutating func jetBlackHair() {
        let original = p
        for y in 0..<24 { for x in 38..<80 {
            let i = (y*W+x)*4
            let r = Int(original[i]), g = Int(original[i+1]), b = Int(original[i+2])
            guard original[i+3] > 0, r < 110, g < 85, b < 85 else { continue }
            let v = (r+g+b)/3
            let c: UInt32 = v < 24 ? 0x08090C : v < 43 ? 0x111318 : 0x23262D
            dot(x, y, c)
        } }
    }
    mutating func separateFacialHair() {
        let original = p
        let left = [55, 55, 56, 57, 59, 61]
        let right = [73, 73, 72, 71, 69, 67]
        for y in 26...31 { for x in 55...75 {
            let i = (y*W+x)*4
            let r = Int(original[i]), g = Int(original[i+1]), b = Int(original[i+2])
            let cloth = g > r+20 && b > r+20
            let lo = left[y-26], hi = right[y-26]
            if x < lo || x > hi {
                if !cloth { for k in 0..<4 { p[i+k] = 0 } }
            } else if x == hi {
                dot(x, y, 0x4B2C20)
            } else if x == lo && y >= 28 {
                dot(x, y, 0xAF6947)
            } else {
                let sample = ((y < 29 ? 26 : 27)*W + 58 + (x+y)%3)*4
                for k in 0..<4 { p[i+k] = original[sample+k] }
            }
        } }
        rect(64, 27, 4, 1, 0xA85B40)
        rect(64, 29, 4, 1, 0x282126)
        rect(63, 30, 6, 1, 0x19171B)
        rect(64, 31, 4, 1, 0x101115)
        // A soft cheek outline: a black dot there reads as a mole.
        for y in 22...25 { dot(73, y, 0x4B2C20); p[(y*W+74)*4+3] = 0; for k in 0..<3 { p[(y*W+74)*4+k] = 0 } }
    }
    func solid(_ x: Int, _ y: Int) -> Bool { x >= 0 && x < W && y >= 0 && y < H && p[(y*W+x)*4+3] > 0 }
    func skin(_ x: Int, _ y: Int) -> Bool { let i = (y*W+x)*4; return solid(x, y) && p[i] > 140 && Int(p[i]) > Int(p[i+2]) + 50 }
    /// Shaded neck between the jaw and the collar, where trimming the beard left see-through gaps.
    mutating func neck() {
        for y in 26...34 { for x in 53...66 where !solid(x, y) {
            let across = (48..<x).contains(where: { solid($0, y) }) && (x+1...76).contains(where: { solid($0, y) })
            if across || (x > 55 && (y-5..<y).contains(where: { solid(x, $0) }) && (y+1...y+4).contains(where: { solid(x, $0) })) {
                dot(x, y, y < 30 ? 0xA8653E : 0x925433)
            }
        } }
    }
    func recolored(_ name: String) -> Canvas {
        var out = self
        // Where each outfit's jeans begin and its shoes start.
        let waist = name == "blue-zip" ? 66 : 71, shoes = name == "casual" ? 98 : 102
        for y in 32..<103 { for x in 30..<90 {
            let i = (y*W+x)*4
            guard p[i+3] > 0 else { continue }
            let r=Int(p[i]), g=Int(p[i+1]), b=Int(p[i+2]), v=(r*3+g*6+b)/10
            let neutral = max(r,max(g,b))-min(r,min(g,b)) < 33
            if name == "blue-zip", y < waist, neutral, v >= 24, v < 150 {
                out.dot(x, y, UInt32(min(255,83+v*78/100)) << 16 |
                              UInt32(min(255,132+v*87/100)) << 8 | UInt32(min(255,163+v*83/100)))
            }
            // Keep the dark outline around the legs and hands.
            let wide = name == "blue-zip" && v < 45 && (!solid(x-2, y) || !solid(x+2, y))
            let edge = wide || v < 30 && [(x-1, y), (x+1, y), (x, y-1), (x, y+1)].contains { !solid($0.0, $0.1) || skin($0.0, $0.1) }
            if name != "kurta", y >= waist, y < shoes, !edge, (neutral || b >= r-15), g >= r-17 {
                out.dot(x, y, UInt32(min(255,78+v*83/100)) << 16 |
                              UInt32(min(255,119+v*90/100)) << 8 | UInt32(min(255,149+v*86/100)))
            }
        } }
        return out
    }
    /// Widening the jeans doubles their outline in places: keep it one pixel thick.
    mutating func thinOutline() {
        func dark(_ x: Int, _ y: Int) -> Bool { let i = (y*W+x)*4; return solid(x, y) && Int(p[i])+Int(p[i+1])+Int(p[i+2]) < 135 }
        for y in 74..<101 {
            guard var l = (0..<W).first(where: { solid($0, y) }), var h = (0..<W).last(where: { solid($0, y) }) else { continue }
            while l < h, dark(l, y), dark(l+1, y) { for k in 0..<4 { p[(y*W+l)*4+k] = 0 }; l += 1 }
            while h > l, dark(h, y), dark(h-1, y) { for k in 0..<4 { p[(y*W+h)*4+k] = 0 }; h -= 1 }
        }
    }
    func baggyJeans() -> Canvas {
        var out = self
        for y in 72..<105 {
            let factor = 1 + 0.12 * min(1, Double(y-71)/9, Double(105-y)/5)
            for x in 30..<90 {
                let i = (y*W+x)*4, sx = Int((60 + Double(x-60)/factor).rounded())
                let j = (y*W+sx)*4
                for k in 0..<4 { out.p[i+k] = p[j+k] }
            }
        }
        return out
    }
    func broaderUpperBody() -> Canvas {
        var out = self
        for y in 33..<83 {
            let factor = 1 + 0.11 * min(1, Double(y-32)/7, Double(83-y)/12)
            for x in 0..<W {
                let i = (y*W+x)*4, sx = Int((60 + Double(x-60)/factor).rounded())
                if sx >= 0 && sx < W {
                    let j = (y*W+sx)*4
                    for k in 0..<4 { out.p[i+k] = p[j+k] }
                } else { for k in 0..<4 { out.p[i+k] = 0 } }
            }
        }
        return out
    }
    func walking(_ phase: Int) -> Canvas {
        if phase == 0 || phase == 2 { return self }
        var out = self
        for y in 83..<110 { for x in 0..<W {
            let i = (y*W+x)*4
            for k in 0..<4 { out.p[i+k] = 0 }
        } }
        for y in 83..<110 { for x in 0..<W {
            let i = (y*W+x)*4
            guard p[i+3] != 0 else { continue }
            let side = x < 60 ? 1 : -1
            let shift = (phase == 1 ? 3 : -3) * side
            let dx = x + Int(Double(shift) * Double(y-82) / 27)
            let dy = y - (shift > 0 && y > 100 ? 1 : 0)
            if dx >= 0 && dx < W {
                let j = (dy*W+dx)*4
                for k in 0..<4 { out.p[j+k] = p[i+k] }
            }
        } }
        return out
    }
    func swim() -> Canvas {
        var out = self
        let edge: UInt32 = 0x241713, rim: UInt32 = 0x197C87
        out.rect(39, 46, 10, 26, edge); out.rect(40, 48, 8, 22, 0xD8A943)
        out.rect(41, 50, 2, 17, 0xF6D979); out.rect(39, 57, 10, 2, edge)
        out.rect(52, 20, 25, 12, edge); out.rect(54, 22, 21, 8, 0x89DDE0)
        out.rect(55, 23, 5, 2, 0xD9F5EB); out.rect(64, 22, 1, 8, rim)
        out.rect(63, 33, 7, 4, edge); out.rect(64, 34, 5, 2, rim)
        out.rect(70, 35, 2, 8, edge); out.rect(67, 41, 5, 2, edge)
        for y in 103..<111 { for x in 38..<83 {
            let i = (y*W+x)*4
            for k in 0..<4 { out.p[i+k] = 0 }
        } }
        for x in [43, 62] {
            out.rect(x, 102, 14, 5, edge); out.rect(x-2, 106, 19, 3, edge)
            out.rect(x, 106, 15, 2, 0x42B9BD); out.rect(x+4, 104, 6, 2, rim)
        }
        return out
    }
    /// His far arm up in this outfit's sleeve: straight out to pet someone, or sloping down around them for a hug.
    func reach(_ name: String, hug: Bool = false) -> Canvas {
        var out = self
        let edge: UInt32 = 0x291914, skin: UInt32 = 0xD88B58, shine: UInt32 = 0xE9A36C
        let sleeve: (UInt32, UInt32) = ["casual": (0x2B2526, 0x3A3233), "blue-zip": (0x83B6D8, 0xA5D2EC), "black-zip": (0x2A2425, 0x3B3435)][name] ?? (0x17596B, 0x2A7E8C)
        // The arm that hung at his side is the one he lifts.
        let side = ["casual": 75, "blue-zip": 76, "black-zip": 75][name] ?? 74
        for y in 52..<74 {
            for x in side+1..<W { for k in 0..<4 { out.p[(y*W+x)*4+k] = 0 } }
            if out.solid(side-1, y) { out.dot(side, y, edge) }
        }
        let from = 72, to = hug ? 101 : 93, cuff = name == "casual" ? 79 : to-7
        for x in from...to {
            let top = (hug ? 43 : 46) + (hug ? (x-from)*2/5 : 0), cloth = x < cuff
            let h = cloth ? 7 : 5, t = cloth ? top : top+1
            if x == to { out.rect(x, t+1, 1, h-1, edge); continue }
            if x > 78 || !cloth { out.dot(x, t, edge) }
            for y in t+1..<t+h { out.dot(x, y, y == t+1 ? (cloth ? sleeve.1 : shine) : cloth ? sleeve.0 : skin) }
            out.dot(x, t+h, edge)
            if x == cuff { for y in t..<t+h { out.dot(x-1, y, edge) } }
        }
        return out
    }
}

func readArt(_ path: String) throws -> Canvas {
    let im = NSBitmapImageRep(data: try Data(contentsOf: URL(fileURLWithPath: path)))!.cgImage!
    let w = im.width, h = im.height
    var src = [UInt8](repeating: 0, count: w*h*4)
    let ctx = CGContext(data: &src, width: w, height: h, bitsPerComponent: 8, bytesPerRow: w*4,
                        space: CGColorSpace(name: CGColorSpace.sRGB)!, bitmapInfo: CGImageAlphaInfo.premultipliedLast.rawValue)!
    ctx.draw(im, in: CGRect(x: 0, y: 0, width: w, height: h))
    var x0 = w, y0 = h, x1 = 0, y1 = 0
    for y in 0..<h { for x in 0..<w where src[(y*w+x)*4+3] > 100 {
        x0 = min(x0,x); x1 = max(x1,x); y0 = min(y0,y); y1 = max(y1,y)
    } }
    let sw = x1-x0+1, sh = y1-y0+1, dw = 42, dh = 104, left = (W-dw)/2, top = 4
    var out = Canvas()
    for y in 0..<dh { for x in 0..<dw {
        let ax = x0+x*sw/dw, bx = x0+(x+1)*sw/dw
        let ay = y0+y*sh/dh, by = y0+(y+1)*sh/dh
        var r=0, g=0, b=0, a=0, n=0
        for yy in ay..<by { for xx in ax..<bx {
            let i=(yy*w+xx)*4
            r += Int(src[i]); g += Int(src[i+1]); b += Int(src[i+2]); a += Int(src[i+3]); n += 1
        } }
        if a > n*125 {
            // Quantize the averaged colors to keep the pixels crisp.
            func q(_ v: Int) -> UInt8 { UInt8(min(255, ((v*255/a + 3)/7)*7)) }
            let i=((top+y)*W+left+x)*4
            out.p[i]=q(r); out.p[i+1]=q(g); out.p[i+2]=q(b); out.p[i+3]=255
        }
    } }
    return out
}
func saveStrip(_ frames: [Canvas], _ path: String) throws {
    let width = W*frames.count
    var bytes = [UInt8](repeating: 0, count: width*H*4)
    for (f, c) in frames.enumerated() { for y in 0..<H {
        let start = (y*width+f*W)*4, from = y*W*4
        for i in 0..<(W*4) { bytes[start+i] = c.p[from+i] }
    } }
    let provider = CGDataProvider(data: Data(bytes) as CFData)!
    let image = CGImage(width: width, height: H, bitsPerComponent: 8, bitsPerPixel: 32, bytesPerRow: width*4,
                        space: CGColorSpace(name: CGColorSpace.sRGB)!,
                        bitmapInfo: CGBitmapInfo(rawValue: CGImageAlphaInfo.premultipliedLast.rawValue),
                        provider: provider, decode: nil, shouldInterpolate: false, intent: .defaultIntent)!
    try NSBitmapImageRep(cgImage: image).representation(using: .png, properties: [:])!.write(to: URL(fileURLWithPath: path))
}
let source = CommandLine.arguments[1], output = CommandLine.arguments[2]
try FileManager.default.createDirectory(atPath: output, withIntermediateDirectories: true)
var master = try readArt(source + "/kurta.png")
master.jetBlackHair()
for name in ["kurta", "casual", "blue-zip", "black-zip"] {
    var base = name == "kurta" ? master : try readArt(source + "/" + name + ".png")
    if name != "kurta" {
        // Keep the same face and hair across outfits.
        for y in 0..<30 { for x in 0..<W {
            let i=(y*W+x)*4
            for k in 0..<4 { base.p[i+k] = master.p[i+k] }
        } }
    }
    base.separateFacialHair()
    base.neck()
    base = base.broaderUpperBody().recolored(name)
    if name.contains("zip") { base = base.baggyJeans(); base.thinOutline() }
    let walk = (0..<4).map { base.walking($0) }
    let water = walk.map { $0.swim() }
    let clips: [(String, [Canvas])] = [
        ("idle", [base, base, base, base]), ("walk", walk), ("run", walk),
        ("pet", [base.reach(name), base]), ("hug", [base.reach(name, hug: true)]), ("swim", water), ("ride", [base.swim().reach(name)])
    ]
    for (clip, frames) in clips { try saveStrip(frames, output + "/" + name + "-" + clip + ".png") }
}
