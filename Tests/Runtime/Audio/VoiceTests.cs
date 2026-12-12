using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Essential.Audio.Tests
{
    public sealed class VoiceTests
    {
        const string FirstKey = "First";
        const string SecondKey = "Second";
        const string ThirdKey = "Third";
        const float LineSeconds = 2f;
        static readonly object PauseKey = new object();

        AudioBank _originalBank;
        AudioBank _bank;
        AudioClip[] _clips;

        static AudioRuntime Runtime => AudioRuntime.Existing;

        [SetUp]
        public void BuildFixtureBank()
        {
            _originalBank = AudioManager.Bank;

            _clips = new[] { CreateTone(FirstKey), CreateTone(SecondKey), CreateTone(ThirdKey) };

            _bank = ScriptableObject.CreateInstance<AudioBank>();
            _bank._voice = new[]
            {
                new AudioEntry
                {
                    _key = FirstKey,
                    _clips = new[] { _clips[0] },
                    _cues = new[] { new VoiceCue(0f, "Captain", "Get to the ship!") }
                },
                new AudioEntry { _key = SecondKey, _clips = new[] { _clips[1] } },
                new AudioEntry { _key = ThirdKey, _clips = new[] { _clips[2] } },
            };
            _bank._speakers = new[] { new SpeakerStyle("Captain", new Color(0.2f, 0.8f, 0.8f, 0f)) };
            _bank.InvalidateLookups();

            AudioManager.Bank = _bank;
        }

        [UnityTearDown]
        public IEnumerator DestroyRuntime()
        {
            GameTime.Resume(PauseKey);
            AudioManager.StopVoice();

            if (Runtime != null) Object.Destroy(Runtime.gameObject);
            yield return null;

            AudioManager.Bank = _originalBank;
            Object.Destroy(_bank);
            foreach (var clip in _clips) Object.Destroy(clip);
        }

        static AudioClip CreateTone(string name)
        {
            const int sampleRate = 44100;
            int sampleCount = Mathf.RoundToInt(sampleRate * LineSeconds);
            var samples = new float[sampleCount];
            for (int i = 0; i < sampleCount; i++) samples[i] = 0.1f * Mathf.Sin(2f * Mathf.PI * 220f * i / sampleRate);

            var clip = AudioClip.Create(name, sampleCount, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        // ------------------------------------------------------------------
        // Cues
        // ------------------------------------------------------------------

        [Test]
        public void CueIndexAt_CoversEdges()
        {
            var entry = new AudioEntry
            {
                _cues = new[] { new VoiceCue(1f, null, "a"), new VoiceCue(3f, null, "b") }
            };

            Assert.That(entry.CueIndexAt(0.5f), Is.EqualTo(-1), "before the first cue");
            Assert.That(entry.CueIndexAt(1f), Is.EqualTo(0), "exactly on the first cue");
            Assert.That(entry.CueIndexAt(2.9f), Is.EqualTo(0), "between cues");
            Assert.That(entry.CueIndexAt(3f), Is.EqualTo(1), "exactly on the last cue");
            Assert.That(entry.CueIndexAt(100f), Is.EqualTo(1), "past the end");
        }

        [Test]
        public void CueIndexAt_IsMinusOneWithoutCues()
        {
            Assert.That(new AudioEntry().CueIndexAt(1f), Is.EqualTo(-1));
        }

        [Test]
        public void SpeakerColor_IsAlwaysOpaque()
        {
            Assert.That(_bank.TryGetSpeakerColor("Captain", out var color), Is.True);
            Assert.That(color.a, Is.EqualTo(1f));
            Assert.That(color.g, Is.EqualTo(0.8f).Within(1e-4f));

            Assert.That(_bank.TryGetSpeakerColor("Nobody", out _), Is.False);
        }

        // ------------------------------------------------------------------
        // Queue
        // ------------------------------------------------------------------

        [UnityTest]
        public IEnumerator Lines_PlayInOrder_AndDuplicatesAreIgnored()
        {
            Assert.That(AudioManager.PlayVoice(FirstKey), Is.True);
            Assert.That(AudioManager.PlayVoice(SecondKey), Is.True);
            Assert.That(AudioManager.PlayVoice(FirstKey), Is.False, "already playing");
            Assert.That(AudioManager.PlayVoice(SecondKey), Is.False, "already queued");
            yield return null;

            Assert.That(AudioManager.CurrentVoice.Key, Is.EqualTo(FirstKey));
            Assert.That(AudioManager.VoiceQueueCount, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator Skip_MovesToTheNextLine()
        {
            AudioManager.PlayVoice(FirstKey);
            AudioManager.PlayVoice(SecondKey);
            yield return null;

            AudioManager.SkipVoice();
            yield return null;

            Assert.That(AudioManager.CurrentVoice.Key, Is.EqualTo(SecondKey));
            Assert.That(AudioManager.VoiceQueueCount, Is.EqualTo(0));
        }

        [UnityTest]
        public IEnumerator Stop_ClearsTheQueue()
        {
            var emptied = 0;
            void CountEmptied() => emptied++;
            AudioManager.VoiceQueueEmptied += CountEmptied;

            AudioManager.PlayVoice(FirstKey);
            AudioManager.PlayVoice(SecondKey);
            AudioManager.PlayVoice(ThirdKey);
            yield return null;

            AudioManager.StopVoice();
            AudioManager.VoiceQueueEmptied -= CountEmptied;

            Assert.That(AudioManager.IsVoicePlaying, Is.False);
            Assert.That(AudioManager.VoiceQueueCount, Is.EqualTo(0));
            Assert.That(emptied, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator FirstCue_ShowsWhenTheLineStarts()
        {
            VoiceCue? last = null;
            void Remember(VoiceCue? cue) => last = cue;
            AudioManager.VoiceCueChanged += Remember;

            AudioManager.PlayVoice(FirstKey);
            yield return null;
            yield return null;

            AudioManager.VoiceCueChanged -= Remember;

            Assert.That(AudioManager.CurrentVoiceCue.HasValue, Is.True);
            Assert.That(AudioManager.CurrentVoiceCue.Value.Text, Is.EqualTo("Get to the ship!"));
            Assert.That(last.HasValue && last.Value.Speaker == "Captain", Is.True);
        }

        [UnityTest]
        public IEnumerator PausingTheGame_HoldsTheLine()
        {
            AudioManager.PlayVoice(FirstKey);
            AudioManager.PlayVoice(SecondKey);
            yield return null;

            GameTime.Pause(PauseKey);
            yield return null;
            var pausedAt = AudioManager.CurrentVoiceTime;

            for (int i = 0; i < 10; i++) yield return null;

            Assert.That(AudioManager.IsVoicePlaying, Is.True, "a paused line is still the current line");
            Assert.That(AudioManager.CurrentVoice.Key, Is.EqualTo(FirstKey), "pausing must not count as the line ending");
            Assert.That(AudioManager.CurrentVoiceTime, Is.EqualTo(pausedAt).Within(1e-3f));

            GameTime.Resume(PauseKey);
        }
    }
}
