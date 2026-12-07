"""Checks lang/: en.json lists exactly the texts the code passes to Lang.T, and every other file is a valid translation.
With --update it first writes en.json from the code."""
import glob, json, os, re, sys

root = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
place = re.compile(r"\{(\d+)[^{}]*\}")
problems = []

ordered = []
for path in sorted(glob.glob(os.path.join(root, "*.cs"))):
    with open(path, encoding="utf-8") as f:
        for m in re.finditer(r'Lang\.T\("((?:[^"\\]|\\.)*)"\)', f.read()):
            text = json.loads('"' + m.group(1) + '"')
            if text not in ordered:
                ordered.append(text)
code_texts = set(ordered)

if "--update" in sys.argv[1:]:
    os.makedirs(os.path.join(root, "lang"), exist_ok=True)
    with open(os.path.join(root, "lang", "en.json"), "w", encoding="utf-8", newline="\n") as f:
        json.dump({t: t for t in ordered}, f, ensure_ascii=False, indent=2)
        f.write("\n")

def read(path):
    try:
        with open(path, encoding="utf-8-sig") as f:
            data = json.load(f)
    except Exception as e:
        problems.append(f"{os.path.basename(path)}: not valid JSON ({e})")
        return None
    if not isinstance(data, dict) or not all(isinstance(k, str) and isinstance(v, str) for k, v in data.items()):
        problems.append(f"{os.path.basename(path)}: must be one object of \"English\": \"translation\" pairs")
        return None
    return data

english = read(os.path.join(root, "lang", "en.json")) or {}
for k, v in english.items():
    if k != v:
        problems.append(f"en.json: \"{k}\" must map to itself")
for missing in sorted(code_texts - english.keys()):
    problems.append(f"en.json: missing \"{missing}\" (used in the code)")
for extra in sorted(english.keys() - code_texts):
    problems.append(f"en.json: \"{extra}\" is not used in the code")

for path in sorted(glob.glob(os.path.join(root, "lang", "*.json"))):
    name = os.path.basename(path)
    if name == "en.json":
        continue
    data = read(path)
    if data is None:
        continue
    for k, v in data.items():
        if k not in english:
            problems.append(f"{name}: \"{k}\" is not an English text from en.json")
            continue
        wrong = {m.group(1) for m in place.finditer(v)} - {m.group(1) for m in place.finditer(k)}
        bare = place.sub("", v)
        if wrong:
            problems.append(f"{name}: \"{k}\" has {{{', '.join(sorted(wrong))}}} that the English does not have")
        elif "{" in bare or "}" in bare:
            problems.append(f"{name}: \"{k}\" has a {{ or }} without its partner")

for p in problems:
    print(p)
print(f"{len(code_texts)} texts, {len(glob.glob(os.path.join(root, 'lang', '*.json')))} language files, {len(problems)} problems")
sys.exit(1 if problems else 0)
