using DECK.Models;

namespace DECK.Services
{
    public interface IThemeService
    {
        public ThemeType CurrentTheme { get; }
        public event EventHandler<ThemeType>? ThemeChanged;      
        public void ApplyTheme(ThemeType theme);  
    }
}