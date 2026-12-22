using System.Text.RegularExpressions;

namespace Identity.Service.Security;

public static partial class SchoolEmail
{
    // Kullanıcı adında yalnızca bu karakterlere izin verilir; ikinci bir '@' geçemez.
    [GeneratedRegex(@"\A[a-z0-9._%+-]+\z")]
    private static partial Regex LocalPart();

    // "Ali@POSTA.mu.edu.tr " ile "ali@posta.mu.edu.tr" aynı hesap sayılsın.
    public static string Normalize(string email) => email.Trim().ToLowerInvariant();

    public static bool IsAllowed(string normalizedEmail, string allowedDomain)
    {
        var suffix = "@" + allowedDomain;
        return normalizedEmail.EndsWith(suffix, StringComparison.Ordinal)
            && LocalPart().IsMatch(normalizedEmail[..^suffix.Length]);
    }
}
