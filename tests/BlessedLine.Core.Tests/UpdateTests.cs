using Xunit;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace BlessedLine.Core.Tests;

public sealed class UpdateTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("blessed-update-").FullName;
    private readonly ECDsa _key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
    private string PublicKey => Convert.ToBase64String(_key.ExportSubjectPublicKeyInfo());

    public void Dispose()
    {
        _key.Dispose();
        Directory.Delete(_root, recursive: true);
    }

    private static UpdateFile Describe(string path, string content) => new(path, Encoding.UTF8.GetByteCount(content),
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(content))));

    private static UpdateManifest Manifest(params UpdateFile[] files) => new("1.2.0", "win-x64",
        new("app.zip", 10, new string('a', 64)), new("full.zip", 20, new string('b', 64)), files);

    private UpdateManifest Read(UpdateManifest manifest, string runtime = "win-x64", Func<byte[], byte[]>? tamper = null)
    {
        var content = JsonSerializer.SerializeToUtf8Bytes(manifest);
        var signature = _key.SignData(content, HashAlgorithmName.SHA256);
        return UpdateManifest.Read(tamper?.Invoke(content) ?? content, signature, PublicKey, runtime);
    }

    private static MemoryStream Zip(params (string Path, string Content)[] entries)
    {
        var stream = new MemoryStream();
        using (var zip = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true))
            foreach (var (path, content) in entries)
                using (var writer = new StreamWriter(zip.CreateEntry(path).Open(), new UTF8Encoding(false)))
                    writer.Write(content);
        stream.Position = 0;
        return stream;
    }

    private void Write(string path, string content)
    {
        var target = Path.Combine(_root, path);
        Directory.CreateDirectory(Path.GetDirectoryName(target)!);
        File.WriteAllText(target, content);
    }

    private string Text(string path) => File.ReadAllText(Path.Combine(_root, path));

    [Fact]
    public void SignedManifestIsAcceptedAndComparesVersions()
    {
        var manifest = Read(Manifest(Describe("BlessedLine.dll", "new")));
        Assert.True(manifest.IsNewerThan("1.1.9"));
        Assert.False(manifest.IsNewerThan("1.2.0"));
        Assert.False(manifest.IsNewerThan("1.10.0"));
    }

    [Fact]
    public void ChangedContentWrongKeyOrWrongRuntimeIsRejected()
    {
        var manifest = Manifest(Describe("BlessedLine.dll", "new"));
        Assert.Throws<InvalidDataException>(() => Read(manifest, tamper: bytes => [.. bytes, (byte)' ']));
        Assert.Throws<InvalidDataException>(() => Read(manifest, runtime: "win-x86"));
        using var other = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var content = JsonSerializer.SerializeToUtf8Bytes(manifest);
        Assert.Throws<InvalidDataException>(() =>
            UpdateManifest.Read(content, other.SignData(content, HashAlgorithmName.SHA256), PublicKey, "win-x64"));
    }

    [Theory]
    [InlineData("../evil.dll")]
    [InlineData("a/../../evil.dll")]
    [InlineData("C:/evil.dll")]
    [InlineData("/evil.dll")]
    [InlineData("a\\evil.dll")]
    [InlineData(".update/evil.dll")]
    [InlineData("")]
    public void PathsOutsideTheProgramFolderAreRejected(string path) =>
        Assert.Throws<InvalidDataException>(() => Read(Manifest(Describe(path, "x"))));

    [Fact]
    public void SmallPackageIsEnoughUntilARuntimeFileChanges()
    {
        Write("BlessedLine.dll", "old");
        Write("System.dll", "runtime");
        Write("tr/System.resources.dll", "text");
        var app = Describe("BlessedLine.dll", "new");
        var manifest = Manifest(app, Describe("System.dll", "runtime"), Describe("tr/System.resources.dll", "text"));
        var changed = manifest.Changed(_root);
        Assert.Equal([app], changed);
        Assert.Equal("app.zip", manifest.PackageFor(changed).Name);

        Write("System.dll", "RUNTIME");
        Assert.Equal("full.zip", manifest.PackageFor(manifest.Changed(_root)).Name);
    }

    [Fact]
    public void StagedFilesReplaceOldOnesAndCanBeReverted()
    {
        Write("BlessedLine.dll", "old");
        UpdateFile[] files = [Describe("BlessedLine.dll", "new"), Describe("tr/added.dll", "added")];
        using var zip = Zip(("BlessedLine.dll", "new"), ("tr/added.dll", "added"));
        UpdateInstaller.Stage(_root, zip, files);
        Assert.Equal("old", Text("BlessedLine.dll"));

        UpdateInstaller.Apply(_root, files);
        Assert.Equal("new", Text("BlessedLine.dll"));
        Assert.Equal("added", Text("tr/added.dll"));

        UpdateInstaller.Revert(_root, files);
        Assert.Equal("old", Text("BlessedLine.dll"));
        Assert.False(File.Exists(Path.Combine(_root, "tr/added.dll")));
        UpdateInstaller.Clean(_root);
        Assert.False(Directory.Exists(Path.Combine(_root, ".update")));
    }

    [Fact]
    public void DamagedPackageNeverTouchesTheProgram()
    {
        Write("BlessedLine.dll", "old");
        using var zip = Zip(("BlessedLine.dll", "bad"));
        Assert.Throws<InvalidDataException>(() => UpdateInstaller.Stage(_root, zip, [Describe("BlessedLine.dll", "new")]));
        Assert.Equal("old", Text("BlessedLine.dll"));
    }

    [Fact]
    public void FailureHalfwayPutsEveryFileBack()
    {
        Write("BlessedLine.dll", "old");
        Write("BlessedLine.exe", "old exe");
        UpdateFile[] files = [Describe("BlessedLine.dll", "new"), Describe("BlessedLine.exe", "new exe")];
        using var zip = Zip(("BlessedLine.dll", "new"), ("BlessedLine.exe", "new exe"));
        UpdateInstaller.Stage(_root, zip, files);
        File.Delete(Path.Combine(_root, ".update/new/BlessedLine.exe"));
        Assert.ThrowsAny<IOException>(() => UpdateInstaller.Apply(_root, files));
        Assert.Equal("old", Text("BlessedLine.dll"));
        Assert.Equal("old exe", Text("BlessedLine.exe"));
    }
}
