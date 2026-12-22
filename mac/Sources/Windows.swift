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
        let talk = NSMenuItem(title: "Chat with " + pet.info.name + "…", action: #selector(AppModel.menuChat(_:)), keyEquivalent: "")
        talk.target = self; talk.representedObject = pet.info.id
        menu.addItem(talk)
        let come = NSMenuItem(title: "Come here!", action: #selector(AppModel.menuComeHere(_:)), keyEquivalent: "")
        come.target = self; come.representedObject = pet.info.id
        menu.addItem(come)
        if ocean.isActive {
            if let f = ocean.actors.first(where: { $0.pet === pet }) {
                let kinds = Love.Kind.allCases.filter { ocean.canLove($0, f) }, names: [Love.Kind: String] = [.squish: "Cuteness attack!", .pet: "Pet " + pet.info.name, .carry: "Pick " + pet.info.name + " up", .dance: "Dance together", .treat: "Give a treat", .race: "Catch me if you can", .fetch: "Play fetch", .ride: "Ride Manny", .deer: "Ride Teddy"]
                if ["arpita", "manny"].contains(pet.info.id), ocean.canCouple {
                    let item = NSMenuItem(title: "Time together…", action: nil, keyEquivalent: ""), sub = NSMenu()
                    for k in CoupleScene.Kind.allCases {
                        let i = NSMenuItem(title: k.title, action: #selector(AppModel.menuCouple(_:)), keyEquivalent: "")
                        i.target = self; i.representedObject = k.rawValue; sub.addItem(i)
                    }
                    item.submenu = sub; menu.addItem(item)
                }
                if humans.contains(pet.info.id), ocean.actors.contains(where: { Family.ids.contains($0.pet.info.id) }) {
                    let item = NSMenuItem(title: "With the family…", action: nil, keyEquivalent: ""), sub = NSMenu()
                    for d in Family.together { let i = NSMenuItem(title: d.title, action: #selector(AppModel.menuAct(_:)), keyEquivalent: ""); i.target = self; i.representedObject = [pet.info.id, d.key]; sub.addItem(i) }
                    item.submenu = sub; menu.addItem(item)
                }
                if !kinds.isEmpty {
                    let with = NSMenuItem(title: "Arpita…", action: nil, keyEquivalent: ""), sub = NSMenu()
                    for k in kinds { let i = NSMenuItem(title: names[k]!, action: #selector(AppModel.menuArpitaInteract(_:)), keyEquivalent: ""); i.target = self; i.representedObject = [pet.info.id, k.rawValue]; sub.addItem(i) }
                    with.submenu = sub; menu.addItem(with)
                }
            }
        }
        if ocean.isActive {
            let dog = pet as? DogPet, all = OceanWorldModel.actions(pet.info.id).filter { $0.key != "call" }
            if humans.contains(pet.info.id) {
                let here = NSMenuItem(title: Wonders.hereName, action: nil, keyEquivalent: ""), sub = NSMenu()
                for a in Wonders.toDo() { let i = NSMenuItem(title: a.title, action: #selector(AppModel.menuAct(_:)), keyEquivalent: ""); i.target = self; i.representedObject = [pet.info.id, a.key]; sub.addItem(i) }
                here.submenu = sub; menu.addItem(here)
            }
            // The dogs' full list; just the highlights for everyone else.
            for a in dog != nil ? all : all.filter({ pet.info.id == "arpita" || Family.ids.contains(pet.info.id) && $0.key != "club" || ["inky", "boop", "teddy"].contains(pet.info.id) || ["found", "home", "sweet"].contains($0.key) || $0.key.hasPrefix("trick:") }) {
                let it = NSMenuItem(title: a.title, action: #selector(AppModel.menuAct(_:)), keyEquivalent: "")
                it.target = self; it.representedObject = [pet.info.id, a.key]
                if a.key == "leash" { it.state = dog!.leashed ? .on : .off }
                if a.key == "bed" { it.state = dog!.inBed ? .on : .off }
                menu.addItem(it)
            }
            menu.addItem(.separator())
        }
        let skins = Art.skins(pet.info.id)
        if skins.count > 1 {
            let look = NSMenuItem(title: "Look", action: nil, keyEquivalent: "")
            let sub = NSMenu()
            for s in skins {
                let it = NSMenuItem(title: pet.info.id == "teddy" && s == "default" ? "Spotted" : Art.skinLabel(s), action: #selector(AppModel.menuSkin(_:)), keyEquivalent: "")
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
        let open = NSMenuItem(title: pet is DogPet ? pet.info.name + "'s control panel…" : "Open Arpita's Animals", action: #selector(AppModel.menuOpen(_:)), keyEquivalent: "")
        open.target = self; open.representedObject = pet.info.id
        menu.addItem(open)
        return menu
    }
}

extension AppModel {
    @objc func menuAct(_ item: NSMenuItem) { if let a = item.representedObject as? [String], a.count == 2 { ocean.act(a[0], a[1]) } }
    @objc func menuCouple(_ item: NSMenuItem) {
        if let raw = item.representedObject as? String, let k = CoupleScene.Kind(rawValue: raw) { ocean.startCouple(k) }
    }
    @objc func menuArpitaInteract(_ item: NSMenuItem) {
        guard let args = item.representedObject as? [String], args.count == 2 else { return }
        if let k = Love.Kind(rawValue: args[1]) { ocean.startLove(k, with: args[0]) }
    }
}
