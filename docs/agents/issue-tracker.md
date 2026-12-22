# Issue tracker: GitHub

Issues and specs for this repository live as GitHub Issues in
`pmdevers/AsyncHypotheek`. Use the `gh` CLI from the repository root.

## Conventions

- Create an issue with `gh issue create --title "..." --body "..."`.
- Read an issue with `gh issue view <number> --json number,title,body,labels,comments`.
- List issues with `gh issue list --state open --json number,title,body,labels,comments`.
- Comment with `gh issue comment <number> --body "..."`.
- Apply or remove labels with `gh issue edit <number> --add-label "..."` and
  `--remove-label "..."`.
- Close an issue only after posting its resolution comment with
  `gh issue close <number>`.

## Sub-issues and blocking

Wayfinder maps use one parent issue and child issues as decision tickets.
Create child issues with `gh issue create --parent <parent> ...`, or link them
after creation with `gh issue edit <parent> --add-sub-issue <child>`.

Use GitHub's native issue dependencies for blocking:
`gh issue edit <child> --add-blocked-by <blocker>`. A ticket is unblocked when
all of its blockers are closed.

## Wayfinding operations

- A map is a single issue labelled `wayfinder:map`.
- A child ticket is labelled `wayfinder:research`, `wayfinder:prototype`,
  `wayfinder:grilling`, or `wayfinder:task`.
- Claim a ticket before working with `gh issue edit <number> --add-assignee @me`.
- Resolve it by posting the answer, closing the issue, and adding a concise
  context pointer under the map's `## Decisions so far` section.
- The frontier is the map's open, unassigned, unblocked child issues, in map
  order.

## Pull requests

Pull requests are not a request surface for triage in this repository.
