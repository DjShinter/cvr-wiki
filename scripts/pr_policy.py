#!/usr/bin/env python3
"""Checks pull requests and commits against the rules in AGENTS.md.

Usage:
  pr_policy.py check-body FILE [--title TITLE]   check a PR description saved to a file
  pr_policy.py check-pr EVENT_JSON               check the PR in a GitHub event payload
  pr_policy.py check-commits BASE HEAD           check every non-merge commit in BASE..HEAD

Exit status is 0 when everything passes and 1 when anything fails.
Uses only the Python standard library.
"""

import json
import re
import subprocess
import sys

REQUIRED_SECTIONS = [
    "What changed?",
    "Why?",
    "How did you test it?",
    "Potential risks",
    "AI assistance",
]
MIN_SECTION_CHARS = 20
# "None." is a complete answer for the AI section, so it gets a lower bar.
MIN_CHARS_OVERRIDE = {"ai assistance": 4}
EMPTY_RISK_ANSWERS = {"none", "n/a", "na", "no", "nothing", "no risks", "none known", "no risk"}

# Commit identities used by AI tools. Matched against author, committer and
# co-author emails. Human employees of AI companies are not matched.
AI_EMAILS = re.compile(
    r"noreply@anthropic\.com|claude@anthropic\.com|copilot@users\.noreply\.github\.com"
    r"|copilot-swe-agent|cursoragent@cursor\.com|aider@aider\.chat|amp@ampcode\.com"
    r"|gemini-code-assist|gemini-cli-robot|devin-ai-integration|chatgpt-codex-connector"
    r"|openhands@all-hands\.dev|openhands-agent@|opendevin@|noreply@openai\.com|codex@openai\.com"
    r"|copilot@github\.com|ai@anthropic\.com|claude[\w.-]*@anthropic\.com|ai@cursor\.com|cursoragent@",
    re.I,
)
# Names AI tools commit under. Kept to product names so that people called
# Devin or Amp are not flagged.
AI_NAMES = re.compile(
    r"^\s*(claude( code)?|claude [\w .()-]+|github copilot|copilot( autofix.*)?|copilot-swe-agent(\[bot\])?"
    r"|cursor( agent)?|codex|chatgpt|gemini( cli| code assist)?|gpt-?[\w.-]+|aider( \(.*\))?"
    r"|windsurf|codeium|tabnine|opencode|openhands|amazon q|codewhisperer)\s*$",
    re.I,
)
CREDIT_TRAILER = re.compile(r"^\s*(co-authored-by|signed-off-by|co-developed-by|reviewed-by)\s*:\s*(.+)$", re.I)
DISCLOSURE_TRAILER = re.compile(
    r"^\s*(assisted-by|generated-by|aided-by|ai-assisted-by|generated-with|created-with)\s*:", re.I
)
AI_FOOTER = re.compile(
    r"generated (with|by|using)\s+\[?(claude|copilot|cursor|codex|gemini|chatgpt|ai\b)"
    r"|claude\.ai/code|claude\.com/claude-code|created with \[?claude",
    re.I,
)

BULLET = re.compile(r"^\s{0,3}[-*+•‣◦▪⁃]\s+\S")
DASHES = re.compile(r"[‒–—―]|(?<=\w) -- (?=\w)")
EMOJI = re.compile("[\U0001F000-\U0001FAFF☀-➿⬀-⯿️]")
FILLER = re.compile(
    r"\b(i hope this helps|as an ai\b|great question|certainly!|in summary,|let me know if you have any questions)",
    re.I,
)
HEADING = re.compile(r"^\s{0,3}#{1,6}\s+(.*?)\s*#*\s*$")
FENCE = re.compile(r"^\s{0,3}(```|~~~)")
COMMENT = re.compile(r"<!--.*?-->", re.S)
INLINE_CODE = re.compile(r"`[^`\n]*`")


def _norm_heading(text):
    return re.sub(r"[?:.\s]+$", "", text.strip()).lower()


def prose_lines(text):
    """Yield (line_number, line) for lines outside fenced code, with HTML
    comments and inline code removed. Line numbers refer to the input."""
    # Blank out comments but keep their newlines so numbering stays right.
    text = COMMENT.sub(lambda m: "\n" * m.group(0).count("\n"), text)
    in_fence = False
    for number, line in enumerate(text.splitlines(), 1):
        if FENCE.match(line):
            in_fence = not in_fence
            continue
        if in_fence:
            continue
        yield number, INLINE_CODE.sub("", line)


def style_problems(text, where):
    problems = []
    for number, line in prose_lines(text):
        loc = f"{where}:{number}"
        if BULLET.match(line):
            problems.append(f"{loc}: bullet point; write this as a sentence instead")
        if DASHES.search(line):
            problems.append(f"{loc}: em or en dash; use a comma, period, colon or parentheses")
        if EMOJI.search(line):
            problems.append(f"{loc}: emoji")
        if FILLER.search(line):
            problems.append(f"{loc}: filler phrase '{FILLER.search(line).group(0)}'")
        if AI_FOOTER.search(line):
            problems.append(f"{loc}: AI 'generated with' footer or session link")
    return problems


