#:project ../src/BlessedLine.Core/BlessedLine.Core.csproj
#:property PublishAot=false
// Prepares the files an in-app update needs. See docs/guncelleme-yayini.md.
//   dotnet run tools/update-package.cs -- keygen <private-key.pem>
//   dotnet run tools/update-package.cs -- pack <published-folder> <version> <win-x64|win-x86> <private-key.pem> <output-folder>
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
    case ["pack", var folder, var version, var runtime, var keyPath, var output]:
    {
        using var key = ECDsa.Create();
        key.ImportFromPem(File.ReadAllText(keyPath));
        Directory.CreateDirectory(output);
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
        UpdateManifest.Read(content, signature, Convert.ToBase64String(key.ExportSubjectPublicKeyInfo()), runtime);
        File.WriteAllBytes(Path.Combine(output, $"update-{runtime}.json"), content);
        File.WriteAllBytes(Path.Combine(output, $"update-{runtime}.json.sig"), signature);
        Console.WriteLine($"{manifest.App.Name}: {manifest.App.Size / 1e6:N2} MB, {manifest.Full.Name}: {manifest.Full.Size / 1e6:N2} MB");
        return 0;
    }
    default:
        Console.Error.WriteLine("Usage: keygen <key.pem> | pack <folder> <version> <runtime> <key.pem> <output>");
        return 1;
}

static string Hash(string path)
{
    using var stream = File.OpenRead(path);
    return Convert.ToHexStringLower(SHA256.HashData(stream));
}
