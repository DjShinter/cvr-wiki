#!/bin/sh
# Creates a ruleset on the default branch: no direct pushes, no force pushes,
# no deletion, every change through a pull request with an approving review
# from someone other than the last pusher, and the pr-policy check must pass.
# Nobody is on the bypass list, admins included.
#
# Usage: sh scripts/setup-branch-ruleset.sh OWNER/REPO [APPROVALS]
# APPROVALS defaults to 1. A solo maintainer cannot approve their own pull
# request on GitHub, so use 0 there; pull requests and the check stay required.
set -eu

REPO="${1:?usage: setup-branch-ruleset.sh OWNER/REPO [APPROVALS]}"
APPROVALS="${2:-1}"

gh api --method POST "repos/$REPO/rulesets" --input - <<EOF
{
  "name": "default-branch-requires-reviewed-pr",
  "target": "branch",
  "enforcement": "active",
  "bypass_actors": [],
  "conditions": { "ref_name": { "include": ["~DEFAULT_BRANCH"], "exclude": [] } },
  "rules": [
    { "type": "deletion" },
    { "type": "non_fast_forward" },
    {
      "type": "pull_request",
      "parameters": {
        "required_approving_review_count": $APPROVALS,
        "dismiss_stale_reviews_on_push": true,
        "require_code_owner_review": false,
        "require_last_push_approval": true,
        "required_review_thread_resolution": true
      }
    },
    {
      "type": "required_status_checks",
      "parameters": {
        "strict_required_status_checks_policy": false,
        "required_status_checks": [ { "context": "pr-policy" }, { "context": "pages" } ]
      }
    }
  ]
}
EOF
echo "Ruleset created on $REPO (required approvals: $APPROVALS)."
