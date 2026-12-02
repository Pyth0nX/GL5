using System.Text;
using System.Text.RegularExpressions;

public static class PlayerNameService
{
    public const string DefaultPlayerName = "Luna";
    public const string PlaceholderToken = "{playerName}";
    public const int MaxNameLength = 20;

    private static readonly Regex LegacyNameRegex =
        new Regex(@"\bLuna\b", RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex RichTextTagStripRegex =
        new Regex(@"<[^>]*>", RegexOptions.Compiled);

    public static string GetActivePlayerName()
    {
        if (GameManager.Instance != null)
        {
            string storedName = GameManager.Instance.GetPlayerName();
            if (!string.IsNullOrWhiteSpace(storedName))
            {
                return storedName;
            }
        }

        return DefaultPlayerName;
    }

    public static string SanitizeName(string rawName)
    {
        string cleaned = CleanRawName(rawName);
        return string.IsNullOrEmpty(cleaned) ? DefaultPlayerName : cleaned;
    }

    public static bool TryCleanUserInput(string rawName, out string cleanedName)
    {
        cleanedName = CleanRawName(rawName);
        return !string.IsNullOrEmpty(cleanedName);
    }

    public static string FormatText(string text)
    {
        return FormatText(text, GetActivePlayerName());
    }

    public static string FormatText(string text, string playerName)
    {
        if (string.IsNullOrEmpty(text))
        {
            return text;
        }

        string resolvedName = SanitizeName(playerName);
        string result = text;

        if (result.IndexOf(PlaceholderToken, System.StringComparison.Ordinal) >= 0)
        {
            result = result.Replace(PlaceholderToken, resolvedName);
        }

        if (!string.Equals(resolvedName, DefaultPlayerName, System.StringComparison.Ordinal) &&
            result.IndexOf(DefaultPlayerName, System.StringComparison.Ordinal) >= 0)
        {
            // Use MatchEvaluator so '$' characters inside a custom name are never treated as regex substitutions.
            result = LegacyNameRegex.Replace(result, _ => resolvedName);
        }

        return result;
    }

    public static string ResolveSpeakerName(string rawSpeaker, Sender sender)
    {
        if (sender == Sender.Player)
        {
            return GetActivePlayerName();
        }

        return FormatText(rawSpeaker);
    }

    private static string CleanRawName(string rawName)
    {
        if (string.IsNullOrWhiteSpace(rawName))
        {
            return string.Empty;
        }

        // Strip rich-text tags and angle brackets so user input cannot inject TMP markup.
        string noTags = RichTextTagStripRegex.Replace(rawName, string.Empty);
        StringBuilder sb = new StringBuilder(noTags.Length);
        bool previousWasSpace = false;

        for (int i = 0; i < noTags.Length; i++)
        {
            char c = noTags[i];
            if (c == '<' || c == '>' || char.IsControl(c))
            {
                continue;
            }

            if (char.IsWhiteSpace(c))
            {
                if (sb.Length > 0 && !previousWasSpace)
                {
                    sb.Append(' ');
                    previousWasSpace = true;
                }
                continue;
            }

            sb.Append(c);
            previousWasSpace = false;
        }

        string normalized = sb.ToString().Trim();
        if (normalized.Length > MaxNameLength)
        {
            normalized = normalized.Substring(0, MaxNameLength).TrimEnd();
        }

        return normalized;
    }
}
