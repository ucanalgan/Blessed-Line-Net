using System.Globalization;
using System.Text.Json;
using System.Windows;
using BlessedLine.Core;

namespace BlessedLine.Desktop;

internal static class TextCatalog
{
    internal sealed record Locale(string Code, string Name, string Culture)
    {
        private Dictionary<string, string>? _texts;
        public CultureInfo Info { get; } = CultureInfo.GetCultureInfo(Culture);
        /// <summary>Read on first use, so only the languages someone picks take up memory.</summary>
        public Dictionary<string, string> Texts => _texts ??= Read<Dictionary<string, string>>(Code);
    }

    /// <summary>Listed in Languages/index.json. Each language has its own file next to it.</summary>
    public static IReadOnlyList<Locale> Languages { get; } = Read<Locale[]>("index");

    private static Locale _language = Languages[0];
    public static CultureInfo Culture => _language.Info;

    public static Locale GetLanguage(string? code) => Languages.FirstOrDefault(item => item.Code == code) ?? Languages[0];

    public static void Select(string? code) => _language = GetLanguage(code);

    public static string Format(string key, params object[] args)
    {
        var format = _language.Texts[key];
        return args.Length == 0 ? format : string.Format(Culture, format, args);
    }

    public static string Status(string status)
    {
        if (status.Length == 0) return "";
        var fields = status.Split('\t');
        if (fields is ["EventsLost", var count] && long.TryParse(count, CultureInfo.InvariantCulture, out var number))
            return Format("EventsLost", number);
        return Format(fields[0]);
    }

    internal static string StatusOrLiteral(string? status) =>
        status is null ? "" : _language.Texts.GetValueOrDefault(status, status);

    public static string Bytes(long bytes) => Units.Format(bytes, Culture);

    public static ResourceDictionary WindowResources()
    {
        var resources = new ResourceDictionary();
        foreach (var (key, value) in _language.Texts) resources.Add($"L_{key}", value);
        return resources;
    }

    private static T Read<T>(string name)
    {
        using var stream = typeof(TextCatalog).Assembly.GetManifestResourceStream($"BlessedLine.Languages.{name}.json")
            ?? throw new InvalidOperationException($"Language file {name}.json is missing.");
        return JsonSerializer.Deserialize<T>(stream, JsonSerializerOptions.Web)!;
    }
}
