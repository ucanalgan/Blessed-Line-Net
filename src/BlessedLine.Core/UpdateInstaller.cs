using System.IO.Compression;

namespace BlessedLine.Core;

/// <summary>
/// Stages verified files inside the program folder and swaps them by renaming, which Windows allows
/// even for files a process still has loaded. The replaced files stay until <see cref="Clean"/>.
/// </summary>
public static class UpdateInstaller
{
    private const string WorkFolder = ".update";

    public static void Stage(string root, Stream package, UpdateFile[] files)
    {
        Clean(root);
        var staging = Path.Combine(root, WorkFolder, "new");
        Directory.CreateDirectory(staging);
        using var zip = new ZipArchive(package, ZipArchiveMode.Read);
        foreach (var file in files)
        {
            var entry = zip.GetEntry(file.Path);
            if (entry is null || entry.Length != file.Size) throw new InvalidDataException($"Update package lacks {file.Path}.");
            var target = Path.Combine(staging, file.Path);
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            entry.ExtractToFile(target);
            if (!UpdateManifest.Matches(target, file)) throw new InvalidDataException($"Update file {file.Path} is damaged.");
        }
    }

    /// <summary>Puts the staged files in place. On failure every file already replaced is put back.</summary>
    public static void Apply(string root, UpdateFile[] files)
    {
        var done = new List<UpdateFile>(files.Length);
        try
        {
            foreach (var file in files)
            {
                done.Add(file);
                var target = Path.Combine(root, file.Path);
                if (File.Exists(target)) Move(target, Path.Combine(root, WorkFolder, "old", file.Path));
                Move(Path.Combine(root, WorkFolder, "new", file.Path), target);
            }
        }
        catch
        {
            Revert(root, done);
            throw;
        }
    }

    public static void Revert(string root, IEnumerable<UpdateFile> files)
    {
        foreach (var file in files)
        {
            var target = Path.Combine(root, file.Path);
            var old = Path.Combine(root, WorkFolder, "old", file.Path);
            var staged = Path.Combine(root, WorkFolder, "new", file.Path);
            // A file still waiting in "new" never reached the program folder.
            if (!File.Exists(staged) && File.Exists(target)) Move(target, Path.Combine(root, WorkFolder, "failed", file.Path));
            if (File.Exists(old)) Move(old, target);
        }
    }

    public static void Clean(string root)
    {
        var folder = Path.Combine(root, WorkFolder);
        if (Directory.Exists(folder)) Directory.Delete(folder, recursive: true);
    }

    private static void Move(string source, string target)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(target)!);
        File.Move(source, target);
    }
}
