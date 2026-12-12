using BenchmarkDotNet.Attributes;
using FsmApi = TheSingularityWorkshop.FSM_API.FsmApi;

namespace FSM_Benchmark
{
    /// <summary>
    /// Measures caller-driven float and integer timer operations independently of FSM execution.
    /// Each iteration prepares a batch of known timer entries, then the timed method performs
    /// the same operation once per entry. Batching keeps setup outside the timed region while
    /// avoiding a one-nanosecond single-operation measurement.
    /// </summary>
    [MemoryDiagnoser]
    public class FSM_TimerBenchmarks
    {
        private const int BatchSize = 1024;
        private const string FloatPrefix = "BenchmarkFloatTimer_";
        private const string IntPrefix = "BenchmarkIntTimer_";
        private readonly string[] _floatKeys = new string[BatchSize];
        private readonly string[] _intKeys = new string[BatchSize];

        [GlobalSetup]
        public void GlobalSetup()
        {
            for (var i = 0; i < BatchSize; i++)
            {
                _floatKeys[i] = $"{FloatPrefix}{i:D4}";
                _intKeys[i] = $"{IntPrefix}{i:D4}";
            }
        }

        private void ClearTimers()
        {
            FsmApi.Interaction.FSMTimers.FloatTimers.Clear();
            FsmApi.Interaction.FSMTimers.IntTimers.Clear();
            FsmApi.Interaction.FSMTimers.LastFloatTime = 0;
            FsmApi.Interaction.FSMTimers.LastIntTime = 0;
        }

        [IterationSetup(Target = nameof(AddFloatTimer))]
        public void SetupAddFloat() => ClearTimers();

        [IterationSetup(Target = nameof(AddIntTimer))]
        public void SetupAddInt() => ClearTimers();

        [IterationSetup(Target = nameof(ResetFloatTimer))]
        public void SetupResetFloat()
        {
            ClearTimers();
            for (var i = 0; i < BatchSize; i++)
                FsmApi.Interaction.FSMTimers.AddOrSetFloatTimer(_floatKeys[i], 1.0f);
        }

        [IterationSetup(Target = nameof(ResetIntTimer))]
        public void SetupResetInt()
        {
            ClearTimers();
            for (var i = 0; i < BatchSize; i++)
                FsmApi.Interaction.FSMTimers.AddOrSetIntTimer(_intKeys[i], 1);
        }

        [IterationSetup(Target = nameof(RemoveFloatTimer))]
        public void SetupRemoveFloat()
        {
            ClearTimers();
            for (var i = 0; i < BatchSize; i++)
                FsmApi.Interaction.FSMTimers.AddOrSetFloatTimer(_floatKeys[i], 1.0f);
        }

        [IterationSetup(Target = nameof(RemoveIntTimer))]
        public void SetupRemoveInt()
        {
            ClearTimers();
            for (var i = 0; i < BatchSize; i++)
                FsmApi.Interaction.FSMTimers.AddOrSetIntTimer(_intKeys[i], 1);
        }

        [IterationSetup(Target = nameof(UpdateTimers))]
        public void SetupUpdateTimers()
        {
            ClearTimers();
            for (var i = 0; i < BatchSize; i++)
            {
                FsmApi.Interaction.FSMTimers.AddOrSetFloatTimer(_floatKeys[i], 1.0f);
                FsmApi.Interaction.FSMTimers.AddOrSetIntTimer(_intKeys[i], 1);
            }
        }

        [Benchmark(OperationsPerInvoke = BatchSize)]
        [BenchmarkCategory("FSMAPI.Interaction.FSMTimers.AddOrSetFloat")]
        public void AddFloatTimer()
        {
            for (var i = 0; i < BatchSize; i++)
                FsmApi.Interaction.FSMTimers.AddOrSetFloatTimer(_floatKeys[i], 1.0f);
        }

        [Benchmark(OperationsPerInvoke = BatchSize)]
        [BenchmarkCategory("FSMAPI.Interaction.FSMTimers.AddOrSetInt")]
        public void AddIntTimer()
        {
            for (var i = 0; i < BatchSize; i++)
                FsmApi.Interaction.FSMTimers.AddOrSetIntTimer(_intKeys[i], 1);
        }

        [Benchmark(OperationsPerInvoke = BatchSize)]
        [BenchmarkCategory("FSMAPI.Interaction.FSMTimers.ResetFloat")]
        public void ResetFloatTimer()
        {
            for (var i = 0; i < BatchSize; i++)
                FsmApi.Interaction.FSMTimers.ResetFloatTimer(_floatKeys[i], 2.0f);
        }

        [Benchmark(OperationsPerInvoke = BatchSize)]
        [BenchmarkCategory("FSMAPI.Interaction.FSMTimers.ResetInt")]
        public void ResetIntTimer()
        {
            for (var i = 0; i < BatchSize; i++)
                FsmApi.Interaction.FSMTimers.ResetIntTimer(_intKeys[i], 2);
        }

        [Benchmark(OperationsPerInvoke = BatchSize)]
        [BenchmarkCategory("FSMAPI.Interaction.FSMTimers.RemoveFloat")]
        public void RemoveFloatTimer()
        {
            for (var i = 0; i < BatchSize; i++)
                FsmApi.Interaction.FSMTimers.RemoveFloatTimer(_floatKeys[i]);
        }

        [Benchmark(OperationsPerInvoke = BatchSize)]
        [BenchmarkCategory("FSMAPI.Interaction.FSMTimers.RemoveInt")]
        public void RemoveIntTimer()
        {
            for (var i = 0; i < BatchSize; i++)
                FsmApi.Interaction.FSMTimers.RemoveIntTimer(_intKeys[i]);
        }

        [Benchmark(OperationsPerInvoke = BatchSize * 2)]
        [BenchmarkCategory("FSMAPI.Interaction.FSMTimers.Update")]
        public void UpdateTimers() => FsmApi.Interaction.FSMTimers.UpdateTimers(0.016f, 1);
    }
}
