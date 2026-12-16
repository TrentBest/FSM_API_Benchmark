#!/usr/bin/env python3
"""Convert one matched and scheduler BenchmarkDotNet run into a fail-closed report."""
from __future__ import annotations

import argparse
import csv
import json
import math
import os
import platform
import re
import subprocess
from datetime import datetime, timezone
from pathlib import Path

EXPECTED_METHODS = {
    "ApplicationLogicBaseline": "applicationLogic",
    "IntegerHandleUpdate": "integerHandle",
    "StringHandleUpdate": "stringHandle",
    "IntegerScheduledTick": "integerScheduled",
    "StringScheduledTick": "stringScheduled",
}
TIME_UNITS_TO_NS = {
    "ns": 1.0,
    "us": 1_000.0,
    "µs": 1_000.0,
    "μs": 1_000.0,
    "ms": 1_000_000.0,
    "s": 1_000_000_000.0,
}
BYTE_UNITS = {"B": 1.0, "KB": 1024.0, "MB": 1024.0**2, "GB": 1024.0**3}


def parse_quantity(value: str | None, units: dict[str, float]) -> float | None:
    if value is None or not value.strip() or value.strip().lower() in {"na", "n/a", "-"}:
        return None
    match = re.match(r"^\s*([+-]?(?:\d[\d,]*(?:\.\d*)?|\.\d+)(?:[eE][+-]?\d+)?)\s*([A-Za-zµμ]+)?\s*$", value)
    if not match:
        raise ValueError(f"Unrecognized BenchmarkDotNet quantity: {value!r}")
    numeric_text = match.group(1)
    if "," in numeric_text and not re.fullmatch(r"[+-]?\d{1,3}(?:,\d{3})+(?:\.\d+)?(?:[eE][+-]?\d+)?", numeric_text):
        raise ValueError(f"Invalid thousands grouping in BenchmarkDotNet quantity: {value!r}")
    number = float(numeric_text.replace(",", ""))
    unit = match.group(2) or next(iter(units))
    if not math.isfinite(number) or unit not in units:
        raise ValueError(f"Unsupported or non-finite quantity: {value!r}")
    return number * units[unit]


def read_measurements(results_dir: Path) -> dict[str, dict[str, float | None]]:
    rows: dict[str, dict[str, float | None]] = {}
    csv_files = sorted(results_dir.glob("*report.csv"))
    if not csv_files:
        raise ValueError(f"No BenchmarkDotNet *report.csv files found in {results_dir}")

    for csv_path in csv_files:
        with csv_path.open(newline="", encoding="utf-8-sig") as stream:
            reader = csv.DictReader(stream)
            if not reader.fieldnames or "Method" not in reader.fieldnames or "Mean" not in reader.fieldnames:
                continue
            for row in reader:
                method = (row.get("Method") or "").strip()
                if method not in EXPECTED_METHODS:
                    continue
                lane = EXPECTED_METHODS[method]
                if lane in rows:
                    raise ValueError(f"Duplicate benchmark result for {method}; refusing to choose one.")
                rows[lane] = {
                    "meanNs": parse_quantity(row.get("Mean"), TIME_UNITS_TO_NS),
                    "errorNs": parse_quantity(row.get("Error"), TIME_UNITS_TO_NS),
                    "standardDeviationNs": parse_quantity(row.get("StdDev"), TIME_UNITS_TO_NS),
                    "medianNs": parse_quantity(row.get("Median"), TIME_UNITS_TO_NS),
                    "allocatedBytesPerOperation": parse_quantity(row.get("Allocated"), BYTE_UNITS),
                }

    missing = sorted(set(EXPECTED_METHODS.values()) - set(rows))
    if missing:
        raise ValueError("Missing matched benchmark lanes: " + ", ".join(missing))
    for lane, metrics in rows.items():
        if metrics["meanNs"] is None or metrics["meanNs"] <= 0:
            raise ValueError(f"{lane} has no valid positive mean measurement.")
    if rows["applicationLogic"]["meanNs"] < 1.0:
        raise ValueError("Application-logic baseline is below 1 ns; this workload includes observable delegate calls and state mutation, so a sub-nanosecond result indicates likely dead-code elimination.")
    return rows



