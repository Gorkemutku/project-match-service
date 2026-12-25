using System.Text.RegularExpressions;

namespace Identity.Service.Security;

public static partial class SchoolEmail
{
    // Kullanıcı adında yalnızca bu karakterlere izin verilir; ikinci bir '@' geçemez.
    // '+' da yok: "ali+1@" ve "ali+2@" aynı kutuya düşer, tek kişi sınırsız hesap açabilirdi.
    [GeneratedRegex(@"\A[a-z0-9._%-]+\z")]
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
