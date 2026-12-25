using System.ComponentModel.DataAnnotations;

namespace Sharing.Service.Contracts;

// Okul e-postası yalnızca giriş içindir; iletişim kişisel e-postayla yapılır.
// Boş ya da bozuk adresi [Required] ve [EmailAddress] yakalar.
public sealed class PersonalEmailAttribute() : ValidationAttribute("Okul e-postanı değil, kişisel e-postanı yaz.")
{
    public override bool IsValid(object? value) =>
        value is not string email
        || !email.Trim().EndsWith("@posta.mu.edu.tr", StringComparison.OrdinalIgnoreCase);
}
