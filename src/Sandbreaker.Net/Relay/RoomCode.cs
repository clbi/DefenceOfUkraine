namespace Sandbreaker.Net;

/// <summary>The short code that friends type to find a match over the internet.</summary>
public static class RoomCode
{
    private const string Letters = "BCDFGHJKMNPQRSTVWXYZ23456789";
    private const int Length = 5;

    /// <summary>Tells a code from an IP address or a computer name, however it was typed.</summary>
    public static bool TryParse(string text, out string code)
    {
        code = new string([.. text.Where(c => !char.IsWhiteSpace(c) && c != '-')]).ToUpperInvariant();
        return code.Length == Length && code.All(Letters.Contains);
    }
}
