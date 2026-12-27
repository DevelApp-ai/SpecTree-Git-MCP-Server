# Requirements (MoSCoW)

Machine-readable requirements with Satisfied By traceability, per the
deterministic-technical-design-specification conventions. The generated
catalog in docs/traceability/index.md links every ID to ADR, code and test.

## Accepted H6 design baseline

TDS-0002 v0.1.1 and ADR-0010 are accepted as the architectural baseline for H6
proof evidence. The H6PE-* identifiers in TDS-0002 section 4 remain draft
proposals: they are intentionally absent from the requirement tables below and
have no Satisfied By claims. No evidence manifest, validator, proof adapter or
MCP proof-evidence tool is represented as shipped. M0 alone is authorized; M1-M7
remain gated by TDS-0002 section 15 and milestone dependencies.

## Must Have

| ID | Requirement | Satisfied By |
|----|-------------|--------------|
| GIT-M-001 | Server runs as an MCP stdio server and answers initialize, ping, tools/list, tools/call; a crashing tool returns an error result, the server never dies mid-session | src/SpecTreeGitMcp.Mcp |
| GIT-M-002 | Generic Git read tools: git_status, git_diff, git_log, git_show, git_branch_list, git_remote_list | src/SpecTreeGitMcp.Git |
| GIT-M-003 | Policy-gated write tools: git_add, git_commit, git_checkout, git_branch_create, git_branch_delete, git_push, git_pull, git_merge, git_stash | src/SpecTreeGitMcp.Git + Policy |
| GIT-M-004 | Deny-by-default policy engine; invalid config denies everything | src/SpecTreeGitMcp.Policy, spec-tree-git.config.json + schema |
| GIT-M-005 | All operations scoped to configured repo roots; path-traversal guard | Git/RepoScope.cs, Policy |
| GIT-M-006 | No direct agent pushes to protected branches (main, master); PR-only per org decisions #28/#29 | Policy rules |
| GIT-M-007 | git_commit enforces the Title (#N) squash convention when configured; forbids empty commits | Policy rules + git_commit |
| GIT-M-008 | Every tool call writes one append-only JSONL audit line; secret values never logged | src/SpecTreeGitMcp.Audit |
| GIT-M-009 | git CLI via argument array (never a shell), per-call timeout and kill; git version checked at startup | Git/GitProcess.cs |
| GIT-M-010 | spectree_onboard generates the initial SpecTree for a target repo using SpecTreeGenerator | src/SpecTreeGitMcp.SpecTree |
| GIT-M-011 | spectree_check validates a tree against hierarchy_policy and guardrails (issue #37 semantics) | SpecTree + SpecTreeGenerator SpecTreeValidator |
| GIT-M-012 | Meta tools: server_doctor, policy_validate, audit_tail | Mcp + Cli |
| GIT-M-013 | .NET build gates identical to SpecTreeGenerator: TreatWarningsAsErrors, latest-recommended analysis, dotnet format verify in CI, xUnit, NetArchTest | Directory.Build.props, .editorconfig, validate.yml, tests/ |
| GIT-M-014 | Repo follows the TDS system: ADR front-matter, MoSCoW, traceability catalog, CI boundary gate with ADR citations | docs/, policies/gate.rego |

## Should Have

| ID | Requirement | Satisfied By |
|----|-------------|--------------|
| GIT-S-001 | Dry-run / pre-flight for write tools (report exact argv, execute nothing) | git_* tools dryRun flag |
| GIT-S-002 | git_commit supports PR-body ADR citation extraction for the gate | Policy/AdrGate.cs |
| GIT-S-003 | spectree_status summarizes a tree (depth, node count, policy, last check) | SpecTree |
| GIT-S-004 | Config hot-reload watch with audit line on reload | Policy/ConfigLoader.cs (planned) |
| GIT-S-005 | Audit log rotation (size-capped, archived) | Audit (planned) |
| GIT-S-006 | Structured JSON results for every tool | Mcp result contract |

## Could Have (later iterations)

| ID | Requirement |
|----|-------------|
| GIT-C-001 | Provider adapters (GitHub first) behind the same policy engine (satisfied by src/SpecTreeGitMcp.Providers + Mcp/ProviderTools.cs, ADR-0008) |
| GIT-C-002 | Changes flow to main as PRs opened via the provider adapter: spectree_onboard_pr orchestrates onboard -> branch -> commit -> push -> github_pr_create (ADR-0008, ADR-0009), human-approved |
| GIT-C-003 | Remote repo support over SSH/HTTPS with credential passthrough rules |

## Won't Have (v1)

| ID | Non-goal |
|----|----------|
| GIT-W-001 | No interactive TUI; no long-running watch mode |
| GIT-W-002 | No git server-side hooks management; enforcement is client-side via MCP only |
| GIT-W-003 | No LLM in the loop anywhere in the server |