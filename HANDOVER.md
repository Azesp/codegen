# Handover
Read [governance milestones](https://github.com/Azesp/azesp-governance/blob/main/MILESTONES.md), verify repository state and applicable acceptance gates before selecting work.

## Next executable work — M04
Read governance issues #80 and #87. Verify compiler/SDK/IDE suitability and architecture acceptance. First slice: incremental typed binding, validation, diagnostics, deterministic metadata, packed consumer tests; no runtime Roslyn dependency. Domain-specific repository generators belong to Data Access.
Read [central milestones](https://github.com/Azesp/azesp-governance/blob/main/MILESTONES.md) and [knowledge rollout #90](https://github.com/Azesp/azesp-governance/issues/90). Verify applicable mandatory foundation gates and exact dependency suitability. No implementation completion or new architecture approval implied.

## R07 isolated compiler validation

Run `bash tests/compiler/check.sh /path/to/dotnet-sdk-10.0.405-linux-x64.tar.gz` using the archive in the [workflow](.github/workflows/compiler-fixtures.yml). Compare two independent model builds, then verify the valid consumer and four rejected calls. These diagnostics come from the SDK compiler. A future generator must distinguish a required nullable initializer from a non-null constraint and preserve omitted defaults separately from explicit zero and null.

Before generator implementation verify R04/R05 acceptance, #80/#87 signatures, compiler compatibility and writer assignment. This fixture uses neither shared draft package, external analyzers nor provider code.

## Solution rollout (#11)
Codex interactive, owner-directed via Azesp/azesp-governance#184 and #90 comment 7666668245. Exercise model and consumer semantics from the solution and retain independent deterministic compiler probes and four negative cases. No generator or IDE compatibility claim. Verify exact-head CI, both formats and configuration parity before independent acceptance. IDE verification remains pending. No publication or production pin change.

## Independent review follow-up (SOL-03)

Inventory every C#, F# and VB project below the solution root, including generated source trees. Only .git, bin and obj directories are ignored. A nested project missing from both files must fail validation. Symlinks are unsupported.

Public same-repository PRs and main pushes only. Fork, unavailable head, private source, incomplete tree, submodule and mismatched archive inputs fail closed. The contents-read token is used only to request the immutable Git tree. The job checks each public archive file against its Git blob ID before running repository code. No privileged target event or fallback to a different revision. The isolated SDK still uses empty or local package sources and retains the independent fixtures.

## SOL-05/06/07 review corrections

Codex interactive, issue #11. Reject unsupported SLNX attributes, nested projects, folder nesting and configuration overrides. Retain explicit Debug and Release Any CPU mappings in SLN and SDK defaults in SLNX. Validate tar inventory, Git object IDs, entry types and executable flags before executing any repository code. Reject unexpected or missing paths and compare the materialized tree. Canonical sources live in Azesp/azesp-governance under scripts/library-solutions. Run python3 scripts/check-solution-copies.py /path/to/sibling-checkouts from governance to detect drift.

#14 catalog binding generator consumes actual Attributes metadata. See README.md for the local feed and tests. SDK 10.0.405 only. Keep Roslyn out of the consumer runtime. Pending independent review, no publication.

## Good Looks catalog consumer (#16)
Codex implemented a disconnected catalog detail projection. Run the README
compiler suite with pinned sibling sources. Review tenant filtering, exact
field output, rejection cases and source hashes before accepting this sample.
Leave provider and deployed API verification with their owning milestones.

## Catalog search (#18)
Codex added bounded, tenant-scoped search to the existing Good Looks
fixture. Replay the README commands and inspect both solution formats for
the search and detail assertions. Review unchanged input pins against
Governance #216. No provider, deployment or publication acceptance.

## Category browsing (#20)
Codex added category counts and per-category product pages to the existing
catalog test fixture. Review stable sorting, hidden-category behavior,
cross-tenant exclusions and unchanged compiler input hashes. Reproduce
with the README compiler suite and category commands. The source permission
remains limited to the existing non-packable local and CI tests.
