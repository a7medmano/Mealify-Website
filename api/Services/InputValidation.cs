using System.Text.RegularExpressions;

namespace Mealify.Api.Services;

/// <summary>
/// The same rules the page has always enforced, applied on the server as well: a browser check is a
/// courtesy to the person typing, not a gate, and the API is reachable without the page.
/// </summary>
public static partial class InputValidation
{
    [GeneratedRegex(@"^[a-z]{2,}$")]
    private static partial Regex AlphabeticTld();

    /// <summary>The contact form's four fields. Returns field name to message.</summary>
    public static Dictionary<string, string> CheckContact(string? name, string? email, string? subject, string? body)
    {
        var errors = new Dictionary<string, string>();
        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length < 2)
            errors["name"] = "Enter your name.";
        else if (name.Trim().Length > 120)
            errors["name"] = "That name is too long.";

        var emailError = CheckEmail(email);
        if (emailError is not null) errors["email"] = emailError;

        if (string.IsNullOrWhiteSpace(subject) || subject.Trim().Length < 2)
            errors["subject"] = "Enter a subject.";
        else if (subject.Trim().Length > 160)
            errors["subject"] = "That subject is too long.";

        if (string.IsNullOrWhiteSpace(body) || body.Trim().Length < 10)
            errors["message"] = "Tell us a little more - at least 10 characters.";
        else if (body.Trim().Length > 4000)
            errors["message"] = "That message is too long.";

        return errors;
    }

    /// <summary>Null when the address is usable, otherwise what is wrong with it.</summary>
    public static string? CheckEmail(string? email)
    {
        if (string.IsNullOrWhiteSpace(email)) return "Enter your email.";
        var value = email.Trim();
        if (value.Length > 254) return "That email is too long.";
        var at = value.LastIndexOf('@');
        if (at <= 0 || at != value.IndexOf('@')) return "That is not an email address.";
        var domain = value[(at + 1)..];
        if (domain.Length is 0 or > 253 || !domain.Contains('.')) return "That is not an email address.";
        // [127.0.0.1] and the like are addresses for machines, not people, and no account uses one.
        if (domain.StartsWith('[') || domain.EndsWith(']')) return "That is not an email address.";
        if (value.Any(char.IsWhiteSpace)) return "That is not an email address.";
        var tld = domain[(domain.LastIndexOf('.') + 1)..];
        if (!AlphabeticTld().IsMatch(tld)) return "The email needs a real ending, like .com or .dev.";
        return null;
    }

    /// <summary>One stored form: trimmed, lower case. Two accounts cannot differ only by case.</summary>
    public static string NormaliseEmail(string email) => email.Trim().ToLowerInvariant();
}
