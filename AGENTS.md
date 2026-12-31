# Instructions for AI tools

This is the only file that holds rules for AI tools in this repository. Codex, GitHub Copilot, Cursor, Zed and OpenCode read it directly. Claude Code reaches it through CLAUDE.md, and Gemini CLI through .gemini/settings.json. If a rule needs to change, change it here and nowhere else.

## Authorship

Using AI to write code, tests and documentation is fine. The human who opens the pull request is still the author of every line in it and is responsible for all of it, including the parts a tool wrote.

Commits stay clean. Do not add Co-authored-by, Signed-off-by, Assisted-by, Generated-by or any other trailer that names an AI tool or model. Do not add "Generated with" footers, robot emoji or links to agent sessions to commits, pull requests or comments. Do not change git user.name or user.email and do not commit under an AI identity. These defaults are switched off in the tool settings, and the pr-policy check rejects a pull request that contains them.

AI use is disclosed in one place only: the "AI assistance" section of the pull request description, written in plain words by the human author.

## Every change goes through a pull request

Never commit to the default branch and never push to it. Create a branch with a short descriptive name, commit there, push the branch and open a pull request using .github/pull_request_template.md. Never merge a pull request, approve one, enable auto-merge or force push to a shared branch. If you cannot open the pull request yourself, stop once the branch is pushed and give the human the description you would have used.

## Filling in the pull request template

All five sections must contain real content. The pr-policy check fails when a section is missing, empty, or only holds the placeholder comment.

"What changed?" describes in a few sentences what the code does differently after the merge.

"Why?" is the case for merging. Say what problem this solves and who it helps, and back it up with evidence a reviewer can check for themselves: a link to the issue or discussion, the documentation or specification you relied on, a measurement with the command that produced it. If you considered another approach, say why you did not take it.

"How did you test it?" says what you ran and what happened. Paste the real output inside a fenced code block. A bug fix should show a test or reproduction that fails before the change and passes after it. If something was not tested, say so plainly. Never invent output, numbers or links.

"Potential risks" is the case against merging. Every change has some: behaviour that changes for existing users, maintenance cost, performance, security, migration work, parts of the change you are unsure about, things you could not test. Write what you know. If you honestly see no risk, explain what you checked to reach that conclusion; "None" on its own is not accepted.

"AI assistance" says whether AI tools were used and for what, for example "Claude Code wrote the first draft of the parser change and the tests; I rewrote the error handling and checked every line." If no AI was used, write "None." Leave this section for the human to confirm. When you draft the description for someone, fill it in honestly and tell them to check it before submitting.

## When asked to review

If a human asks you to review a pull request, give the case for merging and the case against, each tied to evidence such as file and line references, tests you ran and what they printed, or documentation you checked. Point out where the author's evidence does not support their claims, and where their risk section misses something. Finish with what you would want confirmed before deciding. The decision belongs to the human reviewer, so never submit an approving review or a request for changes on their behalf.

## Writing style

This applies to commit messages, pull request titles and descriptions, review comments, code comments and every documentation page under docs/.

Write the way an engineer writes to a colleague, in plain sentences and short paragraphs. Do not use bullet points or bulleted lists. Do not use em dashes or en dashes; use a comma, a period, a colon or parentheses instead. Do not use emoji. Leave out filler at the start and end of a message such as "Great question", "Certainly", "I hope this helps" or "In summary". Avoid promotional words like seamless, cutting-edge or game-changing.

A commit message has a summary line under 72 characters written in the imperative ("Fix timeout when the cache is cold"), a blank line, then a body that explains why the change was made, wrapped at 72 characters. No headings or lists in commit messages.

Text inside fenced code blocks (logs, diffs, command output) is exempt from these style rules, so paste output there exactly as it appeared.

## Documentation pages

This repository holds the pages of cvr.wiki, an independent community guide to ChilloutVR published at https://cvr.wiki. It holds documentation only: the site that renders these pages is maintained separately and picks up this repository when it is deployed, so a change here is plain Markdown, MDX, JSON or C#. Everything lives in the docs folder: the pages themselves, `docs/api-examples` (the examples on the WASM type pages) and `docs/examples` (the full C# example scripts). Pages use Fumadocs Markdown, and https://fumadocs.dev/docs/next/markdown.md covers the syntax.

Pages live under docs/ and the URL is the file path served from the site root, so docs/wasm/events.md is /wasm/events. Use .md for plain pages and .mdx when a page uses components. Sidebar order comes from the meta.json in each folder. A folder without a pages list sorts its pages alphabetically, so a new file shows up on its own. In a folder with a pages list, add the new slug where it belongs; entries like ---Label--- are sidebar headings, and a folder's index page is the folder's own link and is not listed. The llms.txt files and the .md copy of every page are generated at build time, so never write them by hand. The C# files in docs/examples/ are served at /assets/examples/ for the script validator, and a page that embeds one of them must stay identical to the file.

