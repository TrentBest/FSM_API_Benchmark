using System;
using System.Collections.Generic;
using BenchmarkDotNet.Attributes;
using TheSingularityWorkshop.FSM_API;
using FsmApi = TheSingularityWorkshop.FSM_API.FsmApi;

namespace FSM_Benchmark
{
    /// <summary>
    /// Measures explicit diagnostic and error-accounting operations without triggering
    /// threshold cleanup. Each iteration begins with populated instance and definition counters.
    /// </summary>
    [MemoryDiagnoser]
    public class FSM_ErrorBenchmarks
    {
        private const string Group = "ErrorBenchmarkGroup";
        private const string Fsm = "ErrorBenchmarkFSM";
        private FSMHandle _handle = null!;
        private Exception _exception = null!;
        private int _originalInstanceThreshold;
        private int _originalDefinitionThreshold;

        [GlobalSetup]
        public void GlobalSetup()
        {
            _originalInstanceThreshold = FsmApi.Error.InstanceErrorThreshold;
            _originalDefinitionThreshold = FsmApi.Error.DefinitionErrorThreshold;
        }

        [IterationSetup]
        public void Setup()
        {
            BenchmarkSupport.Reset();
            FsmApi.Error.InstanceErrorThreshold = int.MaxValue;
            FsmApi.Error.DefinitionErrorThreshold = int.MaxValue;

            FsmApi.Create.CreateFiniteStateMachine(Fsm, processRate: 1, processingGroup: Group)
                .State("State_0", null, null, null)
                .WithInitialState("State_0")
                .BuildDefinition();

            _handle = FsmApi.Create.CreateInstance(Fsm, new BenchmarkSupport.DummyContext(), Group);
            _exception = new InvalidOperationException("Benchmark exception");

            FsmApi.Error.InvokeInstanceError(_handle, "Seed instance error count", _exception, Group);
            FsmApi.Error.InvokeDefinitionError(Fsm, Group);
        }

        [IterationCleanup]
        public void IterationCleanup() => BenchmarkSupport.Reset();

        [GlobalCleanup]
        public void GlobalCleanup()
        {
            BenchmarkSupport.Reset();
            FsmApi.Error.InstanceErrorThreshold = _originalInstanceThreshold;
            FsmApi.Error.DefinitionErrorThreshold = _originalDefinitionThreshold;
        }

        [Benchmark]
        [BenchmarkCategory("FSMAPI.Error.InvokeInstance")]
        public void InvokeInstanceError() =>
            FsmApi.Error.InvokeInstanceError(_handle, "Benchmark instance error", _exception, Group);

        [Benchmark]
        [BenchmarkCategory("FSMAPI.Error.InvokeDefinition")]
        public void InvokeDefinitionError() => FsmApi.Error.InvokeDefinitionError(Fsm, Group);

        [Benchmark]
        [BenchmarkCategory("FSMAPI.Error.InvokeInternal")]
        public void InvokeInternalApiError() => FsmApi.Error.InvokeInternalApiError("Benchmark internal API error", _exception);

        [Benchmark]
        [BenchmarkCategory("FSMAPI.Error.GetInstanceCounts")]
        public Dictionary<FSMHandle, int> GetInstanceErrorCounts() => FsmApi.Error.GetErrorCounts();

        [Benchmark]
        [BenchmarkCategory("FSMAPI.Error.GetDefinitionCounts")]
        public Dictionary<string, int> GetDefinitionErrorCounts() => FsmApi.Error.GetDefinitionErrorCounts();

        [Benchmark]
        [BenchmarkCategory("FSMAPI.Error.ResetInstanceCount")]
        public void ResetInstanceErrorCount() => FsmApi.Error.ResetInstanceErrorCount(_handle);

        [Benchmark]
        [BenchmarkCategory("FSMAPI.Error.ResetDefinitionCount")]
        public void ResetDefinitionErrorCount() => FsmApi.Error.ResetDefinitionErrorCount(Fsm);

        [Benchmark]
        [BenchmarkCategory("FSMAPI.Error.ResetAll")]
        public void ResetAllErrors() => FsmApi.Error.Reset();
    }
}
