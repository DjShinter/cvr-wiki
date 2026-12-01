import os
import subprocess
import sys
import tempfile
import unittest

sys.path.insert(0, os.path.join(os.path.dirname(__file__), "..", "scripts"))
import pr_policy  # noqa: E402

GOOD_BODY = """## What changed?

The cache now refreshes entries in the background instead of blocking the request that found them stale.

## Why?

Requests that hit a stale entry waited up to two seconds for the refresh (see issue #412). The upstream docs recommend serving stale data while revalidating.

## How did you test it?

I added a test that fails on main and passes here.

```
$ make test
- 1 failed  <- dashes and bullets inside code blocks are fine — really
ok  cache  0.41s
```

## Potential risks

Clients may now see data up to one refresh interval old. I checked every caller and none of them assume fresh reads.

## AI assistance

None.
"""


class BodyTests(unittest.TestCase):
    def test_good_body_passes(self):
        self.assertEqual(pr_policy.check_body(GOOD_BODY, "Refresh stale cache entries in the background"), [])

    def test_template_untouched_fails_every_section(self):
        path = os.path.join(os.path.dirname(__file__), "..", ".github", "pull_request_template.md")
        with open(path, encoding="utf-8") as f:
            problems = pr_policy.check_body(f.read())
        self.assertEqual(len([p for p in problems if "empty or too short" in p]), 5)

    def test_missing_section(self):
        body = GOOD_BODY.replace("## Potential risks", "## Risks")
        self.assertTrue(any("missing section '## Potential risks'" in p for p in pr_policy.check_body(body)))

    def test_risks_none_rejected(self):
        body = GOOD_BODY.split("## Potential risks")[0] + "## Potential risks\n\nNone\n\n## AI assistance\n\nNone.\n"
        problems = pr_policy.check_body(body)
        self.assertTrue(any("cannot just say none" in p or "too short" in p for p in problems))

    def test_bullets_dashes_emoji_flagged(self):
        body = GOOD_BODY.replace(
            "None.\n", "None.\n\n- Claude wrote it — mostly \U0001F916\n"
        )
        text = " ".join(pr_policy.check_body(body))
        self.assertIn("bullet point", text)
        self.assertIn("em or en dash", text)
        self.assertIn("emoji", text)

    def test_generated_with_footer_flagged(self):
        body = GOOD_BODY + "\nGenerated with [Claude Code](https://claude.com/claude-code)\n"
        self.assertTrue(any("generated with" in p for p in pr_policy.check_body(body)))

    def test_title_checked(self):
        self.assertTrue(pr_policy.check_body(GOOD_BODY, "Fix cache — again"))

    def test_horizontal_rule_and_numbered_list_allowed(self):
        body = GOOD_BODY.replace("I added a test", "1. Ran the suite.\n2. Ran it again.\n\n---\n\nI added a test")
        self.assertEqual(pr_policy.check_body(body), [])


class CommitTests(unittest.TestCase):
    def problems(self, message, author=("Jane Dev", "jane@example.com")):
        return pr_policy.commit_problems("a" * 40, *author, *author, message)

    def test_clean_commit(self):
        self.assertEqual(self.problems("Fix timeout when cache is cold\n\nThe refresh blocked callers.\n"), [])

    def test_claude_coauthor(self):
        msg = "Fix it\n\nCo-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>\n"
        self.assertTrue(any("credits an AI tool" in p for p in self.problems(msg)))

    def test_copilot_and_cursor_coauthor(self):
        for trailer in (
            "Co-authored-by: Copilot <223556219+Copilot@users.noreply.github.com>",
            "Co-authored-by: Cursor Agent <cursoragent@cursor.com>",
        ):
            self.assertTrue(self.problems(f"Fix it\n\n{trailer}\n"), trailer)

    def test_human_coauthor_allowed(self):
        msg = "Fix it\n\nCo-authored-by: Devin Smith <devin@example.com>\nCo-authored-by: Amp Lee <amp@example.org>\n"
        self.assertEqual(self.problems(msg), [])

    def test_human_at_ai_company_allowed(self):
        msg = "Fix it\n\nCo-authored-by: Charlie Marsh <charliemarsh@openai.com>\n"
        self.assertEqual(self.problems(msg, ("Ann B", "ann@anthropic.com")), [])

    def test_assisted_by_rejected(self):
        self.assertTrue(any("disclose AI use" in p for p in self.problems("Fix it\n\nAssisted-by: Claude Code:opus\n")))

    def test_ai_author_rejected(self):
        p = self.problems("Fix it\n", ("Copilot", "198982749+Copilot@users.noreply.github.com"))
        self.assertTrue(any("authored by an AI identity" in x for x in p))

    def test_bullets_in_commit_body(self):
        self.assertTrue(any("bullet" in p for p in self.problems("Fix it\n\n- change one\n- change two\n")))


class GitIntegrationTest(unittest.TestCase):
    def test_check_commits_on_real_repo(self):
        with tempfile.TemporaryDirectory() as d:
            def git(*args, env=None):
                return subprocess.run(["git", "-C", d, *args], check=True, capture_output=True, text=True, env=env).stdout.strip()

            env = dict(os.environ, GIT_AUTHOR_NAME="Jane", GIT_AUTHOR_EMAIL="jane@example.com",
                       GIT_COMMITTER_NAME="Jane", GIT_COMMITTER_EMAIL="jane@example.com")
            git("init", "-q", env=env)
            git("commit", "-q", "--allow-empty", "-m", "Initial commit", env=env)
            base = git("rev-parse", "HEAD")
            git("commit", "-q", "--allow-empty", "-m", "Add parser\n\nExplains why.", env=env)
            git("commit", "-q", "--allow-empty", "-m",
                "Fix parser\n\nCo-Authored-By: Claude <noreply@anthropic.com>", env=env)
            head = git("rev-parse", "HEAD")
            cwd = os.getcwd()
            os.chdir(d)
            try:
                commits = pr_policy.list_commits(base, head)
            finally:
                os.chdir(cwd)
            self.assertEqual(len(commits), 2)
            found = [p for c in commits for p in pr_policy.commit_problems(*c)]
            self.assertEqual(len(found), 1)
            self.assertIn("credits an AI tool", found[0])


if __name__ == "__main__":
    unittest.main()