def read_scheduler_measurements(results_dir: Path, allow_missing_uncertainty: bool = False) -> dict[str, object]:
    """Read scheduler fixtures by their owning BenchmarkDotNet report files."""
    def class_rows(class_name: str, expected_methods: set[str]) -> list[dict[str, str]]:
        matches = sorted(results_dir.glob(f"*{class_name}-report.csv"))
        if len(matches) != 1:
            raise ValueError(
                f"Expected exactly one CSV report for {class_name}; found {len(matches)}."
            )
        with matches[0].open(newline="", encoding="utf-8-sig") as stream:
            reader = csv.DictReader(stream)
            required = {"Method", "Mean", "Error", "Allocated"}
            if not reader.fieldnames or not required.issubset(reader.fieldnames):
                raise ValueError(f"{class_name} report is missing required BenchmarkDotNet columns.")
            return [
                row for row in reader
                if (row.get("Method") or "").strip() in expected_methods
            ]

    def metrics(row: dict[str, str]) -> dict[str, float | None]:
        values = {
            "meanNs": parse_quantity(row.get("Mean"), TIME_UNITS_TO_NS),
            "errorNs": parse_quantity(row.get("Error"), TIME_UNITS_TO_NS),
            "standardDeviationNs": parse_quantity(row.get("StdDev"), TIME_UNITS_TO_NS),
            "allocatedBytesPerOperation": parse_quantity(row.get("Allocated"), BYTE_UNITS),
        }
        if values["meanNs"] is None or values["meanNs"] <= 0:
            raise ValueError("A scheduler benchmark row has no valid positive mean measurement.")
        if not allow_missing_uncertainty and (values["errorNs"] is None or values["standardDeviationNs"] is None):
            raise ValueError("A Release scheduler row must include error and standard deviation.")
        return values

    fixed_methods = {"ScheduledGroupTick", "ScheduledAllGroupsTick"}
    fixed_rows = class_rows("FSM_IntegerRuntimeFixedPopulationSchedulerBenchmarks", fixed_methods)
    expected_fixed = {
        (method, eligible, unrelated)
        for method in fixed_methods
        for eligible in (1, 10, 100)
        for unrelated in (0, 100)
    }
    fixed: dict[tuple[str, int, int], dict[str, object]] = {}
    for row in fixed_rows:
        try:
            key = (
                (row.get("Method") or "").strip(),
                int(row["EligibleDefinitionCount"]),
                int(row["OtherGroupDefinitionCount"]),
            )
        except (KeyError, TypeError, ValueError) as exc:
            raise ValueError("Fixed-population scheduler report is missing valid workload parameters.") from exc
        if key in fixed:
            raise ValueError(f"Duplicate fixed-population scheduler result: {key}.")
        fixed[key] = {
            "entryPoint": "groupUpdate" if key[0] == "ScheduledGroupTick" else "allGroupsUpdate",
            "eligibleDefinitionCount": key[1],
            "otherGroupDefinitionCount": key[2],
            **metrics(row),
        }
    if set(fixed) != expected_fixed:
        missing = sorted(expected_fixed - set(fixed))
        extra = sorted(set(fixed) - expected_fixed)
        raise ValueError(f"Fixed-population scheduler matrix mismatch; missing={missing}, extra={extra}.")

    expected_rates = {-1, 0, 1, 2, 5}

    def read_rate_rows(class_name: str) -> dict[int, dict[str, object]]:
        rows = class_rows(class_name, {"ScheduledTick"})
        values: dict[int, dict[str, object]] = {}
        for row in rows:
            try:
                rate = int(row["ProcessRate"])
            except (KeyError, TypeError, ValueError) as exc:
                raise ValueError(f"{class_name} report is missing a valid ProcessRate parameter.") from exc
            if rate in values:
                raise ValueError(f"Duplicate ProcessRate benchmark result in {class_name}: {rate}.")
            values[rate] = {"processRate": rate, **metrics(row)}
        if set(values) != expected_rates:
            raise ValueError(
                f"{class_name} process-rate matrix mismatch; missing={sorted(expected_rates - set(values))}, "
                f"extra={sorted(set(values) - expected_rates)}."
            )
        return values

    integer_rates = read_rate_rows("FSM_IntegerRuntimeProcessRateBenchmarks")
    string_rates = read_rate_rows("FSM_StringRuntimeProcessRateBenchmarks")

    integer_manual_rows = class_rows("FSM_IntegerRuntimeManualUpdateBenchmarks", {"ManualHandleUpdate"})
    string_manual_rows = class_rows("FSM_StringRuntimeManualUpdateBenchmarks", {"ManualHandleUpdate"})
    if len(integer_manual_rows) != 1 or len(string_manual_rows) != 1:
        raise ValueError(
            "Expected exactly one integer and one string manual-only handle-update result; "
            f"found integer={len(integer_manual_rows)}, string={len(string_manual_rows)}."
        )

    return {
        "fixedPopulation": sorted(
            fixed.values(),
            key=lambda item: (
                str(item["entryPoint"]),
                int(item["eligibleDefinitionCount"]),
                int(item["otherGroupDefinitionCount"]),
            ),
        ),
        "processRate": [
            {"processRate": value, "integer": integer_rates[value], "string": string_rates[value]}
            for value in sorted(expected_rates)
        ],
        "manualUpdate": {
            "integer": metrics(integer_manual_rows[0]),
            "string": metrics(string_manual_rows[0]),
        },
    }



