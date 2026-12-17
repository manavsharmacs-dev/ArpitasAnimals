"""
Character registry for the 11 companions from the design manual (starter package, ported as data).
Run:  python3 tools/registry/characters.py   ->  src/Registry/characters.json  (embedded in the app)

The starter definitions are kept as-is. Per-character EXTENSIONS add what our engine needs once a
character is implemented: extra clips (e.g. Sheldon's "hidden"), a behaviour graph (the configurable
personality: weights and durations, no code), panel actions, and app info (bio, stats, scale).
"""
import json
from pathlib import Path


def animation(frames, frame_ms, loop=False):
    return {"frames": frames, "frame_ms": frame_ms, "loop": loop}


COMMON_ANIMATIONS = {
    "idle": animation(4, 180, True), "sleep": animation(4, 250, True), "happy": animation(6, 120),
    "curious": animation(4, 150), "startled": animation(4, 100), "pet_reaction": animation(4, 120),
    "blink": animation(3, 90),
}
DIRECTIONS = ["front", "back", "left", "right", "three_quarter_front", "three_quarter_back"]


def character(name, appearance, personality, controllers, skins, animations, implementation_notes, can_blink=True):
    shared = COMMON_ANIMATIONS.copy()
    if not can_blink:
        shared.pop("blink", None)
    return {
        "name": name, "appearance": appearance, "personality_provisional": personality,
        "controllers": controllers,
        "skins": {"default": {"description": appearance}, **{k: {"description": v} for k, v in skins.items()}},
        "animations": {**shared, **animations},
        "implementation_notes": implementation_notes,
        "autonomous_actions": ["idle", "sleep"], "directions": DIRECTIONS.copy(),
    }


