/// <summary>
/// Хранит канонические имена сцен проекта, чтобы игровая логика не зависела от порядка сцен в Build Settings.
/// </summary>
public static class SceneNames
{
    public const string MainMenu = "MainMenu";
    public const string Game = "Game";
    public const string PhoneInterface = "PhoneInterfaceController";
    public const string PhoneGame = "PhoneGame";
    public const string CalculatorMiniGame = "CalculatorMiniGame";
    public const string HidenTaro = "HidenTaro";

    public static string NormalizeStoryFallback(string sceneName)
    {
        return string.IsNullOrWhiteSpace(sceneName) ? Game : sceneName.Trim();
    }
}
