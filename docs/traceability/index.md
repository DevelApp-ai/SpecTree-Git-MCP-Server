# Traceability catalog

Requirement -> ADR -> code -> test. Generated/maintained per ADR-0007; the CI
boundary gate (policies/gate.rego) requires ADR citations for governed paths.

| ID | ADR | Code | Test |
|----|-----|------|------|
| GIT-M-001 | ADR-0002 | src/SpecTreeGitMcp.Mcp (SDK stdio host), Cli/Program.cs | McpToolsTests |
| GIT-M-002 | ADR-0003 | src/SpecTreeGitMcp.Git/GitOperations.cs (read ops) | McpToolsTests.Read_tool_status_returns_json |
| GIT-M-003 | ADR-0003, ADR-0004 | Git/GitOperations.cs + Mcp/GitToolService.cs + Mcp/GitWriteTools.cs | GitToolServiceTests, McpToolsTests |
| GIT-M-004 | ADR-0004 | Policy/ConfigLoader.cs, Policy/PolicyEngine.cs | PolicyEngineTests, McpToolsTests.Write_tool_commit_denied_without_pr_suffix |
| GIT-M-005 | ADR-0003, ADR-0004 | Git/RepoScope.cs | GitOperationsTests (temp repos) |
| GIT-M-006 | ADR-0004 | Policy/PolicyEngine.cs (protected branches) | GitToolServiceTests.Agent_push_to_main_is_denied_and_audited |
| GIT-M-007 | ADR-0004 | Policy/PolicyEngine.cs (commit pattern), Policy/AdrGate.cs | GitToolServiceTests.Commit_convention_is_enforced |
| GIT-M-008 | ADR-0004 | Audit/AuditLog.cs, Mcp/GitToolService.cs (append per call) | McpToolsTests.Write_tool_commit_allowed_and_audit_tail_sees_it |
| GIT-M-009 | ADR-0003 | Git/GitProcess.cs (argv, timeout, kill) | GitProcessTests |
| GIT-M-010 | ADR-0005 | SpecTree/SpecTreeService.cs (OnboardAsync), Mcp/SpecTreeTools.cs | SpecTreeToolsTests.Onboard_dry_run_reports_plan_without_executing |
| GIT-M-011 | ADR-0005 | SpecTree/SpecTreeService.cs (CheckAsync via SpecTreeCheck) | SpecTreeToolsTests.Check_* |
| GIT-M-012 | ADR-0002 | Mcp/MetaTools.cs, Cli/Program.cs (doctor) | McpToolsTests.Meta_policy_validate_reports_findings |
| GIT-M-013 | ADR-0001 | Directory.Build.props, .editorconfig, global.json, validate.yml, tests/ArchitectureTests | CI validate (both OS), NetArchTest |
| GIT-M-014 | ADR-0007 | docs/adrs/**, docs/requirements/moscow.md, policies/gate.rego, validate.yml gate step | TraceabilityTests |
| GIT-S-001 | ADR-0004 | Mcp/GitWriteTools.cs dryRun -> GitToolService dryRun | GitToolServiceTests.Dry_run_reports_argv_without_executing |
| GIT-S-002 | ADR-0004, ADR-0007 | Policy/AdrGate.cs | AdrGateTests |
| GIT-S-003 | ADR-0005 | SpecTree/SpecTreeService.cs (StatusAsync) | SpecTreeToolsTests.Check_valid_tree_passes_and_status_counts_nodes |
| GIT-S-004 | ADR-0004 | Policy/ConfigLoader.cs (planned) | - |
| GIT-S-005 | ADR-0004 | Audit/AuditLog.cs MaxBytes (planned) | - |
| GIT-S-006 | ADR-0002 | Mcp result contract (JSON in content[0].text) | McpToolsTests |
| GIT-C-001 | ADR-0008 | src/SpecTreeGitMcp.Providers (IGitProvider, GitHubProvider), Mcp/ProviderToolService.cs | ProvidersTests |
| GIT-C-002 | ADR-0008, ADR-0009 | Mcp/OnboardPrTools.cs (spectree_onboard_pr), Mcp/ProviderTools.cs (github_pr_create/list/checks) | ProvidersTests, OnboardPrTests |
| GIT-C-003 | ADR-0008 | later (credential passthrough rules) | - |
| GIT-W-001 | ADR-0006 | non-goal v1 | - |
| GIT-W-002 | ADR-0006 | non-goal v1 | - |
| GIT-W-003 | ADR-0004 | non-goal v1 | - |

## Accepted design baseline, not requirement satisfaction

| Design | ADR | Code | Verification |
|--------|-----|------|--------------|
| [TDS-0002 v0.1.1](../SPEC_TREE_H6_PROOF_EVIDENCE_TECHNICAL_DESIGN.md) | [ADR-0010](../adrs/ADR-0010.md) | No H6 proof-evidence implementation is shipped; H6PE-* requirements remain draft proposals | PR #34 passed Ubuntu, Windows and all_ok checks; M0-M7 delivery is tracked in [parent #25](https://github.com/DevelApp-ai/SpecTree-Git-MCP-Server/issues/25) |