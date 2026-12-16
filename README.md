<!-- The Singularity Workshop moniker -->
<p align="center">
  <a href="https://github.com/TrentBest">
    <img src="https://raw.githubusercontent.com/TrentBest/TheSingularityWorkshop.Visualize/development/docs/assets/moniker.svg" alt="The Singularity Workshop — animated workshop moniker" width="720" />
  </a>
</p>

# FSM_API Benchmark Lab

[![Sith Policy](assets/sith-policy.svg)](https://github.com/TrentBest/FSM_API_Benchmark/actions/workflows/sith-policy.yml)

**[Enter the Workshop Performance Laboratory](https://trentbest.github.io/FSM_API_Benchmark/)** — the foundry's evidence room for controlled FSM runtime and scaling experiments. The report renders measurements only when a matched, successful BenchmarkDotNet run produces every required lane.

## Place in the Workshop

The Performance Laboratory is the foundry's specialist destination for deterministic state and execution. Visitors can enter from the [StoryBuilder Archive](https://trentbest.github.io/StoryBuilder/), investigate controlled runtime and scheduler experiments here, and follow each result to the owning [FSM_API source](https://github.com/TrentBest/FSM_API). StoryBuilder owns narrative canon and visitor continuity; FSM_API owns runtime/API semantics; this repository owns benchmark fixtures, methodology, provenance, raw artifacts, and interpretation; CiAi owns the governed CI and Pages deployment boundary. These links coordinate the visitor journey and do not add runtime dependencies.

The Pages candidate opens with a first-person raycast foundry walkthrough: a short power-up intro, WASD/up/down movement, left/right turning, drag-to-look, and left-click or E interactions at four diegetic stations. Each station leads into its real scheduler, lifecycle, diagnostics, or evidence section. This is a tested 2.5D technical scene prototype—not yet the final full-3D cinematic experience—and the static report/evidence layer remains accessible below it.

The integer-backed API measured by this harness comes from a pinned FSM_API development source; it is not part of the published FSM_API 1.0.13 package line documented by StoryBuilder's current optional adapter. Keep those source identities distinct when interpreting results.

## What we measure

The matched workload executes one active two-state FSM update. Every lane performs the same counter increment and parity-based transition decision. Separate integer-runtime scaling workloads measure one definition with up to one million live handles, a definition-by-instance matrix, fixed-population scheduler fan-out, process-rate scheduling and manual-only execution, definition and instance creation, false/successful/Any-State transition outcomes, instance/definition/group teardown, deferred instance moves plus queue-drain scaling at 1/10/100/1,000 queued moves, string/integer definition transfer, public interaction queries with registry cardinality from 1 to 500 definitions and live-instance lookup from 1 to 1,000 handles, float/integer timers, diagnostic/error accounting, instance/definition/cascading threshold-triggered cleanup, and sparse definition/state identities. The fixed-population experiment holds 10,000 live handles constant while varying eligible definitions and unrelated definitions in another processing group; it compares both group-scoped `Update(0)` and all-groups `UpdateAll()`. The scheduler fixtures verify the documented -1/0/positive-N process-rate modes for both integer-backed and string-backed runtimes and separate automatic scheduling from explicit manual handle updates. Additional API-surface fixtures cover construction, instance creation, transition outcomes, lifecycle teardown, deferred moves, definition transfer, interaction queries, timers, and diagnostics. See [Integer Runtime Scaling Benchmarks](docs/INTEGER_RUNTIME_SCALING.md) for exact fixture dimensions and interpretation boundaries. To reproduce the fixed-population scheduler case locally, run `dotnet run --project FSM_Benchmark/FSM_Benchmark.csproj --configuration Release --no-build -- --filter "*FSM_IntegerRuntimeFixedPopulationSchedulerBenchmarks*"` after the Release build; see the scaling guide for the complete setup and evidence caveats.

| Lane | What it measures |
|---|---|
| Application logic only | The same update/decision delegates without an FSM scheduler, definition lookup, state lookup, or handle lifecycle |
| Integer-backed FSM | The workload through integer FSM/state/group identities |
| String-backed FSM | The same workload through named FSM states and a named processing group |

The executive report shows total time per operation, incremental overhead above the application-logic baseline, the string penalty relative to the integer runtime, measurement spread, allocation per operation, and the exact machine/source/run identity.

**Interpretation boundary:** the application-only lane is a controlled lower-bound comparison, not an idle-CPU benchmark. Results are specific to the workload, runtime, and runner. They are not universal processor constants.

## Reproducibility and source dependency

The integer-backed runtime is not present in the published FSM_API 1.0.13 release line. This harness therefore builds against an immutable Git submodule pin of the FSM_API development source. The commit is recorded in the benchmark evidence. The project targets .NET 10.

- [FSM_API source](https://github.com/TrentBest/FSM_API)
- [Benchmark source and workflows](https://github.com/TrentBest/FSM_API_Benchmark)
- [Executive report methodology](docs/EXECUTIVE_BENCHMARK_REPORT.md)
- [Benchmark domain coverage ledger](docs/BENCHMARK_DOMAIN.md)

Pull requests build the harness and smoke-test the matched workload, bounded scaling, fixed-population group/all-groups scheduling, integer/string process-rate and manual-only scheduling, definition/instance creation, transition cardinality, interaction queries and cardinality scaling, batched timer operations, batched diagnostics/error resets, deferred queue-drain scaling, and sparse-identity fixtures. Development-branch changes run the full BenchmarkDotNet evidence workflow, including the million-handle population case, fixed-population group/all-groups scheduler fan-out, integer/string process-rate scheduling, manual-only handle updates, construction, transition, query, timer, and error fixtures, preserve the raw CSV output, create the executive summary from the matched measurements, and publish the measured site through CiAi. The same workflow can also be run manually from development. No synthetic or hand-entered performance numbers are used.

## Reproduce the experiment

The harness targets .NET 10 and builds against an immutable Git submodule pin of FSM_API development source. Start from a recursive clone so the measured dependency is present:

```bash
git clone --recurse-submodules https://github.com/TrentBest/FSM_API_Benchmark.git
cd FSM_API_Benchmark
dotnet --version
git -C external/FSM_API rev-parse HEAD
dotnet restore FSM_Benchmark/FSM_Benchmark.csproj
dotnet build FSM_Benchmark/FSM_Benchmark.csproj --configuration Release --no-restore
python3 -m unittest discover -s tests -p "test_*.py"
dotnet run --project FSM_Benchmark/FSM_Benchmark.csproj --configuration Release --no-build -- --validate
dotnet run --project FSM_Benchmark/FSM_Benchmark.csproj --configuration Release --no-build -- --filter "*FSM_IntegerStringComparisonBenchmark*"
dotnet run --project FSM_Benchmark/FSM_Benchmark.csproj --configuration Release --no-build -- --filter "*FSM_IntegerRuntimePopulationBenchmarks*"
dotnet run --project FSM_Benchmark/FSM_Benchmark.csproj --configuration Release --no-build -- --filter "*FSM_IntegerRuntimeDefinitionMatrixBenchmarks*"
dotnet run --project FSM_Benchmark/FSM_Benchmark.csproj --configuration Release --no-build -- --filter "*FSM_IntegerRuntimeFixedPopulationSchedulerBenchmarks*"
dotnet run --project FSM_Benchmark/FSM_Benchmark.csproj --configuration Release --no-build -- --filter "*FSM_IntegerRuntimeProcessRateBenchmarks*"
dotnet run --project FSM_Benchmark/FSM_Benchmark.csproj --configuration Release --no-build -- --filter "*FSM_StringRuntimeProcessRateBenchmarks*"
dotnet run --project FSM_Benchmark/FSM_Benchmark.csproj --configuration Release --no-build -- --filter "*FSM_IntegerRuntimeManualUpdateBenchmarks*"
dotnet run --project FSM_Benchmark/FSM_Benchmark.csproj --configuration Release --no-build -- --filter "*FSM_StringRuntimeManualUpdateBenchmarks*"
dotnet run --project FSM_Benchmark/FSM_Benchmark.csproj --configuration Release --no-build -- --filter "*FSM_DefinitionCreationBenchmarks*"
dotnet run --project FSM_Benchmark/FSM_Benchmark.csproj --configuration Release --no-build -- --filter "*FSM_InstanceCreationBenchmarks*"
dotnet run --project FSM_Benchmark/FSM_Benchmark.csproj --configuration Release --no-build -- --filter "*FSM_TransitionScalingBenchmarks*"
dotnet run --project FSM_Benchmark/FSM_Benchmark.csproj --configuration Release --no-build -- --filter "*FSM_TransitionOutcomeBenchmarks*"
dotnet run --project FSM_Benchmark/FSM_Benchmark.csproj --configuration Release --no-build -- --filter "*FSM_DestroyInstanceBenchmarks*"
dotnet run --project FSM_Benchmark/FSM_Benchmark.csproj --configuration Release --no-build -- --filter "*FSM_DestroyDefinitionBenchmarks*"
dotnet run --project FSM_Benchmark/FSM_Benchmark.csproj --configuration Release --no-build -- --filter "*FSM_RemoveProcessingGroupBenchmarks*"
dotnet run --project FSM_Benchmark/FSM_Benchmark.csproj --configuration Release --no-build -- --filter "*FSM_MoveInstanceBenchmarks*"
dotnet run --project FSM_Benchmark/FSM_Benchmark.csproj --configuration Release --no-build -- --filter "*FSM_DeferredMutationQueueBenchmarks*"
dotnet run --project FSM_Benchmark/FSM_Benchmark.csproj --configuration Release --no-build -- --filter "*FSM_DefinitionModifierBenchmarks*"
dotnet run --project FSM_Benchmark/FSM_Benchmark.csproj --configuration Release --no-build -- --filter "*FSM_TransferCompilationBenchmarks*"
dotnet run --project FSM_Benchmark/FSM_Benchmark.csproj --configuration Release --no-build -- --filter "*FSM_InteractionBenchmarks*"
dotnet run --project FSM_Benchmark/FSM_Benchmark.csproj --configuration Release --no-build -- --filter "*FSM_TimerBenchmarks*"
dotnet run --project FSM_Benchmark/FSM_Benchmark.csproj --configuration Release --no-build -- --filter "*FSM_ErrorBenchmarks*"
dotnet run --project FSM_Benchmark/FSM_Benchmark.csproj --configuration Release --no-build -- --filter "*FSM_ThresholdCleanupBenchmarks*"
dotnet run --project FSM_Benchmark/FSM_Benchmark.csproj --configuration Release --no-build -- --filter "*FSM_IntegerSparse*IdentityBenchmarks*"
```

These commands reproduce the harness locally; they do not recreate the GitHub-hosted runner environment. Treat local measurements as a separate experiment. The development evidence workflow records the exact FSM_API SHA, harness SHA, workflow run and attempt, .NET runtime/SDK, operating system, architecture, processor, and raw BenchmarkDotNet CSV artifacts. See the [evidence workflow](https://github.com/TrentBest/FSM_API_Benchmark/actions/workflows/benchmark-run.yml) and [report methodology](docs/EXECUTIVE_BENCHMARK_REPORT.md).

## Why CiAi is linked

These measurements establish the cost of one foundational runtime component. They do **not** establish that autonomous development works. CiAi's commercial proof must separately show exact-source CI evidence, bounded repair authority, and a real red → diagnostic evidence → repair → green cycle.

**[Explore CiAi — verified CI evidence and the Autonomous Development Pipeline](https://trentbest.github.io/TheSingularityWorkshop.CiAi/)**

---

<p align="center">
  <a href="https://github.com/TrentBest/TheSingularityWorkshop" aria-label="The Singularity Workshop">
    <img src="https://raw.githubusercontent.com/TrentBest/WebPage/development/TheSingularityWorkshop/wwwroot/Images/TheSingularityWorkshopLivingAvatar.svg" alt="The Singularity Workshop living avatar" width="112" />
  </a><br />
  <strong>The Singularity Workshop</strong><br />
  <em>Evidence before claims. Performance before promises.</em>
</p>