def read_domain_measurements(results_dir: Path, allow_missing_uncertainty: bool = False) -> dict[str, object]:
    """Read the additional public API domain fixtures and reject partial coverage."""
    def class_rows(class_name: str, expected_methods: set[str]) -> list[dict[str, str]]:
        matches = sorted(results_dir.glob(f"*{class_name}-report.csv"))
        if len(matches) != 1:
            raise ValueError(
                f"Expected exactly one CSV report for {class_name}; found {len(matches)}."
            )
        with matches[0].open(newline="", encoding="utf-8-sig") as stream:
            reader = csv.DictReader(stream)
            required = {"Method", "Mean", "Error", "Allocated"}
            if not reader.fieldnames or not required.issubset(reader.fieldnames):
                raise ValueError(f"{class_name} report is missing required BenchmarkDotNet columns.")
            return [
                row for row in reader
                if (row.get("Method") or "").strip() in expected_methods
            ]

    def metrics(row: dict[str, str]) -> dict[str, float | None]:
        values = {
            "meanNs": parse_quantity(row.get("Mean"), TIME_UNITS_TO_NS),
            "errorNs": parse_quantity(row.get("Error"), TIME_UNITS_TO_NS),
            "standardDeviationNs": parse_quantity(row.get("StdDev"), TIME_UNITS_TO_NS),
            "allocatedBytesPerOperation": parse_quantity(row.get("Allocated"), BYTE_UNITS),
        }
        if values["meanNs"] is None or values["meanNs"] <= 0:
            raise ValueError("A public API domain benchmark row has no valid positive mean measurement.")
        if not allow_missing_uncertainty and (values["errorNs"] is None or values["standardDeviationNs"] is None):
            raise ValueError("A Release API-domain row must include error and standard deviation.")
        return values

    def parameter_matrix(
        class_name: str,
        method: str,
        parameter: str,
        expected_values: set[int],
    ) -> list[dict[str, object]]:
        rows = class_rows(class_name, {method})
        results: dict[int, dict[str, object]] = {}
        for row in rows:
            try:
                value = int(row[parameter])
            except (KeyError, TypeError, ValueError) as exc:
                raise ValueError(f"{class_name} report is missing valid {parameter} parameters.") from exc
            if value in results:
                raise ValueError(f"Duplicate {class_name} result for {parameter}={value}.")
            results[value] = {parameter[0].lower() + parameter[1:]: value, **metrics(row)}
        if set(results) != expected_values:
            raise ValueError(
                f"{class_name} matrix mismatch; missing={sorted(expected_values - set(results))}, "
                f"extra={sorted(set(results) - expected_values)}."
            )
        return [results[value] for value in sorted(expected_values)]

    def unique_methods(class_name: str, expected_methods: set[str]) -> list[dict[str, object]]:
        rows = class_rows(class_name, expected_methods)
        values: dict[str, dict[str, object]] = {}
        for row in rows:
            method = (row.get("Method") or "").strip()
            if method in values:
                raise ValueError(f"Duplicate {class_name} result for method {method}.")
            values[method] = {"operation": method, **metrics(row)}
        if set(values) != expected_methods:
            raise ValueError(
                f"{class_name} method matrix mismatch; missing={sorted(expected_methods - set(values))}, "
                f"extra={sorted(set(values) - expected_methods)}."
            )
        return [values[name] for name in sorted(expected_methods)]

    instance_rows = class_rows("FSM_InstanceCreationBenchmarks", {"CreateInstance"})
    if len(instance_rows) != 1:
        raise ValueError(
            f"Expected exactly one instance-creation result; found {len(instance_rows)}."
        )

    transition_outcome_methods = {"HandleUpdate"}
    transition_outcome_rows = class_rows("FSM_TransitionOutcomeBenchmarks", transition_outcome_methods)
    expected_outcomes = {"FirstMatch", "LastMatch", "NoMatch", "AnyStatePrecedence"}
    expected_transition_outcomes = {
        (count, outcome)
        for count in (1, 10, 50, 100)
        for outcome in expected_outcomes
    }
    transition_outcomes: dict[tuple[int, str], dict[str, object]] = {}
    for row in transition_outcome_rows:
        try:
            key = (int(row["TransitionCount"]), (row.get("Outcome") or "").strip())
        except (KeyError, TypeError, ValueError) as exc:
            raise ValueError("Transition-outcome report is missing valid cardinality/outcome parameters.") from exc
        if key in transition_outcomes:
            raise ValueError(f"Duplicate transition-outcome result: {key}.")
        transition_outcomes[key] = {
            "transitionCount": key[0],
            "outcome": key[1],
            **metrics(row),
        }
    if set(transition_outcomes) != expected_transition_outcomes:
        missing = sorted(expected_transition_outcomes - set(transition_outcomes))
        extra = sorted(set(transition_outcomes) - expected_transition_outcomes)
        raise ValueError(f"Transition-outcome matrix mismatch; missing={missing}, extra={extra}.")

    destroy_instance = unique_methods("FSM_DestroyInstanceBenchmarks", {"DestroyInstance"})
    move_instance = unique_methods("FSM_MoveInstanceBenchmarks", {"MoveInstanceAndCommitAtUpdateBoundary"})
    transfer_rows = class_rows("FSM_TransferCompilationBenchmarks", {"ToInteger", "Decompile"})
    expected_transfer = {
        (method, count)
        for method in ("ToInteger", "Decompile")
        for count in (1, 2, 10, 50, 100)
    }
    transfer: dict[tuple[str, int], dict[str, object]] = {}
    for row in transfer_rows:
        try:
            key = ((row.get("Method") or "").strip(), int(row["StateCount"]))
        except (KeyError, TypeError, ValueError) as exc:
            raise ValueError("Transfer report is missing valid method/state-count parameters.") from exc
        if key in transfer:
            raise ValueError(f"Duplicate transfer result: {key}.")
        transfer[key] = {"operation": key[0], "stateCount": key[1], **metrics(row)}
    if set(transfer) != expected_transfer:
        missing = sorted(expected_transfer - set(transfer))
        extra = sorted(set(transfer) - expected_transfer)
        raise ValueError(f"Transfer matrix mismatch; missing={missing}, extra={extra}.")

    return {
        "deferredMutationQueue": parameter_matrix(
            "FSM_DeferredMutationQueueBenchmarks", "DrainDeferredQueue", "QueueDepth", {1, 10, 100, 1000}
        ),
        "definitionModifierBatch": parameter_matrix(
            "FSM_DefinitionModifierBenchmarks", "ApplyMixedDefinitionBatch", "StateCount", {4, 10, 50}
        ),
        "definitionCreation": parameter_matrix(
            "FSM_DefinitionCreationBenchmarks", "BuildDefinition", "StateCount", {1, 2, 10, 50}
        ),
        "instanceCreation": metrics(instance_rows[0]),
        "transitionCardinality": parameter_matrix(
            "FSM_TransitionScalingBenchmarks", "HandleUpdate", "TransitionCount", {0, 1, 2, 10, 50, 100, 500}
        ),
        "transitionOutcomes": [transition_outcomes[key] for key in sorted(transition_outcomes)],
        "lifecycleTeardown": {
            "destroyInstance": destroy_instance[0],
            "destroyDefinition": parameter_matrix(
                "FSM_DestroyDefinitionBenchmarks", "DestroyDefinitionWithInstances", "InstanceCount", {1, 10, 100}
            ),
            "removeProcessingGroup": parameter_matrix(
                "FSM_RemoveProcessingGroupBenchmarks", "RemoveProcessingGroup", "DefinitionCount", {1, 10, 100}
            ),
            "moveInstanceAndCommit": move_instance[0],
        },
        "transferCompilation": [transfer[key] for key in sorted(transfer, key=lambda item: (item[1], item[0]))],
        "interactionQueries": unique_methods(
            "FSM_InteractionBenchmarks",
            {"Exists", "GetFSMDefinition", "GetInstance", "GetInstances", "GetAllDefinitionNames"},
        ),
        "interactionScaling": {
            "registry": {
                "existsHit": parameter_matrix(
                    "FSM_InteractionRegistryScalingBenchmarks", "ExistsHit", "DefinitionCount", {1, 10, 100, 500}
                ),
                "existsMiss": parameter_matrix(
                    "FSM_InteractionRegistryScalingBenchmarks", "ExistsMiss", "DefinitionCount", {1, 10, 100, 500}
                ),
                "getAllDefinitionNames": parameter_matrix(
                    "FSM_InteractionRegistryScalingBenchmarks", "GetAllDefinitionNames", "DefinitionCount", {1, 10, 100, 500}
                ),
                "getFSMDefinition": parameter_matrix(
                    "FSM_InteractionRegistryScalingBenchmarks", "GetFSMDefinition", "DefinitionCount", {1, 10, 100, 500}
                ),
            },
            "instances": {
                "getInstanceFirst": parameter_matrix(
                    "FSM_InteractionInstanceScalingBenchmarks", "GetInstanceFirst", "InstanceCount", {1, 10, 100, 500, 1000}
                ),
                "getInstanceLast": parameter_matrix(
                    "FSM_InteractionInstanceScalingBenchmarks", "GetInstanceLast", "InstanceCount", {1, 10, 100, 500, 1000}
                ),
                "getInstanceMiss": parameter_matrix(
                    "FSM_InteractionInstanceScalingBenchmarks", "GetInstanceMiss", "InstanceCount", {1, 10, 100, 500, 1000}
                ),
                "getInstances": parameter_matrix(
                    "FSM_InteractionInstanceScalingBenchmarks", "GetInstances", "InstanceCount", {1, 10, 100, 500, 1000}
                ),
            },
        },
        "timerOperations": unique_methods(
            "FSM_TimerBenchmarks",
            {"AddFloatTimer", "AddIntTimer", "ResetFloatTimer", "ResetIntTimer",
             "RemoveFloatTimer", "RemoveIntTimer", "UpdateTimers"},
        ),
        "errorOperations": unique_methods(
            "FSM_ErrorBenchmarks",
            {"InvokeInstanceError", "InvokeDefinitionError", "InvokeInternalApiError",
             "GetInstanceErrorCounts", "GetDefinitionErrorCounts", "ResetInstanceErrorCount",
             "ResetDefinitionErrorCount", "ResetAllErrors"},
        ),
        "thresholdCleanup": unique_methods(
            "FSM_ThresholdCleanupBenchmarks",
            {"InstanceThresholdCleanup", "DefinitionThresholdCleanup", "CascadingThresholdCleanup"},
        ),
    }


