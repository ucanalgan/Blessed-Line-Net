#:project ../src/BlessedLine.Core/BlessedLine.Core.csproj
#:property PublishAot=false
// Prepares the files an in-app update needs. See docs/guncelleme-yayini.md.
//   dotnet run tools/update-package.cs -- keygen <private-key.pem>
//   dotnet run tools/update-package.cs -- protect <private-key.pem> <protected-key.pem>
//   dotnet run tools/update-package.cs -- pack <version> <private-key.pem> <output-folder> <win-x64=folder> [<win-x86=folder>]
//   dotnet run tools/update-package.cs -- verify <output-folder> <win-x64=folder> [<win-x86=folder>]
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using BlessedLine.Core;

switch (args)
{
    case ["keygen", var path]:
    {
        if (File.Exists(path)) throw new IOException($"{path} already exists; replacing it would lock out installed copies.");
        using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        File.WriteAllText(path, key.ExportPkcs8PrivateKeyPem());
        Console.WriteLine(Convert.ToBase64String(key.ExportSubjectPublicKeyInfo()));
        return 0;
    }
    case ["protect", var plain, var target]:
    {
        if (File.Exists(target)) throw new IOException($"{target} already exists.");
        using var key = LoadKey(plain);
        var password = ReadPassword("New password");
        if (password.Length < 12) { Console.Error.WriteLine("Use at least 12 characters."); return 1; }
        if (password != ReadPassword("Repeat it")) { Console.Error.WriteLine("The passwords differ."); return 1; }
        var pem = key.ExportEncryptedPkcs8PrivateKeyPem(password, new PbeParameters(PbeEncryptionAlgorithm.Aes256Cbc, HashAlgorithmName.SHA256, 600_000));
        using var check = ECDsa.Create();
        check.ImportFromEncryptedPem(pem, password);
        if (!check.ExportSubjectPublicKeyInfo().SequenceEqual(key.ExportSubjectPublicKeyInfo())) throw new CryptographicException("The protected key does not match.");
        File.WriteAllText(target, pem);
        Console.WriteLine($"Protected key written to {target}");
        return 0;
    }
    case ["pack", var version, var keyPath, var output, .. { Length: > 0 } builds]:
    {
        using var key = LoadKey(keyPath);
        var publicKey = Convert.ToBase64String(key.ExportSubjectPublicKeyInfo());
        if (publicKey != BuiltInKey())
        {
            Console.Error.WriteLine("This key does not match the public key inside the app; installed copies would reject the update.");
            return 1;
        }
        Directory.CreateDirectory(output);
        foreach (var (runtime, folder) in builds.Select(Split)) Pack(version, runtime, folder, output, key, publicKey);
        return 0;
    }
    case ["verify", var output, .. { Length: > 0 } builds]:
    {
        var failed = false;
        foreach (var (runtime, folder) in builds.Select(Split))
        {
            var name = Path.Combine(output, $"update-{runtime}.json");
            var manifest = UpdateManifest.Read(File.ReadAllBytes(name), File.ReadAllBytes(name + ".sig"), BuiltInKey(), runtime);
            var differing = manifest.Changed(folder).Length;
            var extra = Directory.GetFiles(folder, "*", SearchOption.AllDirectories).Length - manifest.Files.Length;
            Console.WriteLine($"{runtime}: signature valid, version {manifest.Version}, {manifest.Files.Length} files, {differing} different, {extra} unlisted");
            failed |= differing != 0 || extra != 0;
        }
        return failed ? 1 : 0;
    }
    default:
        Console.Error.WriteLine("Usage: keygen | protect | pack | verify. See the top of this file.");
        return 1;
}

static string Hash(string path)
{
    using var stream = File.OpenRead(path);
    return Convert.ToHexStringLower(SHA256.HashData(stream));
}

static void Pack(string version, string runtime, string folder, string output, ECDsa key, string publicKey)
{
    var files = Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories)
        .Select(file => Path.GetRelativePath(folder, file).Replace('\\', '/')).Order(StringComparer.Ordinal)
        .Select(path => new UpdateFile(path, new FileInfo(Path.Combine(folder, path)).Length, Hash(Path.Combine(folder, path)))).ToArray();

    UpdatePackage Zip(string suffix, IEnumerable<UpdateFile> selection)
    {
        var name = $"BlessedLine-{version}-{runtime}-{suffix}.zip";
        var target = Path.Combine(output, name);
        File.Delete(target);
        using (var zip = ZipFile.Open(target, ZipArchiveMode.Create))
            foreach (var file in selection)
                zip.CreateEntryFromFile(Path.Combine(folder, file.Path), file.Path, CompressionLevel.SmallestSize);
        return new(name, new FileInfo(target).Length, Hash(target));
    }

    var manifest = new UpdateManifest(version, runtime, Zip("app", files.Where(file => UpdateManifest.IsOwnFile(file.Path))), Zip("full", files), files);
    var content = JsonSerializer.SerializeToUtf8Bytes(manifest);
    var signature = key.SignData(content, HashAlgorithmName.SHA256);
    UpdateManifest.Read(content, signature, publicKey, runtime);
    File.WriteAllBytes(Path.Combine(output, $"update-{runtime}.json"), content);
    File.WriteAllBytes(Path.Combine(output, $"update-{runtime}.json.sig"), signature);
    Console.WriteLine($"{manifest.App.Name}: {manifest.App.Size / 1e6:N2} MB, {manifest.Full.Name}: {manifest.Full.Size / 1e6:N2} MB");
}

static (string Runtime, string Folder) Split(string build) =>
    build.Split('=', 2) is [var runtime and ("win-x64" or "win-x86"), var folder] ? (runtime, folder) : throw new ArgumentException($"Expected win-x64=folder, got {build}.");

static ECDsa LoadKey(string path)
{
    var pem = File.ReadAllText(path);
    var key = ECDsa.Create();
    if (!pem.Contains("ENCRYPTED PRIVATE KEY")) { key.ImportFromPem(pem); return key; }
    for (var attempt = 1; ; attempt++)
    {
        try { key.ImportFromEncryptedPem(pem, ReadPassword("Signing password")); return key; }
        catch (CryptographicException) when (attempt < 3 && !Console.IsInputRedirected) { Console.Error.WriteLine("Wrong password, try again."); }
    }
}

// The public key the app trusts, read from its source so that both can never drift apart.
static string BuiltInKey() =>
    System.Text.RegularExpressions.Regex.Match(File.ReadAllText("src/BlessedLine.Desktop/Updates/AppUpdater.cs"), "PublicKey =\\s*\"([^\"]+)\"").Groups[1].Value;

static string ReadPassword(string prompt)
{
    Console.Error.Write(prompt + ": ");
    if (Console.IsInputRedirected) return Console.ReadLine() ?? "";
    var text = new System.Text.StringBuilder();
    while (Console.ReadKey(intercept: true) is var pressed && pressed.Key != ConsoleKey.Enter)
    {
        if (pressed.Key == ConsoleKey.Backspace) { if (text.Length > 0) text.Length--; }
        else if (pressed.KeyChar != '\0') text.Append(pressed.KeyChar);
    }
    Console.Error.WriteLine();
    return text.ToString();
}
