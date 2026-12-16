using BenchmarkDotNet.Attributes;
using TheSingularityWorkshop.FSM_API;
using FsmApi = TheSingularityWorkshop.FSM_API.FsmApi;

namespace FSM_Benchmark
{
    /// <summary>Measures definition construction and registration as state cardinality grows.</summary>
    [MemoryDiagnoser]
    public class FSM_DefinitionCreationBenchmarks
    {
        [Params(1, 2, 10, 50)]
        public int StateCount { get; set; }

        [IterationSetup]
        public void Setup() => BenchmarkSupport.Reset();

        [IterationCleanup]
        public void Cleanup() => BenchmarkSupport.Reset();

        [Benchmark]
        [BenchmarkCategory("FSMAPI.Builder.BuildDefinition.StateCardinality")]
        public void BuildDefinition()
        {
            var builder = FsmApi.Create.CreateFiniteStateMachine(
                "CreationBenchmark",
                processRate: 1,
                processingGroup: BenchmarkSupport.Group);

            for (var i = 0; i < StateCount; i++)
                builder.State($"State_{i}", null, null, null);

            builder.WithInitialState("State_0");
            if (StateCount > 1)
                builder.Transition("State_0", "State_1", static _ => false);

            builder.BuildDefinition();
        }
    }

    /// <summary>Measures live-instance creation when its definition already exists.</summary>
    [MemoryDiagnoser]
    public class FSM_InstanceCreationBenchmarks
    {
        [IterationSetup]
        public void Setup()
        {
            BenchmarkSupport.Reset();
            FsmApi.Create.CreateFiniteStateMachine(
                    "InstanceBenchmark",
                    processRate: 1,
                    processingGroup: BenchmarkSupport.Group)
                .State("State_0", null, null, null)
                .WithInitialState("State_0")
                .BuildDefinition();
        }

        [IterationCleanup]
        public void Cleanup() => BenchmarkSupport.Reset();

        [Benchmark]
        [BenchmarkCategory("FSMAPI.Lifecycle.CreateInstance.ExistingDefinition")]
        public void CreateInstance()
        {
            FsmApi.Create.CreateInstance(
                "InstanceBenchmark",
                new BenchmarkSupport.DummyContext(),
                BenchmarkSupport.Group);
        }
    }

    /// <summary>
    /// Measures false-transition evaluation as outgoing transition cardinality grows.
    /// The handle is primed during setup so initial-state entry is excluded.
    /// </summary>
    [MemoryDiagnoser]
    public class FSM_TransitionScalingBenchmarks
    {
        [Params(0, 1, 2, 10, 50, 100, 500)]
        public int TransitionCount { get; set; }

        private FSMHandle _handle = null!;

        [GlobalSetup]
        public void Setup()
        {
            _handle = BenchmarkSupport.BuildSingleHandle(
                transitionCount: TransitionCount,
                stateCount: 502);
        }

        [GlobalCleanup]
        public void Cleanup() => BenchmarkSupport.Reset();

        [Benchmark]
        [BenchmarkCategory("FSMAPI.Execution.Transition.Evaluate.FalseCardinality")]
        public void HandleUpdate()
        {
            _handle.Update(BenchmarkSupport.Group);
        }
    }
}
