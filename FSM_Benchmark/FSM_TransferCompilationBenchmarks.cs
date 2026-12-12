using System;
using System.Linq;
using BenchmarkDotNet.Attributes;
using TheSingularityWorkshop.FSM_API;
using FsmApi = TheSingularityWorkshop.FSM_API.FsmApi;
using StringFsm = TheSingularityWorkshop.FSM_API.FSM;
using IntegerCompilationResult = TheSingularityWorkshop.FSM_API.IntegerBacked.FSMCompilationResult;

namespace FSM_Benchmark
{
    /// <summary>
    /// Measures definition-only conversion between the authored string representation and
    /// the integer-backed execution representation. Live instances are not transferred.
    /// </summary>
    [MemoryDiagnoser]
    public class FSM_TransferCompilationBenchmarks
    {
        private const string Group = "TransferCompilationGroup";
        private const string Fsm = "TransferCompilationFSM";

        [Params(1, 2, 10, 50, 100)]
        public int StateCount { get; set; }

        private StringFsm _source = null!;
        private IntegerCompilationResult _compiled = null!;

        [GlobalSetup]
        public void Setup()
        {
            BenchmarkSupport.Reset();
            var builder = FsmApi.Create.CreateFiniteStateMachine(Fsm, processRate: 1, processingGroup: Group);
            for (var i = 0; i < StateCount; i++)
                builder.State("State_" + i, null, null, null);

            builder.WithInitialState("State_0");
            for (var i = 0; i < StateCount - 1; i++)
                builder.Transition("State_" + i, "State_" + (i + 1), static _ => false);
            builder.BuildDefinition();

            _source = FsmApi.Interaction.GetFSMDefinition(Fsm, Group);
            _compiled = FsmApi.Transfer.ToInteger(_source, fsmID: 731, processingGroupID: 0);
            var reconstructed = FsmApi.Transfer.ToString(
                _compiled.Definition,
                "TransferProbe",
                "TransferProbeGroup",
                _compiled.StateIDToName);

            var expectedTransitions = Math.Max(0, StateCount - 1);
            if (_compiled.StateNameToID.Count != StateCount ||
                _compiled.Definition.GetAllStates().Count() != StateCount ||
                reconstructed.GetAllStates().Count() != StateCount ||
                reconstructed.GetAllTransitions().Count() != expectedTransitions)
            {
                throw new InvalidOperationException("String/integer transfer did not preserve the expected state and transition cardinalities.");
            }
        }

        [GlobalCleanup]
        public void Cleanup() => BenchmarkSupport.Reset();

        [Benchmark]
        [BenchmarkCategory("FSMAPI.Transfer.ToInteger.StateCardinality")]
        public IntegerCompilationResult ToInteger() =>
            FsmApi.Transfer.ToInteger(_source, fsmID: 731, processingGroupID: 0);

        [Benchmark]
        [BenchmarkCategory("FSMAPI.Transfer.ToString.StateCardinality")]
        public StringFsm Decompile() =>
            FsmApi.Transfer.ToString(
                _compiled.Definition,
                "TransferResult",
                "TransferResultGroup",
                _compiled.StateIDToName);
    }
}