def split_sections(body):
    """Return {normalized heading: content} for every heading in the body."""
    sections = {}
    current = None
    in_fence = False
    for line in body.splitlines():
        if FENCE.match(line):
            in_fence = not in_fence
        heading = None if in_fence else HEADING.match(line)
        if heading:
            current = _norm_heading(heading.group(1))
            sections[current] = []
        elif current is not None:
            sections[current].append(line)
    return {k: "\n".join(v) for k, v in sections.items()}


def section_problems(body):
    problems = []
    sections = split_sections(body)
    for title in REQUIRED_SECTIONS:
        key = _norm_heading(title)
        if key not in sections:
            problems.append(f"description: missing section '## {title}'")
            continue
        content = COMMENT.sub("", sections[key]).strip()
        minimum = MIN_CHARS_OVERRIDE.get(key, MIN_SECTION_CHARS)
        if len(re.sub(r"\s+", "", content)) < minimum:
            problems.append(f"description: section '{title}' is empty or too short to be useful")
        if key == "potential risks":
            bare = re.sub(r"[^a-z/ ]", "", content.lower()).strip()
            if bare in EMPTY_RISK_ANSWERS:
                problems.append(
                    "description: 'Potential risks' cannot just say none; explain what you checked"
                )
    return problems


def check_body(body, title=""):
    body = (body or "").replace("\r\n", "\n")
    problems = section_problems(body)
    problems += style_problems(body, "description")
    if title:
        problems += style_problems(title, "title")
    return problems


def is_ai_identity(name, email):
    return bool(AI_EMAILS.search(email or "") or AI_NAMES.match(name or ""))


def commit_problems(sha, author_name, author_email, committer_name, committer_email, message):
    short = sha[:10]
    problems = []
    if is_ai_identity(author_name, author_email):
        problems.append(f"commit {short}: authored by an AI identity ({author_name} <{author_email}>)")
    if is_ai_identity(committer_name, committer_email):
        problems.append(f"commit {short}: committed by an AI identity ({committer_name} <{committer_email}>)")
    for line in message.splitlines():
        credit = CREDIT_TRAILER.match(line)
        if credit:
            value = credit.group(2)
            m = re.match(r"\s*(.*?)\s*<([^>]*)>", value)
            name, email = (m.group(1), m.group(2)) if m else (value, "")
            if is_ai_identity(name, email):
                problems.append(f"commit {short}: '{line.strip()}' credits an AI tool")
        elif DISCLOSURE_TRAILER.match(line):
            problems.append(
                f"commit {short}: '{line.strip()}' trailer; disclose AI use in the PR description instead"
            )
    problems += style_problems(message, f"commit {short}")
    return problems


def commit_warnings(sha, message):
    summary = message.splitlines()[0] if message.strip() else ""
    if len(summary) > 72:
        return [f"commit {sha[:10]}: summary line is {len(summary)} characters, aim for under 72"]
    return []


def list_commits(base, head):
    if re.fullmatch(r"0+", base or ""):
        rev = [head, "-1"]
    else:
        rev = [f"{base}..{head}"]
    out = subprocess.run(
        ["git", "log", "--no-merges", "--format=%H%x00%an%x00%ae%x00%cn%x00%ce%x00%B%x1e", *rev],
        check=True,
        capture_output=True,
        text=True,
    ).stdout
    commits = []
    for record in out.split("\x1e"):
        record = record.strip("\n")
        if record:
            commits.append(record.split("\x00", 5))
    return commits


def report(problems, warnings=()):
    for w in warnings:
        print(f"warning: {w}")
    for p in problems:
        print(f"error: {p}")
    if problems:
        print(f"\n{len(problems)} problem(s) found. See AGENTS.md and CONTRIBUTING.md for the rules.")
        return 1
    print("pr-policy: all checks passed")
    return 0


def main(argv):
    if len(argv) < 2:
        print(__doc__)
        return 2
    cmd = argv[1]
    if cmd == "check-body" and len(argv) >= 3:
        title = argv[argv.index("--title") + 1] if "--title" in argv else ""
        with open(argv[2], encoding="utf-8") as f:
            return report(check_body(f.read(), title))
    if cmd == "check-pr" and len(argv) == 3:
        with open(argv[2], encoding="utf-8") as f:
            pr = json.load(f)["pull_request"]
        return report(check_body(pr.get("body") or "", pr.get("title") or ""))
    if cmd == "check-commits" and len(argv) == 4:
        problems, warnings = [], []
        for sha, an, ae, cn, ce, msg in list_commits(argv[2], argv[3]):
            problems += commit_problems(sha, an, ae, cn, ce, msg)
            warnings += commit_warnings(sha, msg)
        return report(problems, warnings)
    print(__doc__)
    return 2


if __name__ == "__main__":
    sys.exit(main(sys.argv))