Every page starts with YAML frontmatter holding a title and a one line description, with optional tags and an optional source naming the code the page documents (for example `source: "ABI.CCK.Components.ControlPoint (Assembly-CSharp.dll)"`). The body has no H1, because the title is rendered from the frontmatter. It opens with one or two plain sentences that say what the thing is and when you would use it (no "TL;DR" label), then uses H2 sections without skipping heading levels. Add a section only when it has something to say for this page; a fixed set of headings on every page reads like a template. Every code fence declares a language. Cross links use relative file paths such as ../permissions.md or site paths such as /wasm/permissions. Keep a page under about 400 lines and split it rather than letting it grow. The type pages under `docs/wasm/api/types/` are generated from the site's binding data and the examples in `docs/api-examples/`; edit the examples, not the generated pages.

In .mdx pages these components are available without an import: `<Aside type="note|tip|caution|danger" title="...">` or the equivalent `:::note[Title]` block syntax, `<CardGrid>`, `<Card title>`, `<LinkCard title description href>`, `<Badge text variant="success|note|tip|caution|danger">`, the Fumadocs built ins such as `<Callout>`, `<Cards>` and `<Tabs>`, and mermaid code blocks for diagrams.

Write for the person making the content, not for someone reading the game's source: the creator setting up components in Unity and the scripter writing C# or Lua. Document the surface they touch, which is the CCK components and their inspector fields, the API members a script calls, the events it receives, the attributes it uses and what players see in game. For each feature say what to write or set, when it takes effect, what it returns or changes, what the player sees, where it works (world, prop, avatar), what can go wrong and how to handle it, and the limits, and add a short working example where it helps. Turn mechanisms into behaviour: write "the player sees the prompt at most once per world load", not which internal method compares the request with the saved choices. Leave out the game's internal classes and managers, host functions and import names, marshalling structs, guest exports and internal call chains, and do not use the word "linker"; say which content types a thing works in instead. Name an internal detail only when a creator can see it or act on it: a log line, an error message, an exception type a script can catch, a file a player can find, or a setting. The frontmatter `source` records which code a page was checked against, so the prose does not need to cite it.

When a page does name code (a component, a type a script uses, or the frontmatter source), refer to it by its fully qualified type and the DLL it lives in, for example `ABI.CCK.Components.ControlPoint` in `Assembly-CSharp.dll`. Game code is in Assembly-CSharp.dll. CCK scripts compile into Assembly-CSharp.dll in the creator's project, and the CCK's Editor folders into Assembly-CSharp-Editor.dll. Never write file paths or .cs file names for game or CCK code and never write local machine paths. Describe behaviour as it works in the current game build, and only document what exists in the current game build or the current CCK. Quote signatures and short snippets only, never whole source files.

Never publish Steam branch keys; branch names and build IDs are fine. Never describe how the site is built, generated or deployed on a page. The scope is CCK components, avatars, WASM scripting and Lua scripting. Pages never use bullet points or bulleted lists and never use em dashes or en dashes. Write prose in short paragraphs, put reference material such as fields, parameters, API members and lookups in tables, and use a numbered list only for steps that must happen in order. Where a dash would go, use a comma, a period, a colon or parentheses. Text inside code blocks is exempt. Address the reader as "you", use the imperative for steps, name symbols in backticks, and use no emoji. Write like an experienced creator explaining the game to another: vary sentence length, use plain words ("is", "use", "shows"), and leave out filler, hype words and summaries that repeat the page.

## Translations

English is the source language. A translation of a page lives under `docs/<lang>/` at the same path as the English file, so the German copy of docs/linux.mdx is docs/de/linux.mdx and is served at /de/linux. The languages are de, fr, es, pt (Brazilian Portuguese), nl, sv, nb, da, fi, fil, pl, ru, ja, ko, zh (Simplified Chinese) and ar. A page that has no translation yet has no address in that language and is linked in English, so translate whole pages or nothing.

A translation keeps the English page's structure exactly: the same headings at the same levels, the same tables with the same rows, the same numbered steps, and byte for byte the same code blocks, inline code, link targets and MDX components. Only prose, link text, alt text, and the title and description in the frontmatter are translated; tags and source stay as they are. Links keep their English targets such as /wasm/events, because the site adds the language prefix. The writing rules above apply in every language: no bullet points, no em or en dashes, no emoji. Each translated page carries a `sourceHash` in its frontmatter, the first 12 hex digits of the SHA-256 of the English file it was made from; when you update a translation from a newer English page, update the hash too, or the page keeps telling readers it may be out of date. The type reference under docs/wasm/api/types/ is not translated for now; every language shows the English type pages. Pictures with text in them go in `docs/images/<section>/<lang>/`.

## Before you open the pull request

Run the page check, which needs only Python 3, on the files you changed (or with no arguments on every page), the link check and the tests:

```sh
python3 scripts/check_pages.py docs/wasm/events.md
python3 scripts/check_links.py
python3 -m unittest discover -s tests
```

Put what they printed under "How did you test it?". The link check covers every link between the pages, including sections and images, in all languages; when you rename a heading or move a page it names the links to update. The same checks run in CI on every pull request. Code samples on WASM pages can be checked in the validator at https://cvr.wiki/wasm/validator, and the maintainer previews the rendered pages before merging.

You can run the same check that CI runs on your own description before you open the pull request:

```sh
python3 scripts/pr_policy.py check-body pr-description.md
```
