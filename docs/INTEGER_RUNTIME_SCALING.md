# Integer Runtime Scaling Benchmarks

**Status:** benchmark definitions added; no performance result is claimed until a successful BenchmarkDotNet run records the exact source and harness revisions.

These scenarios target the integer-backed runtime in the pinned FSM_API development source. They are designed to establish a measured baseline before changing storage or scheduling structures.

## Scheduler population

`FSM_IntegerRuntimePopulationBenchmarks` holds one definition constant and varies live instances:

| Parameter | Values |
|---|---|
| Definitions | 1 |
| Live handles / contexts | 1, 100, 10,000, 100,000, 1,000,000 |
| Processing group | Integer ID 0 |
| Process rate | Every tick |
| States | One |
| Transitions | None |

The setup creates the runtime, definition, handles, and contexts outside the measured operation. It performs one priming update, verifies exactly one callback per context, and resets the callback counters. The timed operation is a steady-state runtime tick.

This answers how the runtime behaves with a large population sharing one small FSM. It does not measure a million-state definition.

## Definition-by-population matrix

`FSM_IntegerRuntimeDefinitionMatrixBenchmarks` varies both registered definitions and instances per definition:

| Parameter | Values |
|---|---|
| Definitions | 1, 10, 50, 100 |
| Instances per definition | 1, 10, 50, 100 |
| Maximum total live handles | 10,000 |
| Processing group | Shared integer ID 0 |
| Process rate | Every tick |
| States / transitions | One state / no transitions |

This matrix is deliberately important: it distinguishes the cost of updating many instances under one definition from the cost of scanning many definitions against a shared population. The setup verifies one callback per context before measurement.

The measured runtime tick includes its current handle snapshot allocation and definition/handle traversal. Those costs are part of the scheduler operation and must remain visible.

## Fixed-population scheduler decomposition

`FSM_IntegerRuntimeFixedPopulationSchedulerBenchmarks` keeps the total live population fixed at 10,000 while varying eligible definitions across 1, 10, and 100. Each eligible definition receives an even share of the handles and is assigned to processing group zero. A second parameter adds 0 or 100 empty definitions in processing group one. The fixture measures both `Update(0)` (processing-group scoped) and `UpdateAll()` (all registered groups).

This separates two scheduler dimensions:

- **Eligible fan-out:** the same 10,000 handles are distributed over more definitions, exposing repeated per-definition handle filtering without changing total population.
- **Unrelated definitions:** extra definitions in another processing group expose the cost of scanning definition slots even when those definitions are not eligible for the requested group.
- **Update scope:** the group-scoped operation filters definitions by group; `UpdateAll()` visits definitions across groups. With empty unrelated definitions present, the pair exposes the additional traversal associated with the all-groups entry point.

The setup verifies exactly one callback per eligible context through each update entry point before timing. The unrelated definitions have no live handles, so they add definition traversal without adding callback work. The fixture does not change production code or assert a preferred data structure.

Stable IDs:
- `FSMAPI.Execution.Update.IntegerRuntime.FixedPopulationDefinitionFanout.Group`
- `FSMAPI.Execution.Update.IntegerRuntime.FixedPopulationDefinitionFanout.AllGroups`
- `FSMAPI.Execution.Update.IntegerRuntime.ProcessRate`
- `FSMAPI.Execution.Update.StringRuntime.ProcessRate`
- `FSMAPI.Execution.Update.IntegerRuntime.ManualHandle.ProcessRateZero`
- `FSMAPI.Execution.Update.StringRuntime.ManualHandle.ProcessRateZero`

## Process-rate scheduling and manual execution

`FSM_IntegerRuntimeProcessRateBenchmarks` and `FSM_StringRuntimeProcessRateBenchmarks` measure the integer-backed and string-backed automatic scheduler paths for the same documented `ProcessRate` values `-1`, `0`, `1`, `2`, and `5`. Its setup executes ten scheduler ticks and rejects the fixture unless the callback counts match the source contract: -1 and 1 execute every tick, 0 is manual-only, and positive N executes every Nth tick. The timed operation is one scheduler call; for positive N, individual calls intentionally alternate between a scheduler-only gate and a callback-bearing tick.

