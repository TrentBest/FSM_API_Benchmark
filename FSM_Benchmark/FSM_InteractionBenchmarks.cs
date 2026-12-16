using System.Collections.Generic;
using BenchmarkDotNet.Attributes;
using TheSingularityWorkshop.FSM_API;
using FsmApi = TheSingularityWorkshop.FSM_API.FsmApi;

namespace FSM_Benchmark
{
    /// <summary>Measures the public read/query surface against one existing definition and instance.</summary>
    [MemoryDiagnoser]
    public class FSM_InteractionBenchmarks
    {
        private const string Group = "QueryGroup";
        private const string Fsm = "QueryFSM";
        private BenchmarkSupport.DummyContext _context = null!;

        [GlobalSetup]
        public void Setup()
        {
            BenchmarkSupport.Reset();
            _context = new BenchmarkSupport.DummyContext();

            FsmApi.Create.CreateFiniteStateMachine(Fsm, processRate: 1, processingGroup: Group)
                .State("State_0", null, null, null)
                .State("State_1", null, null, null)
                .WithInitialState("State_0")
                .Transition("State_0", "State_1", static _ => false)
                .BuildDefinition();

            FsmApi.Create.CreateInstance(Fsm, _context, Group);
        }

        [GlobalCleanup]
        public void Cleanup() => BenchmarkSupport.Reset();

        [Benchmark(Baseline = true)]
        [BenchmarkCategory("FSMAPI.Interaction.Exists")]
        public bool Exists() => FsmApi.Interaction.Exists(Fsm, Group);

        [Benchmark]
        [BenchmarkCategory("FSMAPI.Interaction.GetFSMDefinition")]
        public FSM GetFSMDefinition() => FsmApi.Interaction.GetFSMDefinition(Fsm, Group);

        [Benchmark]
        [BenchmarkCategory("FSMAPI.Interaction.GetInstance")]
        public FSMHandle GetInstance() => FsmApi.Interaction.GetInstance(Fsm, _context, Group)!;

        [Benchmark]
        [BenchmarkCategory("FSMAPI.Interaction.GetInstances")]
        public IReadOnlyList<FSMHandle> GetInstances() => FsmApi.Interaction.GetInstances(Fsm, Group);

        [Benchmark]
        [BenchmarkCategory("FSMAPI.Interaction.GetAllDefinitionNames")]
        public IReadOnlyCollection<string> GetAllDefinitionNames() => FsmApi.Interaction.GetAllDefinitionNames(Group);
    }
}
