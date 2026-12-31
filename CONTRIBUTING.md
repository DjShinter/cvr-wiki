# Contributing

## Using AI

You can use AI tools for any part of your work. You are still the author of what you submit: you have read and understood all of it, you are responsible for it, and you can answer questions about it in review yourself. Commits never credit an AI tool as a co-author or carry any AI trailer. Instead, the "AI assistance" section of the pull request description says, in your own words, which tools you used and for what.

The rules the AI tools follow live in AGENTS.md. If you want to change how AI behaves in this project, change that file.

## Every change is a pull request

Nobody pushes to the default branch, maintainers included. Open a branch, open a pull request and fill in every section of the template. The pr-policy check fails if a section is empty or still holds only the placeholder comment, if a commit carries an AI trailer or AI author, or if the description breaks the writing style rules.

The template asks you to argue both sides. "Why?" makes the case for the change and backs it with evidence, "How did you test it?" shows real output, and "Potential risks" is where you write down what could go wrong. A reviewer trusts a pull request more when its author has already thought about the downsides.

## Writing style

Commit messages, pull request descriptions and review comments are written in plain prose: no bullet points, no em dashes, no emoji. Logs and command output go in fenced code blocks, where anything goes.

Pages are for people making avatars, props and worlds and writing scripts, not for people reading the game's source. Describe what a creator sets, calls, receives and sees, what can fail and how to handle it, and the limits. Leave out the game's internal classes, managers and call chains unless a creator can see them, such as a log line or an error message. AGENTS.md has the details.

## Checking your description locally

Save your description to a file and run:

```sh
python3 scripts/pr_policy.py check-body pr-description.md
```
