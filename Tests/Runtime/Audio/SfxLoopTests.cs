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

        [UnityTest]
        public IEnumerator OneShotsFillingEveryVoice_NeverTakeALoopsSource()
        {
            var loop = AudioManager.StartLoop(LoopKey);
            var loopSource = loop.Source;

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
            for (int i = 0; i < OneShotVoiceCount * 2; i++) loopSources.Add(AudioManager.StartLoop(LoopKey).Source);

            var oneShots = new HashSet<AudioSource>();
            for (int i = 0; i < OneShotVoiceCount; i++) oneShots.Add(AudioManager.PlaySfx(OneShotKey));

            Assert.That(loopSources.Count, Is.EqualTo(OneShotVoiceCount * 2));
            Assert.That(oneShots.Count, Is.EqualTo(OneShotVoiceCount), "a one-shot was stolen by another one-shot");
            Assert.That(oneShots.Overlaps(loopSources), Is.False);
            foreach (var voice in oneShots) Assert.That(voice.isPlaying, Is.True);
        }

        [Test]
        public void StaleHandle_CannotTouchTheLoopThatReusedItsSource()
        {
            var stale = AudioManager.StartLoop(LoopKey);
            var sharedSource = stale.Source;
            stale.Stop();

            var current = AudioManager.StartLoop(LoopKey);
            Assume.That(current.Source, Is.SameAs(sharedSource), "the stopped loop's source should be reused");

            stale.Pitch = 2.5f;
            stale.Volume = 0f;
            stale.Stop(fadeOut: 1f);

            Assert.That(stale.IsPlaying, Is.False);
            Assert.That(current.IsPlaying, Is.True);
            Assert.That(sharedSource.isPlaying, Is.True);
            Assert.That(sharedSource.pitch, Is.EqualTo(1f).Within(Tolerance));
            Assert.That(sharedSource.volume, Is.EqualTo(1f).Within(Tolerance));
        }

        [UnityTest]
        public IEnumerator DestroyedFollowTarget_StopsTheLoopAndReturnsItsSource()
        {
            var forklift = new GameObject("Forklift");
            var loop = AudioManager.StartLoop(LoopKey, forklift.transform);
            var source = loop.Source;

            yield return null;
            Assume.That(loop.IsPlaying, Is.True);

            Object.Destroy(forklift);
            yield return null;
            yield return null;

            Assert.That(loop.IsPlaying, Is.False);
            Assert.That(source.isPlaying, Is.False);
            Assert.That(Runtime.LiveLoopCount, Is.Zero);
            Assert.That(Runtime.FreeLoopSourceCount, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator FollowTarget_PositionsALoopIn3D_AndNoTargetPlaysIn2D()
        {
            var forklift = new GameObject("Forklift");
            forklift.transform.position = new Vector3(3f, 0f, 0f);

            var followed = AudioManager.StartLoop(LoopKey, forklift.transform);
            var flat = AudioManager.StartLoop(LoopKey);

            Assert.That(followed.Source.spatialBlend, Is.EqualTo(1f));
            Assert.That(followed.Source.transform.position, Is.EqualTo(forklift.transform.position));
            Assert.That(flat.Source.spatialBlend, Is.EqualTo(0f));

            forklift.transform.position = new Vector3(5f, 1f, -2f);
            yield return null;

            Assert.That(followed.Source.transform.position, Is.EqualTo(forklift.transform.position));
            Assert.That(followed.Source.transform.parent, Is.SameAs(Runtime.transform));

            Object.Destroy(forklift);
        }

        [Test]
        public void Warp_ComposesWithPitch_AndNeverOverwritesIt()
        {
            var loop = AudioManager.StartLoop(LoopKey);
            loop.Pitch = 1.5f;

            AudioManager.SetWarp(0.5f, 1000f, warpNewSounds: true);
            Assert.That(loop.Source.pitch, Is.EqualTo(0.75f).Within(Tolerance));

            loop.Pitch = 2f;
            Assert.That(loop.Source.pitch, Is.EqualTo(1f).Within(Tolerance));

            AudioManager.ClearWarp();
            Assert.That(loop.Source.pitch, Is.EqualTo(2f).Within(Tolerance));
            Assert.That(loop.Pitch, Is.EqualTo(2f));
        }

        [Test]
        public void Warp_ThatSparesNewSounds_StillWarpsLoops()
        {
            AudioManager.SetWarp(0.5f, 1000f, warpNewSounds: false);
            var startedDuringWarp = AudioManager.StartLoop(LoopKey);
            AudioManager.SetWarp(0.6f, 1000f, warpNewSounds: false);

            Assert.That(startedDuringWarp.Source.pitch, Is.EqualTo(0.6f).Within(Tolerance));
            Assert.That(startedDuringWarp.Source.GetComponent<AudioLowPassFilter>().enabled, Is.True);
        }

        [Test]
        public void VolumeSliders_ReachPlayingLoops()
        {
            var loop = AudioManager.StartLoop(LoopKey, volume: 0.5f);
            Assert.That(loop.Source.volume, Is.EqualTo(0.5f).Within(Tolerance));

            AudioManager.SfxVolume = 0.5f;
            Assert.That(loop.Source.volume, Is.EqualTo(0.25f).Within(Tolerance));

            AudioManager.MasterVolume = 0.5f;
            Assert.That(loop.Source.volume, Is.EqualTo(0.125f).Within(Tolerance));

            loop.Volume = 1f;
            Assert.That(loop.Source.volume, Is.EqualTo(0.25f).Within(Tolerance));
        }

        [UnityTest]
        public IEnumerator Fades_UseUnscaledTime_AndReturnTheSourceWhenDone()
        {
            GameTime.Pause(PauseKey);

            var loop = AudioManager.StartLoop(LoopKey, fadeIn: 0.1f);
            var source = loop.Source;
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

        [Test]
        public void TooManyLiveLoops_WarnsOnce()
        {
            LogAssert.Expect(LogType.Warning, new Regex("looping sounds are playing at once"));

            for (int i = 0; i < 20; i++) AudioManager.StartLoop(LoopKey);

            Assert.That(Runtime.LiveLoopCount, Is.EqualTo(20));
            LogAssert.NoUnexpectedReceived();
        }
    }
}
