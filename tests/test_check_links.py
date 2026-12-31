"""Tests for scripts/check_links.py. Run: python3 -m unittest discover -s tests"""
import sys
import tempfile
import unittest
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent.parent / "scripts"))
import check_links  # noqa: E402

PAGES = {
    "index.mdx": "---\ntitle: Home\n---\n",
    "linux.mdx": "---\ntitle: Linux\n---\n## Videos don't play\n\n## Setup [#start]\n\n## Setup\n\n## Setup\n",
    "cck/index.md": "---\ntitle: CCK\n---\n",
    "cck/layers.md": "---\ntitle: Layers\n---\n### The `Water` layer\n",
    "cck/components/index.md": "---\ntitle: Components\n---\n",
    "cck/components/cvr-pointer.mdx": "---\ntitle: CVR Pointer\n---\n<div id=\"by-hand\">x</div>\n",
    "de/linux.mdx": "---\ntitle: Linux\n---\n## Videos laufen nicht [#videos-dont-play]\n",
    "de/cck/components/index.md": "---\ntitle: Komponenten\n---\n",
}


class LinkTest(unittest.TestCase):
    def setUp(self):
        self.tmp = tempfile.TemporaryDirectory()
        self.docs = Path(self.tmp.name) / "docs"
        for rel, text in PAGES.items():
            self.write(rel, text)
        self.write("images/linux/step.webp", "x")
        self.write("examples/Counter.cs", "x")

    def tearDown(self):
        self.tmp.cleanup()

    def write(self, rel, text):
        path = self.docs / rel
        path.parent.mkdir(parents=True, exist_ok=True)
        path.write_text(text, encoding="utf-8")

    def broken(self, rel, body):
        """The links reported for a page with this body."""
        self.write(rel, "---\ntitle: Test\n---\n" + body)
        pages = check_links.load(self.docs)
        page = next(p for p in pages.values() if p.rel == rel)
        return [link for _, link in check_links.links(page) if check_links.check(page, link, pages, self.docs)]

    def test_links_that_work(self):
        body = """[a](layers.md) [b](./components/cvr-pointer.mdx) [c](components/) [d](/linux) [e](/linux#videos-dont-play)
[f](../linux.mdx#start) [g](/linux#setup-1) [h](layers.md#the-water-layer) [i](/cck/components/cvr-pointer#by-hand) [j](#here)
![k](/images/linux/step.webp) [l](/assets/examples/Counter.cs) [m](/api/mcp) [n](/llms.txt) [o](/cck/llms-full.txt)
[p](https://example.org/nowhere) [q](mailto:a@example.org) [r](https://cvr.wiki/linux) see https://cvr.wiki/cck/layers.md.
<Card title="x" href="/cck/components" /> <a href="../linux">x</a> [s](/cck/layers "Title") <https://cvr.wiki/cck>
`[t](nope.md)`

## Here

```md
[v](nope.md)
```
"""
        self.assertEqual(self.broken("cck/test.md", body), [])

    def test_links_that_do_not(self):
        cases = ["nope.md", "../nope", "/cck/nope", "/linux#nope", "layers.md#nope", "#nope", "/images/linux/nope.webp",
                 "/assets/examples/Nope.cs", "https://cvr.wiki/nope", "https://cvr.wiki/linux#nope"]
        for link in cases:
            with self.subTest(link):
                self.assertEqual(self.broken("cck/test.md", f"[x]({link})\n"), [link])
        self.assertEqual(self.broken("cck/test.md", '<Card href="/cck/nope" />\n'), ["/cck/nope"])

    def test_comments(self):
        self.assertEqual(self.broken("cck/other.mdx", "{/* [u](nope.md) */} <!-- [u](nope.md) -->\n"), [])
        # the site shows this one as text in .md pages, link included
        self.assertEqual(self.broken("cck/test.md", "{/* [u](nope.md) */}\n"), ["nope.md"])

    def test_section_files(self):
        self.assertEqual(self.broken("cck/test.md", "[x](/lua/llms-full.txt) [y](/linux/llms-full.txt)\n"), ["/lua/llms-full.txt", "/linux/llms-full.txt"])

    def test_menu(self):
        self.write("cck/meta.json", '{"pages": ["---Start---", "layers", "components", "...", "nope"]}')
        self.write("de/cck/meta.json", '{"pages": ["components", "layers", "gone"]}')
        self.assertEqual(list(check_links.menu_problems(self.docs)), [("cck/meta.json", "nope"), ("de/cck/meta.json", "gone")])
        self.assertEqual(check_links.main(["check_links.py", str(self.docs)]), 1)

    def test_translations(self):
        # a page without a translation is linked in English
        self.assertEqual(self.broken("de/cck/test.md", "[a](components/) [b](layers.md) [c](../linux.mdx#videos-dont-play)\n"), [])
        # the German page has no such section, although the English one has
        self.assertEqual(self.broken("de/cck/test.md", "[c](/linux#start)\n"), ["/linux#start"])
        self.assertEqual(self.broken("de/cck/test.md", "[c](components/nope.md)\n"), ["components/nope.md"])
        # a full address opens the English page, whatever language it is written in
        self.assertEqual(self.broken("de/cck/test.md", "[c](https://cvr.wiki/linux#start)\n"), [])

    def test_address_that_runs_into_the_text(self):
        for body in ("(https://cvr.wiki/linux)에서\n", "https://cvr.wiki/linux。次\n", "（https://example.org/a）、次\n"):
            with self.subTest(body):
                self.assertEqual(len(self.broken("ko/test.md", body)), 1)
        self.assertEqual(self.broken("ko/test.md", "(https://cvr.wiki/linux )에서\n"), [])

    def test_exit_status(self):
        self.assertEqual(check_links.main(["check_links.py", str(self.docs)]), 0)
        self.write("cck/test.md", "---\ntitle: Test\n---\n[x](nope.md)\n")
        self.assertEqual(check_links.main(["check_links.py", str(self.docs)]), 1)


if __name__ == "__main__":
    unittest.main()
