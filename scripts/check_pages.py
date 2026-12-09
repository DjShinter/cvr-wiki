"""Check docs pages and examples against the page rules in AGENTS.md.

Usage:
  python3 scripts/check_pages.py                 check every page
  python3 scripts/check_pages.py FILE [FILE ...]  check only these files

Needs only Python 3. Prints one line per problem and exits 1 when there are any.
"""

import json
import re
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
DOCS = ROOT / "docs"
API_EXAMPLES = DOCS / "api-examples"
EXAMPLES = DOCS / "examples"

FRONTMATTER = re.compile(r"\A---\n(.*?)\n---\n", re.S)
FENCE = re.compile(r"^\s{0,3}(```|~~~)(.*)$")
INLINE_CODE = re.compile(r"`[^`\n]*`")
BULLET = re.compile(r"^\s{0,3}[-*+•]\s+\S")
DASH = re.compile(r"[‒–—―]")
DECOMPILE = re.compile(r"\bdecompil", re.I)
LOCAL_PATH = re.compile(r"(/home/\w+|/Users/\w+|[A-Z]:\\Users\\)")
H1 = re.compile(r"^#\s")


def check_page(path: Path) -> list[str]:
    rel = path.relative_to(ROOT).as_posix()
    text = path.read_text(encoding="utf-8")
    problems = []
    fm = FRONTMATTER.match(text)
    if not fm:
        return [f"{rel}: missing YAML frontmatter"]
    head = fm.group(1)
    for field in ("title", "description"):
        if not re.search(rf"^{field}:\s*\S", head, re.M):
            problems.append(f"{rel}: frontmatter has no {field}")
    historical = "/changelog/" in rel
    start = text.count("\n", 0, fm.end()) + 1
    in_fence = False
    for n, line in enumerate(text[fm.end():].splitlines(), start + 1):
        fence = FENCE.match(line)
        if fence:
            if not in_fence and not fence.group(2).strip():
                problems.append(f"{rel}:{n}: code fence without a language")
            in_fence = not in_fence
            continue
        if in_fence:
            continue
        prose = INLINE_CODE.sub("", line)
        if H1.match(prose):
            problems.append(f"{rel}:{n}: H1 heading; the title comes from the frontmatter, start at ##")
        if BULLET.match(line):  # the real line: "`A`- ja `B`-..." is a sentence, not a bullet
            problems.append(f"{rel}:{n}: bullet list; use prose, a table, or a numbered list for ordered steps")
        if DASH.search(prose):
            problems.append(f"{rel}:{n}: em or en dash; use a comma, period, colon or parentheses")
        if DECOMPILE.search(prose) and not historical:
            problems.append(f"{rel}:{n}: say 'the current game build' instead of decompile")
        if LOCAL_PATH.search(line):
            problems.append(f"{rel}:{n}: local machine path")
    if in_fence:
        problems.append(f"{rel}: a code fence is never closed")
    return problems


def check_api_example(path: Path) -> list[str]:
    rel = path.relative_to(ROOT).as_posix()
    try:
        data = json.loads(path.read_text(encoding="utf-8"))
    except json.JSONDecodeError as e:
        return [f"{rel}: invalid JSON: {e}"]
    problems = []
    if not isinstance(data.get("type"), str):
        problems.append(f"{rel}: no \"type\"")
    entries = [("example", data["example"])] if "example" in data else []
    entries += list(data.get("members", {}).items())
    for name, ex in entries:
        if not isinstance(ex, dict):
            problems.append(f"{rel}: {name} is not an object")
            continue
        for field in ("code", "target", "explanation"):
            if not str(ex.get(field, "")).strip():
                problems.append(f"{rel}: {name} has no {field}")
        if ex.get("target") not in (None, "world", "prop", "avatar"):
            problems.append(f"{rel}: {name} target must be world, prop or avatar")
        if DASH.search(str(ex.get("explanation", "")) + str(ex.get("title", ""))):
            problems.append(f"{rel}: {name} explanation uses an em or en dash")
    return problems


def main(args: list[str]) -> int:
    if args:
        files = [Path(a).resolve() for a in args]
    else:
        pages = [p for p in sorted(DOCS.rglob("*.md*")) if p.suffix in (".md", ".mdx") and API_EXAMPLES not in p.parents and EXAMPLES not in p.parents]
        files = pages + sorted(API_EXAMPLES.glob("*.json"))
    problems = []
    for f in files:
        if not f.is_file():
            continue
        if f.suffix in (".md", ".mdx") and DOCS in f.parents and API_EXAMPLES not in f.parents:
            problems += check_page(f)
        elif f.suffix == ".json" and f.parent == API_EXAMPLES:
            problems += check_api_example(f)
    for p in problems:
        print(p)
    print(f"{len(files)} files checked, {len(problems)} problems")
    return 1 if problems else 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