A = animation
CHARACTERS = {
    "atlas": character("Atlas", "Woodland brown, cream facial mask, ear tufts and compact wings.", "Calm, observant study buddy",
        ["flight", "perch"], {"snowy": "Ivory and gray", "midnight": "Navy and plum", "sakura": "Pink and cream"},
        {"perch": A(4, 180, True), "head_tilt": A(4, 150), "takeoff": A(6, 90), "flight": A(8, 85, True), "landing": A(6, 100), "read": A(6, 180, True)},
        "Use window-top anchors. Fly along bounded paths, then align feet to the ledge. Book is a separate prop."),
    "sheldon": character("Sheldon", "Sage green head, brown segmented shell and cream belly.", "Patient, gentle, sleepy",
        ["ground"], {"moss": "Olive shell", "desert": "Sand and ochre", "galaxy": "Indigo shell with stars"},
        {"walk": A(8, 180, True), "retract": A(6, 120), "peek": A(4, 180), "emerge": A(6, 120), "nibble": A(6, 150)},
        "Keep shell fixed during retreat. Reverse transition only if frames match. Foot anchor remains stable."),
    "bubbles": character("Manny", "Soft blue, cream underside, rounded snout, flippers and flukes.", "Cheerful, energetic",
        ["aquatic"], {"sunset_pink": "Coral", "arctic_white": "Ivory and ice blue", "lavender": "Lilac"},
        {"swim": A(8, 100, True), "surface": A(4, 120), "leap": A(8, 85), "flip": A(8, 85), "dive": A(6, 100), "splash": A(6, 90)},
        "Use virtual bottom waterline, bounded jump arc and separate splash layer. Never cover Dock controls."),
    "bandit": character("Bandit", "Gray and cream, dark facial mask and ringed tail.", "Curious, mischievous",
        ["ground", "climb"], {"cinnamon": "Rust and cream", "albino": "Ivory and pale pink", "midnight": "Charcoal and violet"},
        {"scurry": A(8, 85, True), "climb": A(8, 110, True), "peek": A(4, 150), "rummage": A(8, 110), "carry": A(6, 120, True), "snack": A(6, 150)},
        "Use simulated boxes and icon replicas only. No real file reads, moves or clicks. Window geometry only."),
    "noodle": character("Noodle", "Golden brown blotches, cream jaw, round head and thick coil.", "Shy, gentle, curious",
        ["slither"], {"banana": "Yellow and pale cream", "piebald": "White patches", "lavender": "Lilac and gold"},
        {"slither": A(8, 110, True), "coil": A(6, 130), "uncoil": A(6, 130), "tongue_flick": A(4, 90), "raise_head": A(4, 150), "peek": A(4, 150)},
        "Keep body length and markings stable. Use separate marking masks for piebald. No legs or eyelid blink. Use subtle head motion instead.",
        can_blink=False),
    "mochi": character("Twix", "Gray tabby, cream muzzle and chest, optional red bell collar.", "Independent, sassy, affectionate",
        ["ground", "hop"], {"tuxedo": "Black and white", "orange_tabby": "Ginger stripes", "void": "Near-black with gold eyes"},
        {"walk": A(8, 100, True), "run": A(8, 75), "sit": A(4, 120), "loaf": A(4, 150), "stretch": A(6, 130), "swipe": A(4, 90), "pounce": A(6, 90)},
        "Use virtual yarn and cursor proximity. Never capture cursor. Collar is a separate accessory. Keep tabby markings stable."),
    "gilly": character("Gilly", "Pastel pink, six external gill branches and finned tail.", "Innocent, cheerful",
        ["aquatic"], {"golden": "Yellow", "wild_type": "Olive brown speckles", "melanoid": "Charcoal"},
        {"swim": A(8, 120, True), "float": A(4, 180, True), "gill_wiggle": A(4, 150), "rest": A(4, 180, True), "bubble": A(6, 120)},
        "Use the same water controller as the dolphin, but with slower speed. Gills and tail move independently."),
    "sprout": character("Sprout", "Leaf green, cream belly and optional sprout on head.", "Relaxed, goofy",
        ["hop"], {"strawberry": "Red and cream", "blueberry": "Blue", "golden": "Yellow"},
        {"crouch": A(3, 100), "hop": A(6, 90), "land": A(3, 100), "croak": A(4, 150), "tongue_catch": A(6, 85), "peek": A(4, 150)},
        "Use bounded hop arc between safe ledges. Lily pad and imaginary insect are separate props."),
    "pebble": character("Pebble", "Navy and cream, orange beak and feet.", "Clumsy, determined",
        ["ground", "slide"], {"emperor": "Charcoal and gold neck", "snow": "Icy white and blue", "cherry": "Pink and cream"},
        {"waddle": A(8, 130, True), "hop": A(6, 100), "belly_slide": A(6, 90, True), "spin": A(8, 90), "flap": A(4, 120), "snow_play": A(6, 150)},
        "Slide uses friction and bounded stopping distance. Snow and ice are temporary effects."),
    "pudding": character("Pudding", "Spotted cream, whiskers, rounded flippers and split tail.", "Affectionate, silly",
        ["ground", "aquatic"], {"harbor_gray": "Gray spots", "snow_white": "Ivory", "chocolate": "Warm brown"},
        {"scoot": A(8, 130, True), "clap": A(6, 100), "balance_ball": A(6, 140), "surface": A(4, 120), "splash": A(6, 90), "float": A(4, 180, True)},
        "Reuse water controller and ground slide. Ball is a separate prop with a nose anchor."),
    "tater": character("Tater", "Warm tan, broad brown snout, tiny ears and optional citrus hat.", "Peaceful, friendly",
        ["ground"], {"yuzu": "Golden coat and citrus", "cocoa": "Deep brown", "strawberry": "Pink-tan and berry accessory"},
        {"waddle": A(8, 160, True), "lounge": A(4, 150, True), "nibble": A(6, 150), "social_perch": A(4, 180, True), "wake": A(6, 150), "soak": A(4, 260, True)},
        "Define back anchor for small companion riders. Prevent overlap with face. Complete missing back view."),
    # ---- Added by Manny (not in the design manual) ----
    "clover": character("Arpa", "Black-and-white Holstein cow with a pink nose, little horns and a tufted tail.", "Sweet, splashy, a bit silly",
        ["aquatic"], {"highland": "Shaggy ginger", "strawberry": "Pink with white spots", "chocolate": "Brown and white"},
        {"swim": A(8, 120, True), "surface": A(4, 120), "leap": A(8, 90), "dive": A(6, 100), "splash": A(6, 90), "float": A(4, 180, True), "moo": A(4, 150),
         "abducted": A(6, 160, True), "drop": A(4, 90, True)},
        "Swims with the aquatic controller and leaps out of the water together with Bubbles (graph event friend_leap)."),
}

