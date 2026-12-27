# Boundary gate for SpecTree-Git-MCP-Server (ADR-0007).
# A PR that changes governed paths must cite a governing ADR-#### in its body.
# CI enforces this in audit mode (.github/workflows/validate.yml); when OPA is
# available the same policy is authoritative via "opa eval".
package spectree.gitmcp.gate

import rego.v1

governed_prefixes := ["src/", "docs/adrs/", "docs/requirements/", "docs/traceability/", "policies/", ".github/workflows/"]

known_adrs := {"ADR-0001", "ADR-0002", "ADR-0003", "ADR-0004", "ADR-0005", "ADR-0006", "ADR-0007", "ADR-0008", "ADR-0009", "ADR-0010"}

changed_governed contains path if {
	some path in input.changed_files
	startswith(path, governed_prefixes[_])
}

adr_citations contains cite if {
	some cite in regex.find_all_string_n("ADR-[0-9]{4}", input.pr_body, -1)
}

violations contains msg if {
	count(changed_governed) > 0
	count(adr_citations) == 0
	msg := "governed paths changed but the PR body cites no ADR-#### (see policies/gate.rego)"
}

violations contains msg if {
	some cite in adr_citations
	not known_adrs[cite]
	msg := sprintf("PR body cites unknown ADR %s", [cite])
}

allow if {
	count(violations) == 0
}