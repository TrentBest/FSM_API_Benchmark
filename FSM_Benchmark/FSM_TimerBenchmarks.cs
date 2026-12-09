using BenchmarkDotNet.Attributes;
using FsmApi = TheSingularityWorkshop.FSM_API.FsmApi;

namespace FSM_Benchmark
{
    /// <summary>
    /// Measures the caller-driven float and integer timer subsystem independently of FSM execution.
    /// Each operation receives a known timer state from IterationSetup.
    /// </summary>
    [MemoryDiagnoser]
    public class FSM_TimerBenchmarks
    {
        private const string FloatKey = "BenchmarkFloatTimer";
        private const string IntKey = "BenchmarkIntTimer";

        [IterationSetup(Target = nameof(AddFloatTimer))]
        public void SetupAddFloat() => BenchmarkSupport.Reset();

        [IterationSetup(Target = nameof(AddIntTimer))]
        public void SetupAddInt() => BenchmarkSupport.Reset();

        [IterationSetup(Target = nameof(ResetFloatTimer))]
        public void SetupResetFloat()
        {
            BenchmarkSupport.Reset();
            FsmApi.Interaction.FSMTimers.AddOrSetFloatTimer(FloatKey, 1.0f);
        }

        [IterationSetup(Target = nameof(ResetIntTimer))]
        public void SetupResetInt()
        {
            BenchmarkSupport.Reset();
            FsmApi.Interaction.FSMTimers.AddOrSetIntTimer(IntKey, 1);
        }

        [IterationSetup(Target = nameof(RemoveFloatTimer))]
        public void SetupRemoveFloat()
        {
            BenchmarkSupport.Reset();
            FsmApi.Interaction.FSMTimers.AddOrSetFloatTimer(FloatKey, 1.0f);
        }

        [IterationSetup(Target = nameof(RemoveIntTimer))]
        public void SetupRemoveInt()
        {
            BenchmarkSupport.Reset();
            FsmApi.Interaction.FSMTimers.AddOrSetIntTimer(IntKey, 1);
        }

        [IterationSetup(Target = nameof(UpdateTimers))]
        public void SetupUpdateTimers()
        {
            BenchmarkSupport.Reset();
            FsmApi.Interaction.FSMTimers.AddOrSetFloatTimer(FloatKey, 1.0f);
            FsmApi.Interaction.FSMTimers.AddOrSetIntTimer(IntKey, 1);
        }

        [IterationCleanup]
        public void Cleanup() => BenchmarkSupport.Reset();

        [Benchmark]
        [BenchmarkCategory("FSMAPI.Interaction.FSMTimers.AddOrSetFloat")]
        public void AddFloatTimer() => FsmApi.Interaction.FSMTimers.AddOrSetFloatTimer(FloatKey, 1.0f);

        [Benchmark]
        [BenchmarkCategory("FSMAPI.Interaction.FSMTimers.AddOrSetInt")]
        public void AddIntTimer() => FsmApi.Interaction.FSMTimers.AddOrSetIntTimer(IntKey, 1);

        [Benchmark]
        [BenchmarkCategory("FSMAPI.Interaction.FSMTimers.ResetFloat")]
        public void ResetFloatTimer() => FsmApi.Interaction.FSMTimers.ResetFloatTimer(FloatKey, 2.0f);

        [Benchmark]
        [BenchmarkCategory("FSMAPI.Interaction.FSMTimers.ResetInt")]
        public void ResetIntTimer() => FsmApi.Interaction.FSMTimers.ResetIntTimer(IntKey, 2);

        [Benchmark]
        [BenchmarkCategory("FSMAPI.Interaction.FSMTimers.RemoveFloat")]
        public void RemoveFloatTimer() => FsmApi.Interaction.FSMTimers.RemoveFloatTimer(FloatKey);

        [Benchmark]
        [BenchmarkCategory("FSMAPI.Interaction.FSMTimers.RemoveInt")]
        public void RemoveIntTimer() => FsmApi.Interaction.FSMTimers.RemoveIntTimer(IntKey);

        [Benchmark]
        [BenchmarkCategory("FSMAPI.Interaction.FSMTimers.Update")]
        public void UpdateTimers() => FsmApi.Interaction.FSMTimers.UpdateTimers(0.016f, 1);
    }
}
