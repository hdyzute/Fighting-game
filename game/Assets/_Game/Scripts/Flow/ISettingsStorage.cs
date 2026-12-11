namespace GamePK.Flow
{
    public interface ISettingsStorage
    {
        GameSettingsData Load();
        void Save(GameSettingsData settings);
    }
}
