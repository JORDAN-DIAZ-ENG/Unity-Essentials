using System;
using UnityEngine;
using UnityEngine.Profiling;

namespace Essential.Debugging
{
    /// <summary>
    /// Frame timing and memory, sampled every frame on real time. FPS and frame
    /// time are averaged over the last <see cref="SampleCount"/> frames so the
    /// numbers are readable; min and max catch the hitches an average hides.
    /// </summary>
    internal sealed class DebugStats
    {
        const int SampleCount = 120;
        const float BytesPerMegabyte = 1024f * 1024f;

        readonly float[] _frameSeconds = new float[SampleCount];
        int _nextSample;
        int _sampleCount;

        public float AverageMilliseconds { get; private set; }
        public float MinMilliseconds { get; private set; }
        public float MaxMilliseconds { get; private set; }
        public float FramesPerSecond => AverageMilliseconds > 0f ? 1000f / AverageMilliseconds : 0f;

        public float MonoUsedMegabytes => Profiler.GetMonoUsedSizeLong() / BytesPerMegabyte;
        public float TotalAllocatedMegabytes => Profiler.GetTotalAllocatedMemoryLong() / BytesPerMegabyte;
        public int GarbageCollections => GC.CollectionCount(0);

        public void Tick(float unscaledDeltaSeconds)
        {
            _frameSeconds[_nextSample] = unscaledDeltaSeconds;
            _nextSample = (_nextSample + 1) % SampleCount;
            _sampleCount = Mathf.Min(_sampleCount + 1, SampleCount);

            float total = 0f;
            float min = float.MaxValue;
            float max = 0f;
            for (int i = 0; i < _sampleCount; i++)
            {
                float seconds = _frameSeconds[i];
                total += seconds;
                min = Mathf.Min(min, seconds);
                max = Mathf.Max(max, seconds);
            }

            AverageMilliseconds = total / _sampleCount * 1000f;
            MinMilliseconds = min * 1000f;
            MaxMilliseconds = max * 1000f;
        }
    }
}
