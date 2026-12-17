"""Definitions shared by the registry exporter."""
def add_animals(characters, extensions, character, animation):
    A = animation
    descriptions = {
        "inky": ("Inky", "Curious purple octopus with eight curled arms.", "Curious and mischievous",
                 ["aquatic"], {}, {"swim": A(8, 110, True), "curious": A(6, 180), "ink": A(6, 150), "latch": A(4, 220),
                  "camouflage": A(4, 400), "sleep": A(6, 450, True)}),
        "boop": ("Boop", "Fluffy cream sheep with a dark face and springy legs.", "Bouncy and affectionate",
                 ["ground", "hop"], {}, {"walk": A(8, 110, True), "hop": A(6, 100), "graze": A(6, 280), "trim": A(6, 160),
                  "sleep": A(6, 450, True), "happy": A(6, 110)}),
        "teddy": ("Teddy", "A spotted male white-tailed deer with branching antlers.",
                  "Gentle, curious and fond of fireflies", ["ground", "deer"],
                  {"rudolph": "Red nose and warm coat",
                   "heart": "Pink coat and heart-shaped antlers",
                   "white_tail": "Grey-brown coat and a bright white tail",
                   "snowy": "White coat and icy antlers"},
                  {"walk": A(8, 110, True), "run": A(6, 80, True), "hop": A(6, 100), "graze": A(8, 280), "happy": A(6, 140),
                   "sleep": A(6, 450, True), "greet": A(6, 200)})
    }
    actions = {
        "inky": [("ink", "Spray nearby", "Aim at a nearby land friend"),
                 ("camouflage", "Camouflage", "Blend into the surroundings"),
                 ("latch", "Catch a ride", "Latch onto a nearby swimmer"),
                 ("cave", "Visit the cave", "Rest in his underwater cave")],
        "boop": [("trim", "Ask Arpita to trim wool", "Arpita gives Boop a haircut")],
        "teddy": [("fireflies", "Release fireflies", "Let the fireflies fly from his antlers"),
                  ("greet", "Greet Teddy", "A gentle bow"),
                  ("ride", "Give Arpita a ride", "She hops on and off they go")]
    }
    apps = {
        "inky": ("Mischievous Octopus", "Inky explores the water, blends in and sprays nearby friends.",
                 "FFB988D5", [4, 3, 5, 3, 3], 1.5, 30, 90),
        "boop": ("Bouncy Sheep", "Boop bounces across the grass and loves a trim from Arpita.",
                 "FFE8D9C3", [5, 5, 2, 2, 3], 1.5, 30, 110),
        "teddy": ("Male Deer", "Teddy gathers fireflies around his antlers and enjoys gentle walks.",
                  "FFC89165", [3, 4, 2, 2, 3], 1.5, 32, 150)
    }
    for key, (name, appearance, personality, controllers, skins, clips) in descriptions.items():
        characters[key] = character(name, appearance, personality, controllers, skins, clips, "Uses shared movement and animal interactions.")
        species, bio, accent, stats, scale, walk, run = apps[key]
        nodes = {
            "idle": {"clip": "idle", "secs": [3, 7], "next": {"move": 5, "sleep": 1, **({"curious": 2} if key == "inky" else {"graze": 3})}},
            "move": {"clip": "swim" if key == "inky" else "walk",
                     "move": "swim" if key == "inky" else "wander",
                     "secs": [4, 10], "next": {"idle": 1}},
            "sleep": {"clip": "sleep", "secs": [12, 28], "next": {"idle": 1}}
        }
        if key == "inky": nodes["curious"] = {"clip": "curious", "secs": [2, 4], "next": {"idle": 1, "move": 2}}
        else:
            nodes["hop"] = {"clip": "hop", "move": "hop", "secs": [2, 2], "next": {"hop": 5, "idle": 1, "move": 1}}        # several in a row, the same way
            nodes["idle"]["next"]["hop"] = 5 if key == "boop" else 2
            nodes["graze"] = {"clip": "graze", "secs": [5, 11], "next": {"idle": 2, "move": 1}}
        if key == "teddy":
            nodes["greet"] = {"clip": "greet", "once": True, "next": {"idle": 1}}
        extensions[key] = {"implemented": True,
            "app": {"species": species, "bio": bio, "accent": accent, "stats": stats,
                    "tags": [key, "aquatic" if key == "inky" else "land"], "scale": scale,
                    "walk_speed": walk, "run_speed": run},
            "actions": [{"key": k, "label": label, "hint": hint} for k, label, hint in actions[key]],
            "graph": {"start": "idle", "nodes": nodes, "events": {"click": {"*": "move" if key == "inky" else "hop"}}}}
