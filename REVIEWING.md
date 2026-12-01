# Reviewing pull requests

The author makes the case for and against merging. The reviewer decides. Nothing reaches the default branch without an approving review from someone other than the author, and no check, bot or AI tool can stand in for that decision.

## What to look at

Start with "Why?" and ask whether the evidence actually supports it. A claim that something is faster needs numbers and the command that produced them. A bug fix needs a reproduction or a test that failed before. A link to an issue shows that a problem exists, not that this change solves it. Then check "How did you test it?" against the diff: does the pasted output cover the code that changed?

Read "Potential risks" and add anything the author missed. You are free to weigh the risks differently than the author did. A pull request can be well argued and still not be worth merging, because of what it costs to maintain, because it overlaps with other work, or because the project does not need it.

Read "AI assistance" for context, not as a verdict. AI use is allowed. It tells you where to look harder, for example at tests that were generated and might only assert what the code already does.

## Writing the review

Whether you approve or request changes, write down why, and point to the evidence that convinced you or the gap that did not. If you disagree with the author, back it up the way the author had to: a failing case, a link, a measurement. "Looks good" on its own is not a review.

You may use AI tools to help you read the change or run analysis. The decision and the words in the review are yours, and review comments follow the same style rules as everything else: plain prose, no bullet points, no em dashes, no emoji.
