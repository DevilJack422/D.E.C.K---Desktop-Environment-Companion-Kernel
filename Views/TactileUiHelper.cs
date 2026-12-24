using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using DECK.Constants;

namespace DECK.Views
{
    public static class TactileUiHelper
    {
        public static void HighlightButtonByTag(Panel container, string activeTag)
        {
            if (container is null) return;

            foreach (object? child in container.Children)
            {
                if (child is Button btn)
                {
                    bool isActive = string.Equals(btn.Tag?.ToString(), activeTag, StringComparison.OrdinalIgnoreCase);
                    string styleKey = isActive
                        ? AppConstants.Themes.TactileButtonActiveStyleKey
                        : AppConstants.Themes.TactileButtonStyleKey;

                    btn.SetResourceReference(FrameworkElement.StyleProperty, styleKey);
                } 
            }
        }
    }
}