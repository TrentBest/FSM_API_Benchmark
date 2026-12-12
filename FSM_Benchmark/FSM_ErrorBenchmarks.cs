using System;
using System.Collections.Generic;
using BenchmarkDotNet.Attributes;
using TheSingularityWorkshop.FSM_API;
using FsmApi = TheSingularityWorkshop.FSM_API.FsmApi;

namespace FSM_Benchmark
{
    /// <summary>
    /// Measures diagnostic and error-accounting operations without threshold-triggered cleanup.
    /// Destructive counter resets use batched, per-iteration preconditions: every timed batch
    /// begins with populated counters, and each batch processes enough entries to be measurable.
    /// </summary>
    [MemoryDiagnoser]
    public class FSM_ErrorBenchmarks
    {
        private const string Group = "ErrorBenchmarkGroup";
        private const string Fsm = "ErrorBenchmarkFSM";
        private const int BatchSize = 1024;
        private const int ResetAllEntryCount = 10000;
        private FSMHandle _handle = null!;
        private FSMHandle[] _handles = Array.Empty<FSMHandle>();
        private string[] _definitionNames = Array.Empty<string>();
        private Exception _exception = null!;
        private int _originalInstanceThreshold;
        private int _originalDefinitionThreshold;

        [GlobalSetup]
        public void GlobalSetup()
        {
            _originalInstanceThreshold = FsmApi.Error.InstanceErrorThreshold;
            _originalDefinitionThreshold = FsmApi.Error.DefinitionErrorThreshold;
            BenchmarkSupport.Reset();
            FsmApi.Error.InstanceErrorThreshold = int.MaxValue;
            FsmApi.Error.DefinitionErrorThreshold = int.MaxValue;

            FsmApi.Create.CreateFiniteStateMachine(Fsm, processRate: 1, processingGroup: Group)
                .State("State_0", null, null, null)
                .WithInitialState("State_0")
                .BuildDefinition();

            _handle = FsmApi.Create.CreateInstance(Fsm, new BenchmarkSupport.DummyContext(), Group);
            _exception = new InvalidOperationException("Benchmark exception");
        }

        [IterationSetup(Target = nameof(ResetInstanceErrorCount))]
        public void SetupResetInstanceErrorCount()
        {
            BenchmarkSupport.Reset();
            FsmApi.Error.InstanceErrorThreshold = int.MaxValue;
            FsmApi.Error.DefinitionErrorThreshold = int.MaxValue;
            FsmApi.Create.CreateFiniteStateMachine(Fsm, processRate: 1, processingGroup: Group)
                .State("State_0", null, null, null)
                .WithInitialState("State_0")
                .BuildDefinition();

            _handles = new FSMHandle[BatchSize];
            for (var i = 0; i < BatchSize; i++)
            {
                var handle = FsmApi.Create.CreateInstance(Fsm, new BenchmarkSupport.DummyContext(), Group);
                _handles[i] = handle;
                FsmApi.Error.InvokeInstanceError(handle, "Seed instance error count", _exception, Group);
            }
        }

        [IterationSetup(Target = nameof(ResetDefinitionErrorCount))]
        public void SetupResetDefinitionErrorCount()
        {
            BenchmarkSupport.Reset();
            FsmApi.Error.InstanceErrorThreshold = int.MaxValue;
            FsmApi.Error.DefinitionErrorThreshold = int.MaxValue;
            _definitionNames = new string[BatchSize];
            for (var i = 0; i < BatchSize; i++)
            {
                var name = $"ResetDefinition_{i:D4}";
                _definitionNames[i] = name;
                FsmApi.Error.InvokeDefinitionError(name, Group);
            }
        }

        [IterationSetup(Target = nameof(ResetAllErrors))]
        public void SetupResetAllErrors()
        {
            BenchmarkSupport.Reset();
            FsmApi.Error.InstanceErrorThreshold = int.MaxValue;
            FsmApi.Error.DefinitionErrorThreshold = int.MaxValue;
            for (var i = 0; i < ResetAllEntryCount; i++)
                FsmApi.Error.InvokeDefinitionError($"ResetAllDefinition_{i:D5}", Group);
        }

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

        [Benchmark(OperationsPerInvoke = BatchSize)]
        [BenchmarkCategory("FSMAPI.Error.ResetInstanceCount")]
        public void ResetInstanceErrorCount()
        {
            for (var i = 0; i < BatchSize; i++)
                FsmApi.Error.ResetInstanceErrorCount(_handles[i]);
        }

        [Benchmark(OperationsPerInvoke = BatchSize)]
        [BenchmarkCategory("FSMAPI.Error.ResetDefinitionCount")]
        public void ResetDefinitionErrorCount()
        {
            for (var i = 0; i < BatchSize; i++)
                FsmApi.Error.ResetDefinitionErrorCount(_definitionNames[i]);
        }

        [Benchmark]
        [BenchmarkCategory("FSMAPI.Error.ResetAll")]
        public void ResetAllErrors() => FsmApi.Error.Reset();
    }
}
