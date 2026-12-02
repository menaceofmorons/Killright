using System.Diagnostics.CodeAnalysis;

namespace Killright.Core.UpdateCheck;

public sealed class SemVer : IComparable<SemVer>
{
    private readonly string[] _preRelease;

    private SemVer(int major, int minor, int patch, string[] preRelease)
    {
        Major = major;
        Minor = minor;
        Patch = patch;
        _preRelease = preRelease;
    }

    public int Major { get; }

    public int Minor { get; }

    public int Patch { get; }

    public static bool TryParse(string? text, [NotNullWhen(true)] out SemVer? version)
    {
        version = null;

        if (string.IsNullOrWhiteSpace(text))
            return false;

        var core = text.Trim().Split('+')[0];
        var dash = core.IndexOf('-');
        var numbers = (dash < 0 ? core : core[..dash]).Split('.');
        var preRelease = dash < 0 ? [] : core[(dash + 1)..].Split('.');

        if (numbers.Length != 3 || preRelease.Any(string.IsNullOrEmpty) || (dash >= 0 && preRelease.Length == 0))
            return false;

        if (!TryParseNumber(numbers[0], out var major)
            || !TryParseNumber(numbers[1], out var minor)
            || !TryParseNumber(numbers[2], out var patch))
            return false;

        if (preRelease.Any(part => !part.All(IsPreReleaseCharacter)))
            return false;

        version = new SemVer(major, minor, patch, preRelease);
        return true;
    }

    public int CompareTo(SemVer? other)
    {
        if (other is null)
            return 1;

        var core = Major.CompareTo(other.Major);
        if (core != 0) return core;

        core = Minor.CompareTo(other.Minor);
        if (core != 0) return core;

        core = Patch.CompareTo(other.Patch);
        if (core != 0) return core;

        if (_preRelease.Length == 0 || other._preRelease.Length == 0)
            return other._preRelease.Length.CompareTo(_preRelease.Length);

        for (var i = 0; i < Math.Min(_preRelease.Length, other._preRelease.Length); i++)
        {
            var part = ComparePart(_preRelease[i], other._preRelease[i]);
            if (part != 0) return part;
        }

        return _preRelease.Length.CompareTo(other._preRelease.Length);
    }

    private static bool IsPreReleaseCharacter(char c) => char.IsAsciiLetterOrDigit(c) || c == '-';

    private static int ComparePart(string left, string right)
    {
        var leftNumeric = left.All(char.IsAsciiDigit);
        var rightNumeric = right.All(char.IsAsciiDigit);

        if (leftNumeric && rightNumeric)
        {
            var byLength = left.TrimStart('0').Length.CompareTo(right.TrimStart('0').Length);
            return byLength != 0 ? byLength : Math.Sign(string.CompareOrdinal(left.TrimStart('0'), right.TrimStart('0')));
        }

        if (leftNumeric) return -1;
        if (rightNumeric) return 1;

        return Math.Sign(string.CompareOrdinal(left, right));
    }

    private static bool TryParseNumber(string text, out int value)
    {
        value = 0;
        return text.Length > 0 && text.All(char.IsAsciiDigit) && int.TryParse(text, out value);
    }
}
