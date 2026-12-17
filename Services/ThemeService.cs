using System.Windows;
using DECK.Constants;
using DECK.Models;

namespace DECK.Services
{
    public sealed class ThemeService : IThemeService
    {
        public ThemeType CurrentTheme { get; private set; }
        
        public void ApplyTheme(ThemeType theme)
        {
            var app = System.Windows.Application.Current;
            if (app is null) return;

            string themePath = string.Format(AppConstants.Configurations.ThemePathFormat, theme);

            void UpdateDictionaries()
            {
                var newDict = new ResourceDictionary { Source = new Uri(themePath, UriKind.Relative) };
                var mergeDict = app.Resources.MergedDictionaries;

                if (mergeDict.Count > 0)
                    mergeDict[0] = newDict;
                else 
                    mergeDict.Add(newDict);

                CurrentTheme = theme;
            }

            if (app.Dispatcher.CheckAccess())
                UpdateDictionaries();
            else
                app.Dispatcher.Invoke(UpdateDictionaries);
        }
    }
}