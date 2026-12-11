namespace GamePK.Flow
{
    public sealed class GameSettingsData
    {
        public const int MinVolume = 0;
        public const int MaxVolume = 10;

        public int MasterVolume { get; set; } = MaxVolume;
        public int SfxVolume { get; set; } = MaxVolume;
        public int VoiceVolume { get; set; } = MaxVolume;
        public bool ScreenShake { get; set; } = true;
        public bool Fullscreen { get; set; }

        public GameSettingsData()
        {
        }

        public GameSettingsData(
            int masterVolume,
            int sfxVolume,
            int voiceVolume,
            bool screenShake,
            bool fullscreen)
        {
            MasterVolume = ClampVolume(masterVolume);
            SfxVolume = ClampVolume(sfxVolume);
            VoiceVolume = ClampVolume(voiceVolume);
            ScreenShake = screenShake;
            Fullscreen = fullscreen;
        }

        public void Clamp()
        {
            MasterVolume = ClampVolume(MasterVolume);
            SfxVolume = ClampVolume(SfxVolume);
            VoiceVolume = ClampVolume(VoiceVolume);
        }

        public GameSettingsData Clone()
        {
            return new GameSettingsData(
                MasterVolume,
                SfxVolume,
                VoiceVolume,
                ScreenShake,
                Fullscreen);
        }

        public static int ClampVolume(int value)
        {
            if (value < MinVolume)
            {
                return MinVolume;
            }

            if (value > MaxVolume)
            {
                return MaxVolume;
            }

            return value;
        }
    }
}
