# SpecTree-Git-MCP-Server

A .NET 8 MCP stdio server that gives agents policy-enforced, deny-by-default,
fully audited Git access to configured local worktrees, plus SpecTree
onboarding/guardrail tools backed by DevelApp-ai/SpecTreeGenerator.

Design: docs/SPEC_TREE_GIT_MCP_SERVER_TECHNICAL_DESIGN.md (TDS-0001 v1.0) and
docs/SPEC_TREE_H6_PROOF_EVIDENCE_TECHNICAL_DESIGN.md (TDS-0002 v0.1.1, accepted
H6 baseline). Decisions: docs/adrs/ADR-0001..0010. Requirements:
docs/requirements/moscow.md. Traceability: docs/traceability/index.md.

## H6 proof-evidence status

TDS-0002 and ADR-0010 record the accepted architectural baseline, not shipped
functionality. M0 alone is authorized; M1-M7 remain gated. The planned
spectree_proof_status and spectree_evidence_check tools, evidence manifest,
validator and proof adapter are not implemented, so the tool count below remains
21. H6PE-* requirements remain draft proposals rather than Satisfied By claims.

## Build and test

    dotnet restore SpecTreeGitMcp.sln
    dotnet build SpecTreeGitMcp.sln -c Release
    dotnet test SpecTreeGitMcp.sln -c Release

CI (validate.yml) checks out SpecTreeGenerator at a pinned SHA into
external/SpecTreeGenerator, which the SpecTree adapter project references.

## Run

    spectree-git-mcp --mcp [path/to/spec-tree-git.config.json]
    spectree-git-mcp doctor --selftest [config]
    spectree-git-mcp validate-config [path]

Config resolution order: explicit path, then SPECTREE_GIT_CONFIG, then
./spec-tree-git.config.json, then beside the binary. Schema:
src/SpecTreeGitMcp.Policy/spec-tree-git.config.schema.json. Invalid or missing
config denies everything (ADR-0004).

## Tools (21)

Read-only: git_status, git_log, git_diff, git_show, git_branch_list, git_remote_list.
Policy-gated writes (dryRun supported, audited): git_add, git_commit,
git_checkout, git_branch_create, git_branch_delete, git_push, git_pull,
git_merge, git_stash.
SpecTree: spectree_onboard (default target <repo>/.spectree), spectree_check,
spectree_status.
Meta: server_doctor, policy_validate, audit_tail.
Provider (approval gate, audited): github_pr_create (policy-gated: Title (#N) title, ADR-#### citation in body, no protected head), github_pr_list, github_pr_checks.
Orchestration: spectree_onboard_pr (onboard delivered as a human-approved PR: branch, commit, push, PR).

All tool results are JSON in content[0].text; logs go to stderr only.

## Packaging

publish.yml builds single-file self-contained binaries for linux-x64 and
windows-x64 on every main push (artifacts spectree-git-mcp-<rid>).

## Governance

PRs into main only, squash-merged on green (org decisions #28/#29).
Changes under governed paths (src/, docs/, policies/, .github/workflows/)
must cite a governing ADR-#### in the PR body; enforced by policies/gate.rego
in CI.