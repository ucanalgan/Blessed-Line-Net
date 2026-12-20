using System.Security.Cryptography;
using System.Text.Json;

namespace BlessedLine.Core;

public sealed record UpdateFile(string Path, long Size, string Sha256);
public sealed record UpdatePackage(string Name, long Size, string Sha256);

/// <summary>
/// Signed description of a release. The small package holds only BlessedLine's own files and is enough
/// while the bundled .NET runtime stays the same; the full package holds everything.
/// </summary>
public sealed record UpdateManifest(string Version, string Runtime, UpdatePackage App, UpdatePackage Full, UpdateFile[] Files)
{
    public const int MaximumBytes = 1024 * 1024;
    private const long MaximumPackageBytes = 500L * 1024 * 1024;

    /// <summary>Parses a manifest after checking its ECDSA P-256 signature against the built-in public key.</summary>
    public static UpdateManifest Read(byte[] content, byte[] signature, string publicKey, string runtime)
    {
        using var key = ECDsa.Create();
        key.ImportSubjectPublicKeyInfo(Convert.FromBase64String(publicKey), out _);
        if (content.Length > MaximumBytes || !key.VerifyData(content, signature, HashAlgorithmName.SHA256))
            throw new InvalidDataException("Update signature is not valid.");

        UpdateManifest? manifest;
        try { manifest = JsonSerializer.Deserialize<UpdateManifest>(content); }
        catch (JsonException ex) { throw new InvalidDataException("Update manifest is not valid.", ex); }
        if (manifest is not { App: not null, Full: not null, Files.Length: > 0 and <= 2000 } || manifest.Runtime != runtime ||
            !System.Version.TryParse(manifest.Version, out _) || !IsValid(manifest.App) || !IsValid(manifest.Full) ||
            !manifest.Files.All(file => file is { Size: >= 0 } && IsSafePath(file.Path) && IsHash(file.Sha256)))
            throw new InvalidDataException("Update manifest is not valid.");
        return manifest;
    }

    public bool IsNewerThan(string version) =>
        System.Version.TryParse(version, out var current) && System.Version.Parse(Version) > current;

    /// <summary>Files that are missing from the folder or differ from the release.</summary>
    public UpdateFile[] Changed(string folder) => Files.Where(file => !Matches(System.IO.Path.Combine(folder, file.Path), file)).ToArray();

    public UpdatePackage PackageFor(IEnumerable<UpdateFile> changed) => changed.All(file => IsOwnFile(file.Path)) ? App : Full;

    public static bool IsOwnFile(string path) => path.StartsWith("BlessedLine.", StringComparison.Ordinal) && !path.Contains('/');

    public static bool Matches(string path, UpdateFile file)
    {
        var info = new FileInfo(path);
        if (!info.Exists || info.Length != file.Size) return false;
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        return Convert.ToHexString(SHA256.HashData(stream)).Equals(file.Sha256, StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsValid(UpdatePackage package) => package.Size is > 0 and <= MaximumPackageBytes && IsHash(package.Sha256) &&
        package.Name.EndsWith(".zip", StringComparison.Ordinal) && package.Name.All(ch => char.IsAsciiLetterOrDigit(ch) || ch is '.' or '-');

    private static bool IsHash(string? value) => value is { Length: 64 } && value.All(char.IsAsciiHexDigit);

    /// <summary>Accepts plain relative paths only, so a package can never write outside the program folder.</summary>
    private static bool IsSafePath(string? path) => !string.IsNullOrEmpty(path) && path.Length <= 200 &&
        path.Split('/').All(part => part.Length > 0 && part[0] != '.' && part[^1] != '.' &&
            part.All(ch => char.IsAsciiLetterOrDigit(ch) || ch is '.' or '-' or '_'));
}
