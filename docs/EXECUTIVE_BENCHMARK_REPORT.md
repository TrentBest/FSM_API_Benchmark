# Executive benchmark report methodology

## Purpose

This report translates a matched BenchmarkDotNet run into an executive-readable cost model. It is not a marketing calculator and it does not invent missing measurements.

**Source freshness:** the feature branch now pins the reviewed `FSM_API/development` commit `10357ca26470d7a2e72c7107f093b6b83210bfb1` as an immutable gitlink. This follows a 2026-12-14 audit showing the previous pin was 411 commits behind active development. The current exact-head candidate must pass the complete parser/build/Dry fixture gate before this refreshed source is treated as validated. Earlier green results belong to the old pin and do not transfer. See [benchmark issue #15](https://github.com/TrentBest/FSM_API_Benchmark/issues/15).

**Source freshness:** the current candidate pins FSM_API at `f296d4f93115bdf528699e2c0ca64b753be9850b`. The active FSM_API development branch was at `10357ca26470d7a2e72c7107f093b6b83210bfb1` on 2026-12-14, 411 commits ahead of the pin. This report contract and any evidence generated from this candidate apply only to the exact recorded pin. A source refresh and full fixture revalidation are tracked in [benchmark issue #15](https://github.com/TrentBest/FSM_API_Benchmark/issues/15); never compare or combine results across source SHAs without an explicit matched analysis.

The model is:

**Observed runtime time = application work + runtime overhead**

The application-logic baseline is the same counter update and parity decision executed through delegates. It excludes FSM scheduling, definition lookup, state lookup, and handle lifecycle. It is not an idle processor, a hardware instruction benchmark, or a claim that all application logic costs the same amount.

## Public API-domain evidence

The validated domain report also requires a mixed FSM definition-modifier batch at 4/10/50 states. It stages state add/modify/remove, transition add/modify/remove, processing-rate change, and processing-group change in one `FSMModifier` commit. This is a composite transaction measurement, not an isolated cost for any individual modifier method. Against the pinned FSM_API source, the group change relocates the scheduler bucket and the rate change updates its internal rate, but public FSM.ProcessingGroup and FSM.ProcessRate metadata remain at their pre-modification values. The fixture checks the bucket through the non-mutating FsmApi.Internal.GetBucket accessor; Interaction.GetFSMDefinition is unsuitable for negative lookups because it creates a default definition when the requested group/name is absent. The composite benchmark therefore verifies both scheduler-bucket behavior and the documented metadata discrepancy.

The domain report also requires three threshold-cleanup operations: instance threshold teardown with the definition retained, direct definition threshold teardown, and cascading instance-to-definition teardown. Each timed method includes error registration and an explicit deferred-queue drain; fixture creation and postcondition checks are outside the timed path. These fixtures verify destroyed/unregistered handles and counter cleanup against the refreshed FSM_API source. They use non-throwing exit callbacks; callback-failure recovery and cleanup during active scheduler iteration remain separate unmeasured cases.

## Matched lanes

One BenchmarkDotNet class runs five methods against the same logical operation, giving two runtime views plus one shared application baseline:

1. **ApplicationLogicBaseline** — the application callback and transition decision without an FSM runtime.
2. **IntegerHandleUpdate** and **StringHandleUpdate** — call the instance handle directly, excluding processing-group scheduling and group lookup. This is the closer view of per-instance runtime representation cost.
3. **IntegerScheduledTick** and **StringScheduledTick** — advance the same machine through the public processing-group update API. This includes scheduler and group-level runtime costs.

The state callback, transition predicate, process rate, and one-tick workload are equivalent. Setup is performed in GlobalSetup and excluded from the measured operation. The application baseline is shared for both runtime views. The benchmark process is a single controlled runner; do not compare results from different machines as though they were one experiment.

## Executive columns

| Column | Meaning |
|---|---|
| Application logic baseline | Mean nanoseconds for the direct application callback/decision |
| Integer-backed total | Mean nanoseconds for the integer-backed handle or scheduled-group update |
| String-backed total | Mean nanoseconds for the string-backed handle or scheduled-group update |
| Integer runtime overhead | Integer-backed total minus application baseline; also shown as a percentage of baseline |
| String runtime overhead | String-backed total minus application baseline; also shown as a percentage of baseline |
| String penalty over integer | String-backed total minus integer-backed total; also shown as a percentage of integer-backed time |
| Measurement spread | BenchmarkDotNet standard deviation and error (half of the 99.9% confidence interval) |
| Allocation | Bytes allocated per operation, when MemoryDiagnoser reports a value |
| Provenance | FSM_API source SHA, harness SHA, workflow run/attempt, runtime, OS, architecture, processor |

The page presents two rows: direct instance-handle update and scheduled processing-group update. The overhead columns are differences between measured means. They can be negative if measurement noise or runtime effects make a lane faster than the baseline. The report does not clamp or disguise negative values. The scheduled row includes each API's own scheduler and diagnostics implementation; the direct-handle row is the closer comparison of per-instance execution.

## Evidence rules

- The application baseline and all four runtime lanes must be present in the same exported BenchmarkDotNet result set.
- A missing, duplicated, malformed, or non-positive mean rejects report generation.
- The parser does not combine measurements from separate runs or machines.
- The report includes exact source and harness commit SHAs plus workflow run/attempt, .NET runtime and SDK, CPU model, logical processor and physical core counts, operating system, architecture, and the shared GitHub-hosted runner designation.
- Raw BenchmarkDotNet CSV files are uploaded as a separate evidence artifact.
- The static page renders no numbers when the report is absent, malformed, or not marked measured.
- The deferred-mutation station requires all four queue-drain depths (1/10/100/1,000 compatible moves) from the same run; incomplete or duplicate rows reject the report.

## Runtime and source pin

The published FSM_API 1.0.13 release line does not contain the integer-backed API. The benchmark harness therefore pins FSM_API development as a Git submodule and uses a project reference to that source. The actual gitlink commit is checked during CI and recorded in every measured report. This is a source-development comparison, not a comparison against the 1.0.13 NuGet binary.

The harness and workflows target .NET 10. The current hosted-runner result is comparative evidence for this exact environment, not a production performance guarantee; repeat on pinned dedicated hardware before making SLA or contractual claims.

## Scheduler evidence

The executive report includes a separate scheduler evidence section generated from the same BenchmarkDotNet run as the matched comparison. It requires the complete fixed-population matrix (two entry points × three eligible-definition counts × two unrelated-definition counts), all five integer and string process-rate cases, both integer and string manual-only explicit handle-update cases, transition-outcome combinations, lifecycle teardown fan-out, and string/integer definition-transfer cardinalities. The parser rejects missing, duplicate, malformed, or unexpected parameter combinations rather than publishing a partial matrix.

Scheduler values are presented as workload-specific integer/string mean time and allocation. The report also requires complete construction, transition-cardinality, interaction-query, registry-scaling (1/10/100/500 definitions), live-instance query-scaling (1/10/100/500/1,000 handles), timer, and diagnostic matrices; each station reports mean time, uncertainty, and allocation. Timer and per-entry error-reset methods are batched with `OperationsPerInvoke` and restore preconditions in `IterationSetup`, so the timed batch measures the named operation rather than a later missing-key or empty-counter no-op. The report does not collapse the cases into a universal score or infer a data-structure complexity guarantee. The raw CSV files remain in the run artifact, and the page links to the exact workflow run. A PR Dry run validates fixture and report shape; it is not calibrated performance evidence.

## Relationship to CiAi

This benchmark establishes the runtime cost of a foundational FSM operation. It does not establish that CiAi's Autonomous Development Pipeline is operational. That proof requires a distinct, provenance-bound demonstration:

1. A failing candidate commit produces authoritative CI evidence.
2. CiAi validates exact repository, workflow, run, attempt, candidate SHA, and required checks.
3. A bounded agent receives diagnostics and proposes a repair.
4. A trusted host independently authorizes any isolated-branch write.
5. A new candidate SHA receives a new exact-source CI verdict.
6. The successful result is returned as a reviewable handoff; merge, release, and publication remain human-controlled.

The benchmark page links to CiAi because the runtime measurement is one body of supporting evidence in a broader engineering product story—not because this benchmark alone proves autonomous development.
