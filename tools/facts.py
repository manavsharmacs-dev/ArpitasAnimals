"""Copies Atlas's facts out of src/Core/FactLibrary.cs for the Mac app.  Run: python3 tools/facts.py -> mac/art/facts.json"""
import json, re
from pathlib import Path
ROOT = Path(__file__).resolve().parent.parent
src = (ROOT / "src/Core/FactLibrary.cs").read_text()
src = src[src.index("Owls"):]
facts = [s.encode().decode("unicode_escape") if "\\" in s else s for s in re.findall(r'"((?:[^"\\]|\\.)+)"', src)]
facts = [f for f in facts if len(f) > 25 and f[-1] in '.!?']
(ROOT / "mac/art/facts.json").write_text(json.dumps(facts, indent=0, ensure_ascii=False) + "\n")
print(len(facts), "facts")
