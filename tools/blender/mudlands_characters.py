# Builds the Mudlands characters in Blender (tools/blender/mudkit.py): every mesh key of a character, checked
# against the poses its code animation reaches, rendered, and exported for Unity.
#   blender --background --python tools/blender/mudlands_characters.py -- silt
# or through the Blender MCP: set CHARACTERS = ["silt"] and exec this file.
# Writes Assets/Resources/SignalLost/MudCharacters/<Name>.fbx + <Name>Palette.json, art/mudlands-characters/<key>/
# previews, <key>_sheet.png and <key>_check.json (the clip check), and art/mudlands-characters/<Name>.blend.
# Options: --no-previews, --no-export, --no-check.
import sys, os, importlib, json, traceback
import bpy

REPO = os.environ.get("SIGNAL_LOST_REPO", os.path.abspath(os.path.join(os.path.dirname(__file__), "..", "..")))
HERE = os.path.join(REPO, "tools", "blender")
if HERE not in sys.path:
    sys.path.insert(0, HERE)

OUT = os.path.join(REPO, "signal-lost", "Assets", "Resources", "SignalLost", "MudCharacters")
ART = os.path.join(REPO, "art", "mudlands-characters")
NAMES = {"silt": "mud_silt", "kong": "mud_kong", "witch": "mud_witch", "clutch": "mud_clutch", "kart": "mud_kart",
         "bikes": "mud_bikes", "mice": "mud_mice"}

argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
opts = set(argv) | set(globals().get("OPTIONS", []))
wanted = [a for a in argv if a in NAMES] or globals().get("CHARACTERS") or list(NAMES)

import lowkit, bosskit, mudkit
for m in (lowkit, bosskit, mudkit):
    importlib.reload(m)
for dep in ("mud_kart", "mud_bikes"):  # shared by the riders' scripts (their ghosts)
    importlib.reload(importlib.import_module(dep))
results = {}
for key in wanted:
    try:
        mod = importlib.import_module(NAMES[key])
        importlib.reload(mod)
        rig = mod.build()
        info = {"triangles": rig.triangles()}
        body_keys = [k for k in rig.parts if k.startswith("otter_") and k not in getattr(mod, "PROP_KEYS", ())]
        if "--no-check" not in opts and getattr(mod, "CHECK", True):
            P = mod.poses()
            embeds = getattr(mod, "EMBED", ())
            check = rig.clip_check(P, ignore=list(getattr(mod, "IGNORE", ())) + list(embeds))
            embed = rig.embed_check(P, embeds)
            gaps = rig.gap_check(P, getattr(mod, "GAPS", ()))
            os.makedirs(ART, exist_ok=True)
            with open(os.path.join(ART, key + "_check.json"), "w") as f:
                json.dump({"clips": check, "embedded": embed, "gaps": gaps}, f, indent=1)
            # gaps: the worst stretch per joint over all poses, as "instance cm @pose#target"
            worst = {}
            for pn, v in gaps.items():
                for nm, cm, ti in v:
                    if cm > worst.get(nm, (0,))[0]:
                        worst[nm] = (cm, "%s#%d" % (pn, ti))
            info["gaps"] = {k: "%.1f @%s" % v for k, v in worst.items()}
            # one line per pose with clips: the worst few, as "a>b depth"
            info["clips"] = {k: ["%s>%s %.1f" % (c[0], c[1], c[2]) for c in v[:4]] for k, v in check.items() if v}
            # A character that keeps its code model's tested shapes can name that model (baseline(): the same rig with
            # the code's shapes): then what matters is what got worse than the model already in the game.
            if hasattr(mod, "baseline"):
                base = mod.baseline().clip_check(P, ignore=list(getattr(mod, "IGNORE", ())) + list(embeds), report_limit=0)
                full = rig.clip_check(P, ignore=list(getattr(mod, "IGNORE", ())) + list(embeds), report_limit=0)
                worse = {}
                for pn, v in full.items():
                    was = {}
                    for c in base.get(pn, []):
                        was[(c[0], c[1])] = max(was.get((c[0], c[1]), 0), c[2])
                    for c in v:
                        if c[2] > was.get((c[0], c[1]), 0) + 1.5:
                            k = c[0] + ">" + c[1]
                            if c[2] > worse.get(k, (0,))[0]:
                                worse[k] = (c[2], pn, round(was.get((c[0], c[1]), 0), 1))
                info["worse_than_code"] = worse
                with open(os.path.join(ART, key + "_check.json"), "w") as f:
                    json.dump({"clips": full, "embedded": embed, "gaps": gaps, "code_model": base, "worse": worse}, f, indent=1)
            info["embedded"] = embed
        if "--no-export" not in opts:
            rig.export(os.path.join(OUT, rig.name + ".fbx"), os.path.join(OUT, rig.name + "Palette.json"))
            os.makedirs(ART, exist_ok=True)
            bpy.ops.wm.save_as_mainfile(filepath=os.path.join(ART, rig.name + ".blend"), copy=True)
        if "--no-previews" not in opts:
            renders = rig.render(mod.poses(), mod.shots(), os.path.join(ART, key))
            mudkit.contact_sheet(renders, os.path.join(ART, key + "_sheet.png"), cols=6, scale=1)
            info["renders"] = len(renders)
        results[key] = info
    except Exception:
        results[key] = {"error": traceback.format_exc()}
print("CHARACTERS_RESULT", json.dumps(results))
