# cvr.wiki

An independent, community-written guide to ChilloutVR content creation: CCK components, avatars, Lua scripting and WASM scripting. It is not affiliated with the ChilloutVR Team.

Live at https://cvr.wiki

## What is in this repository

The pages of the site, and nothing else, all in the `docs` folder. Every page is a Markdown file whose path is its URL, so `docs/wasm/events.md` is https://cvr.wiki/wasm/events. `docs/api-examples` holds the examples on the WASM type reference pages, and `docs/examples` the full C# example scripts. The site that renders them is maintained separately and is rebuilt from this repository when changes are merged.

To change a page, edit its file and open a pull request. Check your pages with `python3 scripts/check_pages.py` and the links between them with `python3 scripts/check_links.py` (Python 3, no other setup).

## For tools and agents

| URL                        | What it serves                                                          |
| -------------------------- | ----------------------------------------------------------------------- |
| `/llms.txt`                | Index of every page                                                     |
| `/llms-full.txt`           | All pages in one file                                                   |
| `/<section>/llms-full.txt` | One section, such as `/wasm/api/llms-full.txt`                          |
| `/<page>.md`               | The Markdown of one page, such as `/wasm/events.md`                     |
| `/api/mcp`                 | MCP server (streamable HTTP) with `list_pages`, `get_page` and `search` |

Pages also return Markdown when requested with `Accept: text/markdown`.

## Writing pages

See [CONTRIBUTING.md](CONTRIBUTING.md) for how changes are made and [AGENTS.md](AGENTS.md) for the page format and content rules.