`FSM_IntegerRuntimeManualUpdateBenchmarks` and `FSM_StringRuntimeManualUpdateBenchmarks` separately measure explicit handle updates for manual-only (`ProcessRate=0`) definitions. Setup proves that the automatic runtime update does not invoke the callback, primes the explicit handle path, and resets the callback count before measurement.

These are distinct workloads: automatic rate gating must not be conflated with explicit per-handle execution. The benchmark measures the implementation's documented behavior; it does not imply that `ProcessRate=0` disables explicit handle updates.

Stable IDs:
- `FSMAPI.Execution.Update.IntegerRuntime.ProcessRate`
- `FSMAPI.Execution.Update.IntegerRuntime.ManualHandle.ProcessRateZero`

## Sparse identity storage

Two cold-path scenarios measure the storage cost of sparse identities:

- `FSM_IntegerSparseDefinitionIdentityBenchmarks`: creates a fresh runtime and registers one definition at ID 0, 255, 65,535, or 1,048,575.
- `FSM_IntegerSparseStateIdentityBenchmarks`: creates a fresh definition and adds one state at ID 0, 255, 65,535, or 1,048,575.

Each invocation uses a fresh object so array growth is included in the measurement. These cases measure one item at a high identity; they do not represent a definition containing one million actual states.

## Interpretation rules

- Compare cases within the same BenchmarkDotNet run and environment.
- Review mean, spread/error, allocated bytes, and GC counts—not just mean time.
- The single-definition population benchmark measures useful work plus scheduler overhead. The definition matrix exposes scheduler traversal growth.
- Sparse identity cases measure cold registration/definition construction and allocation. They do not establish steady-state lookup speed.
- No result should be attributed to a dictionary, list, or array in isolation unless the benchmark actually isolates that structure.
- Do not change production storage or scheduling based on these cases until the baseline is measured and an alternative implementation is measured with the same workload and correctness checks.

## Stable benchmark IDs

- `FSMAPI.Execution.Update.IntegerRuntime.OneDefinition.Population`
- `FSMAPI.Execution.Update.IntegerRuntime.DefinitionPopulationMatrix`
- `FSMAPI.Execution.Update.IntegerRuntime.FixedPopulationDefinitionFanout.Group`
- `FSMAPI.Execution.Update.IntegerRuntime.FixedPopulationDefinitionFanout.AllGroups`
- `FSMAPI.Registry.Register.IntegerRuntime.SparseDefinitionID`
- `FSMAPI.Definition.AddState.IntegerRuntime.SparseStateID`

The source code is the authoritative fixture definition. Preserve raw BenchmarkDotNet output and exact FSM_API / benchmark repository commit SHAs with every accepted run.

## Reproduce the fixed-population scheduler experiment

From a recursive clone with the pinned FSM_API submodule initialized, build the benchmark project in Release and run the same fixture used by the full evidence workflow:

```bash
dotnet restore FSM_Benchmark/FSM_Benchmark.csproj
dotnet build FSM_Benchmark/FSM_Benchmark.csproj --configuration Release --no-restore
dotnet run --project FSM_Benchmark/FSM_Benchmark.csproj --configuration Release --no-build -- --filter "*FSM_IntegerRuntimeFixedPopulationSchedulerBenchmarks*"
```

Each update entry point runs the same six parameter combinations: 10,000 live handles held constant across 1/10/100 eligible definitions and 0/100 unrelated definitions. The resulting twelve cases compare group-scoped `Update(0)` with `UpdateAll()`. BenchmarkDotNet's local output is a separate machine-specific experiment; do not combine its means with hosted-runner results. The calibrated repository evidence workflow additionally records the exact FSM_API submodule SHA, harness SHA, workflow run/attempt, runtime, runner, and raw CSV artifacts. It runs only from `development` and its successful evidence path also stages the Pages artifact for the governed deployment workflow.
