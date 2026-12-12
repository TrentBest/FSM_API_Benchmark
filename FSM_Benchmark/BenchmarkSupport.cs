using System;
using System.Collections.Generic;
using TheSingularityWorkshop.FSM_API;
using FsmApi = TheSingularityWorkshop.FSM_API.FsmApi;

namespace FSM_Benchmark
{
    /// <summary>
    /// Shared fixture helpers for public string-backed FSM API benchmarks.
    /// Setup and cleanup are kept outside timed operations.
    /// </summary>
    internal static class BenchmarkSupport
    {
        public const string Group = "BenchmarkGroup";
        public const string Fsm = "BenchmarkFSM";

        public sealed class DummyContext : IStateContext
        {
            public int Counter { get; set; }
            public int SelectedTransition { get; set; }
            public bool AnyStateEnabled { get; set; }
            public bool Toggle { get; set; }
            public bool IsValid { get; set; } = true;
            public string Name { get; set; } = "BenchmarkContext";
        }

        public static void Reset()
        {
            FsmApi.Internal.ResetAPI(hardReset: true);
            FsmApi.Error.Reset();
            FsmApi.Interaction.FSMTimers.FloatTimers.Clear();
            FsmApi.Interaction.FSMTimers.IntTimers.Clear();
            FsmApi.Interaction.FSMTimers.LastFloatTime = 0;
            FsmApi.Interaction.FSMTimers.LastIntTime = 0;
        }

        public static FSMHandle BuildSingleHandle(int transitionCount = 0, int stateCount = 2)
        {
            stateCount = Math.Max(stateCount, transitionCount + 1);
            stateCount = Math.Max(stateCount, 2);

            var builder = FsmApi.Create.CreateFiniteStateMachine(
                Fsm,
                processRate: 1,
                processingGroup: Group);

            for (var i = 0; i < stateCount; i++)
            {
                builder.State(
                    $"State_{i}",
                    null,
                    static context =>
                    {
                        if (context is DummyContext dummy)
                            dummy.Counter++;
                    },
                    null);
            }

            builder.WithInitialState("State_0");
            for (var i = 0; i < transitionCount; i++)
            {
                builder.Transition("State_0", $"State_{i + 1}", static _ => false);
            }

            builder.BuildDefinition();
            var handle = FsmApi.Create.CreateInstance(Fsm, new DummyContext(), Group);
            handle.Update(Group);
            return handle;
        }
    }
}
