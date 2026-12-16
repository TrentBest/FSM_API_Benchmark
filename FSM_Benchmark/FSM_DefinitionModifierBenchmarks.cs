using System;
using BenchmarkDotNet.Attributes;
using TheSingularityWorkshop.FSM_API;
using FsmApi = TheSingularityWorkshop.FSM_API.FsmApi;

namespace FSM_Benchmark
{
    /// <summary>
    /// Measures one staged, mixed FSM definition-modification batch at increasing state cardinalities.
    /// Fixture construction is outside the timed operation; validation runs after the commit.
    /// </summary>
    [MemoryDiagnoser]
    public class FSM_DefinitionModifierBenchmarks
    {
        private const string SourceGroup = "ModifierSource";
        private const string TargetGroup = "ModifierTarget";
        private const string Fsm = "ModifierBatchFSM";
        private string _removedState = null!;
        private FSM _definition = null!;

        [Params(4, 10, 50)]
        public int StateCount { get; set; }

        [IterationSetup]
        public void Setup()
        {
            BenchmarkSupport.Reset();
            var builder = FsmApi.Create.CreateFiniteStateMachine(Fsm, processRate: 1, processingGroup: SourceGroup);
            for (var i = 0; i < StateCount; i++)
                builder.State($"State_{i}", null, null, null);

            builder.WithInitialState("State_0");
            for (var i = 0; i < StateCount - 1; i++)
                builder.Transition($"State_{i}", $"State_{i + 1}", static _ => false);
            builder.BuildDefinition();

            _removedState = $"State_{StateCount - 1}";
            _definition = FsmApi.Interaction.GetFSMDefinition(Fsm, SourceGroup);
            if (_definition == null || !_definition.HasState(_removedState) ||
                !_definition.HasTransition("State_0", "State_1") ||
                !_definition.HasTransition("State_1", "State_2"))
                throw new InvalidOperationException("Modifier fixture preflight failed.");
        }

        [Benchmark]
        [BenchmarkCategory("FSMAPI.DefinitionModifier.MixedBatch.StateCount")]
        public void ApplyMixedDefinitionBatch()
        {
            new FSMModifier(_definition)
                .WithState("AddedState", null, null, null)
                .WithModifiedState("State_1", null, static _ => { }, null)
                .WithTransition("State_0", "AddedState", static _ => false)
                .WithModifiedTransition("State_0", "State_1", static _ => true)
                .WithoutTransition("State_1", "State_2")
                .WithoutState(_removedState, "State_0")
                .WithProcessRate(2)
                .WithProcessGroup(TargetGroup)
                .ModifyDefinition();
        }

        [IterationCleanup]
        public void Cleanup()
        {
            // GetFSMDefinition creates a default definition when a name is absent from
            // the requested group, so use the non-mutating bucket accessor for registry checks.
            var targetBucket = FsmApi.Internal.GetBucket(Fsm, TargetGroup);
            var sourceBucket = FsmApi.Internal.GetBucket(Fsm, SourceGroup);
            var definition = targetBucket?.Definition;
            // FSMModifier updates the scheduler bucket's rate/group, but the public FSM
            // metadata properties remain at their pre-modification values in this pinned source.
            if (targetBucket == null ||
                sourceBucket != null ||
                definition == null ||
                !definition.HasState("AddedState") ||
                definition.HasState(_removedState) ||
                !definition.HasTransition("State_0", "AddedState") ||
                definition.HasTransition("State_1", "State_2") ||
                targetBucket.ProcessRate != 2 ||
                definition.ProcessingGroup != SourceGroup ||
                definition.ProcessRate != 1)
            {
                throw new InvalidOperationException(
                    $"Mixed modifier postcondition failed: targetBucketFound={targetBucket != null}, " +
                    $"sourceBucketStillRegistered={sourceBucket != null}, " +
                    $"addedState={definition?.HasState("AddedState")}, " +
                    $"removedStateStillPresent={definition?.HasState(_removedState)}, " +
                    $"addedTransition={definition?.HasTransition("State_0", "AddedState")}, " +
                    $"removedTransitionStillPresent={definition?.HasTransition("State_1", "State_2")}, " +
                    $"bucketProcessRate={targetBucket?.ProcessRate}, " +
                    $"definitionProcessingGroup={definition?.ProcessingGroup}, " +
                    $"definitionProcessRate={definition?.ProcessRate}.");
            }

            BenchmarkSupport.Reset();
        }
    }
}
