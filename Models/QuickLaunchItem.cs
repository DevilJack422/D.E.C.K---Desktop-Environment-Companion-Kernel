namespace DECK.Models
{
    public sealed class QuickLaunchItem
    {
        public string Id { get; set; } = Guid.NewGuid().ToString("N");
        public string DisplayName { get; set; } = string.Empty;
        public string TargetPath { get; set; } = string.Empty;
        public QuickLaunchItemType ItemType { get; set; } = QuickLaunchItemType.App; 
    }
}