def processor_details() -> tuple[str, int | None, int | None]:
    cpuinfo_path = Path("/proc/cpuinfo")
    try:
        cpuinfo = cpuinfo_path.read_text(encoding="utf-8", errors="replace")
    except OSError:
        cpuinfo = ""
    model_match = re.search(r"^model name\s*:\s*(.+)$", cpuinfo, re.MULTILINE)
    processor = model_match.group(1).strip() if model_match else (platform.processor() or os.environ.get("PROCESSOR_IDENTIFIER", "not reported by runner"))
    physical_ids = re.findall(r"^physical id\s*:\s*(\d+)\s*$", cpuinfo, re.MULTILINE)
    core_ids = re.findall(r"^core id\s*:\s*(\d+)\s*$", cpuinfo, re.MULTILINE)
    physical_cores = len(set(zip(physical_ids, core_ids))) if physical_ids and len(physical_ids) == len(core_ids) else None
    return processor, os.cpu_count(), physical_cores


def dotnet_runtime_details(results_dir: Path) -> tuple[str, str | None]:
    # BenchmarkDotNet records the runtime that actually hosted each measured job.
    # --list-runtimes can list older installed patch versions first, which may
    # differ from the runtime selected by BenchmarkDotNet.
    reported_runtimes: set[str] = set()
    for report_path in results_dir.glob("*report-github.md"):
        report = report_path.read_text(encoding="utf-8", errors="replace")
        # Full BenchmarkDotNet runs identify the runtime as DefaultJob.
        # Pull-request smoke runs use Job=Dry and report both [Host] and Dry.
        # Accept these explicit runtime rows, but still require every report to
        # agree on exactly one .NET 10 patch version.
        runtime_rows = re.findall(
            r"^\s*(?:DefaultJob|\[Host\]|Dry)\s*:\s*[.]NET +(10[.][0-9]+[.][0-9]+)\b"
            r"|^\s*Runtime\s*=\s*[.]NET +(10[.][0-9]+[.][0-9]+)\b",
            report,
            re.MULTILINE,
        )
        for row in runtime_rows:
            version = next((value for value in row if value), None)
            if version:
                reported_runtimes.add(f".NET {version}")
    if len(reported_runtimes) != 1:
        raise ValueError(
            "Expected exactly one consistent .NET 10 BenchmarkDotNet runtime "
            f"across measured reports; found {sorted(reported_runtimes)}."
        )
    try:
        sdk = subprocess.run(["dotnet", "--version"], capture_output=True, text=True, check=True).stdout.strip()
    except (OSError, subprocess.CalledProcessError):
        sdk = None
    return next(iter(reported_runtimes)), sdk or None

