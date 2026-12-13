using System;
using System.Collections.Generic;
using BenchmarkDotNet.Attributes;
using TheSingularityWorkshop.FSM_API;
using FsmApi = TheSingularityWorkshop.FSM_API.FsmApi;

namespace FSM_Benchmark
{
    /// <summary>
    /// Measures the deferred-modification drain at controlled queue depths.
    /// Queue population and compatible source/target definitions are prepared outside the timed method.
    /// </summary>
    [MemoryDiagnoser]
    public class FSM_DeferredMutationQueueBenchmarks
    {
        private const string SourceGroup = "DeferredQueueSource";
        private const string TargetGroup = "DeferredQueueTarget";
        private const string Fsm = "DeferredQueueFSM";

        [Params(1, 10, 100, 1000)]
        public int QueueDepth { get; set; }

        private readonly List<FSMHandle> _handles = new();

        [IterationSetup]
        public void Setup()
        {
            // A prior failed iteration must not leak queued actions into this workload.
            FsmApi.Internal.ProcessDeferredModifications();
            BenchmarkSupport.Reset();
            _handles.Clear();

            CreateCompatibleDefinition(SourceGroup);
            CreateCompatibleDefinition(TargetGroup);

            for (var i = 0; i < QueueDepth; i++)
            {
                var handle = FsmApi.Create.CreateInstance(
                    Fsm,
                    new BenchmarkSupport.DummyContext(),
                    SourceGroup);
                handle.Update(SourceGroup);
                _handles.Add(handle);
                FsmApi.Interaction.MoveInstance(handle, TargetGroup);
            }

            if (FsmApi.Internal.GetDeferred().Count != QueueDepth)
                throw new InvalidOperationException("Deferred queue did not contain the requested number of operations.");

            foreach (var handle in _handles)
            {
                if (handle.ProcessingGroup != SourceGroup || handle.IsDestroyed)
                    throw new InvalidOperationException("Queue setup changed a handle before the deferred drain.");
            }
        }

        private static void CreateCompatibleDefinition(string group)
        {
            FsmApi.Create.CreateFiniteStateMachine(Fsm, processRate: 1, processingGroup: group)
                .State("State_0", null, null, null)
                .WithInitialState("State_0")
                .BuildDefinition();
        }

        [Benchmark]
        [BenchmarkCategory("FSMAPI.DeferredMutation.ProcessQueue.QueueDepth")]
        public void DrainDeferredQueue() => FsmApi.Internal.ProcessDeferredModifications();

        [IterationCleanup]
        public void Cleanup()
        {
            if (FsmApi.Internal.GetDeferred().Count != 0)
                throw new InvalidOperationException("Deferred queue was not empty after processing.");

            foreach (var handle in _handles)
            {
                if (handle.ProcessingGroup != TargetGroup || handle.IsDestroyed)
                    throw new InvalidOperationException("Deferred queue drain did not commit every compatible instance move.");
            }

            BenchmarkSupport.Reset();
        }
    }
}
