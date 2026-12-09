using System;
using System.Collections.Generic;
using BenchmarkDotNet.Attributes;
using TheSingularityWorkshop.FSM_API;
using FsmApi = TheSingularityWorkshop.FSM_API.FsmApi;

namespace FSM_Benchmark
{
    /// <summary>Measures destruction of one live instance, including its OnExit callback.</summary>
    [MemoryDiagnoser]
    public class FSM_DestroyInstanceBenchmarks
    {
        private const string Group = "DestroyInstanceGroup";
        private const string Fsm = "DestroyInstanceFSM";
        private FSMHandle _handle = null!;
        private BenchmarkSupport.DummyContext _context = null!;

        [IterationSetup]
        public void Setup()
        {
            BenchmarkSupport.Reset();
            _context = new BenchmarkSupport.DummyContext();
            FsmApi.Create.CreateFiniteStateMachine(Fsm, processRate: 1, processingGroup: Group)
                .State("State_0", null, null, static context => ((BenchmarkSupport.DummyContext)context).Counter++)
                .WithInitialState("State_0")
                .BuildDefinition();
            _handle = FsmApi.Create.CreateInstance(Fsm, _context, Group);
            _handle.Update(Group);
        }

        [Benchmark]
        [BenchmarkCategory("FSMAPI.Lifecycle.DestroyInstance")]
        public void DestroyInstance() => FsmApi.Interaction.DestroyInstance(_handle);

        [IterationCleanup]
        public void Cleanup()
        {
            if (!_handle.IsDestroyed || _context.Counter != 1)
                throw new InvalidOperationException("DestroyInstance did not destroy the live handle and execute exactly one OnExit callback.");
            BenchmarkSupport.Reset();
        }
    }

    /// <summary>Measures definition teardown as the number of registered live instances grows.</summary>
    [MemoryDiagnoser]
    public class FSM_DestroyDefinitionBenchmarks
    {
        private const string Group = "DestroyDefinitionGroup";
        private const string Fsm = "DestroyDefinitionFSM";

        [Params(1, 10, 100)]
        public int InstanceCount { get; set; }

        private readonly List<FSMHandle> _handles = new();
        private readonly List<BenchmarkSupport.DummyContext> _contexts = new();

        [IterationSetup]
        public void Setup()
        {
            BenchmarkSupport.Reset();
            _handles.Clear();
            _contexts.Clear();
            FsmApi.Create.CreateFiniteStateMachine(Fsm, processRate: 1, processingGroup: Group)
                .State("State_0", null, null, static context => ((BenchmarkSupport.DummyContext)context).Counter++)
                .WithInitialState("State_0")
                .BuildDefinition();

            for (var i = 0; i < InstanceCount; i++)
            {
                var context = new BenchmarkSupport.DummyContext();
                var handle = FsmApi.Create.CreateInstance(Fsm, context, Group);
                handle.Update(Group);
                _contexts.Add(context);
                _handles.Add(handle);
            }
        }

        [Benchmark]
        [BenchmarkCategory("FSMAPI.Lifecycle.DestroyDefinition.InstanceFanout")]
        public void DestroyDefinitionWithInstances() => FsmApi.Interaction.DestroyFiniteStateMachine(Fsm, Group);

        [IterationCleanup]
        public void Cleanup()
        {
            if (FsmApi.Interaction.Exists(Fsm, Group))
                throw new InvalidOperationException("DestroyFiniteStateMachine left the definition registered.");
            for (var i = 0; i < _handles.Count; i++)
            {
                if (!_handles[i].IsDestroyed || _contexts[i].Counter != 1)
                    throw new InvalidOperationException("Definition teardown did not destroy every instance and execute every OnExit callback.");
            }
            BenchmarkSupport.Reset();
        }
    }

    /// <summary>Measures processing-group removal across increasing definition and instance counts.</summary>
    [MemoryDiagnoser]
    public class FSM_RemoveProcessingGroupBenchmarks
    {
        private const string Group = "RemoveProcessingGroupBenchmark";

        [Params(1, 10, 100)]
        public int DefinitionCount { get; set; }

        private readonly List<string> _names = new();
        private readonly List<FSMHandle> _handles = new();
        private readonly List<BenchmarkSupport.DummyContext> _contexts = new();

