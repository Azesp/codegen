# Status
Public knowledge bootstrap verified; product PRs #1 and #2 merged. [Architecture knowledge CI](https://github.com/Azesp/codegen/actions/runs/48788003790) passed. Local handover and structural validation installed. No application implementation verified. Next: read HANDOVER.md and live governance acceptance; M01 cold-start and M02 gates remain outstanding.

## Issue #11 preparation

[Compiler fixtures](tests/compiler) cover model semantics, deterministic output and compiler diagnostics using only the scoped SDK and framework references. Runtime binding, generator packaging and analyzer compatibility remain unverified.

## Solution rollout (#11)
Codex interactive, owner-directed via Azesp/azesp-governance#184 and #90 comment 7666668245. Exercise model and consumer semantics from the solution and retain independent deterministic compiler probes and four negative cases. No generator or IDE compatibility claim. Verify exact-head CI, both formats and configuration parity before independent acceptance. IDE verification remains pending. No publication or production pin change.

Codex review follow-up for SOL-03 on #11. Recheck current CI and request independent review of the corrected head. See HANDOVER.md.

## SOL-05/06/07 review corrections

Codex interactive, issue #11. Regression coverage updated. Recheck CI and obtain fresh independent review on the new head.

#14 catalog binding generator consumes actual Attributes metadata. See README.md for the local feed and tests. SDK 10.0.405 only. Keep Roslyn out of the consumer runtime. Pending independent review, no publication.
