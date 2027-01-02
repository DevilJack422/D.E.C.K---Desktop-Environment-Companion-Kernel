using System.Net.Http;
using System.Net.Http.Json;
using System.Runtime.Serialization;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using DECK.Constants;
using DECK.Models;

namespace DECK.Services
{
    public sealed class LyricsService : DisposableServiceBase, ILyricsService
    {
        private sealed record LrclibResponse(
            [property: JsonPropertyName("syncedLyrics")] string? SyncedLyrics,
            [property: JsonPropertyName("plainLyrics")] string? PlainLyrics
        );

        private readonly HttpClient _httpClient;

        private static readonly Regex LrcLineRegex = new(
            @"\[(?<min>\d{1,3}):(?<sec>\d{2})(?:[\.:](?<frac>\d{1,3}))?\](?<text>.*)",
            RegexOptions.Compiled);
        private static readonly Regex NoiseTagRegex = new(
            @"(\(|\[)[^)\]]*\b(official|music\s*video|lyric\s*video|lyrics|mv|audio|visualizer|hd|4k|hq|vietsub|remastered|remaster|live)\b[^)\]]*(\)|\])",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly Regex TrailingNoiseRegex = new(
            @"\s*-\s*(topic|remastered(\s+\d{4})?|official)\b.*$",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly LyricsResult NotFound = new(
            Found: false,
            IsSynced: false,
            Lines: Array.Empty<LyricLine>(),
            StatusMessage: AppConstants.Music.LyricsNotFoundOrOfflineMessage
        );

        private const int MilisecondDigitCount = 3;
        private const string InstrumentalNoteSysmbol = "♪";

        private string _cachedKey = string.Empty;
        private LyricsResult? _cachedResult;

        public LyricsService()
        {
            _httpClient = new HttpClient
            {
                Timeout = TimeSpan.FromSeconds(AppConstants.Music.LyricsHttpTimeoutSecond)
            };
            _httpClient.DefaultRequestHeaders.UserAgent.ParseAdd(AppConstants.Music.LyricsUserAgent);
        }

        public async Task<LyricsResult> GetLyricsAsync(string title, string artist, CancellationToken cancellationToken = default)
        {
            string cleanTitle = title?.Trim() ?? string.Empty;
            string cleanArtist = artist?.Trim() ?? string.Empty;

            if (string.IsNullOrWhiteSpace(cleanTitle) || cleanTitle == AppConstants.Music.NoMediaTitle)
                return NotFound;

            string key = $"{cleanTitle}|{cleanArtist}";
            if (_cachedResult is { Found: true } &&
                string.Equals(key, _cachedKey, StringComparison.OrdinalIgnoreCase))
            {
                return _cachedResult;
            }

            try
            {
                LyricsResult result = await TryGetExactAsync(cleanTitle, cleanArtist, cancellationToken);

                if (!result.Found)
                {
                    string sanitizedTitle = SanitizeTitle(cleanTitle);
                    string primaryArtist = SanitizeArtist(cleanArtist);

                    string searchUrl = sanitizedTitle.Contains(" - ")
                        ? $"{AppConstants.Music.LyricsSearchApiUrl}?q={Uri.EscapeDataString(sanitizedTitle)}"
                        : $"{AppConstants.Music.LyricsSearchApiUrl}?track_name={Uri.EscapeDataString(sanitizedTitle)}&artist_name={Uri.EscapeDataString(primaryArtist)}";

                    result = await TrySearchBestMatchAsync(searchUrl, cancellationToken);

                    if (!result.Found && !sanitizedTitle.Contains(" - "))
                    {
                        string fallbackQuery = $"{sanitizedTitle} {primaryArtist}".Trim();
                        string fallbackUrl = $"{AppConstants.Music.LyricsSearchApiUrl}?q={Uri.EscapeDataString(fallbackQuery)}";

                        result = await TrySearchBestMatchAsync(fallbackUrl, cancellationToken);
                    }
                }

                if (result.Found)
                {
                    _cachedKey = key;
                    _cachedResult = result;
                }

                return result;
            }
            catch (Exception)
            {
                return NotFound;
            }
        }

        protected override void OnDisposeManaged()
        {
            _httpClient.Dispose();
            base.OnDisposeManaged();
        }

        private static List<LyricLine> ParseLrc(string lrcContent)
        {
            var list = new List<LyricLine>();

            foreach (var rawLine in lrcContent.Split('\n'))
            {
                Match match = LrcLineRegex.Match(rawLine.Trim());
                if (!match.Success) continue;

                int min = int.Parse(match.Groups["min"].Value);
                int sec = int.Parse(match.Groups["sec"].Value);

                string fracStr = match.Groups["frac"].Value;
                string text = match.Groups["text"].Value.Trim();

                int ms = string.IsNullOrWhiteSpace(fracStr)
                    ? 0
                    : int.Parse(fracStr.PadRight(MilisecondDigitCount, '0').Substring(0, MilisecondDigitCount));

                if (string.IsNullOrWhiteSpace(text))
                    text = InstrumentalNoteSysmbol;

                list.Add(new LyricLine
                {
                    TimeStamp = new TimeSpan(0, 0, min, sec, ms),
                    Text = text
                });
            }

            return list.OrderBy(x => x.TimeStamp).ToList();
        }

        private static string BuildRequestUrl(string title, string artist) =>
            $"{AppConstants.Music.LyricsApiBaseUrl}?track_name={Uri.EscapeDataString(title)}&artist_name={Uri.EscapeDataString(artist)}";

        private static LyricsResult BuildLyricsResult(LrclibResponse? dto)
        {
            if (dto is null) return NotFound;

            if (!string.IsNullOrWhiteSpace(dto.SyncedLyrics))
            {
                List<LyricLine> syncedLines = ParseLrc(dto.SyncedLyrics);
                if (syncedLines.Count > 0)
                    return new LyricsResult(true, true, syncedLines, "LRC SYNCED");
            }

            if (!string.IsNullOrWhiteSpace(dto.PlainLyrics))
            {
                List<LyricLine> plainLines = ParsePlainLyrics(dto.PlainLyrics);
                if (plainLines.Count > 0)
                    return new LyricsResult(true, false, plainLines, "PLAIN LYRICS");
            }

            return NotFound;
        }

        private static List<LyricLine> ParsePlainLyrics(string plainContent) =>
            plainContent
                .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(line => new LyricLine { TimeStamp = TimeSpan.Zero, Text = line })
                .ToList();

        private async Task<LyricsResult> TryGetExactAsync(string title, string artist, CancellationToken token)
        {
            string url = BuildRequestUrl(title, artist);
            using var response = await _httpClient.GetAsync(url, token);
            if (!response.IsSuccessStatusCode) return NotFound;

            var dto = await response.Content.ReadFromJsonAsync<LrclibResponse>(token);
            return BuildLyricsResult(dto);
        }

        private async Task<LyricsResult> TrySearchBestMatchAsync(string searchUrl, CancellationToken token)
        {
            using var response = await _httpClient.GetAsync(searchUrl, token);
            if (!response.IsSuccessStatusCode) return NotFound;

            var items = await response.Content.ReadFromJsonAsync<LrclibResponse[]>(token);
            if (items is null || items.Length == 0) return NotFound;

            LrclibResponse? best = items.FirstOrDefault(x => !string.IsNullOrWhiteSpace(x.SyncedLyrics)) 
                ?? items.FirstOrDefault(x => !string.IsNullOrWhiteSpace(x.PlainLyrics));

            return BuildLyricsResult(best);
        }

        private static string SanitizeTitle(string rawTitle)
        {
            string cleaned = NoiseTagRegex.Replace(rawTitle, string.Empty);
            cleaned = TrailingNoiseRegex.Replace(cleaned, string.Empty);
            return cleaned.Trim();
        }

        private static string SanitizeArtist(string rawArtist)
        {
            if (rawArtist == "UNKNOWN ARTIST") return string.Empty;
            
            string cleand = TrailingNoiseRegex.Replace(rawArtist, string.Empty);
            if (cleand.EndsWith(" Official", StringComparison.OrdinalIgnoreCase))
                cleand = cleand[..^9];

            int commaIdx = cleand.IndexOf(',');
            if (commaIdx > 0)
                cleand = cleand[..commaIdx];

            return cleand.Trim();
        }
    }
}