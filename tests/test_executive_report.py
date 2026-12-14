import importlib.util
import tempfile
import unittest
from pathlib import Path

SCRIPT = Path(__file__).resolve().parents[1] / "scripts" / "build_executive_report.py"
SPEC = importlib.util.spec_from_file_location("executive_report", SCRIPT)
REPORT = importlib.util.module_from_spec(SPEC)
assert SPEC and SPEC.loader
SPEC.loader.exec_module(REPORT)


class ExecutiveReportParserTests(unittest.TestCase):
    def write_csv(self, folder: Path, rows: list[str]) -> None:
        path = folder / "matched-report.csv"
        path.write_text(
            "Method,Mean,Error,StdDev,Median,Allocated\n" + "\n".join(rows) + "\n",
            encoding="utf-8",
        )

    def test_uses_runtime_recorded_by_benchmarkdotnet(self) -> None:
        with tempfile.TemporaryDirectory() as temp:
            folder = Path(temp)
            (folder / "run-report-github.md").write_text(
                "BenchmarkDotNet v0.15.2\n  DefaultJob : .NET 10.0.15, X64 RyuJIT\n",
                encoding="utf-8",
            )
            runtime, _ = REPORT.dotnet_runtime_details(folder)
            self.assertEqual(runtime, ".NET 10.0.15")

    def test_uses_runtime_recorded_by_benchmarkdotnet_dry_job(self) -> None:
        with tempfile.TemporaryDirectory() as temp:
            folder = Path(temp)
            (folder / "dry-report-github.md").write_text(
                "BenchmarkDotNet v0.15.2\n"
                "  [Host] : .NET 10.0.15 (10.0.1526.53008), X64 RyuJIT\n"
                "  Dry    : .NET 10.0.15 (10.0.1526.53008), X64 RyuJIT\n"
                "Job=Dry  IterationCount=1\n",
                encoding="utf-8",
            )
            runtime, _ = REPORT.dotnet_runtime_details(folder)
            self.assertEqual(runtime, ".NET 10.0.15")

    def test_rejects_inconsistent_benchmarkdotnet_runtimes(self) -> None:
        with tempfile.TemporaryDirectory() as temp:
            folder = Path(temp)
            (folder / "a-report-github.md").write_text("  DefaultJob : .NET 10.0.15\n", encoding="utf-8")
            (folder / "b-report-github.md").write_text("  DefaultJob : .NET 10.0.16\n", encoding="utf-8")
            with self.assertRaisesRegex(ValueError, "exactly one consistent"):
                REPORT.dotnet_runtime_details(folder)

    def test_converts_time_and_allocation_units(self) -> None:
        self.assertEqual(REPORT.parse_quantity("1.5 us", REPORT.TIME_UNITS_TO_NS), 1500.0)
        self.assertEqual(REPORT.parse_quantity("2,387.4 μs", REPORT.TIME_UNITS_TO_NS), 2387400.0)
        self.assertEqual(REPORT.parse_quantity("2 KB", REPORT.BYTE_UNITS), 2048.0)

    def test_requires_all_five_matched_lanes(self) -> None:
        with tempfile.TemporaryDirectory() as temp:
            folder = Path(temp)
            self.write_csv(folder, ["ApplicationLogicBaseline,5 ns,0.2 ns,1 ns,5 ns,0 B"])
            with self.assertRaisesRegex(ValueError, "Missing matched benchmark lanes"):
                REPORT.read_measurements(folder)

    def test_rejects_duplicate_lane_instead_of_selecting_a_favorable_row(self) -> None:
        with tempfile.TemporaryDirectory() as temp:
            folder = Path(temp)
            self.write_csv(folder, [
                "ApplicationLogicBaseline,5 ns,0.2 ns,1 ns,5 ns,0 B",
                "ApplicationLogicBaseline,4 ns,0.1 ns,0.5 ns,4 ns,0 B",
                "IntegerHandleUpdate,20 ns,1 ns,2 ns,20 ns,0 B",
                "StringHandleUpdate,30 ns,1 ns,3 ns,30 ns,0 B",
                "IntegerScheduledTick,25 ns,1 ns,2 ns,25 ns,0 B",
                "StringScheduledTick,45 ns,2 ns,4 ns,45 ns,0 B",
            ])
            with self.assertRaisesRegex(ValueError, "Duplicate benchmark result"):
                REPORT.read_measurements(folder)

    def test_rejects_subnanosecond_application_baseline(self) -> None:
        with tempfile.TemporaryDirectory() as temp:
            folder = Path(temp)
            self.write_csv(folder, [
                "ApplicationLogicBaseline,0.5 ns,0.01 ns,0.02 ns,0.5 ns,0 B",
                "IntegerHandleUpdate,20 ns,1 ns,2 ns,20 ns,0 B",
                "StringHandleUpdate,30 ns,1 ns,3 ns,30 ns,8 B",
                "IntegerScheduledTick,25 ns,1 ns,2 ns,25 ns,0 B",
                "StringScheduledTick,45 ns,2 ns,4 ns,45 ns,8 B",
            ])
            with self.assertRaisesRegex(ValueError, "below 1 ns"):
                REPORT.read_measurements(folder)

    def test_accepts_complete_matched_run_and_preserves_each_lane(self) -> None:
        with tempfile.TemporaryDirectory() as temp:
            folder = Path(temp)
            self.write_csv(folder, [
                "ApplicationLogicBaseline,5 ns,0.2 ns,1 ns,5 ns,0 B",
                "IntegerHandleUpdate,20 ns,1 ns,2 ns,20 ns,0 B",
                "StringHandleUpdate,30 ns,1 ns,3 ns,30 ns,8 B",
                "IntegerScheduledTick,25 ns,1 ns,2 ns,25 ns,0 B",
                "StringScheduledTick,45 ns,2 ns,4 ns,45 ns,8 B",
            ])
            values = REPORT.read_measurements(folder)
            self.assertEqual(values["integerHandle"]["meanNs"], 20.0)
            self.assertEqual(values["stringScheduled"]["allocatedBytesPerOperation"], 8.0)


    def test_accepts_complete_scheduler_matrix_and_manual_path(self) -> None:
        with tempfile.TemporaryDirectory() as temp:
            folder = Path(temp)
            fixed_rows = [
                "Method,EligibleDefinitionCount,OtherGroupDefinitionCount,Mean,Error,StdDev,Allocated"
            ]
            for method in ("ScheduledGroupTick", "ScheduledAllGroupsTick"):
                for eligible in (1, 10, 100):
                    for unrelated in (0, 100):
                        fixed_rows.append(f"{method},{eligible},{unrelated},120 ns,2 ns,1 ns,64 B")
            (folder / "FSM_Benchmark.FSM_IntegerRuntimeFixedPopulationSchedulerBenchmarks-report.csv").write_text(
                "\n".join(fixed_rows) + "\n", encoding="utf-8"
            )
            rate_rows = ["Method,ProcessRate,Mean,Error,StdDev,Allocated"]
            for rate in (-1, 0, 1, 2, 5):
                rate_rows.append(f"ScheduledTick,{rate},25 ns,1 ns,0.8 ns,32 B")
            (folder / "FSM_Benchmark.FSM_IntegerRuntimeProcessRateBenchmarks-report.csv").write_text(
                "\n".join(rate_rows) + "\n", encoding="utf-8"
            )
            string_rate_rows = ["Method,ProcessRate,Mean,Error,StdDev,Allocated"]
            for rate in (-1, 0, 1, 2, 5):
                string_rate_rows.append(f"ScheduledTick,{rate},35 ns,1 ns,0.9 ns,40 B")
            (folder / "FSM_Benchmark.FSM_StringRuntimeProcessRateBenchmarks-report.csv").write_text(
                "\n".join(string_rate_rows) + "\n", encoding="utf-8"
            )
            (folder / "FSM_Benchmark.FSM_IntegerRuntimeManualUpdateBenchmarks-report.csv").write_text(
                "Method,Mean,Error,StdDev,Allocated\nManualHandleUpdate,18 ns,0.5 ns,0.4 ns,16 B\n",
                encoding="utf-8",
            )

            (folder / "FSM_Benchmark.FSM_StringRuntimeManualUpdateBenchmarks-report.csv").write_text(
                "Method,Mean,Error,StdDev,Allocated\nManualHandleUpdate,22 ns,0.6 ns,0.5 ns,24 B\n",
                encoding="utf-8",
            )
            result = REPORT.read_scheduler_measurements(folder)
            self.assertEqual(len(result["fixedPopulation"]), 12)
            self.assertEqual(len(result["processRate"]), 5)
            self.assertEqual(result["processRate"][0]["processRate"], -1)
            self.assertEqual(result["processRate"][0]["integer"]["meanNs"], 25.0)
            self.assertEqual(result["processRate"][0]["string"]["meanNs"], 35.0)
            self.assertEqual(result["manualUpdate"]["integer"]["meanNs"], 18.0)
            self.assertEqual(result["manualUpdate"]["string"]["meanNs"], 22.0)

    def test_rejects_incomplete_scheduler_matrix(self) -> None:
        with tempfile.TemporaryDirectory() as temp:
            folder = Path(temp)
            (folder / "FSM_Benchmark.FSM_IntegerRuntimeFixedPopulationSchedulerBenchmarks-report.csv").write_text(
                "Method,EligibleDefinitionCount,OtherGroupDefinitionCount,Mean,Error,StdDev,Allocated\n"
                "ScheduledGroupTick,1,0,120 ns,2 ns,1 ns,64 B\n",
                encoding="utf-8",
            )
            (folder / "FSM_Benchmark.FSM_IntegerRuntimeProcessRateBenchmarks-report.csv").write_text(
                "Method,ProcessRate,Mean,Error,StdDev,Allocated\n"
                + "\n".join(f"ScheduledTick,{rate},25 ns,1 ns,0.8 ns,32 B" for rate in (-1, 0, 1, 2, 5))
                + "\n",
                encoding="utf-8",
            )
            (folder / "FSM_Benchmark.FSM_IntegerRuntimeManualUpdateBenchmarks-report.csv").write_text(
                "Method,Mean,Error,StdDev,Allocated\nManualHandleUpdate,18 ns,0.5 ns,0.4 ns,16 B\n",
                encoding="utf-8",
            )
            with self.assertRaisesRegex(ValueError, "Fixed-population scheduler matrix mismatch"):
                REPORT.read_scheduler_measurements(folder)


    def test_accepts_complete_public_api_domain_matrices(self) -> None:
        with tempfile.TemporaryDirectory() as temp:
            folder = Path(temp)
            (folder / "FSM_Benchmark.FSM_DefinitionCreationBenchmarks-report.csv").write_text(
                "Method,StateCount,Mean,Error,StdDev,Allocated\n"
                + "\n".join(f"BuildDefinition,{value},100 ns,2 ns,1 ns,64 B" for value in (1, 2, 10, 50))
                + "\n",
                encoding="utf-8",
            )
            (folder / "FSM_Benchmark.FSM_InstanceCreationBenchmarks-report.csv").write_text(
                "Method,Mean,Error,StdDev,Allocated\nCreateInstance,80 ns,2 ns,1 ns,48 B\n",
                encoding="utf-8",
            )
            (folder / "FSM_Benchmark.FSM_TransitionScalingBenchmarks-report.csv").write_text(
                "Method,TransitionCount,Mean,Error,StdDev,Allocated\n"
                + "\n".join(f"HandleUpdate,{value},30 ns,1 ns,0.8 ns,16 B" for value in (0, 1, 2, 10, 50, 100, 500))
                + "\n",
                encoding="utf-8",
            )
            query_methods = ("Exists", "GetFSMDefinition", "GetInstance", "GetInstances", "GetAllDefinitionNames")
            (folder / "FSM_Benchmark.FSM_InteractionBenchmarks-report.csv").write_text(
                "Method,Mean,Error,StdDev,Allocated\n"
                + "\n".join(f"{method},20 ns,1 ns,0.8 ns,16 B" for method in query_methods)
                + "\n",
                encoding="utf-8",
            )
            registry_rows = ["Method,DefinitionCount,Mean,Error,StdDev,Allocated"]
            for count in (1, 10, 100, 500):
                for method in ("ExistsHit", "ExistsMiss", "GetAllDefinitionNames", "GetFSMDefinition"):
                    registry_rows.append(f"{method},{count},25 ns,1 ns,0.8 ns,16 B")
            (folder / "FSM_Benchmark.FSM_InteractionRegistryScalingBenchmarks-report.csv").write_text(
                "\n".join(registry_rows) + "\n", encoding="utf-8"
            )
            instance_rows = ["Method,InstanceCount,Mean,Error,StdDev,Allocated"]
            for count in (1, 10, 100, 500, 1000):
                for method in ("GetInstanceFirst", "GetInstanceLast", "GetInstanceMiss", "GetInstances"):
                    instance_rows.append(f"{method},{count},30 ns,1 ns,0.8 ns,24 B")
            (folder / "FSM_Benchmark.FSM_InteractionInstanceScalingBenchmarks-report.csv").write_text(
                "\n".join(instance_rows) + "\n", encoding="utf-8"
            )
            timer_methods = ("AddFloatTimer", "AddIntTimer", "ResetFloatTimer", "ResetIntTimer", "RemoveFloatTimer", "RemoveIntTimer", "UpdateTimers")
            (folder / "FSM_Benchmark.FSM_TimerBenchmarks-report.csv").write_text(
                "Method,Mean,Error,StdDev,Allocated\n"
                + "\n".join(f"{method},25 ns,1 ns,0.8 ns,16 B" for method in timer_methods)
                + "\n",
                encoding="utf-8",
            )
            error_methods = ("InvokeInstanceError", "InvokeDefinitionError", "InvokeInternalApiError",
                             "GetInstanceErrorCounts", "GetDefinitionErrorCounts", "ResetInstanceErrorCount",
                             "ResetDefinitionErrorCount", "ResetAllErrors")
            (folder / "FSM_Benchmark.FSM_ErrorBenchmarks-report.csv").write_text(
                "Method,Mean,Error,StdDev,Allocated\n"
                + "\n".join(f"{method},35 ns,1 ns,0.8 ns,24 B" for method in error_methods)
                + "\n",
                encoding="utf-8",
            )

            outcome_rows = ["Method,TransitionCount,Outcome,Mean,Error,StdDev,Allocated"]
            for count in (1, 10, 50, 100):
                for outcome in ("FirstMatch", "LastMatch", "NoMatch", "AnyStatePrecedence"):
                    outcome_rows.append(f"HandleUpdate,{count},{outcome},40 ns,1 ns,0.8 ns,16 B")
            (folder / "FSM_Benchmark.FSM_TransitionOutcomeBenchmarks-report.csv").write_text(
                "\n".join(outcome_rows) + "\n", encoding="utf-8"
            )
            (folder / "FSM_Benchmark.FSM_DestroyInstanceBenchmarks-report.csv").write_text(
                "Method,Mean,Error,StdDev,Allocated\nDestroyInstance,45 ns,1 ns,0.8 ns,24 B\n",
                encoding="utf-8",
            )
            destroy_rows = ["Method,InstanceCount,Mean,Error,StdDev,Allocated"]
            remove_rows = ["Method,DefinitionCount,Mean,Error,StdDev,Allocated"]
            for count in (1, 10, 100):
                destroy_rows.append(f"DestroyDefinitionWithInstances,{count},50 ns,1 ns,0.8 ns,32 B")
                remove_rows.append(f"RemoveProcessingGroup,{count},60 ns,1 ns,0.8 ns,40 B")
            (folder / "FSM_Benchmark.FSM_DestroyDefinitionBenchmarks-report.csv").write_text(
                "\n".join(destroy_rows) + "\n", encoding="utf-8"
            )
            (folder / "FSM_Benchmark.FSM_RemoveProcessingGroupBenchmarks-report.csv").write_text(
                "\n".join(remove_rows) + "\n", encoding="utf-8"
            )
            (folder / "FSM_Benchmark.FSM_MoveInstanceBenchmarks-report.csv").write_text(
                "Method,Mean,Error,StdDev,Allocated\nMoveInstanceAndCommitAtUpdateBoundary,70 ns,1 ns,0.8 ns,48 B\n",
                encoding="utf-8",
            )
            deferred_queue_rows = ["Method,QueueDepth,Mean,Error,StdDev,Allocated"]
            for depth in (1, 10, 100, 1000):
                deferred_queue_rows.append(f"DrainDeferredQueue,{depth},75 ns,1 ns,0.8 ns,48 B")
            (folder / "FSM_Benchmark.FSM_DeferredMutationQueueBenchmarks-report.csv").write_text(
                "\n".join(deferred_queue_rows) + "\n", encoding="utf-8"
            )

            transfer_rows = ["Method,StateCount,Mean,Error,StdDev,Allocated"]
            for method in ("ToInteger", "Decompile"):
                for count in (1, 2, 10, 50, 100):
                    transfer_rows.append(f"{method},{count},90 ns,2 ns,1 ns,64 B")
            (folder / "FSM_Benchmark.FSM_TransferCompilationBenchmarks-report.csv").write_text(
                "\n".join(transfer_rows) + "\n", encoding="utf-8"
            )

            modifier_rows = ["Method,StateCount,Mean,Error,StdDev,Allocated"]
            for count in (4, 10, 50):
                modifier_rows.append(f"ApplyMixedDefinitionBatch,{count},110 ns,2 ns,1 ns,96 B")
            (folder / "FSM_Benchmark.FSM_DefinitionModifierBenchmarks-report.csv").write_text(
                "\n".join(modifier_rows) + "\n", encoding="utf-8"
            )

            threshold_methods = (
                "InstanceThresholdCleanup",
                "DefinitionThresholdCleanup",
                "CascadingThresholdCleanup",
            )
            (folder / "FSM_Benchmark.FSM_ThresholdCleanupBenchmarks-report.csv").write_text(
                "Method,Mean,Error,StdDev,Allocated\n"
                + "\n".join(f"{method},130 ns,3 ns,1.2 ns,128 B" for method in threshold_methods)
                + "\n",
                encoding="utf-8",
            )

            result = REPORT.read_domain_measurements(folder)
            self.assertEqual(len(result["deferredMutationQueue"]), 4)
            self.assertEqual(len(result["definitionModifierBatch"]), 3)
            self.assertEqual(len(result["definitionCreation"]), 4)
            self.assertEqual(result["instanceCreation"]["meanNs"], 80.0)
            self.assertEqual(len(result["transitionCardinality"]), 7)
            self.assertEqual(len(result["transitionOutcomes"]), 16)
            self.assertEqual(len(result["lifecycleTeardown"]["destroyDefinition"]), 3)
            self.assertEqual(len(result["lifecycleTeardown"]["removeProcessingGroup"]), 3)
            self.assertEqual(len(result["transferCompilation"]), 10)
            self.assertEqual(len(result["interactionQueries"]), 5)
            self.assertEqual(len(result["interactionScaling"]["registry"]["existsHit"]), 4)
            self.assertEqual(len(result["interactionScaling"]["instances"]["getInstanceLast"]), 5)
            self.assertEqual(len(result["timerOperations"]), 7)
            self.assertEqual(len(result["errorOperations"]), 8)
            self.assertEqual({item["operation"] for item in result["thresholdCleanup"]}, set(threshold_methods))



if __name__ == "__main__":
    unittest.main()
