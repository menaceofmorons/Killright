using System.Collections;
using System.Globalization;
using System.Resources;
using System.Text.RegularExpressions;

namespace Killright.UI.Tests.Resources;

internal static class ResourceTextMatcher
{
    private const string AnyText = ".*";
    private const string Number = @"-?\d+(\.\d+)?";

    private static readonly string[] AcceptedWordlessTemplates = ["Menu.Appearance.PercentFormat"];

    public static Func<string, bool> Create()
    {
        var entries = new ResourceManager("Killright.UI.Resources.Strings", typeof(App).Assembly)
            .GetResourceSet(CultureInfo.InvariantCulture, createIfNotExists: true, tryParents: true)!
            .Cast<DictionaryEntry>()
            .ToDictionary(entry => (string)entry.Key, entry => (string)entry.Value!);
        var values = entries.Values.ToHashSet();

        foreach (var value in entries.Values)
        {
            var label = value.IndexOf(':') + 1;

            if (label > 0)
                values.UnionWith([value[..label], value[label..]]);
        }

        var templates = values
            .Where(value => IsTemplate(value) && HasWord(value))
            .Select(value => Pattern(value, AnyText))
            .Concat(AcceptedWordlessTemplates.Select(key => Pattern(entries[key], Number)))
            .ToArray();

        return text => values.Contains(text) || templates.Any(template => template.IsMatch(text));
    }

    private static bool IsTemplate(string value) => Regex.IsMatch(value, @"\{\d");

    private static bool HasWord(string value) => Regex.IsMatch(Regex.Replace(value, @"\{[^}]*\}", " "), @"\p{L}{3}");

    private static Regex Pattern(string template, string placeholder) => new(
        "^" + Regex.Replace(Regex.Escape(template), @"\\\{\d[^}]*}", _ => placeholder) + "$",
        RegexOptions.Singleline);
}
