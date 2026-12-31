#!/usr/bin/env python3
"""Checks every link between the pages in docs/: the page or file exists, and so does the section.

Usage:
  check_links.py [DOCS_DIR]     check all pages (default: docs next to this script's folder)

Links are resolved the way the site does it. A relative link starts from the page's file
(`events.md#x`, `../lua/index.md`, `cvr-pointer` for a page in the same folder) or from its URL
(`../wasm/`); a link that starts with / starts from the site root. In a translation a link opens
the target's translation, or the English page when there is none, so both have the same links.
A section is the id of a heading: its text in lower case with dashes, or the id written as
`## Heading [#id]`. Links to other websites are not checked here.

Exit status is 0 when every link works and 1 when any is broken.
Uses only the Python standard library.
"""
from __future__ import annotations

import difflib
import json
import posixpath
import re
import sys
import unicodedata
from pathlib import Path
from urllib.parse import unquote

LANGS = {"ar", "da", "de", "es", "fi", "fil", "fr", "ja", "ko", "nb", "nl", "pl", "pt", "ru", "sv", "zh"}
NOT_PAGES = {"api-examples", "examples", "images"}
# served by the site itself, not from this repository
SITE_FILES = re.compile(r"/(api|og)(/|$)|/(llms|llms-full)\.txt$|/(sitemap\.xml|robots\.txt)$|/assets/(?!examples/)")

FENCE = re.compile(r"^([ \t]*)(`{3,}|~{3,})[^\n]*\n.*?^[ \t]*\2[`~]*[ \t]*$", re.S | re.M)
INLINE = re.compile(r"(`+)(?!`)(?:(?!\n\n).)*?(?<!`)\1(?!`)", re.S)
COMMENT = re.compile(r"<!--.*?-->", re.S)
MDX_COMMENT = re.compile(r"\{/\*.*?\*/\}", re.S)  # plain text in .md pages
HEAD = re.compile(r"^(#{1,6})[ \t]+(.+?)[ \t]*$", re.M)
CUSTOM = re.compile(r"\s*\[#([^\]]+)\]\s*$")
MD_LINK = re.compile(r"\]\(\s*<?([^)\s>]+)>?(?:\s+[\"'][^)]*[\"'])?\s*\)")
REF_LINK = re.compile(r"^\[[^\]]+\]:[ \t]*<?(\S+?)>?(?:[ \t]|$)", re.M)
ATTR = re.compile(r"\b(?:href|src)=(?:\"([^\"]*)\"|'([^']*)'|\{\s*[\"'`]([^\"'`]*)[\"'`]\s*\})")
BARE = re.compile(r"(?<![\w\"'=(<\]/])https?://[^\s<>`\"]+|(?<=\()https?://[^\s<>`\"]+")
ID = re.compile(r"\bid=(?:\"([^\"]+)\"|\{\s*[\"']([^\"']+)[\"']\s*\})")


def blank(text: str, pattern: re.Pattern) -> str:
    """Replaces matches with spaces, so line numbers and positions stay the same."""
    return pattern.sub(lambda m: re.sub(r"[^\n]", " ", m.group(0)), text)


def slug(text: str) -> str:
    text = re.sub(r"`([^`]*)`", r"\1", text)
    text = re.sub(r"\[([^\]]*)\]\([^)]*\)", r"\1", text)
    text = re.sub(r"(\*\*|__|\*|(?<!\w)_)(\S(?:.*?\S)?)\1", r"\2", text)
    out = []
    for ch in text.lower():
        if ch in " -_" or unicodedata.category(ch)[0] in "LNM":
            out.append("-" if ch == " " else ch)
    return "".join(out)


class Page:
    def __init__(self, path: Path, rel: str):
        self.path, self.rel = path, rel
        first = rel.split("/")[0]
        self.lang = first if first in LANGS else "en"
        self.file = rel[len(first) + 1:] if self.lang != "en" else rel  # as in the English folder
        self.slug = page_slug(self.file)
        self.text = path.read_text(encoding="utf-8")
        self.body = blank(blank(self.text, FENCE), COMMENT)
        if rel.endswith(".mdx"):
            self.body = blank(self.body, MDX_COMMENT)
        self._ids: set[str] | None = None

    @property
    def ids(self) -> set[str]:
        if self._ids is None:
            seen: dict[str, int] = {}
            self._ids = {a or b for a, b in ID.findall(self.body)}
            front = re.match(r"\A---\n.*?\n---\n", self.body, re.S)
            for m in HEAD.finditer(self.body, front.end() if front else 0):
                custom = CUSTOM.search(m.group(2))
                base = custom.group(1) if custom else slug(m.group(2))
                n = seen.get(base, 0)
                seen[base] = n + 1
                self._ids.add(base if n == 0 else f"{base}-{n}")
        return self._ids


def page_slug(file: str) -> str:
    file = re.sub(r"\.mdx?$", "", file)
    return re.sub(r"(^|/)index$", "", file).strip("/")


def load(docs: Path) -> dict[tuple[str, str], Page]:
    pages = {}
    for path in sorted(docs.rglob("*.md")) + sorted(docs.rglob("*.mdx")):
        rel = path.relative_to(docs).as_posix()
        if rel.split("/")[0] in NOT_PAGES:
            continue
        page = Page(path, rel)
        pages[(page.lang, page.slug)] = page
    return pages


