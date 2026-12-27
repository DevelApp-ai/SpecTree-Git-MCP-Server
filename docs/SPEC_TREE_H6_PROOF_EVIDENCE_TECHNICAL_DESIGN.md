---
id: TDS-0002
title: SpecTree H6 Proof Evidence and Intent/Test Verification
status: Accepted
version: 0.1.1
date: 2026-12-27
author: Lars Buch (DevelApp)
tags: [spectree, h6, proof-evidence, intent, tests, mcp, golem, orlog]
supersedes: []
related_requirements: []
governs: []
---

# SpecTree H6 Proof Evidence and Intent/Test Verification

> **Status: Accepted by Lars Buch on 2026-12-27 as the architectural baseline. M0 is authorized; M1-M7 remain gated by section 15 and milestone dependencies.**  
> Parent tracker: [#25](https://github.com/DevelApp-ai/SpecTree-Git-MCP-Server/issues/25). Acceptance milestone: [#26](https://github.com/DevelApp-ai/SpecTree-Git-MCP-Server/issues/26).

# 1. Purpose and scope

TDS-0002 defines a cross-repository program that extends SpecTree H6 Verification with reviewable evidence connecting:

1. approved natural-language intent in .ai files;
2. natural-language test intent in .test files;
3. Intent Seat-approved formal contracts and proof obligations;
4. implementation and test artifacts at exact commits;
5. deterministic CI verification receipts; and
6. hierarchy obligations and explicitly trusted assumptions.

The methodological takeaway from githubnext/pdd-kit is useful, but the direct proposition that PDD can prove correctness from .ai and .test files is **not** accepted. Natural-language intent and test files are not formal proof inputs by themselves. The required chain is:

**approved intent → proposed intent/test/contract mapping → independent review and Intent Seat approval → versioned formal contract and test obligations → deterministic CI verification → hash-bound receipt → MCP evidence projection.**

Golem may propose natural-language mappings. Orlog Agents may coordinate review, approvals and audit. Neither may promote a mapping or agent consensus to proved status. Only the scoped result of a pinned deterministic verifier in CI can support a proved verification facet, and only for the obligation and assumptions named by its receipt.

The SpecTree MCP server is in scope as a **read-only evidence and control plane**. Its planned tools return CI validation identity, verdicts, receipt hashes, trusted assumptions and staleness. They do not execute arbitrary provers, write evidence directly or create proof authority.

## 1.1 In scope

- SpecTree H6 method and Intent Seat approval semantics.
- SpecTreeGenerator evidence-manifest schema, deterministic validation and typed-edge contracts.
- A CI proof adapter with PDD Kit as an optional, replaceable backend.
- One pure-C# pilot containing one genuine proof and one intentional refutation.
- Read-only SpecTree MCP proof-status and evidence-check tools.
- Golem natural-language intent/test mapping proposals and a retrieval-versus-pretraining evaluation.
- Orlog Agents orchestration, human approvals and audit adapters.
- Measurement of specification/proof effort, review effort and trusted-boundary size.

## 1.2 Non-goals for this phase

- Direct deterministic proof from unformalized natural language.
- Code pretraining; it is inactive and explicitly outside this phase.
- A claim that natural-language pretraining already works consistently. That is a hypothesis to measure, not an assumption.
- Whole-system correctness inferred from leaf proofs.
- Model-created verdicts, arbitrary prover execution through MCP or direct MCP evidence writes.
- Automatic learning over MCP/A2A wires or exchange of raw latent vectors or model weights between agents.
- Earned autonomy over intent approval, formal-contract approval or proof certification.

# 2. References

| Reference | Use in this design |
|---|---|
| [SpecTree method](https://github.com/DevelApp-ai/software-field-guide/blob/0934d93c1c2bbc0023f5bf40354df4f78abc9cf2/spectree/spectree.md) | Existing H1-H6 method, Intent Seat, .ai/.test artifacts, plan-conformance audit, Rego guardrails and typed edges |
| [PDD Kit architecture](https://github.com/githubnext/pdd-kit/blob/main/docs/agent-guides/architecture.md) and [C# backend guide](https://github.com/githubnext/pdd-kit/blob/main/apps/skills/core/pulse-csharp/SKILL.md) | Optional proof-backend patterns; not a source of proof authority by itself |
| [TDS-0001](SPEC_TREE_GIT_MCP_SERVER_TECHNICAL_DESIGN.md) | Existing MCP server architecture and tool conventions |
| [ADR-0004](adrs/ADR-0004.md), [ADR-0007](adrs/ADR-0007.md), [ADR-0008](adrs/ADR-0008.md) | Deny-by-default policy and audit, deterministic TDS governance, and PR approval gates |
| [Parent tracker #25](https://github.com/DevelApp-ai/SpecTree-Git-MCP-Server/issues/25) | Cross-repository coordination and program definition of done |
| [Golem research umbrella #386](https://github.com/DevelApp-ai/Golem/issues/386) and [transformation benchmark #203](https://github.com/DevelApp-ai/Golem/issues/203) | Possible Golem research home and measurement context |
| [Orlog Agents tracker #162](https://github.com/DevelApp-ai/Orlogiq/issues/162) | Orchestration framework context |

# 3. Definitions

- **Intent**: an approved natural-language statement of desired behavior or constraints in a SpecTree .ai artifact.
- **Test intent**: a natural-language statement of scenarios, boundaries or expected observations in a .test artifact. Test intent is related to intent but is not automatically adequate coverage of it.
- **Formal contract**: a versioned, machine-checkable specification approved through the Intent Seat. It names the obligation to be verified and its explicit assumptions.
- **Proof obligation**: a stable identifier binding an intent node, a proposed or Intent Seat-approved formal clause, test intent, implementation scope and required evidence.
- **Evidence manifest**: a versioned Git artifact containing obligation identifiers, artifact hashes, approval references, hierarchy edges, CI identities, receipt hashes, assumptions and separate trust decisions.
- **Verification receipt**: deterministic CI output binding a verdict to exact input hashes, verifier identity/version, CI run identity and assumptions.
- **Deterministic verifier**: a pinned compiler, prover, model checker, test runner or combination whose result is reproducible for the same inputs and environment.
- **Intent Seat**: the existing human approval boundary for intent and semantic specification changes.
- **Assumption**: a condition that the verifier does not establish. It remains part of the trusted boundary whether or not a consumer accepts it.
- **Trust decision**: a separate human approval accepting named residual assumptions for a defined consumer, obligation scope and artifact hashes. It never changes a verification verdict.
- **Trusted assumption**: an assumption covered by a current trust decision for the requesting consumer and scope.
- **Stale evidence**: proof evidence whose bound intent, contract, code, configuration, dependency, verifier or receipt no longer matches the requested commit. Staleness is orthogonal to the historical verdict and does not erase it. Trust decisions have separate consumer-scoped currency; a stale trust decision makes trust untrusted without rewriting the verification verdict.
- **Refuted evidence**: a deterministic counterexample to the named obligation. An inconclusive result or verifier error is not a refutation. An intentional refutation can validate the gate while the underlying claim remains refuted.

# 4. Draft requirements

These identifiers are proposals for review only. They are not yet added to the repository's accepted MoSCoW requirements or generated traceability index.

## 4.1 Must have

| ID | Requirement | Draft verification |
|---|---|---|
| H6PE-M-001 | Keep natural-language intent, approved formal contracts and deterministic proof results as distinct artifact classes. | Negative tests reject a direct .ai/.test-to-proved transition. |
| H6PE-M-002 | Bind every evidence claim to stable obligation IDs and exact artifact/commit/configuration/verifier hashes. | Hash mismatch and missing-binding tests fail closed. |
| H6PE-M-003 | Treat pinned deterministic CI verification and its receipt as authoritative for the scoped verification verdict only; agent output is advisory only. | CI receipt tests cover proved, refuted, inconclusive, error and not-run projections. |
| H6PE-M-004 | Evaluate intent coverage, test adequacy and implementation conformance separately. | A green implementation suite cannot by itself satisfy intent-coverage or test-adequacy checks. |
| H6PE-M-005 | Define explicit proof and trust semantics for inherits, composes and references; never infer parent correctness or transitive trust from leaves alone. | Parent-claim tests reject unsupported leaf-to-parent propagation and transitive trust. |
| H6PE-M-006 | Mark affected proof evidence stale after relevant spec, contract, code, configuration, verifier or receipt changes, and mark affected consumer trust untrusted after trust-decision changes. | Fixtures cover every proof-input class and consumer-scoped trust currency. |
| H6PE-M-007 | Keep MCP evidence tools read-only and deny-by-default, with repo scoping, structured JSON and append-only audit. | Protocol, policy and denied-path audit tests pass. |
| H6PE-M-008 | Restrict Golem's current training scope to approved natural-language intent/test material; code pretraining is excluded. | Dataset provenance review and pipeline tests show no code-pretraining input. |
| H6PE-M-009 | Require Golem mappings to carry provenance, confidence and ambiguity escalation and never to set the proved verification facet. | Schema tests and ambiguous/contradictory fixtures pass. |
| H6PE-M-010 | Establish a retrieval-only baseline before claiming benefit from additional natural-language pretraining. | Held-out A/B report includes ablations, counts, confidence intervals and negative controls. |
| H6PE-M-011 | Restrict Orlog Agents to orchestration, approvals and audit; never use consensus as proof or permit automatic wire learning. | Approval, denial, stale-context and audit tests pass. |
| H6PE-M-012 | Demonstrate one genuine proof and one intentional refutation, and measure specification/proof effort and trusted-boundary size. | M2 and M7 reports contain reproducible receipts and measured values. |
| H6PE-M-013 | Derive semantic approval, validation, verification, freshness and trust from separate authoritative records; reject self-asserted evidence facets. | Fixture tests reject manifest or MCP input that asserts approval, proof or trust without its required authoritative reference. |

## 4.2 Should have

| ID | Requirement | Draft verification |
|---|---|---|
| H6PE-S-001 | Keep proof backends replaceable behind a versioned adapter and receipt contract. | At least one adapter contract test uses a fake backend; PDD is not hard-coded into evidence semantics. |
| H6PE-S-002 | Use mutation checks or refuted twins where the selected backend supports them. | The pilot reports which checks ran and which were unsupported. |
| H6PE-S-003 | Calibrate Golem confidence and measure independent-review disagreement. | M4 reports calibration and disagreement counts with limitations. |
| H6PE-S-004 | Make trusted assumptions and trusted-boundary size visible in MCP output. | Protocol fixtures include explicit assumptions and boundary measurements. |

## 4.3 Won't have in this phase

| ID | Excluded capability |
|---|---|
| H6PE-W-001 | Natural-language text accepted directly as a formal proof input |
| H6PE-W-002 | LLM or agent-consensus proof certification |
| H6PE-W-003 | Arbitrary prover execution or evidence mutation through MCP |
| H6PE-W-004 | Code pretraining |
| H6PE-W-005 | Automatic learning over MCP/A2A wires or raw latent/weight exchange |
| H6PE-W-006 | Automatic parent/system correctness claims from leaf evidence |

# 5. Verification model

## 5.1 Three different questions

SpecTree H6 must not collapse three different claims into one green check:

1. **Intent coverage**: does every approved intent obligation map to a test scenario, formal clause or other explicitly approved verification method, and are omissions visible?
2. **Test adequacy**: do the tests exercise the approved contract's positive, negative and boundary obligations, with mutation or refutation checks where supported?
3. **Implementation conformance**: does the exact implementation satisfy the approved formal contract under its stated assumptions?

A green test suite alone establishes none of the first two claims. A proof of implementation conformance does not establish that the chosen contract covers the approved intent. This is why PDD-style verification complements, rather than replaces, SpecTree's plan-conformance audit for omissions and unapproved additions.

## 5.2 Evidence facets

Evidence is derived from independent authoritative records. No manifest author, Golem run, Orlog agent or MCP caller may assign the complete evidence state. The facets are orthogonal; they are not a linear workflow.

| Facet | Values | Authoritative source and meaning |
|---|---|---|
| Semantic | candidate, approved | An Intent Seat PR controls approval. candidate means the required semantic approval is absent; approved is not a proof. |
| Validation | invalid, validated | The deterministic validator controls this facet. validated means the historical record is internally consistent at its own bound commit; it implies neither semantic approval, proof nor freshness. |
| Verification | not-run, proved, refuted, inconclusive, error | A CI receipt controls the historical verdict for exact input hashes. Only proved discharges the named obligation; refuted is a deterministic counterexample; inconclusive and error are not counterexamples. |
| Freshness | current, stale | The deterministic validator compares the requested commit with every bound proof input. A historical proved or refuted verdict can be stale without being erased. |
| Trust | not-evaluated, untrusted, trusted | A separate human trust-decision PR controls consumer-scoped acceptance of residual assumptions. not-evaluated means no consumer was supplied. trusted requires a current decision; a stale or expired decision yields untrusted and never changes verification or proof freshness. |

A **current proof claim** requires semanticState approved, validation validated, verification proved, freshness current and no blocking reasons. It applies only to the named obligation's approved formal contract and implementation scope; it does not assert intent coverage, test adequacy or parent/system correctness. Proof freshness and trust currency are independent: a stale trust decision can block consumer reliance without changing the historical verification verdict or proof freshness. Consumer reliance additionally requires a current trusted decision for every residual assumption in that consumer's scope.

MCP returns the raw facets and blocking reasons, not a convenience status that could hide a stale, refuted or untrusted facet. Trusted must never upgrade candidate, invalid, refuted, inconclusive, error, not-run or stale evidence.

## 5.3 Authority separation

- The Intent Seat PR controls semantic approval only.
- The pinned CI verifier and receipt control the scoped verification verdict only.
- The deterministic validator controls validation, freshness and dependency blocking only.
- The human trust-decision PR controls consumer-scoped trust only and cannot rewrite a receipt.
- Golem, Orlog Agents and MCP callers can propose or request evidence but cannot create or overwrite any authoritative facet.

# 6. Component boundaries

| Component | Owns | Must not own |
|---|---|---|
| SpecTree method / software-field-guide | Intent nodes, H6 audit, Intent Seat approval, obligation and hierarchy semantics | Declaring a model proposal formally proved |
| SpecTreeGenerator | Evidence schema, deterministic manifest validation, typed-edge and traceability checks | Arbitrary prover execution or semantic approval |
| CI proof adapter | Pinned backend invocation, reproducible verification and receipt emission | Changing approved intent or hiding assumptions |
| SpecTree-Git-MCP-Server | Read-only evidence status/check tools, policy, repo scoping and audit | Proof creation, direct evidence writes or model verdicts |
| Golem | Natural-language intent/test mapping proposals and measured retrieval/pretraining experiments | Final semantic approval, code pretraining in this phase or proved status |
| Orlog Agents / Orlogiq | Delegation, independent review roles, human approvals and audit coordination | Proof authority, automatic wire learning or raw latent/weight exchange |
| PDD Kit or another prover | Optional backend for scoped formal obligations | Intent approval, test-intent adequacy by itself or hierarchy correctness by itself |

~~~text
.ai + .test natural-language intent
                │
                ▼
     retrieval/Golem candidate mapping
       provenance + confidence + ambiguity
                │
                ▼
      independent review + Intent Seat
                │
                ▼
 versioned formal contract + test obligations
                │
                ▼
       pinned deterministic CI verifier
                │
                ▼
 hash-bound receipt + evidence manifest
                │
                ▼
     read-only MCP evidence projection
~~~

# 7. Evidence manifest

## 7.1 Storage and versioning

The pilot shall use a versioned JSON manifest stored in Git at a SpecTree-root path confirmed during M0/M1. The illustrative name below is spectree.evidence.json; the final path and schema are acceptance decisions, not silent implementation choices. Manifest and receipt changes require policy-gated PRs. Schema changes require an explicit version migration.

## 7.2 Illustrative manifest

~~~json
{
  "schemaVersion": "h6pe/v1",
  "repository": "DevelApp-ai/<pilot-repository>",
  "commit": "<full-commit-sha>",
  "specTree": {
    "commit": "<full-spectree-commit-sha>",
    "rootHash": "sha256:<root-hash>"
  },
  "obligations": [
    {
      "id": "OBL-<stable-id>",
      "nodeId": "<spectree-node-id>",
      "intent": {
        "path": "<intent>.ai",
        "sha256": "<intent-hash>",
        "approval": { "pr": "<approval-pr>", "actor": "<intent-seat-actor>" }
      },
      "contract": {
        "path": "<formal-contract>",
        "sha256": "<contract-hash>",
        "approval": { "pr": "<approval-pr>", "actor": "<intent-seat-actor>" }
      },
      "tests": [
        { "path": "<test-intent>.test", "sha256": "<test-hash>", "covers": ["<contract-clause-id>"] }
      ],
      "implementation": [
        { "path": "<source>.cs", "commit": "<full-commit-sha>", "sha256": "<source-hash>" }
      ],
      "backend": {
        "id": "<replaceable-backend-id>",
        "version": "<pinned-version>",
        "imageDigest": "sha256:<digest-or-not-applicable>"
      },
      "ci": {
        "provider": "github",
        "runId": "<run-id>",
        "runAttempt": "1",
        "checkRunId": "<check-run-id>"
      },
      "receipt": { "path": "<receipt>.json", "sha256": "<receipt-hash>" },
      "assumptionIds": ["ASM-<stable-id>"],
      "dependsOnObligationIds": ["OBL-<stable-id>"]
    }
  ],
  "hierarchyObligations": [
    {
      "id": "EDGE-<stable-id>",
      "type": "inherits|composes|references",
      "sourceNodeId": "<type-specific-source-in-section-8>",
      "targetNodeId": "<type-specific-target-in-section-8>",
      "obligationId": "OBL-<claim-being-checked>",
      "requiredObligationIds": ["OBL-<stable-id>"],
      "interactionObligationIds": ["OBL-<stable-id-or-empty>"],
      "referenceKind": "informational|dependency|trusted-input|null"
    }
  ],
  "assumptions": [
    {
      "id": "ASM-<stable-id>",
      "statement": "<explicit-assumption>",
      "source": { "artifactPath": "<contract-or-receipt>", "sha256": "<artifact-hash>" }
    }
  ],
  "trustDecisions": [
    {
      "id": "TRUST-<stable-id>",
      "assumptionIds": ["ASM-<stable-id>"],
      "consumer": "<consumer>",
      "obligationIds": ["OBL-<stable-id>"],
      "approvedBy": "<human-actor>",
      "approvalPr": "<approval-pr>",
      "boundArtifactHashes": ["sha256:<artifact-hash>"],
      "reviewAfter": "<date-or-null>"
    }
  ]
}
~~~

Angle-bracket values are placeholders, not valid pilot evidence. The manifest intentionally has no self-asserted approved, proved or trusted status fields. Semantic approval comes from the referenced Intent Seat PR, verification from the referenced CI receipt, and trust from the separate referenced human trust-decision PR.

## 7.3 Deterministic validation

The M1 validator must check:

- schema version and required fields;
- unique stable obligation, edge, assumption and trust-decision IDs;
- existence and hash equality for every bound artifact;
- exact commit equality and valid CI run/attempt identity;
- receipt schema, verdict and receipt hash;
- Intent Seat approval PR existence, merged/approved state, actor and artifact-hash bindings for semantic artifacts, separate from verification receipts;
- explicit assumptions and absence of unreviewed admit, assume or unchecked axiom entries where the backend exposes them;
- trust-decision PR existence, merged/approved state, human actor, consumer, obligation, assumption and artifact-hash bindings plus review date;
- rejection of self-asserted semantic, validation, verification, freshness or trust facets without authoritative references;
- typed-edge direction, required dependency coverage and discharge of parent/interaction obligations;
- consistency between direct dependsOnObligationIds and hierarchy requiredObligationIds, without duplicate or conflicting dependency claims;
- dependency-specific blocking for stale, refuted, inconclusive and error evidence;
- proof staleness across intent, contract, tests, code, configuration, dependencies, verifier and receipts; and
- trust currency across consumer, obligation, assumption and artifact-hash bindings plus review date.

Missing or malformed evidence fails closed. The validator never calls an LLM and never executes an arbitrary prover.

# 8. Hierarchy proof and trust semantics

Leaf proofs do not automatically establish parent or system correctness. Every edge declares its direction, exact versioned endpoints, target obligation and required dependency obligations. An edge is a declaration to validate, not evidence by itself.

| Edge | Endpoint direction | Proof obligation | Trust rule |
|---|---|---|---|
| inherits | source is the inheriting node; target is the inherited node | Discharge each inherited obligation in the inheriting node or change it through an Intent Seat-approved refinement with deterministic refinement evidence. Parent and system claims still require their own complete obligation sets. | No inherited or transitive trust; each residual assumption needs its own consumer-scoped decision |
| composes | source is the composed parent; target is a composed child | The parent obligation lists every required child obligation plus interface, interaction and integration obligations. Child receipts satisfy only their named child obligations; the parent claim requires its own current proof. | Composition does not pool or propagate trust; every residual assumption remains explicit |
| references | source is the referencing node; target is the exact referenced node/version | Informational references have no proof effect. Dependency references block the referencing claim when required target evidence is stale, refuted, inconclusive or error. Trusted-input references still supply no proof. | A trusted-input decision applies only to the named consumer, obligation and assumptions; it is non-transitive |

Blocking is dependency-specific. Stale, refuted, inconclusive or error proof evidence blocks only claims that explicitly list it as a required dependency; unrelated claims remain evaluable. A stale trust decision blocks only the affected consumer reliance, not the underlying verification facet. Trust propagation is deny-by-default and never transitive without a separate explicit decision at each hop. Existing acyclicity and hierarchy guardrails remain in force.

# 9. CI proof adapter and receipts

## 9.1 Adapter contract

The adapter must provide pinned setup, deterministic invocation, output capture and receipt generation behind a replaceable backend interface. PDD Kit is one candidate backend, not a required dependency of the evidence model. Backend version, container digest where applicable, configuration and dependency hashes are receipt inputs.

The pure-C# pilot must include:

- one genuine proof whose CI test requires a proved receipt for the exact obligation and input hashes;
- one intentional refutation whose negative CI test passes only when the verifier returns refuted for the expected reason and the dependent claim is blocked;
- applicable test/SPOT, mutation or refuted-twin checks;
- inherits, composes and references cases, including rejection of unsupported parent-level claims and transitive trust; and
- a report of specification effort, proof effort, review effort and trusted-boundary size.

## 9.2 Minimum receipt fields

| Field group | Required content |
|---|---|
| Identity | receipt schema version, obligation ID, repository and full commit SHA |
| Inputs | intent, contract, test, implementation, configuration and dependency hashes |
| Verifier | backend ID, pinned version, image digest where applicable and verifier configuration hash |
| CI | provider, run ID, run attempt, check-run ID, workflow identity and run URL |
| Result | proved, refuted, inconclusive or error; deterministic output digest; start/finish timestamps |
| Integrity | receipt hash and manifest reference |
| Trust inputs | explicit assumption IDs, trusted-boundary version/size and unresolved limitations; never a self-asserted trusted verdict |

| Receipt verdict | Meaning | Effect on a proof claim |
|---|---|---|
| proved | The verifier discharged the exact named obligation under the named assumptions and input hashes | Supports the historical verification facet; current use also requires approval, validation and freshness |
| refuted | The verifier produced a deterministic counterexample to the named obligation | Blocks every claim that explicitly depends on this evidence |
| inconclusive | The verifier ran but neither discharged nor refuted the obligation | Blocks a proof claim; is not a counterexample |
| error | Infrastructure, configuration, verifier or receipt processing failed | Blocks a proof claim; is not a counterexample |

not-run is an MCP projection when no usable receipt exists; it is not a receipt verdict. A green CI workflow alone is not proof. For the intentional refutation, CI is green when the expected refuted verdict and dependent-claim blocking are observed.

CI and the pinned verifier are authoritative for their scoped verification result only. They cannot approve intent, formal contracts or consumer trust. Reproducibility deviations, hidden assumptions and unsupported checks must be reported rather than omitted. Agent review may recommend action but cannot overwrite a receipt.

# 10. SpecTree MCP interface

## 10.1 Planned tools

| Tool | Input sketch | Read-only behavior |
|---|---|---|
| spectree_proof_status | repo, commit?, nodeId?, obligationId?, consumer? | Return derived evidence facets and CI validation status for the requested commit; evaluate trust only when consumer is supplied |
| spectree_evidence_check | repo, commit?, manifestPath?, obligationId? | Validate manifest/receipt structure, hashes, authoritative references, typed edges, dependency blocking and staleness; do not rerun a prover |

Both tools reuse the existing deny-by-default policy, repository scoping, structured JSON results and append-only audit. Denied calls are audited. Neither tool accepts a model-supplied verdict, approval or trust decision as evidence.

## 10.2 Minimum output projection

~~~json
{
  "schemaVersion": "h6pe-mcp/v1",
  "repository": "<owner/repo>",
  "requestedCommit": "<full-commit-sha>",
  "obligationId": "OBL-<stable-id>",
  "semanticState": "candidate|approved",
  "validation": "invalid|validated",
  "verification": "not-run|proved|refuted|inconclusive|error",
  "freshness": "current|stale",
  "trust": "not-evaluated|untrusted|trusted",
  "currentProofClaim": false,
  "blockingReasons": ["<dependency-or-facet-reason>"],
  "ci": {
    "runId": "<run-id>",
    "runAttempt": "1",
    "checkRunId": "<check-run-id>",
    "runUrl": "<ci-run-url>",
    "verdict": "proved|refuted|inconclusive|error|not-run"
  },
  "backend": { "id": "<backend-id>", "version": "<pinned-version>" },
  "receiptHash": "sha256:<receipt-hash>",
  "trustedAssumptions": ["ASM-<stable-id>"],
  "trustGapReasons": ["<consumer-scope-reason>"],
  "staleReasons": ["<deterministic-reason-or-empty>"],
  "limitations": ["<scope-limitation>"]
}
~~~

The false value and angle-bracket values above are illustrative, not evidence. currentProofClaim is derived, never accepted from the caller. It is true only when semanticState is approved, validation is validated, verification is proved, freshness is current and blockingReasons is empty. It covers only the named obligation's formal contract and implementation scope, not intent coverage, test adequacy or parent/system correctness.

Trust is evaluated only for the supplied consumer; otherwise it is not-evaluated. A stale or expired trust decision produces untrusted and a trustGapReason; it does not alter verification or proof freshness. Consumer reliance additionally requires trust to be trusted for every residual assumption in that consumer's scope. Trusted never upgrades a verification verdict or proof freshness. A missing, malformed or unavailable CI result is not proved; error and inconclusive are not refutations.

# 11. Golem natural-language mapping and evaluation

## 11.1 Current-phase boundary

The only Golem pretraining input in scope is approved, versioned natural-language intent/test text and approved natural-language pairings between that text. Formal contracts and code are evaluation targets, not pretraining inputs in this phase. This TDS does not assert that the required pretraining already exists or that it improves consistency. Code pretraining is not active and is outside this phase.

Golem may produce schema-constrained candidates linking:

- .ai obligations to .test scenarios;
- intent/test text to proposed formal clauses; and
- proposed clauses to existing test or verification artifacts.

Every candidate includes source spans, provenance, confidence and ambiguity or missing-coverage escalation. Golem cannot edit approved intent, approve its own mapping, invoke a prover through MCP or mark evidence proved. Ambiguous and contradictory cases escalate to independent review instead of being guessed.

## 11.2 Required evaluation

M3/M4 must establish the retrieval-only baseline before attributing improvement to additional training. On identical held-out inputs, compare:

1. retrieval only;
2. natural-language pretraining only; and
3. the combined retrieval plus pretraining pipeline.

The evaluation must use approved versioned pairs, held-out repositories, rejected/ambiguous examples and negative controls. Report omitted obligations, false links, ambiguity escalation, calibration, independent-review disagreement, counts and confidence intervals. Dataset provenance and limitations are mandatory. Raw latent vectors and weights are not exchanged between agents. If consistency or improvement is not measured, the claim is removed.

# 12. Orlog Agents orchestration and governance

Orlog Agents may coordinate independent reviewer, prover, adversary and trust-auditor roles through plugin/tool adapters. These roles improve review and refutation coverage; their consensus is not deterministic evidence.

Required constraints:

- tasks, results and artifact references travel over A2A; raw latents and weights do not;
- no automatic learning occurs over MCP/A2A wires;
- AG-UI or equivalent human approval is required for file-applying and irreversible operations;
- stale context and denied approvals stop dependent operations;
- every delegation, approval, denial and artifact reference is auditable; and
- earned autonomy is deferred to narrow, measured proposal classes only, never intent approval or proof certification.

CI dispatch uses the existing approval-gated provider path. Orlog adapters do not gain a separate write path around repository policy.

# 13. Security, trust and audit

- Evidence manifests and receipts are versioned in Git and changed through policy-gated PRs.
- Existing protected-branch, PR-only, squash Title (#N), green-CI and human-approval conventions remain unchanged.
- MCP operations are read-only, repo-scoped, deny-by-default and append-only audited.
- Receipts identify the CI run and exact verifier/input hashes; possession of a JSON verdict alone is insufficient.
- Approval, validation, verification, freshness and trust are derived from separate authoritative records; a manifest or MCP field asserting one of these states without its required reference is invalid.
- Trusted assumptions, prover/compiler/runtime dependencies and CI infrastructure are explicitly included in the trusted computing base.
- No hidden admit, assume or unchecked axiom is acceptable. Every residual assumption is visible and reviewed.
- Public design repositories contain no private training corpus, raw latent/weight material or secrets. Corpus provenance and access controls remain in the owning repositories.
- TDS acceptance authorizes a separate governance PR proposing ADR-0010 and updates to MoSCoW, traceability, gate.rego and README. Those changes are deliberately excluded from this TDS PR.

# 14. Milestones and tracker map

M0 is active following TDS-0002 baseline acceptance. M1-M7 remain blocked by their milestone dependencies and the detailed decisions in section 15. Cross-repo coordination is tracked in this repository; implementation PRs belong to the owning repositories named in each subissue.

| Milestone | Tracker | Scope and exit outcome |
|---|---|---|
| M0 | [#26](https://github.com/DevelApp-ai/SpecTree-Git-MCP-Server/issues/26) | Record TDS acceptance; amend the H6 method and hierarchy semantics; prepare the acceptance artifacts |
| M1 | [#27](https://github.com/DevelApp-ai/SpecTree-Git-MCP-Server/issues/27) | Versioned evidence manifest and deterministic validator with current/stale/refuted/trust fixtures |
| M2 | [#28](https://github.com/DevelApp-ai/SpecTree-Git-MCP-Server/issues/28) | CI proof adapter and pure-C# genuine-proof/intentional-refutation pilot with measured trust boundary |
| M3 | [#29](https://github.com/DevelApp-ai/SpecTree-Git-MCP-Server/issues/29) | Golem natural-language mapping proposals with provenance, confidence and ambiguity escalation |
| M4 | [#30](https://github.com/DevelApp-ai/SpecTree-Git-MCP-Server/issues/30) | Retrieval baseline and natural-language pretraining A/B evaluation on held-out data |
| M5 | [#31](https://github.com/DevelApp-ai/SpecTree-Git-MCP-Server/issues/31) | Read-only MCP proof-status and evidence-check tools returning CI validation and staleness |
| M6 | [#32](https://github.com/DevelApp-ai/SpecTree-Git-MCP-Server/issues/32) | Orlog Agents orchestration, approval and audit adapters without proof authority |
| M7 | [#33](https://github.com/DevelApp-ai/SpecTree-Git-MCP-Server/issues/33) | End-to-end pilot and measured evaluation report accepted by Lars |

## 14.1 Program definition of done

TDS accepted; evidence schema and hierarchy semantics approved; one genuine proof and one intentional refutation produce their expected CI outcomes; MCP returns current, stale, missing and refuted evidence correctly; natural-language mapping is measured against a retrieval-only baseline with held-out data and negative controls; specification/proof/review effort and trusted-boundary size are measured; and all results carry an honest evaluation status and explicit proof-scope limitations.

# 15. Detailed decisions gated after baseline acceptance

Baseline acceptance does not silently choose the following detailed inputs. Record explicit decisions before the affected milestone:

1. the required formal-contract artifact format and its Intent Seat approval flow;
2. the revised evidence facets, verdict meanings and dependency-specific proof/trust rules for inherits, composes and references;
3. the evidence-manifest path, schema ownership and receipt-storage convention;
4. the pure-C# pilot target and whether PDD Kit is the first optional backend; and
5. corpus provenance, held-out evaluation data and acceptance thresholds for the Golem A/B comparison.

TDS-0002 baseline acceptance is recorded on 2026-12-27 and authorizes M0 only. M1-M7 remain gated until their applicable detailed decisions and predecessor milestones are complete.
