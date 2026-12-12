using System;
using System.Collections.Generic;
using BenchmarkDotNet.Attributes;
using TheSingularityWorkshop.FSM_API;
using FsmApi = TheSingularityWorkshop.FSM_API.FsmApi;

namespace FSM_Benchmark
{
    /// <summary>
    /// Measures how the string-backed registry query surface behaves as definition
    /// cardinality grows. Each definition has one live instance; setup validates the
    /// registered population before any query is timed.
    /// </summary>
    [MemoryDiagnoser]
    public class FSM_InteractionRegistryScalingBenchmarks
    {
        private const string Group = "RegistryScalingGroup";
        private const string Prefix = "RegistryScalingFSM_";
        private string _targetName = null!;
        private BenchmarkSupport.DummyContext _targetContext = null!;

        [Params(1, 10, 100, 500)]
        public int DefinitionCount { get; set; }

        [GlobalSetup]
        public void Setup()
        {
            BenchmarkSupport.Reset();
            for (var i = 0; i < DefinitionCount; i++)
            {
                var name = $"{Prefix}{i:D4}";
                var context = new BenchmarkSupport.DummyContext();
                FsmApi.Create.CreateFiniteStateMachine(name, processRate: 1, processingGroup: Group)
                    .State("State_0", null, null, null)
                    .WithInitialState("State_0")
                    .BuildDefinition();
                FsmApi.Create.CreateInstance(name, context, Group);

                if (i == DefinitionCount - 1)
                {
                    _targetName = name;
                    _targetContext = context;
                }
            }

            var names = FsmApi.Interaction.GetAllDefinitionNames(Group);
            if (names.Count != DefinitionCount)
                throw new InvalidOperationException($"Expected {DefinitionCount} registered definitions, found {names.Count}.");
            if (!FsmApi.Interaction.Exists(_targetName, Group))
                throw new InvalidOperationException("Expected target definition to exist.");
            if (FsmApi.Interaction.GetInstance(_targetName, _targetContext, Group) == null)
                throw new InvalidOperationException("Expected target instance lookup to succeed.");
            if (FsmApi.Interaction.GetInstances(_targetName, Group).Count != 1)
                throw new InvalidOperationException("Expected exactly one instance for the target definition.");
        }

        [GlobalCleanup]
        public void Cleanup() => BenchmarkSupport.Reset();

        [Benchmark]
        [BenchmarkCategory("FSMAPI.Interaction.Registry.ExistsHit")]
        public bool ExistsHit() => FsmApi.Interaction.Exists(_targetName, Group);

        [Benchmark]
        [BenchmarkCategory("FSMAPI.Interaction.Registry.ExistsMiss")]
        public bool ExistsMiss() => FsmApi.Interaction.Exists("MissingRegistryDefinition", Group);

        [Benchmark]
        [BenchmarkCategory("FSMAPI.Interaction.Registry.GetAllDefinitionNames")]
        public IReadOnlyCollection<string> GetAllDefinitionNames() => FsmApi.Interaction.GetAllDefinitionNames(Group);

        [Benchmark]
        [BenchmarkCategory("FSMAPI.Interaction.Registry.GetFSMDefinition")]
        public FSM GetFSMDefinition() => FsmApi.Interaction.GetFSMDefinition(_targetName, Group);
    }

    /// <summary>
    /// Measures instance lookup and collection retrieval as the number of live handles
    /// under one definition grows. First/last/miss cases expose the linear-search positions
    /// of the current string-backed GetInstance implementation.
    /// </summary>
    [MemoryDiagnoser]
    public class FSM_InteractionInstanceScalingBenchmarks
    {
        private const string Group = "InstanceScalingGroup";
        private const string Fsm = "InstanceScalingFSM";
        private readonly List<BenchmarkSupport.DummyContext> _contexts = new();
        private BenchmarkSupport.DummyContext _firstContext = null!;
        private BenchmarkSupport.DummyContext _lastContext = null!;
        private BenchmarkSupport.DummyContext _missingContext = null!;

        [Params(1, 10, 100, 500, 1000)]
        public int InstanceCount { get; set; }

        [GlobalSetup]
        public void Setup()
        {
            BenchmarkSupport.Reset();
            FsmApi.Create.CreateFiniteStateMachine(Fsm, processRate: 1, processingGroup: Group)
                .State("State_0", null, null, null)
                .WithInitialState("State_0")
                .BuildDefinition();

            _contexts.Clear();
            for (var i = 0; i < InstanceCount; i++)
            {
                var context = new BenchmarkSupport.DummyContext();
                _contexts.Add(context);
                FsmApi.Create.CreateInstance(Fsm, context, Group);
            }

            _firstContext = _contexts[0];
            _lastContext = _contexts[_contexts.Count - 1];
            _missingContext = new BenchmarkSupport.DummyContext();

            var instances = FsmApi.Interaction.GetInstances(Fsm, Group);
            if (instances.Count != InstanceCount)
                throw new InvalidOperationException($"Expected {InstanceCount} live instances, found {instances.Count}.");
            if (!ReferenceEquals(FsmApi.Interaction.GetInstance(Fsm, _firstContext, Group)?.Context, _firstContext))
                throw new InvalidOperationException("First-instance lookup preflight failed.");
            if (!ReferenceEquals(FsmApi.Interaction.GetInstance(Fsm, _lastContext, Group)?.Context, _lastContext))
                throw new InvalidOperationException("Last-instance lookup preflight failed.");
            if (FsmApi.Interaction.GetInstance(Fsm, _missingContext, Group) != null)
                throw new InvalidOperationException("Missing-instance lookup preflight should return null.");
        }

        [GlobalCleanup]
        public void Cleanup() => BenchmarkSupport.Reset();

        [Benchmark]
        [BenchmarkCategory("FSMAPI.Interaction.Instances.GetInstanceFirst")]
        public FSMHandle? GetInstanceFirst() => FsmApi.Interaction.GetInstance(Fsm, _firstContext, Group);

        [Benchmark]
        [BenchmarkCategory("FSMAPI.Interaction.Instances.GetInstanceLast")]
        public FSMHandle? GetInstanceLast() => FsmApi.Interaction.GetInstance(Fsm, _lastContext, Group);

        [Benchmark]
        [BenchmarkCategory("FSMAPI.Interaction.Instances.GetInstanceMiss")]
        public FSMHandle? GetInstanceMiss() => FsmApi.Interaction.GetInstance(Fsm, _missingContext, Group);

        [Benchmark]
        [BenchmarkCategory("FSMAPI.Interaction.Instances.GetInstances")]
        public IReadOnlyList<FSMHandle> GetInstances() => FsmApi.Interaction.GetInstances(Fsm, Group);
    }
}
