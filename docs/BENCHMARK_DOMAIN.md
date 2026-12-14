# Benchmark Domain Coverage

**Purpose:** make the benchmark laboratory's scope explicit against the FSM_API abstraction. A fixture list is not a claim that every public API member has been measured.

The harness builds against the exact FSM_API Git submodule commit recorded in each run. The commit in a report—not a floating branch name or package version—is the source identity for that evidence. The benchmark repository owns workload design, fixture correctness, raw CSV retention, report generation, and interpretation. FSM_API remains the authority for API and runtime semantics.

## Source freshness boundary

At the 2026-12-14 source-freshness audit, the previous pin `f296d4f93115bdf528699e2c0ca64b753be9850b` was 411 commits behind active `FSM_API/development`. The feature branch now pins the reviewed development commit `10357ca26470d7a2e72c7107f093b6b83210bfb1` as a gitlink; it does not float with the branch. This pin refresh is being revalidated against the complete benchmark fixture matrix. Until the exact-head checks pass, prior green results on the old pin must not be transferred to this source revision. The refresh and audit trail are tracked in [issue #15](https://github.com/TrentBest/FSM_API_Benchmark/issues/15). Never blend results from different source SHAs.

## Current measured domains

| Domain | Current fixture coverage | Boundary |
|---|---|---|
| Matched execution | Application-logic baseline; integer/string direct-handle update; integer/string scheduled group update | One controlled two-state workload. This is a paired representation comparison, not a universal workload score. |
| Integer population and scheduler scaling | One definition with growing live populations; definition-by-population matrix; fixed 10,000-handle population with 1/10/100 eligible definitions; group-scoped `Update(0)` versus `UpdateAll()`; 0/100 unrelated definitions | Setup and callback correctness are verified before timing. The fixed-population cases expose definition/handle traversal dimensions without changing total live population. |
| Process-rate scheduling | Integer-backed and string-backed `ProcessRate` values -1, 0, 1, 2, and 5; explicit handle update for manual-only definitions | Ten-tick setup probes verify callback frequency. Automatic scheduler gating and explicit handle execution are measured separately. |
| Construction and lifecycle | Definition build across 1/2/10/50 states; live-instance creation; a mixed FSMModifier batch (state add/modify/remove, transition add/modify/remove, process-rate and processing-group changes) across 4/10/50 states; instance destruction; definition teardown with 1/10/100 instances; processing-group removal with 1/10/100 definitions; compatible instance move committed at the next update boundary; deferred queue drain at 1/10/100/1,000 queued compatible moves | Covers create/destroy, one deferred move path, a composite staged-definition modifier commit, and queue-drain cost as queued work grows. In the pinned FSM_API source, the modifier moves the scheduler bucket and changes its internal ProcessRate, but leaves the public FSM.ProcessingGroup and FSM.ProcessRate metadata at their pre-modification values. The fixture inspects FsmApi.Internal.GetBucket directly: this is important because Interaction.GetFSMDefinition creates and registers a default definition when the requested group/name is absent, so using it as a negative lookup would mutate the workload and produce a false failure. The fixture verifies target/source bucket membership, bucket rate, and the stale public metadata explicitly. This is a source-backed runtime/API discrepancy, not a benchmark-harness workaround. Isolated per-modifier-operation costs, unregister variants, and runtime/instance reset costs remain unmeasured; error-counter reset operations are measured separately below. |
| Transition evaluation | False-transition evaluation across 0/1/2/10/50/100/500 outgoing transitions; first-match, last-match, no-match, and Any-State-precedence outcomes across 1/10/50/100 outgoing transitions | Isolates unsuccessful scans and verifies selected transition outcomes. Guard complexity, state callback cost, forced transitions, and mutation are not yet measured. |
| Public interaction queries | Definition existence, definition retrieval, handle retrieval, instance collection retrieval, and definition-name enumeration; registry cardinality at 1/10/100/500 definitions; first/last/missing handle lookup and instance-list retrieval at 1/10/100/500/1,000 live handles | The registry fixture holds one instance per definition and validates the exact registry size. The instance fixture holds one definition and varies only its live-handle population; first/last/miss cases expose the current linear search positions. These are string-backed queries; integer-backed query scaling and cross-group search remain unmeasured. |
| Timers | Float/integer add, reset, remove, and update operations | Each iteration prepares 1,024 keys; timed methods batch 1,024 adds/resets/removes or update 1,024 float plus 1,024 integer timers, with `OperationsPerInvoke` normalizing the result. Add begins with absent keys; reset/remove begin with populated keys. This avoids measuring later no-op calls while retaining enough work per measurement. Larger timer populations and expiry policies are not yet measured. |
| Diagnostics and error accounting | Instance/definition/internal error reporting; counter reads; per-entry and global counter resets; instance-threshold cleanup; definition-threshold cleanup; cascading instance-to-definition threshold cleanup | Counter-reset thresholds are held above the measured count to isolate accounting. Per-entry reset benchmarks batch 1,024 populated counters per iteration; global reset begins with 10,000 populated definition counters. Separate threshold fixtures time error registration plus explicit deferred-queue drain, with preconditions and postconditions proving handle unregistration, definition survival/removal, and counter cleanup. The threshold fixtures use successful teardown callbacks; thrown callback/guard recovery and cleanup during active scheduler iteration remain unmeasured. |
| Definition transfer/compiler | String-to-integer compilation and integer-to-string reconstruction across 1/2/10/50/100 states | Definition conversion only; live-instance migration and malformed mapping/error paths remain unmeasured. |
| Integer identity storage | Sparse definition registration and sparse state insertion at increasing integer IDs | Cold-path array growth for one high identity; not a benchmark of dense lookup throughput or large live state graphs. |

## Explicit gaps and next coverage

The following are not represented as measured capabilities yet. They remain follow-up work rather than implied coverage:

1. **Deferred mutation breadth:** the queue-drain fixture now measures 1/10/100/1,000 queued compatible moves. The mixed modifier batch now covers the staged operations as one commit; isolated modifier-operation costs, cleanup under active iteration, and runtime/instance reset costs remain unmeasured. Error-counter reset methods are already measured and are not part of this gap.
2. **Transfer edge cases and live migration:** malformed/missing/duplicate mappings, Any-State transfer, validation failures, and live-instance migration semantics.
3. **Transition behavior breadth:** multiple simultaneously true guards, state entry/exit callback cost, forced transitions, reset, and invalid-context gates.
4. **Additional query dimensions:** name-length sensitivity, cross-group lookups, integer-backed query operations, and mixed registry/instance cardinality interactions.
5. **Runtime error paths:** thrown callbacks/guards, cleanup while a scheduler iteration is active, and string/integer cleanup parity. Error-threshold boundary behavior and the normal deferred instance/definition/cascading teardown paths are now measured.
6. **Timer scaling:** many timers, update cost by cardinality, and explicit expiration/consumer polling patterns.

Add a fixture only when its semantics can be stated precisely, its setup can prove the intended workload, and its result can be interpreted without conflating unrelated costs.

## Fixture and evidence rules

- Every benchmark method has a stable `FSMAPI.*` category ID.
- Scenario construction, registration, priming, and cleanup stay outside the timed method unless the named operation is specifically construction or registration.
- Preflight checks assert expected callback counts and state before measurement. A benchmark that cannot establish its workload fails rather than emitting a plausible-looking number.
- For state-mutating micro-operations, use `IterationSetup` to restore the precondition and batch multiple independent operations inside the timed method with `OperationsPerInvoke`. BenchmarkDotNet runs one benchmark-method invocation per iteration when iteration setup is present; batching amortizes timer resolution and setup constraints while keeping the precondition work outside the timed method. Verify that every batched key/handle starts in the intended state.
- The report parser rejects incomplete or duplicate required matrices. It never selects a favorable duplicate or fabricates missing results.
- Pull-request Dry jobs validate build, fixture behavior, parser shape, and page integrity. They are not calibrated performance evidence.
- Full Release evidence runs from `development`, records the exact FSM_API and harness SHAs, workflow run/attempt, runtime, runner, and raw BenchmarkDotNet CSV artifacts.
- Shared hosted runners are comparative evidence for that run, not pinned-hardware guarantees. No headline ratio is treated as an application-wide promise.
- `FsmApi.Internal.ResetAPI(hardReset: true)` is used only by string-runtime fixture setup/cleanup to isolate global static state. It is not called from a timed benchmark method and is not represented as a consumer workload.

## Ownership and visitor path

StoryBuilder owns the canonical visitor route, narrative continuity, and roster entry. FSM_API owns runtime/API semantics and correctness. FSM_API_Benchmark owns fixtures, methodology, source/harness provenance, raw results, report validation, and honest interpretation. CiAi owns the governed evidence and Pages deployment boundary.

The Performance Laboratory's visualizations describe fixture design until a complete Release report supplies measurements. The page renders measured tables only from a complete, provenance-bound report; it does not invent live telemetry or turn schematic workload shapes into timing claims.
