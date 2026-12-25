using MindAttic.Components.Electron.Host;

namespace MindAttic.Browser.UiHost;

/// <summary>
/// What the methods take. The caller is the app itself, but addresses, titles and pictures come from web pages. A
/// refusal never repeats what was sent: an address can hold a secret, and error messages get logged.
/// </summary>
internal static class InputLimits
{
    public const int AddressLength = 8192;
    public const int TitleLength = 500;
    public const int PictureBytes = 32 * 1024 * 1024;

    /// <summary>A frame that holds the largest picture as base64, with room for the rest of the call.</summary>
    public const int FrameBytes = PictureBytes / 3 * 4 + 1024 * 1024;

    /// <summary>The address, when it is one the page view may show: http, https or about, as pageGuard.ts has it.</summary>
    public static string PageAddress(string url, string field = "url")
    {
        RequireLength(url, AddressLength, field);
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || uri.Scheme is not ("http" or "https" or "about"))
            throw new HostMethodException(JsonRpcErrorCodes.Refused, "Only http, https and about addresses can be opened.");
        return url;
    }

    /// <summary>The title, shortened when a page made it longer than anyone reads; null when it is blank.</summary>
    public static string? Title(string? title)
    {
        if (string.IsNullOrWhiteSpace(title)) return null;
        var text = title.Trim();
        if (text.Length <= TitleLength) return text;
        // Not between the two halves of a character outside the basic plane.
        return text[..(char.IsHighSurrogate(text[TitleLength - 1]) ? TitleLength - 1 : TitleLength)];
    }

    public static void RequireLength(string text, int limit, string field)
    {
        if (text.Length > limit) throw Invalid(field, $"{field} is longer than {limit} characters.");
    }

    public static HostMethodException Invalid(string field, string message) =>
        new(JsonRpcErrorCodes.InvalidParams, message, new { fields = new[] { field } });
}
