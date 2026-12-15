import AppKit

/// One small see-through window per animal, drawn with crisp pixels. Click = hop, double-click =
/// open the picker, right-click = menu (look, come here, put away).
final class PetWindow: NSPanel {
    let pet: Pet
    let view: PetView
    weak var app: AppModel?

    init(pet: Pet, app: AppModel) {
        self.pet = pet
        self.app = app
        view = PetView(pet: pet)
        super.init(contentRect: NSRect(x: 0, y: 0, width: 10, height: 10), styleMask: [.borderless, .nonactivatingPanel], backing: .buffered, defer: false)
        isOpaque = false
        backgroundColor = .clear
        hasShadow = false
        hidesOnDeactivate = false
        isFloatingPanel = true
        becomesKeyOnlyIfNeeded = true
        collectionBehavior = [.canJoinAllSpaces, .stationary, .ignoresCycle, .fullScreenAuxiliary]
        contentView = view
        view.window_ = self
        setOnTop(app.onTop)
    }

    func setOnTop(_ v: Bool) {
        // On top: floats above apps. Off: sits on the desktop, behind the apps.
        level = v ? .floating : NSWindow.Level(rawValue: Int(CGWindowLevelForKey(.desktopIconWindow)) + 1)
    }

    override var canBecomeKey: Bool { false }
    override var canBecomeMain: Bool { false }

    private var lastFrame: CGImage?
    private var lastFacing = true
    private var lastRect = NSRect.zero

    /// Moves/redraws only when something changed.
    func render() {
        let s = pet.sprites
        let scale = pet.scale
        let anchor = pet.facingRight ? s.anchorX : CGFloat(s.cellW) - s.anchorX
        let rect = NSRect(x: (pet.x - anchor * scale).rounded(), y: (pet.y - CGFloat(s.cellH - s.groundRow - 1) * scale).rounded(),
                          width: (CGFloat(s.cellW) * scale).rounded(), height: (CGFloat(s.cellH) * scale).rounded())
        if rect != lastRect { setFrame(rect, display: false); lastRect = rect }
        let img = pet.currentFrame
        if img !== lastFrame || pet.facingRight != lastFacing {
            view.image = img
            view.facingRight = pet.facingRight
            view.needsDisplay = true
            lastFrame = img
            lastFacing = pet.facingRight
        }
        if !isVisible { orderFrontRegardless() }
    }
}

final class PetView: NSView {
    let pet: Pet
    var image: CGImage?
    var facingRight = true
    weak var window_: PetWindow?

    init(pet: Pet) { self.pet = pet; super.init(frame: .zero) }
    required init?(coder: NSCoder) { fatalError() }

    override var isFlipped: Bool { false }

    override func draw(_ dirtyRect: NSRect) {
        guard let ctx = NSGraphicsContext.current?.cgContext, let img = image else { return }
        ctx.clear(bounds)
        ctx.interpolationQuality = .none
        ctx.saveGState()
        if !facingRight { ctx.translateBy(x: bounds.width, y: 0); ctx.scaleBy(x: -1, y: 1) }
        ctx.draw(img, in: bounds)
        ctx.restoreGState()
    }

    /// Only the animal itself takes clicks (not the see-through parts around it).
    override func hitTest(_ point: NSPoint) -> NSView? {
        guard let img = image, bounds.width > 0 else { return nil }
        let local = convert(point, from: superview)
        var px = Int(local.x / bounds.width * CGFloat(img.width))
        let py = Int((1 - local.y / bounds.height) * CGFloat(img.height))
        if !facingRight { px = img.width - 1 - px }
        guard px >= 0, py >= 0, px < img.width, py < img.height else { return nil }
        return alphaAt(img, px, py) > 20 ? self : nil
    }

    private func alphaAt(_ img: CGImage, _ x: Int, _ y: Int) -> UInt8 {
        guard let data = img.dataProvider?.data, let ptr = CFDataGetBytePtr(data) else { return 255 }
        let bpp = img.bitsPerPixel / 8
        let off = y * img.bytesPerRow + x * bpp
        let info = img.alphaInfo
        let alphaFirst = info == .premultipliedFirst || info == .first || info == .noneSkipFirst
        return ptr[off + (alphaFirst ? 0 : bpp - 1)]
    }

    override func mouseDown(with event: NSEvent) {
        if event.clickCount >= 2 { window_?.app?.showPicker(select: pet.info.id); return }
        pet.hop()
    }

    override func rightMouseDown(with event: NSEvent) {
        guard let app = window_?.app else { return }
        NSMenu.popUpContextMenu(app.petMenu(pet), with: event, for: self)
    }
}

extension AppModel {
    /// The right-click menu for an animal, on the desktop or in the world.
    func petMenu(_ pet: Pet) -> NSMenu {
        let menu = NSMenu()
        menu.addItem(withTitle: pet.info.name + " the " + pet.info.species, action: nil, keyEquivalent: "").isEnabled = false
        menu.addItem(.separator())
        let come = NSMenuItem(title: "Come here!", action: #selector(AppModel.menuComeHere(_:)), keyEquivalent: "")
        come.target = self; come.representedObject = pet.info.id
        menu.addItem(come)
        let skins = Art.skins(pet.info.id)
        if skins.count > 1 {
            let look = NSMenuItem(title: "Look", action: nil, keyEquivalent: "")
            let sub = NSMenu()
            for s in skins {
                let it = NSMenuItem(title: Art.skinLabel(s), action: #selector(AppModel.menuSkin(_:)), keyEquivalent: "")
                it.target = self; it.representedObject = [pet.info.id, s]
                it.state = skin(pet.info.id) == s ? .on : .off
                sub.addItem(it)
            }
            look.submenu = sub
            menu.addItem(look)
        }
        let away = NSMenuItem(title: "Put " + pet.info.name + " away", action: #selector(AppModel.menuPutAway(_:)), keyEquivalent: "")
        away.target = self; away.representedObject = pet.info.id
        menu.addItem(away)
        menu.addItem(.separator())
        let open = NSMenuItem(title: "Open Arpita's Animals", action: #selector(AppModel.menuOpen(_:)), keyEquivalent: "")
        open.target = self
        menu.addItem(open)
        return menu
    }
}
