using System.Text.Json;

namespace Sandbreaker.Net;

/// <summary>
/// The newest published version, as described by the file latest.json that is published with it.
/// </summary>
/// <param name="Version">For example 0.1.46.</param>
/// <param name="File">Name of the zip file. It contains the game's program and nothing else.</param>
/// <param name="Size">Size of the zip file in bytes.</param>
/// <param name="Sha256">Checksum of the zip file, in hexadecimal.</param>
public sealed record Release(Version Version, string File, long Size, string Sha256)
{
    public const string FileName = "latest.json";
    private const long MaxSize = 4L * 1024 * 1024 * 1024;

    /// <summary>Throws <see cref="InvalidDataException"/> when something in it cannot be right.</summary>
    public static Release Parse(string json)
    {
        Release? release;
        try
        {
            release = JsonSerializer.Deserialize<Release>(json, JsonSerializerOptions.Web);
        }
        catch (JsonException error)
        {
            throw new InvalidDataException("The description of the newest version is damaged.", error);
        }
        // The names end up in paths and addresses, so nothing but plain names is let through.
        return release is { Version: not null, File: not null, Sha256.Length: 64, Size: > 0 and <= MaxSize }
            && release.File.All(c => char.IsAsciiLetterOrDigit(c) || c is '.' or '-' or '_') && release.File.Length > 0 && release.File[0] != '.'
            && release.Sha256.All(char.IsAsciiHexDigit)
            ? release
            : throw new InvalidDataException("The description of the newest version is not valid.");
    }
}
