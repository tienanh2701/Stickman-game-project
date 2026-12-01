using System;
using System.Collections.Generic;
using StickmanBeatEmUp.CorePure.Interfaces;

namespace StickmanBeatEmUp.Tests.CoreUnit.TV2.TestDoubles
{
    /// <summary>
    /// Test Double thuần C# cho IAudioService dùng để kiểm thử tương tác âm thanh mà không cần Unity AudioSource.
    /// </summary>
    public sealed class FakeAudioService : IAudioService
    {
        private readonly List<string> playedBgmTracks = new List<string>();
        private readonly List<string> playedSfxIds = new List<string>();

        public float MasterVolume { get; private set; } = 1f;
        public bool IsMuted { get; private set; }
        public string ActiveBgmTrack { get; private set; } = string.Empty;
        public int StopBgmCallCount { get; private set; }

        public IReadOnlyList<string> PlayedBgmTracks => playedBgmTracks;
        public IReadOnlyList<string> PlayedSfxIds => playedSfxIds;

        public void PlayBgm(string trackId)
        {
            if (string.IsNullOrWhiteSpace(trackId)) return;
            ActiveBgmTrack = trackId.Trim();
            playedBgmTracks.Add(ActiveBgmTrack);
        }

        public void StopBgm()
        {
            StopBgmCallCount++;
            ActiveBgmTrack = string.Empty;
        }

        public void PlaySfx(string sfxId)
        {
            if (string.IsNullOrWhiteSpace(sfxId)) return;
            playedSfxIds.Add(sfxId.Trim());
        }

        public void SetMasterVolume(float volume)
        {
            if (float.IsNaN(volume) || float.IsInfinity(volume))
            {
                MasterVolume = 0f;
                return;
            }
            MasterVolume = Math.Max(0f, Math.Min(1f, volume));
        }

        public void SetMuted(bool muted)
        {
            IsMuted = muted;
        }
    }
}
