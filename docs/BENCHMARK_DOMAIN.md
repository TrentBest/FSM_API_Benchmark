# Benchmark Domain Coverage

**Purpose:** make the benchmark laboratory's scope explicit against the FSM_API abstraction. A fixture list is not a claim that every public API member has been measured.

The harness builds against the exact FSM_API Git submodule commit recorded in each run. The commit in a report—not a floating branch name or package version—is the source identity for that evidence. The benchmark repository owns workload design, fixture correctness, raw CSV retention, report generation, and interpretation. FSM_API remains the authority for API and runtime semantics.

## Current measured domains

| Domain | Current fixture coverage | Boundary |
|---|---|---|
| Matched execution | Application-logic baseline; integer/string direct-handle update; integer/string scheduled group update | One controlled two-state workload. This is a paired representation comparison, not a universal workload score. |
| Integer population and scheduler scaling | One definition with growing live populations; definition-by-population matrix; fixed 10,000-handle population with 1/10/100 eligible definitions; group-scoped `Update(0)` versus `UpdateAll()`; 0/100 unrelated definitions | Setup and callback correctness are verified before timing. The fixed-population cases expose definition/handle traversal dimensions without changing total live population. |
| Process-rate scheduling | Integer-backed and string-backed `ProcessRate` values -1, 0, 1, 2, and 5; explicit handle update for manual-only definitions | Ten-tick setup probes verify callback frequency. Automatic scheduler gating and explicit handle execution are measured separately. |
| Construction and lifecycle entry | Definition build across 1/2/10/50 states; live-instance creation from an existing definition | Covers creation costs, not teardown, move, unregister, or reset costs. |
| Transition evaluation | False-transition evaluation across 0/1/2/10/50/100/500 outgoing transitions | Isolates unsuccessful transition scans. Successful transitions, Any-State precedence, guard complexity, and mutation are not yet measured. |
| Public interaction queries | Definition existence, definition retrieval, handle retrieval, instance collection retrieval, and definition-name enumeration | One existing group, definition, and instance. Query scaling by registry cardinality is not yet measured. |
| Timers | Float/integer add, reset, remove, and update operations | Caller-driven timer utility operations with controlled single-entry state; large timer populations and expiry policies are not yet measured. |
| Diagnostics and error accounting | Instance/definition/internal error reporting; counter reads; per-entry and global counter resets | Thresholds are held above the measured count to avoid mixing deferred teardown into these operations. Thrown callback failures and threshold-triggered cleanup are not yet measured. |
| Integer identity storage | Sparse definition registration and sparse state insertion at increasing integer IDs | Cold-path array growth for one high identity; not a benchmark of dense lookup throughput or large live state graphs. |

## Explicit gaps and next coverage

The following are not represented as measured capabilities yet. They remain follow-up work rather than implied coverage:

1. **Lifecycle teardown and deferred mutation:** instance destroy, definition unregister/destroy, processing-group removal, move between compatible groups, reset, deferred mutation queue processing, and cleanup under active iteration.
2. **Transfer and compiler paths:** string-to-integer compilation, integer-to-string reconstruction, validation failures, mapping density, and transfer allocation/cost. These are definition conversion operations, not live-instance migration.
3. **Transition behavior breadth:** successful transition selection, Any-State precedence, multiple true guards, state entry/exit callback cost, forced transitions, reset, and invalid-context gates.
4. **Registry/query scaling:** hit/miss behavior across many definitions and groups, name-length sensitivity, instance collection size, and integer-backed query operations.
5. **Runtime error paths:** thrown callbacks/guards, error-threshold boundary behavior, deferred destruction, and string/integer cleanup parity.
6. **Timer scaling:** many timers, update cost by cardinality, and explicit expiration/consumer polling patterns.

Add a fixture only when its semantics can be stated precisely, its setup can prove the intended workload, and its result can be interpreted without conflating unrelated costs.

## Fixture and evidence rules

- Every benchmark method has a stable `FSMAPI.*` category ID.
- Scenario construction, registration, priming, and cleanup stay outside the timed method unless the named operation is specifically construction or registration.
- Preflight checks assert expected callback counts and state before measurement. A benchmark that cannot establish its workload fails rather than emitting a plausible-looking number.
- The report parser rejects incomplete or duplicate required matrices. It never selects a favorable duplicate or fabricates missing results.
- Pull-request Dry jobs validate build, fixture behavior, parser shape, and page integrity. They are not calibrated performance evidence.
- Full Release evidence runs from `development`, records the exact FSM_API and harness SHAs, workflow run/attempt, runtime, runner, and raw BenchmarkDotNet CSV artifacts.
- Shared hosted runners are comparative evidence for that run, not pinned-hardware guarantees. No headline ratio is treated as an application-wide promise.
- `FsmApi.Internal.ResetAPI(hardReset: true)` is used only by string-runtime fixture setup/cleanup to isolate global static state. It is not called from a timed benchmark method and is not represented as a consumer workload.

## Ownership and visitor path

StoryBuilder owns the canonical visitor route, narrative continuity, and roster entry. FSM_API owns runtime/API semantics and correctness. FSM_API_Benchmark owns fixtures, methodology, source/harness provenance, raw results, report validation, and honest interpretation. CiAi owns the governed evidence and Pages deployment boundary.

The Performance Laboratory's visualizations describe fixture design until a complete Release report supplies measurements. The page renders measured tables only from a complete, provenance-bound report; it does not invent live telemetry or turn schematic workload shapes into timing claims.
