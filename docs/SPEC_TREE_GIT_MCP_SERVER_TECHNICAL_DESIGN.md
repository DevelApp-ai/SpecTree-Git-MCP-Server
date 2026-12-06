# SpecTree-Git-MCP-Server — Technical Design Specification (TDS) v1.0

---
id: TDS-0001
title: SpecTree-Git-MCP-Server Technical Design Specification
status: Draft
version: 1.0.0
date: 2026-12-06
author: Lars Buch (DevelApp)
tags: [mcp, git, spectree, enforcement, dotnet]
related_requirements: [GIT-M-*, GIT-S-*, SPT-M-*, SPT-S-*, GOV-M-*, GOV-S-*]
governs: [src/, tests/, docs/, .github/workflows/]
---

# 1. Purpose and scope

**SpecTree-Git-MCP-Server** is a .NET MCP (Model Context Protocol) server that gives
AI agents a single, policy-enforced way to operate on Git repositories. The problem
it solves: agents with direct shell access run arbitrary `git` commands, bypass
branch/PR conventions, and can push to protected branches. Routing Git through an
MCP server makes every operation **visible, allowlisted, and audited** — the same
safety boundary Robot-MCP-Service applies to UI automation (deny-by-default
allowlist, append-only audit log, never a per-call human gate).

Two capability layers:

1. **Generic Git core (this iteration)** — read operations plus policy-gated write
   operations (add/commit/branch/push/pull/merge/checkout/stash) against any local
   Git worktree, with enforcement of org delivery conventions (PR-only into `main`,
   squash `Title (#N)` merges, ADR citation gate).
2. **SpecTree onboarding (this iteration, via SpecTreeGenerator)** — generate the
   initial SpecTree organization (`spectree.json` + intent `.md` files) for an
   existing repository, and run the SpecTree guardrail checks against a tree.

**Provider-specific implementations (GitHub/GitLab/Azure DevOps APIs: PR creation,
labels, checks) are explicitly out of scope for v1** — the core is provider-agnostic
and later iterations add a provider adapter behind the same policy engine.

