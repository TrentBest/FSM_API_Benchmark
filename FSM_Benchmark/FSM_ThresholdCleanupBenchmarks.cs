using System;
using BenchmarkDotNet.Attributes;
using TheSingularityWorkshop.FSM_API;
using FsmApi = TheSingularityWorkshop.FSM_API.FsmApi;

namespace FSM_Benchmark
{
    /// <summary>
    /// Measures threshold-triggered teardown as end-to-end error handling operations.
    /// The timed methods include error registration and an explicit deferred-queue drain;
    /// fixture construction and postcondition checks remain outside the timed region.
    /// </summary>
    [MemoryDiagnoser]
    public class FSM_ThresholdCleanupBenchmarks
    {
        private const string Group = "ThresholdCleanupGroup";
        private const string Fsm = "ThresholdCleanupFSM";
        private FSMHandle _handle = null!;
        private int _originalInstanceThreshold;
        private int _originalDefinitionThreshold;

        [GlobalSetup]
        public void GlobalSetup()
        {
            _originalInstanceThreshold = FsmApi.Error.InstanceErrorThreshold;
            _originalDefinitionThreshold = FsmApi.Error.DefinitionErrorThreshold;
            BenchmarkSupport.Reset();
        }

        [IterationSetup(Target = nameof(InstanceThresholdCleanup))]
        public void SetupInstanceThresholdCleanup() => BuildFixture(1, int.MaxValue);

        [IterationSetup(Target = nameof(DefinitionThresholdCleanup))]
        public void SetupDefinitionThresholdCleanup() => BuildFixture(int.MaxValue, 1);

        [IterationSetup(Target = nameof(CascadingThresholdCleanup))]
        public void SetupCascadingThresholdCleanup() => BuildFixture(1, 1);

        private void BuildFixture(int instanceThreshold, int definitionThreshold)
        {
            BenchmarkSupport.Reset();
            FsmApi.Error.InstanceErrorThreshold = instanceThreshold;
            FsmApi.Error.DefinitionErrorThreshold = definitionThreshold;

            FsmApi.Create.CreateFiniteStateMachine(Fsm, processRate: -1, processingGroup: Group)
                .State("Active", null, null, null)
                .WithInitialState("Active")
                .BuildDefinition();

            _handle = FsmApi.Create.CreateInstance(Fsm, new BenchmarkSupport.DummyContext(), Group);
            var bucket = FsmApi.Internal.GetBucket(Fsm, Group);
            if (bucket == null || bucket.Instances.Count != 1 ||
                !bucket.Instances.Contains(_handle) ||
                FsmApi.Internal.TotalFsmHandleCount != 1)
            {
                throw new InvalidOperationException("Threshold-cleanup fixture preflight failed.");
            }
        }

        [Benchmark]
        [BenchmarkCategory("FSMAPI.ErrorThreshold.InstanceCleanup")]
        public void InstanceThresholdCleanup()
        {
            FsmApi.Error.InvokeInstanceError(_handle, "Benchmark instance threshold", null, Group);
            FsmApi.Internal.ProcessDeferredModifications();
        }

        [IterationCleanup(Target = nameof(InstanceThresholdCleanup))]
        public void VerifyInstanceThresholdCleanup()
        {
            var bucket = FsmApi.Internal.GetBucket(Fsm, Group);
            var definitionCounts = FsmApi.Error.GetDefinitionErrorCounts();
            var definitionCount = 0;
            var hasDefinitionErrorCount = definitionCounts.TryGetValue(Fsm, out definitionCount);
            if (!_handle.IsDestroyed ||
                bucket == null ||
                bucket.Instances.Contains(_handle) ||
                bucket.Instances.Count != 0 ||
                FsmApi.Internal.TotalFsmHandleCount != 0 ||
                FsmApi.Error.GetErrorCounts().ContainsKey(_handle) ||
                !hasDefinitionErrorCount ||
                definitionCount != 1)
            {
                throw new InvalidOperationException(
                    $"Instance threshold cleanup postcondition failed: destroyed={_handle.IsDestroyed}, " +
                    $"definitionRemains={bucket != null}, registeredInstances={bucket?.Instances.Count}, " +
                    $"totalHandles={FsmApi.Internal.TotalFsmHandleCount}, " +
                    $"instanceErrorRetained={FsmApi.Error.GetErrorCounts().ContainsKey(_handle)}, " +
                    $"definitionErrorCount={definitionCount}.");
            }

            BenchmarkSupport.Reset();
        }

