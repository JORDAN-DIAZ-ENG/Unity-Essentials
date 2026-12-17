using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Essential.Audio.Tests
{
    public sealed class SfxLoopTests
    {
        const string LoopKey = "Hum";
        const string OneShotKey = "Blip";
        const int OneShotVoiceCount = 4;
        const float Tolerance = 1e-4f;
        static readonly object PauseKey = new object();

        AudioBank _originalBank;
        AudioBank _bank;
        AudioClip _loopClip;
        AudioClip _oneShotClip;
        float _originalMasterVolume;
        float _originalSfxVolume;

        static AudioRuntime Runtime => AudioRuntime.Existing;

        [SetUp]
        public void BuildFixtureBank()
        {
            _originalBank = AudioManager.Bank;
            _originalMasterVolume = AudioManager.MasterVolume;
            _originalSfxVolume = AudioManager.SfxVolume;

            _loopClip = CreateTone("Hum", 2f);
            _oneShotClip = CreateTone("Blip", 2f);

            _bank = ScriptableObject.CreateInstance<AudioBank>();
            _bank._sfxVoiceCount = OneShotVoiceCount;
            _bank._sfx = new[]
            {
                new AudioEntry { _key = LoopKey, _clips = new[] { _loopClip } },
                new AudioEntry { _key = OneShotKey, _clips = new[] { _oneShotClip } },
            };
            _bank.InvalidateLookups();

            AudioManager.Bank = _bank;
            AudioManager.MasterVolume = 1f;
            AudioManager.SfxVolume = 1f;
            AudioManager.ClearWarp();
        }

        [UnityTearDown]
        public IEnumerator DestroyRuntime()
        {
            AudioManager.ClearWarp();
            GameTime.Resume(PauseKey);

            if (Runtime != null) Object.Destroy(Runtime.gameObject);
            yield return null;

            AudioManager.Bank = _originalBank;
            AudioManager.MasterVolume = _originalMasterVolume;
            AudioManager.SfxVolume = _originalSfxVolume;

            Object.Destroy(_bank);
            Object.Destroy(_loopClip);
            Object.Destroy(_oneShotClip);
        }

        static AudioClip CreateTone(string name, float lengthSeconds)
        {
            const int sampleRate = 44100;
            int sampleCount = Mathf.RoundToInt(sampleRate * lengthSeconds);
            var samples = new float[sampleCount];
            for (int i = 0; i < sampleCount; i++) samples[i] = 0.1f * Mathf.Sin(2f * Mathf.PI * 220f * i / sampleRate);

            var clip = AudioClip.Create(name, sampleCount, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        // ------------------------------------------------------------------
        // Reuse
        // ------------------------------------------------------------------

        [Test]
        public void Loop_CanPlayStopAndPlayAgain()
        {
            var loop = new SfxLoop(LoopKey);
            Assert.That(loop.IsPlaying, Is.False);

            loop.Play();
            Assert.That(loop.IsPlaying, Is.True);
            Assert.That(loop.CurrentSource.isPlaying, Is.True);

            loop.Stop();
            Assert.That(loop.IsPlaying, Is.False);
            Assert.That(loop.CurrentSource, Is.Null);
            Assert.That(Runtime.FreeLoopSourceCount, Is.EqualTo(1), "a stopped loop should give its source back");

            loop.Play();
            Assert.That(loop.IsPlaying, Is.True);
            Assert.That(loop.CurrentSource.clip, Is.SameAs(_loopClip));
        }

        [Test]
        public void Play_WhilePlaying_DoesNothing()
        {
            var loop = new SfxLoop(LoopKey);
            loop.Play();
            var source = loop.CurrentSource;

            loop.Play();
            loop.SetPlaying(true, 0.5f);

            Assert.That(loop.CurrentSource, Is.SameAs(source));
            Assert.That(Runtime.LiveLoopCount, Is.EqualTo(1));
        }

        [Test]
        public void SetPlaying_FollowsTheCondition()
        {
            var loop = new SfxLoop(LoopKey);

            loop.SetPlaying(true, 0f);
            Assert.That(loop.IsPlaying, Is.True);

            loop.SetPlaying(false, 0f);
            Assert.That(loop.IsPlaying, Is.False);
            Assert.That(Runtime.LiveLoopCount, Is.Zero);
        }

        [Test]
        public void VolumeAndPitch_SetWhileStopped_PersistAcrossPlays()
        {
            var loop = new SfxLoop(LoopKey) { Volume = 0.5f, Pitch = 1.5f };

            loop.Play();
            Assert.That(loop.CurrentSource.volume, Is.EqualTo(0.5f).Within(Tolerance));
            Assert.That(loop.CurrentSource.pitch, Is.EqualTo(1.5f).Within(Tolerance));

            loop.Stop();
            loop.Volume = 0.25f;
            loop.Pitch = 0.8f;

            loop.Play();
            Assert.That(loop.CurrentSource.volume, Is.EqualTo(0.25f).Within(Tolerance));
            Assert.That(loop.CurrentSource.pitch, Is.EqualTo(0.8f).Within(Tolerance));
        }

        [Test]
        public void OldPlayback_CannotTouchTheLoopThatReusedItsSource()
        {
            var first = new SfxLoop(LoopKey);
            first.Play();
            var sharedSource = first.CurrentSource;
            first.Stop();

            var second = new SfxLoop(LoopKey);
            second.Play();
            Assume.That(second.CurrentSource, Is.SameAs(sharedSource), "the stopped loop's source should be reused");

            first.Pitch = 2.5f;
            first.Volume = 0f;
            first.Position = new Vector3(9f, 9f, 9f);
            first.Stop(fadeOut: 1f);

            Assert.That(first.IsPlaying, Is.False);
            Assert.That(second.IsPlaying, Is.True);
            Assert.That(sharedSource.isPlaying, Is.True);
            Assert.That(sharedSource.pitch, Is.EqualTo(1f).Within(Tolerance));
            Assert.That(sharedSource.volume, Is.EqualTo(1f).Within(Tolerance));
            Assert.That(sharedSource.spatialBlend, Is.EqualTo(0f));
        }

        // ------------------------------------------------------------------
        // Missing sounds
        // ------------------------------------------------------------------

        [Test]
        public void MissingSound_WarnsOnce_AndStaysSilent()
        {
            LogAssert.Expect(LogType.Warning, new Regex("No sound effect named 'DoesNotExist'"));

            var loop = new SfxLoop("DoesNotExist");
            for (int frame = 0; frame < 10; frame++) loop.SetPlaying(true, 0f);
            loop.Stop();
            loop.Volume = 0.3f;

            Assert.That(loop.IsPlaying, Is.False);
            Assert.That(Runtime == null || Runtime.LiveLoopCount == 0, Is.True);
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void EmptySound_WarnsOnce_AndStaysSilent()
        {
            LogAssert.Expect(LogType.Warning, new Regex("no sound assigned"));

            var loop = new SfxLoop(default(SfxRef));
            loop.Play();
            loop.Play();

            Assert.That(loop.IsPlaying, Is.False);
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void StartLoop_WithMissingSound_ReturnsASilentLoop()
        {
            LogAssert.Expect(LogType.Warning, new Regex("No sound effect named 'DoesNotExist'"));

            var loop = AudioManager.StartLoop("DoesNotExist");

            Assert.That(loop, Is.Not.Null);
            Assert.That(loop.IsPlaying, Is.False);
        }

        // ------------------------------------------------------------------
        // Positioning
        // ------------------------------------------------------------------

        [Test]
        public void NoPosition_PlaysIn2D()
        {
            var loop = AudioManager.StartLoop(LoopKey);

            Assert.That(loop.IsPositional, Is.False);
            Assert.That(loop.CurrentSource.spatialBlend, Is.EqualTo(0f));
        }

        [Test]
        public void FixedPosition_PlaysIn3DAtThatPoint_AndCanMoveLive()
        {
            var point = new Vector3(4f, 0f, 2f);
            var loop = AudioManager.StartLoop(LoopKey, point);

            Assert.That(loop.IsPositional, Is.True);
            Assert.That(loop.CurrentSource.spatialBlend, Is.EqualTo(1f));
            Assert.That(loop.CurrentSource.transform.position, Is.EqualTo(point));

            loop.Position = new Vector3(-1f, 2f, 3f);
            Assert.That(loop.CurrentSource.transform.position, Is.EqualTo(new Vector3(-1f, 2f, 3f)));

            loop.Position = null;
            Assert.That(loop.CurrentSource.spatialBlend, Is.EqualTo(0f));
        }

        [UnityTest]
        public IEnumerator FollowTarget_TracksTheTransformIn3D()
        {
            var forklift = new GameObject("Forklift");
            forklift.transform.position = new Vector3(3f, 0f, 0f);

            var loop = new SfxLoop(LoopKey, forklift.transform);
            loop.Play();

            Assert.That(loop.CurrentSource.spatialBlend, Is.EqualTo(1f));
            Assert.That(loop.CurrentSource.transform.position, Is.EqualTo(forklift.transform.position));

            forklift.transform.position = new Vector3(5f, 1f, -2f);
            yield return null;

            Assert.That(loop.CurrentSource.transform.position, Is.EqualTo(forklift.transform.position));
            Assert.That(loop.CurrentSource.transform.parent, Is.SameAs(Runtime.transform));

            Object.Destroy(forklift);
        }

        [Test]
        public void SettingFollowTarget_ClearsPosition_AndTheOtherWayRound()
        {
            var forklift = new GameObject("Forklift");
            var loop = new SfxLoop(LoopKey, new Vector3(1f, 0f, 0f));

            loop.FollowTarget = forklift.transform;
            Assert.That(loop.Position, Is.Null);

            loop.Position = Vector3.zero;
            Assert.That(loop.FollowTarget, Is.Null);

            Object.DestroyImmediate(forklift);
        }

        [UnityTest]
        public IEnumerator DestroyedFollowTarget_StopsTheLoopAndReturnsItsSource()
        {
            var forklift = new GameObject("Forklift");
            var loop = new SfxLoop(LoopKey, forklift.transform);
            loop.Play();
            var source = loop.CurrentSource;

            yield return null;
            Assume.That(loop.IsPlaying, Is.True);

            Object.Destroy(forklift);
            yield return null;
            yield return null;

            Assert.That(loop.IsPlaying, Is.False);
            Assert.That(source.isPlaying, Is.False);
            Assert.That(Runtime.LiveLoopCount, Is.Zero);
            Assert.That(Runtime.FreeLoopSourceCount, Is.EqualTo(1));

            loop.Play();
            Assert.That(loop.IsPlaying, Is.False, "a loop whose target is gone should stay quiet");

            loop.FollowTarget = null;
            loop.Play();
            Assert.That(loop.IsPlaying, Is.True, "clearing the dead target should make the loop playable in 2D");
        }

        // ------------------------------------------------------------------
        // Doppler
        // ------------------------------------------------------------------

        [Test]
        public void Doppler_IsOffByDefault_OnEveryPackageSource()
        {
            var loop = AudioManager.StartLoop(LoopKey, new Vector3(1f, 0f, 0f));
            var oneShot = AudioManager.PlaySfxAt(OneShotKey, Vector3.zero);

            Assert.That(loop.CurrentSource.dopplerLevel, Is.EqualTo(0f));
            Assert.That(oneShot.dopplerLevel, Is.EqualTo(0f));
            foreach (var source in Runtime.GetComponentsInChildren<AudioSource>())
            {
                Assert.That(source.dopplerLevel, Is.EqualTo(0f), source.name);
            }
        }

        [Test]
        public void BankDoppler_AppliesToThatSoundsOneShotsAndLoops()
        {
            _bank.GetSfx(LoopKey)._dopplerLevel = 1f;

            var loop = AudioManager.StartLoop(LoopKey, new Vector3(1f, 0f, 0f));
            var oneShot = AudioManager.PlaySfxAt(LoopKey, Vector3.zero);
            var otherSound = AudioManager.PlaySfxAt(OneShotKey, Vector3.zero);

            Assert.That(loop.CurrentSource.dopplerLevel, Is.EqualTo(1f));
            Assert.That(oneShot.dopplerLevel, Is.EqualTo(1f));
            Assert.That(otherSound.dopplerLevel, Is.EqualTo(0f));
        }

        [Test]
        public void PooledVoice_DoesNotCarryDopplerIntoTheNextSound()
        {
            _bank.GetSfx(LoopKey)._dopplerLevel = 1f;

            var voices = new List<AudioSource>();
            for (int i = 0; i < OneShotVoiceCount; i++) voices.Add(AudioManager.PlaySfx(LoopKey));
            foreach (var voice in voices) voice.Stop();

            for (int i = 0; i < OneShotVoiceCount; i++)
            {
                Assert.That(AudioManager.PlaySfx(OneShotKey).dopplerLevel, Is.EqualTo(0f));
            }
        }

        [Test]
        public void LoopDoppler_OverridesTheBank_LiveAndAcrossPlays()
        {
            _bank.GetSfx(LoopKey)._dopplerLevel = 0.5f;
            var loop = new SfxLoop(LoopKey, new Vector3(1f, 0f, 0f)) { DopplerLevel = 2f };

            loop.Play();
            Assert.That(loop.CurrentSource.dopplerLevel, Is.EqualTo(2f));

            loop.DopplerLevel = 1f;
            Assert.That(loop.CurrentSource.dopplerLevel, Is.EqualTo(1f));

            loop.Stop();
            loop.Play();
            Assert.That(loop.CurrentSource.dopplerLevel, Is.EqualTo(1f));

            loop.DopplerLevel = null;
            Assert.That(loop.CurrentSource.dopplerLevel, Is.EqualTo(0.5f), "null should fall back to the bank's value");
        }

        [Test]
        public void ReusedLoopSource_DoesNotCarryAnotherLoopsDoppler()
        {
            var noisy = new SfxLoop(LoopKey) { DopplerLevel = 3f };
            noisy.Play();
            var sharedSource = noisy.CurrentSource;
            noisy.Stop();

            var quiet = new SfxLoop(LoopKey);
            quiet.Play();

            Assume.That(quiet.CurrentSource, Is.SameAs(sharedSource));
            Assert.That(sharedSource.dopplerLevel, Is.EqualTo(0f));
        }

        [Test]
        public void LoopHearingRange_SetsLinearFalloff_LiveAndAcrossPlays()
        {
            var loop = new SfxLoop(LoopKey, new Vector3(1f, 0f, 0f)) { HearingRange = new Vector2(3f, 25f) };

            loop.Play();
            Assert.That(loop.CurrentSource.rolloffMode, Is.EqualTo(AudioRolloffMode.Linear));
            Assert.That(loop.CurrentSource.minDistance, Is.EqualTo(3f));
            Assert.That(loop.CurrentSource.maxDistance, Is.EqualTo(25f));

            loop.HearingRange = new Vector2(5f, 10f);
            Assert.That(loop.CurrentSource.maxDistance, Is.EqualTo(10f));

            loop.Stop();
            loop.Play();
            Assert.That(loop.CurrentSource.minDistance, Is.EqualTo(5f));

            loop.HearingRange = null;
            Assert.That(loop.CurrentSource.rolloffMode, Is.EqualTo(AudioRolloffMode.Logarithmic));
        }

        [Test]
        public void ReusedLoopSource_DoesNotCarryAnotherLoopsHearingRange()
        {
            var fan = new SfxLoop(LoopKey, new Vector3(1f, 0f, 0f)) { HearingRange = new Vector2(3f, 25f) };
            fan.Play();
            var sharedSource = fan.CurrentSource;
            fan.Stop();

            var plain = new SfxLoop(LoopKey, new Vector3(1f, 0f, 0f));
            plain.Play();

            Assume.That(plain.CurrentSource, Is.SameAs(sharedSource));
            Assert.That(sharedSource.rolloffMode, Is.EqualTo(AudioRolloffMode.Logarithmic));
            Assert.That(sharedSource.maxDistance, Is.EqualTo(500f));
        }

        [Test]
        public void LoopMuffle_CutsHighFrequencies_LiveAndClearsAtZero()
        {
            var loop = new SfxLoop(LoopKey, new Vector3(1f, 0f, 0f));
            loop.Play();
            var filter = loop.CurrentSource.GetComponent<AudioLowPassFilter>();
            Assume.That(filter.enabled, Is.False);

            loop.Muffle = 1f;
            Assert.That(filter.enabled, Is.True);
            Assert.That(filter.cutoffFrequency, Is.EqualTo(600f).Within(1f));

            loop.Muffle = 0.5f;
            Assert.That(filter.cutoffFrequency, Is.GreaterThan(600f).And.LessThan(AudioManager.NoFilterCutoffHz));

            loop.Muffle = 0f;
            Assert.That(filter.enabled, Is.False);
        }

        [Test]
        public void LoopMuffle_AndWarp_TheLowerCutoffWins()
        {
            var loop = new SfxLoop(LoopKey) { Muffle = 1f };
            loop.Play();
            var filter = loop.CurrentSource.GetComponent<AudioLowPassFilter>();

            AudioManager.SetWarp(1f, 300f, warpNewSounds: true);
            Assert.That(filter.cutoffFrequency, Is.EqualTo(300f).Within(1f));

            AudioManager.SetWarp(1f, 5000f, warpNewSounds: true);
            Assert.That(filter.cutoffFrequency, Is.EqualTo(600f).Within(1f));

            AudioManager.ClearWarp();
            Assert.That(filter.cutoffFrequency, Is.EqualTo(600f).Within(1f), "clearing the warp should leave the muffle");
        }

        [Test]
        public void ReusedLoopSource_DoesNotCarryAnotherLoopsMuffle()
        {
            var muffled = new SfxLoop(LoopKey) { Muffle = 1f };
            muffled.Play();
            var sharedSource = muffled.CurrentSource;
            muffled.Stop();

            var clear = new SfxLoop(LoopKey);
            clear.Play();

            Assume.That(clear.CurrentSource, Is.SameAs(sharedSource));
            Assert.That(sharedSource.GetComponent<AudioLowPassFilter>().enabled, Is.False);
        }

        // ------------------------------------------------------------------
        // Pool separation
        // ------------------------------------------------------------------

        [UnityTest]
        public IEnumerator OneShotsFillingEveryVoice_NeverTakeALoopsSource()
        {
            var loop = AudioManager.StartLoop(LoopKey);
            var loopSource = loop.CurrentSource;

            for (int i = 0; i < OneShotVoiceCount * 3; i++)
            {
                Assert.That(AudioManager.PlaySfx(OneShotKey), Is.Not.SameAs(loopSource));
            }

            yield return null;

            Assert.That(loop.IsPlaying, Is.True);
            Assert.That(loopSource.isPlaying, Is.True);
            Assert.That(loopSource.clip, Is.SameAs(_loopClip));
        }

        [Test]
        public void ManyLoops_LeaveEveryOneShotVoiceFree()
        {
            var loopSources = new HashSet<AudioSource>();
            for (int i = 0; i < OneShotVoiceCount * 2; i++) loopSources.Add(AudioManager.StartLoop(LoopKey).CurrentSource);

            var oneShots = new HashSet<AudioSource>();
            for (int i = 0; i < OneShotVoiceCount; i++) oneShots.Add(AudioManager.PlaySfx(OneShotKey));

            Assert.That(loopSources.Count, Is.EqualTo(OneShotVoiceCount * 2));
            Assert.That(oneShots.Count, Is.EqualTo(OneShotVoiceCount), "a one-shot was stolen by another one-shot");
            Assert.That(oneShots.Overlaps(loopSources), Is.False);
            foreach (var voice in oneShots) Assert.That(voice.isPlaying, Is.True);
        }

        [Test]
        public void TooManyLiveLoops_WarnsOnce()
        {
            LogAssert.Expect(LogType.Warning, new Regex("looping sounds are playing at once"));

            for (int i = 0; i < 20; i++) AudioManager.StartLoop(LoopKey);

            Assert.That(Runtime.LiveLoopCount, Is.EqualTo(20));
            LogAssert.NoUnexpectedReceived();
        }

        // ------------------------------------------------------------------
        // Warp, volume and fades
        // ------------------------------------------------------------------

        [Test]
        public void Warp_ComposesWithPitch_AndNeverOverwritesIt()
        {
            var loop = AudioManager.StartLoop(LoopKey);
            loop.Pitch = 1.5f;

            AudioManager.SetWarp(0.5f, 1000f, warpNewSounds: true);
            Assert.That(loop.CurrentSource.pitch, Is.EqualTo(0.75f).Within(Tolerance));

            loop.Pitch = 2f;
            Assert.That(loop.CurrentSource.pitch, Is.EqualTo(1f).Within(Tolerance));

            AudioManager.ClearWarp();
            Assert.That(loop.CurrentSource.pitch, Is.EqualTo(2f).Within(Tolerance));
        }

        [Test]
        public void Warp_ThatSparesNewSounds_StillWarpsLoops()
        {
            AudioManager.SetWarp(0.5f, 1000f, warpNewSounds: false);
            var startedDuringWarp = AudioManager.StartLoop(LoopKey);
            AudioManager.SetWarp(0.6f, 1000f, warpNewSounds: false);

            Assert.That(startedDuringWarp.CurrentSource.pitch, Is.EqualTo(0.6f).Within(Tolerance));
            Assert.That(startedDuringWarp.CurrentSource.GetComponent<AudioLowPassFilter>().enabled, Is.True);
        }

        [Test]
        public void VolumeSliders_ReachPlayingLoops()
        {
            var loop = AudioManager.StartLoop(LoopKey, volume: 0.5f);
            Assert.That(loop.CurrentSource.volume, Is.EqualTo(0.5f).Within(Tolerance));

            AudioManager.SfxVolume = 0.5f;
            Assert.That(loop.CurrentSource.volume, Is.EqualTo(0.25f).Within(Tolerance));

            AudioManager.MasterVolume = 0.5f;
            Assert.That(loop.CurrentSource.volume, Is.EqualTo(0.125f).Within(Tolerance));

            loop.Volume = 1f;
            Assert.That(loop.CurrentSource.volume, Is.EqualTo(0.25f).Within(Tolerance));
        }

        [UnityTest]
        public IEnumerator Fades_UseUnscaledTime_AndReturnTheSourceWhenDone()
        {
            GameTime.Pause(PauseKey);

            var loop = new SfxLoop(LoopKey);
            loop.Play(fadeIn: 0.1f);
            var source = loop.CurrentSource;
            Assert.That(source.volume, Is.EqualTo(0f));

            yield return new WaitForSecondsRealtime(0.25f);
            Assert.That(source.volume, Is.EqualTo(1f).Within(Tolerance));

            loop.Stop(fadeOut: 0.1f);
            Assert.That(loop.IsPlaying, Is.False);
            Assert.That(source.isPlaying, Is.True, "the source should keep playing while it fades out");

            yield return new WaitForSecondsRealtime(0.25f);
            GameTime.Resume(PauseKey);

            Assert.That(source.isPlaying, Is.False);
            Assert.That(Runtime.FreeLoopSourceCount, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator PlayDuringFadeOut_StartsAFreshPlayWhileTheOldOneFades()
        {
            var loop = new SfxLoop(LoopKey);
            loop.Play();
            var fadingSource = loop.CurrentSource;

            loop.Stop(fadeOut: 0.1f);
            loop.Play();

            Assert.That(loop.IsPlaying, Is.True);
            Assert.That(loop.CurrentSource, Is.Not.SameAs(fadingSource));

            yield return new WaitForSecondsRealtime(0.25f);

            Assert.That(fadingSource.isPlaying, Is.False);
            Assert.That(loop.IsPlaying, Is.True, "the old fade finishing must not stop the new play");
            Assert.That(Runtime.LiveLoopCount, Is.EqualTo(1));
        }
    }
}
