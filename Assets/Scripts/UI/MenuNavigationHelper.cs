namespace StickmanBeatEmUp.UI
{
    /// <summary>
    /// Bảng luật điều hướng quay lại (Back) và kiểm tra chuyển màn tách từ UIManager theo SRP.
    /// </summary>
    public static class MenuNavigationHelper
    {
        public static MainMenuScreen ResolveBackScreen(MainMenuScreen current, bool hasModeSelectPanel)
        {
            switch (current)
            {
                case MainMenuScreen.ModeSelect:
                case MainMenuScreen.Instructions:
                    return MainMenuScreen.MainMenu;
                case MainMenuScreen.Shop:
                case MainMenuScreen.CharacterSelect:
                    return hasModeSelectPanel ? MainMenuScreen.ModeSelect : MainMenuScreen.MainMenu;
                case MainMenuScreen.WorldSelect:
                    return MainMenuScreen.CharacterSelect;
                case MainMenuScreen.StageSelect:
                    return MainMenuScreen.WorldSelect;
                default:
                    return MainMenuScreen.MainMenu;
            }
        }

        public static bool CanNavigateBack(MainMenuScreen current)
        {
            return current != MainMenuScreen.MainMenu;
        }
    }
}