The repo itself follows the
[deterministic-technical-design-specification](https://github.com/DevelApp-ai/deterministic-technical-design-specification)
system: ADRs with machine-readable front-matter, MoSCoW requirements, a generated
traceability catalog, OPA-style boundary gate in CI, deterministic .NET builds,
and no hand-written published artifacts.

# 2. References

| Reference | What it governs here |
|---|---|
| [DevelApp-ai/SpecTreeGenerator](https://github.com/DevelApp-ai/SpecTreeGenerator) | Source of the SpecTree onboarding pipeline (`OptimizationPipeline`, `spectree` CLI) and the `spectree.json` v1.0 contract incl. `hierarchy_policy` (merged PRs #36, #38) |
| [DevelApp-ai/deterministic-technical-design-specification](https://github.com/DevelApp-ai/deterministic-technical-design-specification) | TDS conventions this repo must follow: ADR front-matter (`id/title/status/date/author/tags/supersedes/related_requirements/governs`), MoSCoW requirement tables with `Satisfied By`, `__rego__metadoc__` policy metadata, `gate.rego` PR boundary gate (PR must cite governing `ADR-####`), traceability catalog, deterministic .NET gates |
| [DevelApp-ai/Robot-MCP-Service](https://github.com/DevelApp-ai/Robot-MCP-Service) `docs/ROBOT_MCP_SERVICE_TECHNICAL_DESIGN.md` v1.4 | In-org TDS precedent: project layout `src/Robot.{Domain,Policy,...}`, deny-by-default config + JSON Schema, append-only JSONL audit, minimal stdio MCP layer, `doctor --selftest`, validate.yml, milestone tracker M0–M6, single-file publish lessons (IL3000: never touch `Assembly.Location`) |
| [DevelApp-ai/mcp-hub](https://github.com/DevelApp-ai/mcp-hub) | Deployment pattern: stdio servers aggregated/served by mcp-hub; our server must be a well-behaved stdio citizen |
| Org decisions [#28](https://github.com/DevelApp-ai/DevelApp-Repo-Global/issues/28), [#29](https://github.com/DevelApp-ai/DevelApp-Repo-Global/issues/29) | PR-only into `main`, squash `Title (#N)`, self-merge on green with tests — enforced by this server's policy engine for the repos it serves |
| [SpecTreeGenerator issue #37](https://github.com/DevelApp-ai/SpecTreeGenerator/issues/37) (closed, PR #38) | Guardrails the `spectree_check` tool runs: `hierarchy_policy` budgets (`max_depth`, `node_budget_chars`, `total_prompt_budget_chars`, `max_conditional_depth`), typed edges (inherits upward-only, references acyclic), conditional-split proposals, `*.policy.rego` (OPA when available, audit mode otherwise); CI remains the authoritative gate |

# 3. Definitions

- **MCP** — Model Context Protocol; this server speaks it over **stdio** (spawned by an
  MCP client such as Taskhandler/Lemonade or mcp-hub). Protocol version negotiation
  per the spec (robot precedent: `2025-06-18`).
- **SpecTree** — the specification-tree organization produced by SpecTreeGenerator:
  a hierarchy of intent files plus a machine-readable `spectree.json`
  (`schemaVersion: "1.0"`, `roots[]`, `metrics`, `hierarchy_policy`).
- **TDS** — deterministic technical design specification; this document.
- **ADR** — architecture decision record in `docs/adrs/` with front-matter.
- **Actor** — `human` (interactive CLI user) or `agent` (MCP tool caller). Policy is
  evaluated per actor.

# 4. Requirements (MoSCoW)

Format follows `example/docs/requirements/moscow.md` in the TDS reference repo:
machine-readable Markdown table with `Satisfied By` traceability.

## 4.1 Must Have

| ID | Requirement | Satisfied By |
|----|-------------|--------------|
| GIT-M-001 | Server runs as an MCP stdio server and answers `initialize`, `ping`, `tools/list`, `tools/call`; a crashing tool returns an error result, the server never dies mid-session | `src/SpecTreeGitMcp.Mcp` |
| GIT-M-002 | Generic Git read tools: `git_status`, `git_diff`, `git_log`, `git_show`, `git_branch_list`, `git_remote_list` — usable on any local worktree | `src/SpecTreeGitMcp.Git` |
| GIT-M-003 | Policy-gated write tools: `git_add`, `git_commit`, `git_checkout`, `git_branch_create`, `git_branch_delete`, `git_push`, `git_pull`, `git_merge`, `git_stash` | `src/SpecTreeGitMcp.Git` + `Policy` |
| GIT-M-004 | Deny-by-default policy engine: a command not explicitly allowed for the actor is denied with a structured decision; invalid config denies everything | `src/SpecTreeGitMcp.Policy`, `spec-tree-git.config.json` + schema |
| GIT-M-005 | All operations scoped to configured repo roots; path arguments are canonicalized and must stay inside a configured root (path-traversal guard) | `Git/RepoScope.cs`, `Policy` |
| GIT-M-006 | No direct pushes to protected branches (`main`, `master`) by `agent` actors — PR-only per org decisions #28/#29; `human` may be allowed per config | `Policy` rules |
| GIT-M-007 | Commit tool enforces the squash convention `Title (#N)` when a PR/issue reference is configured, and forbids empty commits | `Policy` rules + `git_commit` |
| GIT-M-008 | Every tool call writes one append-only JSONL audit line: ts, actor, tool, repo, command, arg-hash, decision, exit code, duration; secret values never logged | `src/SpecTreeGitMcp.Audit` |
| GIT-M-009 | Git is executed as the `git` CLI via argument array (never a shell), with per-call timeout and process kill; git version is checked at startup | `Git/GitProcess.cs` |
| GIT-M-010 | SpecTree onboarding tool `spectree_onboard` generates the initial SpecTree (`spectree.json` + `.md` intent files) for a target repo using SpecTreeGenerator | `src/SpecTreeGitMcp.SpecTree` |
| GIT-M-011 | SpecTree guardrail tool `spectree_check` validates a tree against its `hierarchy_policy` and guardrails (issue #37 semantics) | `SpecTree` + SpecTreeGenerator's `SpecTreeValidator` |
| GIT-M-012 | Meta tools: `server_doctor` (selftest), `policy_validate`, `audit_tail` | `Mcp` + `Cli` |
| GIT-M-013 | .NET build gates identical to SpecTreeGenerator: `TreatWarningsAsErrors`, `AnalysisLevel=latest-recommended`, `EnforceCodeStyleInBuild`, `dotnet format --verify-no-changes` in CI, xUnit tests, NetArchTest architecture policies | `Directory.Build.props`, `.editorconfig`, `.github/workflows/validate.yml`, `tests/` |
| GIT-M-014 | This repo follows the TDS system: `docs/adrs/` front-matter, `docs/requirements/moscow.md`, generated traceability catalog, CI boundary gate requiring governing ADR citations in PR descriptions | `docs/`, `policies/gate.rego`, `scripts/` |

## 4.2 Should Have

| ID | Requirement | Satisfied By |
|----|-------------|--------------|
| GIT-S-001 | Dry-run / pre-flight mode for write tools (report the exact git argv that would run, execute nothing) | `git_*` tools `dryRun` flag |
| GIT-S-002 | `git_commit` supports conventional-commit parsing and PR-body ADR citation extraction for the gate | `Policy/AdrGate.cs` |
| GIT-S-003 | `spectree_status` summarizes a tree (depth, node count, policy block, last check result) | `SpecTree` |
| GIT-S-004 | Config hot-reload watch (FileSystemWatcher) with audit line on reload | `Policy/ConfigLoader.cs` |
| GIT-S-005 | Audit log rotation (size-capped, archived) | `Audit` |
| GIT-S-006 | Structured JSON results for every tool (machine-consumable by agents), human text in a second content block | `Mcp` result contract |

## 4.3 Could Have (later iterations)

| ID | Requirement |
|----|-------------|
| GIT-C-001 | Provider adapters (GitHub first): create PR via API, set labels, read check runs — behind the same policy engine |
| GIT-C-002 | `spectree_onboard` can open the onboarding result as a PR via the provider adapter |
| GIT-C-003 | Remote (non-local) repo support over SSH/HTTPS with credential passthrough rules |

## 4.4 Won't Have (v1)

| ID | Non-goal |
|----|----------|
| GIT-W-001 | No interactive TUI; no long-running watch mode |
| GIT-W-002 | No git server-side hooks management; enforcement is client-side via MCP only |
| GIT-W-003 | No LLM in the loop anywhere in the server (deterministic, like the robot) |

# 5. Architecture

```
MCP client (Taskhandler/Lemonade, mcp-hub, Claude/Cursor)
        │  stdio JSON-RPC 2.0 (MCP)
        ▼
┌──────────────────────── SpecTreeGitMcp.Mcp ────────────────────────┐
│  McpProtocol (initialize/ping/tools/list/tools/call)                │
│  McpToolset: git_* (11) + spectree_* (3) + meta (3) = 17 tools      │
│  Tool result contract: content[0].text = JSON result, isError flag  │
└────────┬───────────────────────────────┬────────────────────────────┘
         ▼                               ▼
┌────────────────────┐        ┌──────────────────────────┐
│ SpecTreeGitMcp.Git │        │ SpecTreeGitMcp.SpecTree  │
│ GitProcess (CLI,   │        │ onboarding via            │
│ argv, timeout,kill)│        │ SpecTreeGenerator projects│
│ RepoScope (root    │        │ guardrails via            │
│ canonicalization)  │        │ SpecTreeValidator/Check   │
└────────┬───────────┘        └──────────────────────────┘
         ▼                               │
┌────────────────────────────────┐      │ reads spectree.json v1.0
│ SpecTreeGitMcp.Policy          │◄─────┘ + hierarchy_policy
│ ConfigLoader (config.json +    │  JSON Schema 2020-12 validation
│ semantic validation),          │  Deny-by-default PolicyEngine.Decide(actor, op, args)
│ rules: allowedCommands,       │  protectedBranches, commitConventions, adrGate
└────────┬───────────────────────┘
         ▼ every call
┌────────────────────────────────┐
│ SpecTreeGitMcp.Audit           │  append-only JSONL, one flushed line per entry
│ AuditLog (FileShare.Read,      │  ts/actor/tool/repo/command/argHash/decision/exit/ms
│ no value fields by design)     │
└────────────────────────────────┘
         ▲
┌────────┴───────────┐
│ SpecTreeGitMcp.Cli │  `spectree-git-mcp --mcp [config]` | `doctor --selftest` | `validate-config`
└────────────────────┘
```

Project layout (mirrors Robot-MCP-Service):

| Project | Purpose |
|---------|---------|
| `src/SpecTreeGitMcp.Domain` | Model shapes: GitResult, PolicyDecision, AuditEntry, tool DTOs |
| `src/SpecTreeGitMcp.Git` | GitProcess (CLI runner), RepoScope, GitOperations (read + write ops) |
| `src/SpecTreeGitMcp.Policy` | ConfigLoader (JSON Schema + semantic validation), PolicyEngine, AdrGate |
| `src/SpecTreeGitMcp.Audit` | AuditLog (append-only JSONL) |
| `src/SpecTreeGitMcp.SpecTree` | Onboarding + guardrail check via SpecTreeGenerator project references |
| `src/SpecTreeGitMcp.Mcp` | MCP protocol + toolset |
| `src/SpecTreeGitMcp.Cli` | Entry point (`--mcp`, `doctor`, `validate-config`) |
| `tests/SpecTreeGitMcp.Tests` | xUnit; protocol loop over in-memory fakes, policy unit tests, git ops over temp repos |
| `tests/SpecTreeGitMcp.ArchitectureTests` | NetArchTest policies (layering: Mcp→Git/Policy/SpecTree, no cycles) |

# 6. Decisions (ADR summary — full records in `docs/adrs/`)

| ADR | Decision | Rationale |
|-----|----------|-----------|
| ADR-0001 | **.NET 8.0 LTS**, `net8.0`, matching SpecTreeGenerator so its projects can be referenced directly; `global.json` pins the SDK; `Deterministic` + `ContinuousIntegrationBuild` | Same TFM as SpecTreeGenerator (`Directory.Build.props` there is net8.0); net10 upgrade is a later decision |
| ADR-0002 | **Official `ModelContextProtocol` NuGet SDK** over a hand-rolled JSON-RPC layer | The robot hand-rolled one for single-file/Windows constraints; here the official SDK is the maintainable default. Fallback: copy Robot.Mcp's minimal layer if packaging forces it (IL3000 lesson applies) |
| ADR-0003 | **git CLI subprocess with strict argv allowlist**, not LibGit2Sharp | "Generic Git" means behaving exactly like the user's git (hooks, config, signing, worktrees); CLI output is stable and auditable; LibGit2Sharp would silently diverge from CLI behavior |
| ADR-0004 | **Deny-by-default policy + append-only audit**, actor-aware (`human`/`agent`) | Directly from Robot-MCP-Service TDS §12.1; the safety boundary is the server, never a per-call human gate |
| ADR-0005 | **SpecTree onboarding in-process** via ProjectReference to SpecTreeGenerator (`Pipeline`, `Cli` contracts, `HierarchyOptimization` guardrails) | No external binary dependency; deterministic; same TFM. Subprocess fallback if single-file publish breaks assembly loading |
| ADR-0006 | **Generic core now, provider adapters later** behind `IGitProvider` | User's explicit phasing; v1 ships local-worktree operations only |
| ADR-0007 | **This repo follows the deterministic-technical-design-specification system** (ADRs, MoSCoW, traceability, gate.rego boundary gate, deterministic .NET gates) | User requirement: the git MCP covers all that the TDS repo defines |

# 7. MCP surface (tools)

Result contract (robot precedent): `content[0].text` = JSON result, plus `isError`
for failures; a crashing tool answers with an error result and the server keeps
serving. Every call is policy-checked and audited before execution.

## 7.1 Generic Git tools

| Tool | Args (sketch) | Default policy |
|------|---------------|----------------|
| `git_status` | `repo`, `porcelain?` | allow all actors |
| `git_diff` | `repo`, `path?`, `staged?`, `ref?` | allow all actors |
| `git_log` | `repo`, `count?`, `oneline?` | allow all actors |
| `git_show` | `repo`, `revision`, `path?` | allow all actors |
| `git_branch_list` | `repo`, `all?` | allow all actors |
| `git_remote_list` | `repo` | allow all actors |
| `git_add` | `repo`, `paths[]`, `dryRun?` | agent: allow with path scoping; dry-run recommended first |
| `git_commit` | `repo`, `message`, `dryRun?` | gated: message convention + branch rules |
| `git_checkout` | `repo`, `branch`, `create?` | gated: no switching away with dirty tree unless forced by config |
| `git_branch_create` / `git_branch_delete` | `repo`, `name` | gated: delete of protected branches always denied |
| `git_push` | `repo`, `remote?`, `branch?`, `setUpstream?`, `dryRun?` | agent: **denied to protected branches** (PR-only, #28/#29); human per config |
| `git_pull` / `git_merge` | `repo`, `remote?`, `branch?`, `dryRun?` | gated: merge into protected branch denied for agent |
| `git_stash` | `repo`, `includeUntracked?`, `message?` | gated |

## 7.2 SpecTree tools

| Tool | Args | Behavior |
|------|------|----------|
| `spectree_onboard` | `repo`, `sourceDir?`, `outputDir?`, `maxMinutes?`, `maxDepth?`, `dryRun?` | Runs SpecTreeGenerator's `OptimizationPipeline` on the target repo and writes `spectree.json` + intent `.md` files (default under `<repo>/.spectree/`); dry-run reports what would be generated. Gated: writes into the repo require policy allow; audit records the generated file list (names only) |
| `spectree_check` | `repo`, `treeDir?` | Loads `spectree.json` (schema v1.0), runs the issue-#37 guardrails via `SpecTreeValidator`/`SpecTreeCheck`: `hierarchy_policy` budgets, parent-chain cycles, typed-edge rules, conditional-split proposals, `*.policy.rego` (OPA on PATH = deny-capable; absent = audit mode warn). Returns structured violations; exit semantics mirror `spectree check` (0 clean / 1 violations). Read-only |
| `spectree_status` | `repo`, `treeDir?` | Summary: schema version, node/root counts, max depth, `hierarchy_policy` block, last-known check result. Read-only |

## 7.3 Meta tools

| Tool | Behavior |
|------|----------|
| `server_doctor` | selftest: git on PATH + version, config schema valid, policy engine denies unknown op, audit writable, MCP loop over fake transport, SpecTreeGenerator assemblies load |
| `policy_validate` | validates config file (JSON Schema + semantic), prints findings |
| `audit_tail` | `n?` last audit lines (read-only) |

# 8. Policy engine and config

`spec-tree-git.config.json` (resolved: env `SPECTREE_GIT_CONFIG` → cwd → beside-exe),
validated by JSON Schema 2020-12 (JsonSchema.Net, robot precedent) then semantic
validation (known commands, regex compile, duplicate names, protected-branch
overlaps). Shipped default config denies all writes for `agent`, allows reads.

```json
{
  "$schema": "./spec-tree-git.config.schema.json",
  "repoRoots": [{ "path": "/repos/allowed", "alias": "myrepo" }],
  "actors": {
    "agent": {
      "allowedCommands": ["status", "diff", "log", "show", "branch_list", "remote_list", "add"],
      "protectedBranches": ["main", "master"],
      "denyPushToProtected": true,
      "commitMessagePattern": "^.+ \\(#\\d+\\)$",
      "requireAdrCitationInPrBody": true
    },
    "human": { "allowedCommands": ["*"], "protectedBranches": ["main"], "denyPushToProtected": false }
  },
  "audit": { "path": "audit.jsonl", "maxBytes": 10485760 },
  "git": { "exe": "git", "timeoutSeconds": 30, "maxOutputBytes": 1048576 }
}
```

`PolicyEngine.Decide(actor, command, args, repo)` returns a structured
`PolicyDecision { allow, reason, rule }`; **deny-by-default** — invalid config
denies everything (`config-invalid`). The ADR citation gate mirrors
`gate.rego` semantics from the TDS reference repo: for governed paths, the PR
body must cite a governing `ADR-####`; unknown/superseded ADR links are findings.

# 9. Git execution layer

- `GitProcess`: starts `git` with an **argument array** (no shell), `--no-pager`,
  `-C <repoRoot>`; captures stdout/stderr up to `maxOutputBytes`; timeout → kill;
  exit code + duration recorded. `git --version` checked at startup and in doctor.
- `RepoScope`: canonicalizes every path argument (`Path.GetFullPath`), rejects
  anything outside a configured `repoRoots` entry; `repo` argument resolves via
  alias or canonical path.
- Read operations never pass mutating flags; the allowlist is per subcommand, so
  `git status --porcelain` is fine but `git clean` is not in the vocabulary at all
  (unknown subcommand = deny).
- Output contract: structured JSON parsed from porcelain formats (`--porcelain=v2`,
  `-z` where supported) — never free-text scraping.

# 10. SpecTree integration details

- Project references (net8.0): `SpecTreeGenerator.Pipeline` (OptimizationPipeline,
  SpecTreeJsonWriter), `SpecTreeGenerator.HierarchyOptimization` (guardrails:
  `SpecTreeValidator`), `SpecTreeGenerator.Cli` is referenced for the `check`
  semantics only — the MCP server calls `SpecTreeCheck.Run`/`SpecTreeValidator`
  directly, not the CLI.
- `spectree_onboard` maps tool args onto `OptimizationPipelineConfig`
  (`SourceCodeDirectory`, `OutputDirectory`, `OptimizerConfig.MaxOptimizationTimeMinutes`,
  `MaxHierarchyDepth`); result: `spectree.json` path + metrics, written under the
  target repo. The `hierarchy_policy` block in the generated `spectree.json` comes
  from the optimizer config (PR #38) — onboarding accepts optional budget overrides.
- `spectree_check` = the agent-side pre-check from issue #37; **the CI pull-request
  gate remains authoritative** — the tool result says so explicitly.
- No credentials: the pipeline's local deterministic extractor is the default;
  `MISTRAL_API_KEY` is read from env by the pipeline, never stored in audit.

# 11. Security and safety model

- Deny-by-default policy; actor-aware; structured decision on **every** call,
  audited with `actor` field.
- Path scoping to configured repo roots; traversal attempts denied + audited.
- No secrets in audit (no value fields by construction); no network calls except
  the git operations themselves against already-configured remotes.
- Process timeout + kill; output size caps.
- Single-file publish: never touch `Assembly.Location` (IL3000, robot lesson);
  canonical LF-only JSON output (robot Windows lesson: normalize `\r\n`).
- Server is a pure stdio citizen: no listeners, no telemetry.

# 12. CLI and CI

- CLI: `spectree-git-mcp --mcp [config]` (MCP stdio mode; invalid config → stderr +
  exit 2), `spectree-git-mcp doctor --selftest` (exit 0/1), `spectree-git-mcp validate-config [path]`.
- `validate.yml` (ubuntu-latest + windows-latest): restore → `dotnet build -c Release
  /warnaserror` → `dotnet test --no-build` → `dotnet format --verify-no-changes` →
  `doctor --selftest` step. Same shape as SpecTreeGenerator's build.yml.
- Repo docs pipeline per the TDS reference repo: `docs/adrs/` + `docs/requirements/moscow.md`
  are the declaration layer; `scripts/generate-docs.sh` regenerates the traceability
  catalog; `policies/gate.rego` + a CI step fail PRs touching governed paths without a
  governing `ADR-####` citation in the PR body.

# 13. Milestones (tracker issue + sub-issues, robot pattern)

| Milestone | Scope | Sub-issues |
|-----------|-------|------------|
| M0 | Skeleton: solution + 7 projects + Directory.Build.props/.editorconfig mirroring SpecTreeGenerator + validate.yml + doctor stub + TDS v1.0 (this doc) in `docs/` | tracker + M0 issue |
| M1 | Config + schema + PolicyEngine (deny-by-default, actors, protected branches) + audit log + tests | M1 issue |
| M2 | Git layer: GitProcess, RepoScope, read tools (6) over temp-repo tests | M2 issue |
| M3 | Write tools (9) with policy gates + dry-run + commit convention + ADR gate | M3 issue |
| M4 | MCP surface: protocol + 17 tools + result contract + in-memory fake transport tests | M4 issue |
| M5 | SpecTree layer: project refs to SpecTreeGenerator, `spectree_onboard`, `spectree_check`, `spectree_status` | M5 issue |
| M6 | Packaging: single-file publish (linux/windows), doctor contract complete, README from real commands, docs pipeline (traceability catalog + gate) | M6 issue |

# 14. Traceability

Every requirement in §4 carries a `Satisfied By`; the generated
`docs/traceability/index.md` (script-generated, like the reference repo) links
requirement → ADR → policy/rule → code path → test. The CI boundary gate
(`policies/gate.rego`) enforces that PRs touching `governs` paths cite the
governing ADR — same semantics as the reference repo's gate.

# 15. Open questions for Lars

1. **MCP SDK**: confirm official `ModelContextProtocol` NuGet SDK (ADR-0002), or
   prefer the hand-rolled minimal layer for single-file packaging parity with the
   robot?
2. **Protected branches**: is `main`/`master` the right default set, and should
   `agent` pushes be denied everywhere (PR-only via provider adapter in a later
   iteration) or allowed to non-protected branches?
3. **Onboarding target**: write the initial SpecTree under `<repo>/.spectree/`, or
   directly as a branch + PR via the later GitHub provider adapter?
4. **Commit convention**: enforce `Title (#N)` for agent commits, or allow free
   messages on non-protected branches?
5. **TFM**: net8.0 to match SpecTreeGenerator (ADR-0001) confirmed, or go net10.0
   like the robot?
