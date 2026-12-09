<!-- The Singularity Workshop moniker -->
<p align="center">
  <a href="https://github.com/TrentBest">
    <img src="https://raw.githubusercontent.com/TrentBest/TheSingularityWorkshop.Visualize/development/docs/assets/moniker.svg" alt="The Singularity Workshop — animated workshop moniker" width="720" />
  </a>
</p>

# FSM_API Benchmark Lab

[![Sith Policy](assets/sith-policy.svg)](https://github.com/TrentBest/FSM_API_Benchmark/actions/workflows/sith-policy.yml)

**[Open the executive performance brief](https://trentbest.github.io/FSM_API_Benchmark/)** — a plain-language comparison of application logic alone, integer-backed FSM execution, and string-backed FSM execution. The report remains empty until a matched, successful benchmark run produces every required measurement.

## Place in the Workshop

The Performance Laboratory is the foundry's specialist destination for deterministic state and execution. Visitors can enter from the [StoryBuilder Archive](https://trentbest.github.io/StoryBuilder/), investigate controlled runtime and scheduler experiments here, and follow each result to the owning [FSM_API source](https://github.com/TrentBest/FSM_API). StoryBuilder owns narrative canon and visitor continuity; FSM_API owns runtime/API semantics; this repository owns benchmark fixtures, methodology, provenance, raw artifacts, and interpretation; CiAi owns the governed CI and Pages deployment boundary. These links coordinate the visitor journey and do not add runtime dependencies.

The integer-backed API measured by this harness comes from a pinned FSM_API development source; it is not part of the published FSM_API 1.0.13 package line documented by StoryBuilder's current optional adapter. Keep those source identities distinct when interpreting results.

## What we measure

The matched workload executes one active two-state FSM update. Every lane performs the same counter increment and parity-based transition decision. Separate integer-runtime scaling workloads measure one definition with up to one million live handles, a definition-by-instance matrix, fixed-population scheduler fan-out, and sparse definition/state identities. The fixed-population experiment holds 10,000 live handles constant while varying eligible definitions and unrelated definitions in another processing group. See [Integer Runtime Scaling Benchmarks](docs/INTEGER_RUNTIME_SCALING.md) for exact fixture dimensions and interpretation boundaries. To reproduce the fixed-population scheduler case locally, run `dotnet run --project FSM_Benchmark/FSM_Benchmark.csproj --configuration Release --no-build -- --filter "*FSM_IntegerRuntimeFixedPopulationSchedulerBenchmarks*"` after the Release build; see the scaling guide for the complete setup and evidence caveats.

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

Pull requests build the harness and smoke-test the matched workload plus bounded scaling and sparse-identity fixtures. Development-branch changes run the full BenchmarkDotNet evidence workflow, including the million-handle population case and fixed-population scheduler fan-out experiment, preserve the raw CSV output, create the executive summary from the matched measurements, and publish the measured site through CiAi. The same workflow can also be run manually from development. No synthetic or hand-entered performance numbers are used.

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