def percentage(delta: float, baseline: float) -> float | None:
    return (delta / baseline) * 100.0 if baseline > 0 else None


def derive(integer: float, string: float, baseline: float) -> dict[str, float | None]:
    integer_overhead = integer - baseline
    string_overhead = string - baseline
    string_penalty = string - integer
    return {
        "integerRuntimeOverheadNs": integer_overhead,
        "integerRuntimeOverheadPercent": percentage(integer_overhead, baseline),
        "stringRuntimeOverheadNs": string_overhead,
        "stringRuntimeOverheadPercent": percentage(string_overhead, baseline),
        "stringPenaltyOverIntegerNs": string_penalty,
        "stringPenaltyOverIntegerPercent": percentage(string_penalty, integer),
        "stringToIntegerRatio": string / integer,
    }


def main() -> None:
    parser = argparse.ArgumentParser()
    parser.add_argument("--results-dir", required=True, type=Path)
    parser.add_argument("--output", required=True, type=Path)
    parser.add_argument("--source-sha", required=True)
    parser.add_argument("--harness-sha", required=True)
    parser.add_argument("--run-id", required=True)
    parser.add_argument("--run-attempt", required=True, type=int)
    parser.add_argument("--allow-missing-uncertainty", action="store_true", help="Permit Dry jobs to omit standard deviation/error fields.")
    args = parser.parse_args()

    for label, sha in (("source", args.source_sha), ("harness", args.harness_sha)):
        if not re.fullmatch(r"[0-9a-fA-F]{40}", sha):
            raise SystemExit(f"{label} SHA must be a full 40-character hexadecimal commit.")
    if not args.run_id.isdigit() or int(args.run_id) <= 0 or args.run_attempt < 1:
        raise SystemExit("Run ID and attempt must be positive integers.")

    metrics = read_measurements(args.results_dir)
    scheduler_metrics = read_scheduler_measurements(args.results_dir, allow_missing_uncertainty=args.allow_missing_uncertainty)
    domain_metrics = read_domain_measurements(args.results_dir, allow_missing_uncertainty=args.allow_missing_uncertainty)
    baseline = metrics["applicationLogic"]["meanNs"]
    integer_handle = metrics["integerHandle"]["meanNs"]
    string_handle = metrics["stringHandle"]["meanNs"]
    integer_scheduled = metrics["integerScheduled"]["meanNs"]
    string_scheduled = metrics["stringScheduled"]["meanNs"]
    assert all(value is not None for value in (baseline, integer_handle, string_handle, integer_scheduled, string_scheduled))
    baseline = float(baseline)
    integer_handle = float(integer_handle)
    string_handle = float(string_handle)
    integer_scheduled = float(integer_scheduled)
    string_scheduled = float(string_scheduled)

    processor, logical_processors, physical_cores = processor_details()
    runtime, sdk = dotnet_runtime_details(args.results_dir)
    report = {
        "schema": "fsm-benchmark.executive-report.v2",
        "status": "measured",
        "generatedUtc": datetime.now(timezone.utc).isoformat(),
        "source": {
            "repository": "TrentBest/FSM_API",
            "commitSha": args.source_sha.lower(),
            "harnessRepository": "TrentBest/FSM_API_Benchmark",
            "harnessCommitSha": args.harness_sha.lower(),
            "workflowRunId": int(args.run_id),
            "workflowAttempt": args.run_attempt,
        },
        "environment": {
            "runtime": runtime,
            "sdk": sdk,
            "runner": "GitHub-hosted Actions runner (shared/virtualized)",
            "operatingSystem": platform.platform(),
            "architecture": platform.machine(),
            "processor": processor,
            "logicalProcessorCount": logical_processors,
            "physicalCoreCount": physical_cores,
        },
        "workloads": {
            "instanceUpdate": {
                "identity": "direct handle update",
                "description": "The same two-state machine update invoked directly on the instance handle; excludes processing-group scheduling and group lookup.",
            },
            "scheduledGroupUpdate": {
                "identity": "scheduled processing-group update",
                "description": "The same two-state machine advanced through the public processing-group update API; includes scheduler/group-level runtime costs.",
            },
            "baseline": {
                "identity": "application logic only",
                "description": "The same counter update and parity decision executed directly through delegates without an FSM scheduler, definition lookup, state lookup, or handle lifecycle.",
            },
        },
        "measurements": metrics,
        "schedulerMeasurements": scheduler_metrics,
        "domainMeasurements": domain_metrics,
        "derived": {
            "instanceUpdate": derive(integer_handle, string_handle, baseline),
            "scheduledGroupUpdate": derive(integer_scheduled, string_scheduled, baseline),
        },
        "interpretation": {
            "status": "measured",
            "summary": (
                f"The application-logic-only baseline averaged {baseline:.3f} ns. For a direct instance update, "
                f"integer-backed execution averaged {integer_handle:.3f} ns and string-backed execution "
                f"averaged {string_handle:.3f} ns (string difference: {string_handle - integer_handle:+.3f} ns). "
                f"Through the scheduled group API, integer-backed execution averaged {integer_scheduled:.3f} ns "
                f"and string-backed execution averaged {string_scheduled:.3f} ns "
                f"(string difference: {string_scheduled - integer_scheduled:+.3f} ns)."
            ),
            "caveat": "These are measurements of two specific public execution paths on a shared GitHub-hosted runner, not universal processor constants or a guarantee for every application. Repeat on pinned dedicated hardware before making an SLA or contractual performance claim. The scheduled path includes each API's scheduler and diagnostics implementation; the direct-handle path is the closer comparison of per-instance execution.",
        },
    }
    args.output.parent.mkdir(parents=True, exist_ok=True)
    args.output.write_text(json.dumps(report, indent=2) + "\n", encoding="utf-8")
    print(f"Wrote measured executive report: {args.output}")


if __name__ == "__main__":
    main()
