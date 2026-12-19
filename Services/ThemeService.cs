using System.Windows;
using DECK.Constants;
using DECK.Models;

namespace DECK.Services
{
    public class ThemeService : IThemeService
    {
        public ThemeType CurrentTheme => _currentTheme;
        public event EventHandler<ThemeType>? ThemeChanged;

        private ThemeType _currentTheme = ThemeType.MidnightLavender;

        public void ApplyTheme(ThemeType theme)
        {
            var app = Application.Current;
            if (app is null) return;
            if (!app.Dispatcher.CheckAccess())
            {
                app.Dispatcher.Invoke(() => ApplyTheme(theme));
                return;
            }

            string uriString = ResolveTheme(theme);

            ResourceDictionary newDict = new ResourceDictionary
            {
                Source = new Uri(uriString, UriKind.Absolute)
            };

            IList<ResourceDictionary> merge = app.Resources.MergedDictionaries;
            if (merge.Count > AppConstants.Themes.ThemeDictionaryIndex)
                merge[AppConstants.Themes.ThemeDictionaryIndex] = newDict;
            else
                merge.Insert(0, newDict);

            _currentTheme = theme;
            ThemeChanged?.Invoke(this, theme);
        }

        private static string ResolveTheme(ThemeType theme) => theme switch
        {
            ThemeType.CyberMint  => AppConstants.Themes.CyberMintUri,
            ThemeType.SolarAmber => AppConstants.Themes.SolarAmberUri,
            _                    => AppConstants.Themes.MidnightLavenderUri
        };
    }
}