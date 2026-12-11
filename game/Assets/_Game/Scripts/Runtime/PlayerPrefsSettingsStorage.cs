using GamePK.Flow;
using UnityEngine;

namespace GamePK.Runtime
{
    public sealed class PlayerPrefsSettingsStorage : ISettingsStorage
    {
        private const string MasterKey = "GamePK.MasterVolume";
        private const string SfxKey = "GamePK.SfxVolume";
        private const string VoiceKey = "GamePK.VoiceVolume";
        private const string ShakeKey = "GamePK.ScreenShake";
        private const string FullscreenKey = "GamePK.Fullscreen";

        public GameSettingsData Load()
        {
            int master = PlayerPrefs.GetInt(MasterKey, GameSettingsData.MaxVolume);
            int sfx = PlayerPrefs.GetInt(SfxKey, GameSettingsData.MaxVolume);
            int voice = PlayerPrefs.GetInt(VoiceKey, GameSettingsData.MaxVolume);
            bool shake = PlayerPrefs.GetInt(ShakeKey, 1) != 0;
            bool fullscreen = PlayerPrefs.GetInt(FullscreenKey, Screen.fullScreen ? 1 : 0) != 0;

            return new GameSettingsData(master, sfx, voice, shake, fullscreen);
        }

        public void Save(GameSettingsData settings)
        {
            if (settings == null)
            {
                return;
            }

            settings.Clamp();
            PlayerPrefs.SetInt(MasterKey, settings.MasterVolume);
            PlayerPrefs.SetInt(SfxKey, settings.SfxVolume);
            PlayerPrefs.SetInt(VoiceKey, settings.VoiceVolume);
            PlayerPrefs.SetInt(ShakeKey, settings.ScreenShake ? 1 : 0);
            PlayerPrefs.SetInt(FullscreenKey, settings.Fullscreen ? 1 : 0);
            PlayerPrefs.Save();
        }
    }
}
