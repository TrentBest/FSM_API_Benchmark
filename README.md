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

The shared [StoryBuilder ecosystem vision](https://github.com/TrentBest/StoryBuilder/blob/development/docs/ECOSYSTEM_STORY_VISION.md) places FSM_API_Benchmark in the **foundry: deterministic state and execution**. Visitors move from the [StoryBuilder Archive](https://trentbest.github.io/StoryBuilder/) into this specialist laboratory to inspect workload design, measurement method, source revisions, runner conditions, raw results, and interpretation—then follow the evidence to the owning source.

Ownership stays explicit: StoryBuilder owns authored worlds and narrative provenance; FSM_API owns runtime/API semantics; this repository owns benchmark fixtures, methodology, measurements, and reports; CiAi owns CI evidence and the reusable Pages deployment boundary. StoryBuilder's currently documented optional FSM_API adapter references package 1.0.13. The integer-backed API measured here comes from a pinned FSM_API development source and is not present in that published release. These are navigation and evidence links, not new runtime dependencies.

## What we measure

The matched workload executes one active two-state FSM update. Every lane performs the same counter increment and parity-based transition decision. Separate integer-runtime scaling workloads now measure one definition with up to one million live handles, a definition-by-instance matrix, and sparse definition/state identities. See [Integer Runtime Scaling Benchmarks](docs/INTEGER_RUNTIME_SCALING.md) for exact fixture dimensions and interpretation boundaries.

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

Pull requests build the harness and smoke-test the matched workload plus bounded scaling and sparse-identity fixtures. Development-branch changes run the full BenchmarkDotNet evidence workflow, including the million-handle population case, preserve the raw CSV output, create the executive summary from the matched measurements, and publish the measured site through CiAi. The same workflow can also be run manually from development. No synthetic or hand-entered performance numbers are used.

## Reproduce the experiment

The harness targets .NET 10 and checks out FSM_API through an immutable Git submodule pin. Start from a recursive clone so the measured source dependency is present:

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
dotnet run --project FSM_Benchmark/FSM_Benchmark.csproj --configuration Release --no-build -- --filter "*FSM_IntegerSparse*IdentityBenchmarks*"
```

These commands reproduce the harness locally; they do not recreate the GitHub-hosted runner environment. Treat local measurements as a separate experiment. The development evidence workflow additionally records the exact FSM_API SHA, harness SHA, workflow run/attempt, .NET runtime/SDK, operating system, architecture, processor, and raw BenchmarkDotNet CSV artifacts. See the [evidence workflow](https://github.com/TrentBest/FSM_API_Benchmark/actions/workflows/benchmark-run.yml) and [report methodology](docs/EXECUTIVE_BENCHMARK_REPORT.md).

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
