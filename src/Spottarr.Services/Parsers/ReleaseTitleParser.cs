using System.Text.RegularExpressions;

namespace Spottarr.Services.Parsers;

/// <summary>
/// Finds the scene-style release title of a spot. Radarr and Sonarr read the name of a movie or show
/// from the start of the release title, so a fragment that lacks its name is never returned.
/// </summary>
internal static partial class ReleaseTitleParser
{
    public static string? Parse(string title, string description) =>
        ParseTitle(title) ?? ParseDescription(title, description);

    private static string? ParseTitle(string title)
    {
        var text = SpaceInReleaseTitleRegex().Replace(title, ".");

        foreach (var match in ReleaseTitleRegex().EnumerateMatches(text))
        {
            var before = text.AsSpan(0, match.Index);
            var after = text.AsSpan(match.Index + match.Length);
            var candidate = TrimFileExtension(text.Substring(match.Index, match.Length));

            if (
                IsReleaseTitle(candidate)
                && !AttributeRegex().IsMatch(before)
                && !AttributeRegex().IsMatch(after)
                && (
                    before.IsWhiteSpace()
                    || IsNameComplete(GetName(title, candidate), title, before)
                )
            )
                return candidate;
        }

        return null;
    }

    private static string? ParseDescription(string title, string description)
    {
        foreach (var match in ReleaseTitleRegex().EnumerateMatches(description))
        {
            var before = description.AsSpan(0, match.Index);
            var candidate = TrimFileExtension(description.Substring(match.Index, match.Length));

            if (!IsReleaseTitle(candidate) || HasOtherEpisode(title, candidate))
                continue;

            if (
                GetName(title, candidate) is { } name
                    ? IsNameComplete(name, title, before)
                    : SharesFirstWords(title, candidate)
            )
                return candidate;
        }

        return null;
    }

    private static bool IsReleaseTitle(string candidate)
    {
        var dot = candidate.IndexOf('.', StringComparison.Ordinal);
        return dot >= 0 && candidate.AsSpan(dot).Contains('-');
    }

    /// <summary>
    /// Gets the part before the first attribute, or null when the candidate has no attributes.
    /// </summary>
    private static string? GetName(string title, string candidate)
    {
        var attribute = AttributeRegex().Match(candidate);

        // The name itself can be a year, e.g. "1917.2019.1080p.WEB-DL".
        if (attribute is { Success: true, Index: 0 } && SharesFirstWords(title, attribute.Value))
            attribute = attribute.NextMatch();

        return attribute.Success ? candidate[..attribute.Index].TrimEnd('.', '-', '(', '[') : null;
    }

    /// <summary>
    /// A single word that follows other words is the end of a longer name, e.g. "The Movie.2026.1080p".
    /// A number is only a name when the spot title starts with it, otherwise it is an episode or an audio format.
    /// </summary>
    private static bool IsNameComplete(string? name, string title, ReadOnlySpan<char> before)
    {
        if (string.IsNullOrEmpty(name))
            return false;

        if (SharesFirstWords(title, name))
            return true;

        if (!name.Any(char.IsLetter))
            return false;

        var previous = before.TrimEnd(' ');
        return previous.IsEmpty
            || !char.IsLetterOrDigit(previous[^1])
            || name.IndexOf('.', StringComparison.Ordinal) > 1;
    }

    private static bool HasOtherEpisode(string title, string candidate)
    {
        var (_, seasons, episodes) = YearEpisodeSeasonParser.Parse(title, string.Empty);
        var (_, otherSeasons, otherEpisodes) = YearEpisodeSeasonParser.Parse(
            candidate,
            string.Empty
        );

        return IsOutside(otherSeasons, seasons) || IsOutside(otherEpisodes, episodes);
    }

    private static bool IsOutside(HashSet<int> values, HashSet<int> range) =>
        values.Count > 0
        && range.Count > 0
        && !values.Any(v => v >= range.Min() && v <= range.Max());

    private static bool SharesFirstWords(string left, string right) =>
        WordRegex()
            .Matches(left)
            .Zip(WordRegex().Matches(right), (l, r) => (Left: l.Value, Right: r.Value))
            .Take(2)
            .Select(w => string.Equals(w.Left, w.Right, StringComparison.OrdinalIgnoreCase))
            .DefaultIfEmpty(false)
            .All(equal => equal);

    private static string TrimFileExtension(string candidate) =>
        FileExtensionRegex().Replace(candidate, string.Empty);

    [GeneratedRegex(
        @"(?<![\w/@.'’-])(?!(?:www|alt\.binaries|a\.b)\.)(?>(?:[\w+]+(?:['’][\w+]+)*|\([\w+]+\)|\[[\w+]+\]|&)(?:[.-]{1,3}(?:[\w+]+(?:['’][\w+]+)*|\([\w+]+\)|\[[\w+]+\]|&))*)",
        RegexOptions.IgnoreCase
    )]
    private static partial Regex ReleaseTitleRegex();

    [GeneratedRegex(@"(?<=\w)\. +(?=\w+\.\w)")]
    private static partial Regex SpaceInReleaseTitleRegex();

    [GeneratedRegex(
        @"(?<![a-z0-9])(?:(?:19|20)\d{2}|s\d{1,3}(?:e\d{1,4})*|e\d{2,4}|\d{1,2}x\d{2,3}|\d{3,4}[ip]|[xh]\.?26[45]|hevc|avc|xvid|divx|web|web-?(?:dl|rip)|dl|blu-?ray|b[dr]-?(?:rip|remux)|dvd-?(?:rip|scr|r|[59])?|hd-?(?:tv|rip|cam|ts)|pdtv|uhd|remux|cam|telesync|pal|ntsc|hdr(?:10\+?)?|dv|dts|truehd|atmos|e?ac-?3|aac|ddp?\+?(?:\d(?:\.\d)?)?|nl-?subs?)(?![a-z0-9])",
        RegexOptions.IgnoreCase
    )]
    private static partial Regex AttributeRegex();

    [GeneratedRegex(@"[\p{L}\p{N}]+")]
    private static partial Regex WordRegex();

    [GeneratedRegex(
        @"\.(?:(?:mkv|avi|mp4|rar|nfo)$|(?:nzb|par2|vol\d+\+\d+)(?![a-z0-9]).*)",
        RegexOptions.IgnoreCase
    )]
    private static partial Regex FileExtensionRegex();
}
