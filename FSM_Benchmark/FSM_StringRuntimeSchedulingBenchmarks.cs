using System;
using BenchmarkDotNet.Attributes;
using TheSingularityWorkshop.FSM_API;
using FsmApi = TheSingularityWorkshop.FSM_API.FsmApi;

namespace FSM_Benchmark
{
    /// <summary>Measures string-backed automatic scheduler eligibility across documented ProcessRate modes.</summary>
    [MemoryDiagnoser]
    public class FSM_StringRuntimeProcessRateBenchmarks
    {
        [Params(-1, 0, 1, 2, 5)]
        public int ProcessRate { get; set; }

        private const string Group = "StringProcessRateGroup";
        private const string Fsm = "StringProcessRateFSM";
        private BenchmarkSupport.DummyContext _context = null!;

        [GlobalSetup]
        public void Setup()
        {
            BenchmarkSupport.Reset();
            _context = new BenchmarkSupport.DummyContext();

            FsmApi.Create.CreateFiniteStateMachine(Fsm, processRate: ProcessRate, processingGroup: Group)
                .State("State_0", null, static context => ((BenchmarkSupport.DummyContext)context).Counter++, null)
                .WithInitialState("State_0")
                .BuildDefinition();

            FsmApi.Create.CreateInstance(Fsm, _context, Group);

            const int calibrationTicks = 10;
            for (var i = 0; i < calibrationTicks; i++)
                FsmApi.Interaction.Update(Group);

            var expectedCallbacks = ProcessRate < 0
                ? calibrationTicks
                : ProcessRate == 0
                    ? 0
                    : calibrationTicks / ProcessRate;

            if (_context.Counter != expectedCallbacks)
            {
                throw new InvalidOperationException(
                    "String ProcessRate " + ProcessRate + " expected " + expectedCallbacks +
                    " callbacks across " + calibrationTicks + " scheduler ticks; observed " + _context.Counter + ".");
            }

            _context.Counter = 0;
        }

        [GlobalCleanup]
        public void Cleanup() => BenchmarkSupport.Reset();

        [Benchmark]
        [BenchmarkCategory("FSMAPI.Execution.Update.StringRuntime.ProcessRate")]
        public int ScheduledTick()
        {
            FsmApi.Interaction.Update(Group);
            return _context.Counter;
        }
    }

    /// <summary>Measures explicit handle execution for a string definition configured as manual-only.</summary>
    [MemoryDiagnoser]
    public class FSM_StringRuntimeManualUpdateBenchmarks
    {
        private const string Group = "StringManualGroup";
        private const string Fsm = "StringManualFSM";
        private FSMHandle _handle = null!;
        private BenchmarkSupport.DummyContext _context = null!;

        [GlobalSetup]
        public void Setup()
        {
            BenchmarkSupport.Reset();
            _context = new BenchmarkSupport.DummyContext();

            FsmApi.Create.CreateFiniteStateMachine(Fsm, processRate: 0, processingGroup: Group)
                .State("State_0", null, static context => ((BenchmarkSupport.DummyContext)context).Counter++, null)
                .WithInitialState("State_0")
                .BuildDefinition();

            _handle = FsmApi.Create.CreateInstance(Fsm, _context, Group);
            FsmApi.Interaction.Update(Group);
            if (_context.Counter != 0)
                throw new InvalidOperationException("A string manual-only definition was processed by the automatic scheduler.");

            _handle.Update(Group);
            if (_context.Counter != 1)
                throw new InvalidOperationException("An explicit string handle update did not execute the manual-only definition.");

            _context.Counter = 0;
        }

        [GlobalCleanup]
        public void Cleanup() => BenchmarkSupport.Reset();

        [Benchmark]
        [BenchmarkCategory("FSMAPI.Execution.Update.StringRuntime.ManualHandle.ProcessRateZero")]
        public int ManualHandleUpdate()
        {
            _handle.Update(Group);
            return _context.Counter;
        }
    }
}