        [Benchmark]
        [BenchmarkCategory("FSMAPI.ErrorThreshold.DefinitionCleanup")]
        public void DefinitionThresholdCleanup()
        {
            FsmApi.Error.InvokeDefinitionError(Fsm, Group);
            FsmApi.Internal.ProcessDeferredModifications();
        }

        [IterationCleanup(Target = nameof(DefinitionThresholdCleanup))]
        public void VerifyDefinitionThresholdCleanup()
        {
            if (!_handle.IsDestroyed ||
                FsmApi.Internal.GetBucket(Fsm, Group) != null ||
                FsmApi.Internal.TotalFsmHandleCount != 0 ||
                FsmApi.Error.GetErrorCounts().ContainsKey(_handle) ||
                FsmApi.Error.GetDefinitionErrorCounts().ContainsKey(Fsm))
            {
                throw new InvalidOperationException(
                    $"Definition threshold cleanup postcondition failed: destroyed={_handle.IsDestroyed}, " +
                    $"definitionRemains={FsmApi.Internal.GetBucket(Fsm, Group) != null}, " +
                    $"totalHandles={FsmApi.Internal.TotalFsmHandleCount}, " +
                    $"instanceErrorRetained={FsmApi.Error.GetErrorCounts().ContainsKey(_handle)}, " +
                    $"definitionErrorRetained={FsmApi.Error.GetDefinitionErrorCounts().ContainsKey(Fsm)}.");
            }

            BenchmarkSupport.Reset();
        }

        [Benchmark]
        [BenchmarkCategory("FSMAPI.ErrorThreshold.CascadingCleanup")]
        public void CascadingThresholdCleanup()
        {
            FsmApi.Error.InvokeInstanceError(_handle, "Benchmark cascading threshold", null, Group);
            FsmApi.Internal.ProcessDeferredModifications();
        }

        [IterationCleanup(Target = nameof(CascadingThresholdCleanup))]
        public void VerifyCascadingThresholdCleanup()
        {
            if (!_handle.IsDestroyed ||
                FsmApi.Internal.GetBucket(Fsm, Group) != null ||
                FsmApi.Internal.TotalFsmHandleCount != 0 ||
                FsmApi.Error.GetErrorCounts().ContainsKey(_handle) ||
                FsmApi.Error.GetDefinitionErrorCounts().ContainsKey(Fsm))
            {
                throw new InvalidOperationException(
                    $"Cascading threshold cleanup postcondition failed: destroyed={_handle.IsDestroyed}, " +
                    $"definitionRemains={FsmApi.Internal.GetBucket(Fsm, Group) != null}, " +
                    $"totalHandles={FsmApi.Internal.TotalFsmHandleCount}, " +
                    $"instanceErrorRetained={FsmApi.Error.GetErrorCounts().ContainsKey(_handle)}, " +
                    $"definitionErrorRetained={FsmApi.Error.GetDefinitionErrorCounts().ContainsKey(Fsm)}.");
            }

            BenchmarkSupport.Reset();
        }

        [GlobalCleanup]
        public void GlobalCleanup()
        {
            BenchmarkSupport.Reset();
            FsmApi.Error.InstanceErrorThreshold = _originalInstanceThreshold;
            FsmApi.Error.DefinitionErrorThreshold = _originalDefinitionThreshold;
        }
    }
}
