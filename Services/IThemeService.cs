using DECK.Models;

namespace DECK.Services
{
    public interface IThemeService
    {
        ThemeType CurrentTheme { get; }
        void ApplyTheme(ThemeType theme);        
    }
}