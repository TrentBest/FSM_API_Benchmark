using System;
using TheSingularityWorkshop.FSM_API;
using IntegerFSM = TheSingularityWorkshop.FSM_API.IntegerBacked.FSM;
using IntegerFSMRuntime = TheSingularityWorkshop.FSM_API.IntegerBacked.FSMRuntime;
using IntegerFSMState = TheSingularityWorkshop.FSM_API.IntegerBacked.FSMState;

namespace FSM_Benchmark
{
    /// <summary>
    /// Correctness probes for integer-runtime contracts that are not timing benchmarks.
    /// </summary>
    internal static class IntegerRuntimeValidation
    {
        private const int DefinitionId = 900001;

        private sealed class FailureContext : IStateContext
        {
            public string Name { get; set; } = "IntegerRuntimeValidation";
            public bool IsValid { get; set; } = true;
            public bool ShouldThrow { get; set; }
        }


        public static void ValidateGuardFailureIsDiagnosticOnly()
        {
            var previousInstanceThreshold = FsmApi.Error.InstanceErrorThreshold;
            var previousDefinitionThreshold = FsmApi.Error.DefinitionErrorThreshold;
            var expectedException = new InvalidOperationException("Expected integer transition-guard validation failure.");
            var observedOriginalException = false;
            FsmApi.Error.InternalApiErrorEventHandler handler = (_, exception) =>
            {
                if (ReferenceEquals(exception, expectedException))
                    observedOriginalException = true;
            };

            FsmApi.Error.InstanceErrorThreshold = 1;
            FsmApi.Error.DefinitionErrorThreshold = 1;
            FsmApi.Error.OnInternalApiError += handler;

            try
            {
                var definition = new IntegerFSM(DefinitionId + 1, processRate: 0);
                definition.AddState(new IntegerFSMState(10, null, null, null));
                definition.AddState(new IntegerFSMState(20, null, null, null));
                definition.AddTransition(10, 20, _ => throw expectedException);

                var runtime = new IntegerFSMRuntime();
                runtime.Register(definition, processingGroupID: 0);
                var handle = runtime.CreateInstance(DefinitionId + 1, new FailureContext());

                handle.EvaluateConditions();

                if (!observedOriginalException ||
                    handle.CurrentStateID != 10 ||
                    handle.IsDestroyed ||
                    runtime.GetHandleCount(0) != 1 ||
                    runtime.GetInstanceErrorCounts().Count != 0)
                {
                    throw new InvalidOperationException(
                        "Integer transition-guard validation failed: " +
                        $"originalExceptionObserved={observedOriginalException}, " +
                        $"currentState={handle.CurrentStateID}, " +
                        $"handleDestroyed={handle.IsDestroyed}, " +
                        $"remainingHandles={runtime.GetHandleCount(0)}, " +
                        $"instanceErrorCounters={runtime.GetInstanceErrorCounts().Count}.");
                }
            }
            finally
            {
                FsmApi.Error.OnInternalApiError -= handler;
                FsmApi.Error.InstanceErrorThreshold = previousInstanceThreshold;
                FsmApi.Error.DefinitionErrorThreshold = previousDefinitionThreshold;
            }
        }

        public static void ValidateFailureCleanupAtUpdateBoundary()
        {
            var previousInstanceThreshold = FsmApi.Error.InstanceErrorThreshold;
            var previousDefinitionThreshold = FsmApi.Error.DefinitionErrorThreshold;
            var expectedException = new InvalidOperationException("Expected integer runtime validation failure.");
            var observedOriginalException = false;
            var healthyUpdates = 0;
            FsmApi.Error.InternalApiErrorEventHandler handler = (_, exception) =>
            {
                if (ReferenceEquals(exception, expectedException))
                    observedOriginalException = true;
            };

            FsmApi.Error.InstanceErrorThreshold = 1;
            FsmApi.Error.DefinitionErrorThreshold = 2;
            FsmApi.Error.OnInternalApiError += handler;

            try
            {
                var definition = new IntegerFSM(DefinitionId, processRate: -1);
                definition.AddState(new IntegerFSMState(
                    10,
                    null,
                    context =>
                    {
                        var fixture = (FailureContext)context;
                        if (fixture.ShouldThrow)
                            throw expectedException;

                        healthyUpdates++;
                    },
                    null));

                var runtime = new IntegerFSMRuntime();
                runtime.Register(definition, processingGroupID: 0);
                var failing = runtime.CreateInstance(DefinitionId, new FailureContext
                {
                    Name = "ExpectedFailure",
                    ShouldThrow = true
                });
                var healthy = runtime.CreateInstance(DefinitionId, new FailureContext
                {
                    Name = "HealthySibling"
                });

                runtime.UpdateAll();
                var hasDefinitionFailures = runtime.GetDefinitionErrorCounts().TryGetValue(DefinitionId, out var definitionFailures);

                if (!observedOriginalException ||
                    !failing.IsDestroyed ||
                    healthy.IsDestroyed ||
                    healthyUpdates != 1 ||
                    !runtime.Contains(DefinitionId) ||
                    runtime.GetHandleCount(0) != 1 ||
                    runtime.GetInstances(DefinitionId).Count != 1 ||
                    runtime.GetInstanceErrorCounts().Count != 0 ||
                    !hasDefinitionFailures ||
                    definitionFailures != 1)
                {
                    throw new InvalidOperationException(
                        "Integer runtime failure-boundary validation failed: " +
                        $"originalExceptionObserved={observedOriginalException}, " +
                        $"failingHandleDestroyed={failing.IsDestroyed}, " +
                        $"healthyHandleDestroyed={healthy.IsDestroyed}, " +
                        $"healthyUpdates={healthyUpdates}, " +
                        $"definitionRegistered={runtime.Contains(DefinitionId)}, " +
                        $"remainingHandles={runtime.GetHandleCount(0)}, " +
                        $"instanceErrorCounters={runtime.GetInstanceErrorCounts().Count}, " +
                        $"definitionFailures={definitionFailures}.");
                }
            }
            finally
            {
                FsmApi.Error.OnInternalApiError -= handler;
                FsmApi.Error.InstanceErrorThreshold = previousInstanceThreshold;
                FsmApi.Error.DefinitionErrorThreshold = previousDefinitionThreshold;
            }
        }
    }
}
