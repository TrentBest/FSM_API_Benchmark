using System;
using BenchmarkDotNet.Attributes;
using TheSingularityWorkshop.FSM_API;
using FsmApi = TheSingularityWorkshop.FSM_API.FsmApi;

namespace FSM_Benchmark
{
    /// <summary>
    /// Measures first-match, last-match, no-match, and Any-State-precedence transition outcomes.
    /// The handle is primed with all guards false before the measured update.
    /// </summary>
    [MemoryDiagnoser]
    public class FSM_TransitionOutcomeBenchmarks
    {
        private const string Group = "TransitionOutcomeGroup";
        private const string Fsm = "TransitionOutcomeFSM";

        [Params(1, 10, 50, 100)]
        public int TransitionCount { get; set; }

        [Params("FirstMatch", "LastMatch", "NoMatch", "AnyStatePrecedence")]
        public string Outcome { get; set; } = "NoMatch";

        private FSMHandle _handle = null!;
        private BenchmarkSupport.DummyContext _context = null!;
        private string _expectedState = "State_0";

        [IterationSetup]
        public void Setup()
        {
            BenchmarkSupport.Reset();
            _context = new BenchmarkSupport.DummyContext();

            var anyStateTarget = "State_" + (TransitionCount + 1);
            var builder = FsmApi.Create.CreateFiniteStateMachine(Fsm, processRate: 1, processingGroup: Group);
            for (var i = 0; i <= TransitionCount + 1; i++)
                builder.State("State_" + i, null, null, null);

            builder.WithInitialState("State_0");
            for (var i = 1; i <= TransitionCount; i++)
            {
                var target = i;
                builder.Transition(
                    "State_0",
                    "State_" + target,
                    context => ((BenchmarkSupport.DummyContext)context).SelectedTransition == target);
            }

            builder.AnyTransition(
                anyStateTarget,
                context => ((BenchmarkSupport.DummyContext)context).AnyStateEnabled);
            builder.BuildDefinition();

            _handle = FsmApi.Create.CreateInstance(Fsm, _context, Group);
            _handle.Update(Group);

            switch (Outcome)
            {
                case "FirstMatch":
                    _context.SelectedTransition = 1;
                    _expectedState = "State_1";
                    break;
                case "LastMatch":
                    _context.SelectedTransition = TransitionCount;
                    _expectedState = "State_" + TransitionCount;
                    break;
                case "NoMatch":
                    _context.SelectedTransition = 0;
                    _expectedState = "State_0";
                    break;
                case "AnyStatePrecedence":
                    _context.SelectedTransition = 1;
                    _context.AnyStateEnabled = true;
                    _expectedState = anyStateTarget;
                    break;
                default:
                    throw new InvalidOperationException("Unknown transition outcome: " + Outcome);
            }
        }

        [Benchmark]
        [BenchmarkCategory("FSMAPI.Execution.Transition.SelectOutcome")]
        public void HandleUpdate() => _handle.Update(Group);

        [IterationCleanup]
        public void Cleanup()
        {
            if (!string.Equals(_handle.CurrentState, _expectedState, StringComparison.Ordinal))
                throw new InvalidOperationException(
                    "Transition outcome " + Outcome + " expected " + _expectedState +
                    " but reached " + _handle.CurrentState + ".");
            BenchmarkSupport.Reset();
        }
    }
}