        [IterationSetup]
        public void Setup()
        {
            BenchmarkSupport.Reset();
            _names.Clear();
            _handles.Clear();
            _contexts.Clear();

            for (var i = 0; i < DefinitionCount; i++)
            {
                var name = "RemoveGroupFSM_" + i;
                var context = new BenchmarkSupport.DummyContext();
                FsmApi.Create.CreateFiniteStateMachine(name, processRate: 1, processingGroup: Group)
                    .State("State_0", null, null, static stateContext => ((BenchmarkSupport.DummyContext)stateContext).Counter++)
                    .WithInitialState("State_0")
                    .BuildDefinition();
                var handle = FsmApi.Create.CreateInstance(name, context, Group);
                handle.Update(Group);
                _names.Add(name);
                _contexts.Add(context);
                _handles.Add(handle);
            }
        }

        [Benchmark]
        [BenchmarkCategory("FSMAPI.Lifecycle.RemoveProcessingGroup.DefinitionFanout")]
        public void RemoveProcessingGroup() => FsmApi.Interaction.RemoveProcessingGroup(Group);

        [IterationCleanup]
        public void Cleanup()
        {
            for (var i = 0; i < _names.Count; i++)
            {
                if (FsmApi.Interaction.Exists(_names[i], Group))
                    throw new InvalidOperationException("RemoveProcessingGroup left a definition registered.");
                if (!_handles[i].IsDestroyed || _contexts[i].Counter != 1)
                    throw new InvalidOperationException("Group removal did not destroy every instance and execute every OnExit callback.");
            }
            BenchmarkSupport.Reset();
        }
    }

    /// <summary>
    /// Measures moving a live instance between compatible definitions and committing the deferred
    /// structural change at the next update boundary.
    /// </summary>
    [MemoryDiagnoser]
    public class FSM_MoveInstanceBenchmarks
    {
        private const string SourceGroup = "MoveSourceGroup";
        private const string TargetGroup = "MoveTargetGroup";
        private const string Fsm = "MoveBenchmarkFSM";
        private FSMHandle _handle = null!;

        [IterationSetup]
        public void Setup()
        {
            BenchmarkSupport.Reset();
            CreateCompatibleDefinition(SourceGroup);
            CreateCompatibleDefinition(TargetGroup);

            var probe = FsmApi.Create.CreateInstance(Fsm, new BenchmarkSupport.DummyContext(), SourceGroup);
            probe.Update(SourceGroup);
            FsmApi.Interaction.MoveInstance(probe, TargetGroup);
            FsmApi.Interaction.Update(SourceGroup);
            if (probe.ProcessingGroup != TargetGroup)
                throw new InvalidOperationException("Deferred move did not commit at the source update boundary.");

            FsmApi.Interaction.MoveInstance(probe, SourceGroup);
            FsmApi.Interaction.Update(TargetGroup);
            if (probe.ProcessingGroup != SourceGroup)
                throw new InvalidOperationException("Deferred move did not return to the original processing group.");
            FsmApi.Interaction.DestroyInstance(probe);

            _handle = FsmApi.Create.CreateInstance(Fsm, new BenchmarkSupport.DummyContext(), SourceGroup);
            _handle.Update(SourceGroup);
        }

        private static void CreateCompatibleDefinition(string group)
        {
            FsmApi.Create.CreateFiniteStateMachine(Fsm, processRate: 1, processingGroup: group)
                .State("State_0", null, null, null)
                .WithInitialState("State_0")
                .BuildDefinition();
        }

        [Benchmark]
        [BenchmarkCategory("FSMAPI.Lifecycle.MoveInstance.DeferredCommit")]
        public void MoveInstanceAndCommitAtUpdateBoundary()
        {
            FsmApi.Interaction.MoveInstance(_handle, TargetGroup);
            FsmApi.Interaction.Update(SourceGroup);
        }

        [IterationCleanup]
        public void Cleanup()
        {
            if (_handle.ProcessingGroup != TargetGroup)
                throw new InvalidOperationException("MoveInstance did not commit to the compatible target group.");
            BenchmarkSupport.Reset();
        }
    }
}