def links(page: Page):
    """(position, link) of every link in the page, outside code."""
    text = blank(page.body, INLINE)
    front = re.match(r"\A---\n.*?\n---\n", text, re.S)
    start = front.end() if front else 0
    for pattern in (MD_LINK, REF_LINK, ATTR):
        for m in pattern.finditer(text, start):
            yield m.start(), next((g for g in m.groups() if g is not None), "")
    # addresses written out in the text; the site links them up to the next space
    for m in BARE.finditer(blank(text, MD_LINK), start):
        address = m.group(0)
        while address and (address[-1] in ".,;:!?*_~" or (address[-1] == ")" and address.count(")") > address.count("("))):
            address = address[:-1]
        yield m.start(), address


def check(page: Page, link: str, pages: dict, docs: Path) -> str | None:
    """Why a link is broken, or None when it works or is not ours to check."""
    link = link.strip()
    site = re.match(r"https?://(?:www\.)?cvr\.wiki(?=[/#?]|$)", link, re.I)
    if re.match(r"https?://", link) and re.search(r"[^\x00-\x7f]", link):
        return "the address runs into the text after it; put a space between them"
    if site:
        link = link[site.end():] or "/"
    if not link or re.match(r"([a-z][a-z0-9+.-]*:|//)", link, re.I):
        return None
    path, _, anchor = link.partition("#")
    path, anchor = unquote(path.split("?")[0]), unquote(anchor)

    if not path:
        target = page
    else:
        if site and re.search(r"\.md$", path):  # the Markdown copy of a page
            path = path[:-3]
        if SITE_FILES.match(path):
            return None
        if path.startswith("/assets/examples/"):
            return None if (docs / path[len("/assets/"):]).is_file() else "no such file"
        if path.endswith("/llms-full.txt"):  # one per folder with a start page
            folder = pages.get(("en", path[1:-len("/llms-full.txt")]))
            return None if folder and folder.path.stem == "index" else "no such section"
        if path.startswith("/images/"):
            return None if (docs / path[1:]).is_file() else "no such image"
        lang, target = page.lang, None
        if path.startswith("/"):
            first = path.strip("/").split("/")[0]
            if first in LANGS:
                lang, path = first, path[len(first) + 1:]
            elif site:  # a full address opens the page it names, which is the English one
                lang = "en"
            candidates = [page_slug(path.strip("/"))]
        else:
            candidates = []
            from_file = posixpath.normpath(posixpath.join(posixpath.dirname(page.file), path))
            if not from_file.startswith(".."):
                candidates.append(page_slug("" if from_file == "." else from_file))
            candidates.append(page_slug(posixpath.normpath(posixpath.join("/", page.slug, "..", path)).strip("/")))
        for candidate in candidates:
            target = pages.get((lang, candidate)) or pages.get(("en", candidate))
            if target:
                break
        if not target:
            if not path.startswith("/") and (page.path.parent / path).is_file():
                return None
            names = [s for (l, s) in pages if l == "en"]
            last = candidates[0].split("/")[-1]
            near = [n for n in names if n.split("/")[-1] == last] or difflib.get_close_matches(candidates[0], names, 1, 0.75)
            return "no such page" + (f"; did you mean /{near[0]}" if near else "")
    if anchor and anchor not in target.ids and anchor != "top":
        near = difflib.get_close_matches(anchor, sorted(target.ids), 1, 0.6)
        return f"no section #{anchor} on /{target.slug}" + (f"; did you mean #{near[0]}" if near else "")
    return None


def menu_problems(docs: Path):
    """(file, entry) of menu entries in meta.json files that name no page or folder."""
    for meta in sorted(docs.rglob("meta.json")):
        if meta.relative_to(docs).parts[0] in NOT_PAGES:
            continue
        for entry in json.loads(meta.read_text(encoding="utf-8")).get("pages", []):
            if re.match(r"---|\.\.\.$|\[|external:", entry):  # separators, "the rest", links
                continue
            target = (meta.parent / re.sub(r"^(\.\.\.|!)", "", entry)).relative_to(docs)
            # the menu of a translation opens the English page where there is no translation
            english = [Path(*target.parts[1:])] if target.parts[0] in LANGS else []
            if not any((docs / t).is_dir() or (docs / f"{t}.md").is_file() or (docs / f"{t}.mdx").is_file() for t in [target, *english]):
                yield meta.relative_to(docs).as_posix(), entry


def main(argv: list[str]) -> int:
    docs = Path(argv[1]) if len(argv) > 1 else Path(__file__).resolve().parent.parent / "docs"
    pages = load(docs)
    checked = broken = 0
    for page in pages.values():
        for pos, link in links(page):
            checked += 1
            why = check(page, link, pages, docs)
            if why:
                broken += 1
                print(f"docs/{page.rel}:{page.text.count(chr(10), 0, pos) + 1}: {link}: {why}")
    for file, entry in menu_problems(docs):
        broken += 1
        print(f"docs/{file}: {entry}: the menu names a page that does not exist")
    print(f"{len(pages)} pages, {checked} links checked, {broken} broken")
    return 1 if broken else 0


if __name__ == "__main__":
    sys.exit(main(sys.argv))
