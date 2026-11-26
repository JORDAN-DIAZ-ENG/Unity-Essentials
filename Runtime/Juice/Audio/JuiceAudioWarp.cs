using Essential.Audio;
using UnityEngine;

namespace Essential.Juice.Audio
{
    /// <summary>
    /// Bends Essential.Audio along with Juice's time effects:
    ///
    /// - Hitstop muffles the soundscape and drops it slightly in pitch, then clears
    ///   over a short tail. Sounds started during the hitstop, including the impact
    ///   played in the same frame, stay crisp and punch through the muffle.
    /// - Slow motion pitches down and muffles in proportion to how slow time is,
    ///   and opens back up as it eases out.
    ///
    /// This bridge is the only place the two modules meet, so Juice and Audio each
    /// still work without the other. It attaches itself to the juice runtime and
    /// is switched and tuned from <see cref="JuiceSettings"/>.
    /// </summary>
    [AddComponentMenu("")]
    [DisallowMultipleComponent]
    public sealed class JuiceAudioWarp : MonoBehaviour
    {
        // 0..1: how much of the hitstop warp is in effect. Snaps to 1 while a
        // hitstop holds and drains over the recovery tail once it ends.
        float _hitstopWarp;
        bool _isWarping;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterAssembliesLoaded)]
        static void Register()
        {
            // AfterAssembliesLoaded runs after the core's SubsystemRegistration reset,
            // so these subscriptions are never wiped. The -= first keeps them single
            // when domain reload is disabled and this runs again in the same domain.
            JuiceRuntime.Created -= Attach;
            JuiceRuntime.Created += Attach;
            Juice.HitstopStarted -= HandleHitstopStarted;
            Juice.HitstopStarted += HandleHitstopStarted;

            var existing = JuiceRuntime.Existing;
            if (existing != null) Attach(existing);
        }

        static void Attach(JuiceRuntime runtime)
        {
            if (runtime.GetComponent<JuiceAudioWarp>() == null) runtime.gameObject.AddComponent<JuiceAudioWarp>();
        }

        // Applied immediately rather than on the next Update, so the muffle lands on
        // the same frame as the freeze and the impact sound is recognised as new.
        static void HandleHitstopStarted()
        {
            var runtime = JuiceRuntime.Existing;
            if (runtime == null) return;

            var warp = runtime.GetComponent<JuiceAudioWarp>();
            if (warp != null) warp.Refresh(0f);
        }

        void Update() => Refresh(Time.unscaledDeltaTime);

        void OnDisable() => Release();

        void Refresh(float deltaSeconds)
        {
            var settings = Juice.Settings;
            if (!settings.AudioWarpEnabled)
            {
                _hitstopWarp = 0f;
                Release();
                return;
            }

            TickHitstopWarp(deltaSeconds, settings);

            float slowMotion = Juice.SlowMotionTimeScale;
            float pitch = Mathf.Lerp(1f, settings.HitstopAudioPitch, _hitstopWarp)
                          * Mathf.Lerp(1f, slowMotion, settings.SlowMotionAudioPitchFollow);
            float cutoff = Mathf.Min(LerpFrequency(settings.HitstopLowPassHz, _hitstopWarp),
                                     LerpFrequency(settings.SlowMotionLowPassHz, 1f - slowMotion));

            if (Mathf.Approximately(pitch, 1f) && cutoff >= AudioManager.NoFilterCutoffHz)
            {
                Release();
                return;
            }

            // New sounds are spared for the whole hitstop and its tail; once only
            // slow motion is left, they slow down with everything else.
            AudioManager.SetWarp(pitch, cutoff, warpNewSounds: _hitstopWarp <= 0f);
            _isWarping = true;
        }

        void TickHitstopWarp(float deltaSeconds, JuiceSettings settings)
        {
            if (Juice.IsHitstopActive)
            {
                _hitstopWarp = 1f;
                return;
            }

            float recoverSeconds = settings.HitstopAudioRecoverSeconds;
            _hitstopWarp = recoverSeconds > 0f ? Mathf.Max(0f, _hitstopWarp - deltaSeconds / recoverSeconds) : 0f;
        }

        void Release()
        {
            if (!_isWarping) return;

            _isWarping = false;
            AudioManager.ClearWarp();
        }

        // Hearing is logarithmic in frequency, so the cutoff sweeps in log space:
        // halfway from 22 kHz to 1 kHz is about 4.7 kHz, which sounds halfway, not 11.5 kHz.
        static float LerpFrequency(float targetHz, float amount)
        {
            if (amount <= 0f) return AudioManager.NoFilterCutoffHz;

            float fromLog = Mathf.Log(AudioManager.NoFilterCutoffHz);
            float toLog = Mathf.Log(Mathf.Max(1f, targetHz));
            return Mathf.Exp(Mathf.Lerp(fromLog, toLog, Mathf.Clamp01(amount)));
        }
    }
}