# ---------------------------------------------------------------------------------------------
# Extensions for implemented characters (read by the C# engine; tune freely, no code changes).
#   graph.nodes.<state>: clip to play; "secs": [min,max] to stay (loops) or "once": play once;
#                        "move": "wander" walks somewhere; "next": {state: weight}.
#   graph.events: what happens on "click" / "startled" (another animal racing past), per state ("*" = any).
#   actions: extra buttons in the animal's control panel -> graph state.
# ---------------------------------------------------------------------------------------------
EXTENSIONS = {
    "clover": {
        "implemented": True,
        "app": {
            "species": "Swimming Cow",
            "bio": "A sweet, splashy cow who paddles around and leaps out of the water with Manny.",
            "accent": "FFCFE8F0", "stats": [3, 5, 4, 3, 3], "tags": ["cow", "aquatic"],
            "scale": 2.0, "walk_speed": 30, "run_speed": 80, "call_hint": "Paddles over to you",
        },
        "actions": [
            {"key": "leap", "label": "Leap!", "hint": "Up and out of the water"},
            {"key": "moo", "label": "Moo", "hint": "She has opinions"},
            {"key": "float", "label": "Float", "hint": "A lazy drift"},
            {"key": "ufo", "label": "Beam me up", "hint": "Call the UFO right now"},
        ],
        # On/off switches in her control panel. Graph states with "requires" only happen when it's on.
        "toggles": [
            {"key": "ufo_mode", "label": "UFO mode", "hint": "Every so often a UFO beams her up", "default": "on"},
        ],
        "graph": {
            "start": "swim",
            "nodes": {
                "swim":    {"clip": "swim", "secs": [5, 12], "move": "swim", "follow": "dolphin",
                            "next": {"leap": 10, "dive": 8, "surface": 8, "float": 14, "moo": 10, "happy": 6, "ufo": 3, "swim": 44}},
                # UFO mode: a saucer beams her up, she floats around in the beam, then gets dropped back in.
                "ufo":     {"clip": "abducted", "secs": [8, 12], "move": "ufo", "requires": "ufo_mode", "next": {"drop": 1}},
                "drop":    {"clip": "drop", "once": True, "move": "drop", "next": {"splash": 1}},
                "float":   {"clip": "float", "secs": [5, 12], "blink": True, "next": {"swim": 3, "moo": 1}},
                "surface": {"clip": "surface", "once": True, "move": "surface", "next": {"swim": 1}},
                "leap":    {"clip": "leap", "once": True, "move": "leap", "next": {"splash": 4, "swim": 6}},
                "dive":    {"clip": "dive", "once": True, "move": "dive", "next": {"surface": 1}},
                "splash":  {"clip": "splash", "once": True, "next": {"swim": 1}},
                "moo":     {"clip": "moo", "once": True, "next": {"swim": 1}},
                "happy":   {"clip": "happy", "once": True, "next": {"swim": 1}},
                "curious": {"clip": "curious", "once": True, "next": {"swim": 1}},
            },
            "events": {
                "click": {"ufo": "ufo", "drop": "drop", "*": "moo"},
                "startled": {"ufo": "ufo", "drop": "drop", "*": "dive"},
                "friend_leap": {"swim": "leap", "float": "leap"},
            },
        },
    },
    # Atlas keeps his hand-written flight/perching controller. This flag only
    # exposes the registry skins and Look picker; deliberately no app/graph.
    "atlas": {
        "implemented": True,
    },
    "bubbles": {
        "implemented": True,
        "app": {
            "species": "Playful Dolphin",
            "bio": "A bright little dolphin who swims, leaps and makes a happy splash above the taskbar.",
            "accent": "FF76B9D6", "stats": [5, 3, 3, 4, 2], "tags": ["dolphin", "aquatic"],
            "scale": 2.0, "walk_speed": 42, "run_speed": 90, "call_hint": "Swims over to you",
        },
        "actions": [
            {"key": "leap", "label": "Leap!", "hint": "A big happy jump"},
            {"key": "flip", "label": "Do a flip", "hint": "Show-off"},
            {"key": "splash", "label": "Make a splash", "hint": "Just a little ripple"},
        ],
        "graph": {
            "start": "swim",
            "nodes": {
                "swim":    {"clip": "swim", "secs": [4, 10], "move": "swim",
                            "next": {"leap": 22, "flip": 10, "dive": 12, "surface": 10, "happy": 8, "swim": 38}},
                "surface": {"clip": "surface", "once": True, "move": "surface", "next": {"swim": 1}},
                "leap":    {"clip": "leap", "once": True, "move": "leap", "next": {"splash": 3, "swim": 7}},
                "flip":    {"clip": "flip", "once": True, "move": "flip", "next": {"splash": 4, "swim": 6}},
                "dive":    {"clip": "dive", "once": True, "move": "dive", "next": {"swim": 1}},
                "splash":  {"clip": "splash", "once": True, "next": {"swim": 1}},
                "happy":   {"clip": "happy", "once": True, "next": {"swim": 1}},
                "curious": {"clip": "curious", "once": True, "next": {"swim": 1}},
                "startled": {"clip": "startled", "once": True, "move": "dive", "next": {"swim": 1}},
            },
            "events": {
                "click": {"*": "happy"},
                "startled": {"*": "dive"},
                "friend_leap": {"swim": "leap"},
            },
        },
    },
    "bandit": {
        "implemented": True,
        "app": {
            "species": "Mischievous Raccoon",
            "bio": "A curious little raccoon who scurries, climbs the screen edge and rummages through imaginary treasures.",
            "accent": "FF8D879D", "stats": [4, 3, 5, 3, 2], "tags": ["raccoon", "climber"],
            "scale": 1.5, "walk_speed": 46, "run_speed": 110, "call_hint": "Scurries over to you",
        },
        "actions": [
            {"key": "climb", "label": "Climb up", "hint": "Up the edge he goes"},
            {"key": "rummage", "label": "Rummage around", "hint": "What did he find?"},
            {"key": "snack", "label": "Snack time", "hint": "A tiny stolen treat"},
        ],
        "graph": {
            "start": "idle",
            "nodes": {
                "idle":    {"clip": "idle", "secs": [3, 8], "blink": True,
                            "next": {"scurry": 28, "sleep": 5, "rummage": 15, "climb": 10, "snack": 10, "curious": 7, "idle": 25}},
                "sleep":   {"clip": "sleep", "secs": [12, 28], "next": {"idle": 1}},
                "scurry":  {"clip": "scurry", "secs": [3, 8], "move": "wander", "next": {"idle": 1}},
                "climb":   {"clip": "climb", "secs": [4, 8], "move": "climb", "next": {"peek": 1}},
                "peek":    {"clip": "peek", "secs": [2, 5], "move": "climb", "next": {"rummage": 3, "idle": 2}},
                "rummage": {"clip": "rummage", "once": True, "next": {"carry": 2, "snack": 2, "idle": 3}},
                "carry":   {"clip": "carry", "secs": [2, 5], "next": {"rummage": 1, "idle": 2}},
                "snack":   {"clip": "snack", "once": True, "next": {"idle": 1}},
                "curious": {"clip": "curious", "once": True, "next": {"idle": 1}},
                "happy":   {"clip": "happy", "once": True, "next": {"idle": 1}},
            },
            "events": {
                "click": {"*": "happy"},
                "startled": {"*": "curious"},
            },
        },
    },
    "noodle": {
        "implemented": True,
        "app": {
            "species": "Ball Python",
            "bio": "A gentle, curious ball python who slithers slowly, flicks his tongue and curls up for a nap.",
            "accent": "FFB98252", "stats": [2, 4, 1, 2, 5], "tags": ["snake", "gentle"],
            "scale": 1.5, "walk_speed": 18, "run_speed": 42, "call_hint": "Slithers over slowly",
        },
        "actions": [
            {"key": "tongue_flick", "label": "Flick his tongue", "hint": "What's that smell?"},
            {"key": "raise_head", "label": "Look around", "hint": "A curious little noodle"},
            {"key": "coil", "label": "Coil up", "hint": "Comfy"},
        ],
        "graph": {
            "start": "idle",
            "nodes": {
                "idle":        {"clip": "idle", "secs": [4, 10], "next": {"slither": 25, "sleep": 16, "coil": 12, "tongue_flick": 12, "raise_head": 8, "idle": 27}},
                "slither":     {"clip": "slither", "secs": [5, 14], "move": "wander", "next": {"idle": 1}},
                "sleep":       {"clip": "sleep", "secs": [18, 40], "next": {"idle": 1}},
                "coil":        {"clip": "coil", "once": True, "next": {"idle": 1}},
                "uncoil":       {"clip": "uncoil", "once": True, "next": {"slither": 1}},
                "tongue_flick": {"clip": "tongue_flick", "once": True, "next": {"idle": 1}},
                "raise_head":   {"clip": "raise_head", "once": True, "next": {"idle": 1}},
                "peek":          {"clip": "peek", "once": True, "next": {"idle": 1}},
                "happy":         {"clip": "happy", "once": True, "next": {"idle": 1}},
            },
            "events": {
                "click": {"*": "happy"},
                "startled": {"*": "peek"},
            },
        },
    },
    "mochi": {
        "implemented": True,
        "app": {
            "species": "Sassy Cat", "bio": "A soft tabby cat who loafs, stretches and pounces at an imaginary yarn ball.",
            "accent": "FFB28D82", "stats": [3, 5, 3, 3, 3], "tags": ["cat"],
            "scale": 1.5, "walk_speed": 34, "run_speed": 85, "call_hint": "Pads over to you",
        },
        "actions": [
            {"key": "pounce", "label": "Pounce!", "hint": "Yarn ball!"},
            {"key": "stretch", "label": "Stretch", "hint": "Long cat"},
            {"key": "swipe", "label": "Tiny paw swipe", "hint": "Boop"},
        ],
        "graph": {
            "start": "idle",
            "nodes": {
                "idle": {"clip": "idle", "secs": [3, 8], "blink": True, "next": {"walk": 24, "sleep": 12, "loaf": 18, "stretch": 10, "pounce": 8, "idle": 28}},
                "walk": {"clip": "walk", "secs": [4, 10], "move": "wander", "next": {"idle": 1}},
                "sleep": {"clip": "sleep", "secs": [15, 35], "next": {"idle": 1}},
                "loaf": {"clip": "loaf", "secs": [5, 14], "next": {"idle": 1}},
                "stretch": {"clip": "stretch", "once": True, "next": {"idle": 1}},
                "swipe": {"clip": "swipe", "once": True, "next": {"idle": 1}},
                "pounce": {"clip": "pounce", "once": True, "move": "hop", "next": {"idle": 1}},
                "happy": {"clip": "happy", "once": True, "next": {"idle": 1}},
            },
            "events": {"click": {"*": "happy"}, "startled": {"*": "pounce"}},
        },
    },
    "gilly": {
        "implemented": True,
        "app": {
            "species": "Cheerful Axolotl",
            "bio": "A pastel axolotl who paddles, wiggles her feathery gills and blows tiny bubbles.",
            "accent": "FFF0A6B8", "stats": [4, 4, 3, 5, 3], "tags": ["axolotl", "aquatic"],
            "scale": 1.5, "walk_speed": 26, "run_speed": 62, "call_hint": "Paddles over to you",
        },
        "actions": [
            {"key": "gill_wiggle", "label": "Wiggle her gills", "hint": "Fluffy little fans"},
            {"key": "bubble", "label": "Blow bubbles", "hint": "Pop!"},
            {"key": "float", "label": "Float peacefully", "hint": "A calm little drift"},
        ],
        "graph": {
            "start": "swim",
            "nodes": {
                "swim":       {"clip": "swim", "secs": [5, 12], "move": "swim",
                               "next": {"float": 14, "gill_wiggle": 12, "bubble": 10, "rest": 10, "happy": 8, "swim": 46}},
                "float":      {"clip": "float", "secs": [4, 9], "move": "surface", "next": {"swim": 1}},
                "gill_wiggle": {"clip": "gill_wiggle", "once": True, "next": {"swim": 1}},
                "rest":       {"clip": "rest", "secs": [8, 18], "next": {"swim": 1}},
                "bubble":     {"clip": "bubble", "once": True, "next": {"swim": 1}},
                "happy":      {"clip": "happy", "once": True, "next": {"swim": 1}},
                "curious":    {"clip": "curious", "once": True, "next": {"swim": 1}},
                "startled":   {"clip": "startled", "once": True, "move": "dive", "next": {"swim": 1}},
            },
            "events": {"click": {"*": "happy"}, "startled": {"*": "startled"}},
        },
    },
    "sprout": {
        "implemented": True,
        "app": {
            "species": "Silly Frog",
            "bio": "A relaxed little frog who crouches, hops after imaginary bugs and croaks hello.",
            "accent": "FF8FCB78", "stats": [4, 4, 4, 5, 3], "tags": ["frog", "hoppy"],
            "scale": 1.5, "walk_speed": 24, "run_speed": 68, "call_hint": "Hops over to you",
        },
        "actions": [
            {"key": "hop", "label": "Big hop!", "hint": "Boing"},
            {"key": "croak", "label": "Croak hello", "hint": "Ribbit"},
            {"key": "tongue_catch", "label": "Catch an insect", "hint": "Got it!"},
        ],
        "graph": {
            "start": "idle",
            "nodes": {
                "idle":        {"clip": "idle", "secs": [3, 8], "blink": True,
                                "next": {"hop": 22, "sleep": 8, "crouch": 12, "croak": 10, "tongue_catch": 9, "idle": 39}},
                "sleep":       {"clip": "sleep", "secs": [12, 28], "next": {"idle": 1}},
                "crouch":      {"clip": "crouch", "once": True, "next": {"hop": 1}},
                "hop":         {"clip": "hop", "once": True, "move": "hop", "next": {"land": 1}},
                "land":        {"clip": "land", "once": True, "next": {"idle": 1}},
                "croak":       {"clip": "croak", "once": True, "next": {"idle": 1}},
                "tongue_catch": {"clip": "tongue_catch", "once": True, "next": {"idle": 1}},
                "peek":        {"clip": "peek", "once": True, "next": {"idle": 1}},
                "happy":       {"clip": "happy", "once": True, "next": {"idle": 1}},
            },
            "events": {"click": {"*": "happy"}, "startled": {"*": "hop"}},
        },
    },
    "pebble": {
        "implemented": True,
        "app": {
            "species": "Determined Penguin",
            "bio": "A clumsy little penguin who waddles, belly-slides and flaps with great determination.",
            "accent": "FF536B86", "stats": [4, 4, 3, 3, 4], "tags": ["penguin", "slide"],
            "scale": 1.5, "walk_speed": 22, "run_speed": 72, "call_hint": "Waddles over to you",
        },
        "actions": [
            {"key": "belly_slide", "label": "Belly slide", "hint": "Wheee!"},
            {"key": "spin", "label": "Do a spin", "hint": "Careful!"},
            {"key": "snow_play", "label": "Play in the snow", "hint": "A tiny flurry"},
        ],
        "graph": {
            "start": "idle",
            "nodes": {
                "idle":        {"clip": "idle", "secs": [3, 8], "blink": True,
                                "next": {"waddle": 26, "sleep": 8, "belly_slide": 12, "spin": 8, "flap": 8, "snow_play": 10, "idle": 28}},
                "sleep":       {"clip": "sleep", "secs": [14, 30], "next": {"idle": 1}},
                "waddle":      {"clip": "waddle", "secs": [4, 10], "move": "wander", "next": {"idle": 1}},
                "belly_slide": {"clip": "belly_slide", "secs": [2, 2], "move": "slide", "next": {"spin": 2, "idle": 3}},
                "spin":        {"clip": "spin", "once": True, "next": {"idle": 1}},
                "flap":        {"clip": "flap", "once": True, "next": {"idle": 1}},
                "snow_play":   {"clip": "snow_play", "once": True, "next": {"idle": 1}},
                "curious":     {"clip": "curious", "once": True, "next": {"idle": 1}},
                "happy":       {"clip": "happy", "once": True, "next": {"idle": 1}},
            },
            "events": {"click": {"*": "happy"}, "startled": {"*": "flap"}},
        },
    },
    "pudding": {
        "implemented": True,
        "app": {
            "species": "Spotted Seal", "bio": "Pudding scoots along the taskbar and balances a ball on her nose.",
            "accent": "FFE6D3BC", "stats": [3, 5, 4, 3, 4], "tags": ["seal"],
            "scale": 1.5, "walk_speed": 24, "run_speed": 65, "call_hint": "Scoots over to you",
        },
        "actions": [
            {"key": "balance_ball", "label": "Balance a ball", "hint": "Right on her nose"},
            {"key": "clap", "label": "Clap flippers", "hint": "An encore"},
            {"key": "float", "label": "Go for a float", "hint": "A quiet swim"},
        ],
        "graph": {
            "start": "idle",
            "nodes": {
                "idle": {"clip": "idle", "secs": [4, 9], "blink": True, "next": {"scoot": 4, "float": 2, "balance_ball": 2, "sleep": 1}},
                "scoot": {"clip": "scoot", "move": "wander", "secs": [4, 9], "next": {"idle": 1}},
                "float": {"clip": "float", "move": "swim", "secs": [5, 10], "next": {"surface": 1}},
                "surface": {"clip": "surface", "move": "surface", "once": True, "next": {"splash": 1}},
                "splash": {"clip": "splash", "once": True, "next": {"idle": 1}},
                "clap": {"clip": "clap", "once": True, "next": {"idle": 1}},
                "balance_ball": {"clip": "balance_ball", "once": True, "next": {"clap": 1}},
                "sleep": {"clip": "sleep", "secs": [12, 28], "next": {"idle": 1}},
            },
            "events": {"click": {"*": "clap"}, "startled": {"*": "scoot"}},
        },
    },
    "tater": {
        "implemented": True,
        "app": {
            "species": "Sleepy Capybara", "bio": "Tater takes slow walks and enjoys sharing a quiet spot with friends.",
            "accent": "FFE0AE79", "stats": [1, 5, 1, 2, 5], "tags": ["capybara"],
            "scale": 1.5, "walk_speed": 15, "run_speed": 48, "call_hint": "Waddles over slowly",
        },
        "actions": [
            {"key": "lounge", "label": "Lounge", "hint": "A sunny spot"},
            {"key": "nibble", "label": "Have a snack", "hint": "A little nibble"},
            {"key": "social_perch", "label": "Settle beside friends", "hint": "Room for company"},
        ],
        "graph": {
            "start": "idle",
            "nodes": {
                "idle": {"clip": "idle", "secs": [4, 10], "blink": True, "next": {"waddle": 3, "lounge": 6, "social_perch": 2, "nibble": 2}},
                "waddle": {"clip": "waddle", "move": "wander", "secs": [5, 12], "next": {"idle": 1}},
                "lounge": {"clip": "lounge", "secs": [12, 30], "next": {"sleep": 1, "idle": 2}},
                "sleep": {"clip": "sleep", "secs": [16, 32], "next": {"wake": 1}},
                "wake": {"clip": "wake", "once": True, "next": {"idle": 1}},
                "nibble": {"clip": "nibble", "once": True, "next": {"idle": 1}},
                "social_perch": {"clip": "social_perch", "secs": [8, 20], "next": {"idle": 1}},
            },
            "events": {"click": {"sleep": "wake", "*": "nibble"}, "startled": {"*": "wake"}},
        },
    },
    "sheldon": {
        "implemented": True,
        "app": {
            "species": "Sleepy Turtle",
            "bio": "Patient and gentle. Strolls very slowly, naps a lot, and hides in his shell when things get rowdy.",
            "accent": "FFDCEFC4", "stats": [1, 4, 1, 2, 5], "tags": ["turtle"],
            "scale": 1.5, "walk_speed": 12, "run_speed": 45, "call_hint": "Walks over... very slowly",
        },
        "extra_animations": {"hidden": A(1, 400, True)},
        "extra_skins": {"pink": "Rose shell with a blush rim"},
        "actions": [
            {"key": "retract", "label": "Hide in his shell", "hint": "He'll peek out when he's ready"},
            {"key": "nibble", "label": "Snack time", "hint": "A little leaf"},
        ],
        "graph": {
            "start": "idle",
            "nodes": {
                "idle":    {"clip": "idle", "secs": [3, 8], "blink": True,
                            "next": {"walk": 35, "sleep": 14, "retract": 10, "nibble": 12, "curious": 6, "idle": 23}},
                "walk":    {"clip": "walk", "secs": [5, 14], "move": "wander", "next": {"idle": 1}},
                "sleep":   {"clip": "sleep", "secs": [20, 50], "next": {"idle": 1}},
                "retract": {"clip": "retract", "once": True, "next": {"hidden": 1}},
                "hidden":  {"clip": "hidden", "secs": [3, 9], "next": {"peek": 55, "emerge": 45}},
                "peek":    {"clip": "peek", "once": True, "next": {"hidden": 40, "emerge": 60}},
                "emerge":  {"clip": "emerge", "once": True, "next": {"idle": 1}},
                "nibble":  {"clip": "nibble", "once": True, "next": {"idle": 1}},
                "curious": {"clip": "curious", "once": True, "next": {"idle": 1}},
                "happy":   {"clip": "happy", "once": True, "next": {"idle": 1}},
            },
            "events": {
                "click": {"hidden": "peek", "retract": "retract", "peek": "peek", "emerge": "emerge", "*": "happy"},
                "startled": {"hidden": "hidden", "retract": "retract", "peek": "retract", "*": "retract"},
            },
        },
    },
}


from new_animals import add_animals
add_animals(CHARACTERS, EXTENSIONS, character, animation)

def build():
    out = {}
    for key, spec in CHARACTERS.items():
        spec = json.loads(json.dumps(spec))
        ext = EXTENSIONS.get(key, {})
        spec["animations"].update(ext.get("extra_animations", {}))
        for k, v in ext.get("extra_skins", {}).items():
            spec["skins"][k] = {"description": v}
        for k in ("implemented", "app", "actions", "toggles", "graph"):
            if k in ext:
                spec[k] = ext[k]
        spec.setdefault("implemented", False)
        out[key] = spec
    return out


if __name__ == "__main__":
    root = Path(__file__).resolve().parents[2]
    path = root / "src" / "Registry" / "characters.json"
    path.write_text(json.dumps(build(), indent=1), encoding="utf-8")
    print("Exported", len(CHARACTERS), "characters to", path)
