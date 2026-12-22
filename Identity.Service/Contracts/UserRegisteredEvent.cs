namespace Identity.Service.Contracts;

// Diğer servislere duyurulan bilgi. E-posta bilerek yok: dinleyenlerin ihtiyacı değil.
public sealed record UserRegisteredEvent(
    Guid UserId,
    string FullName,
    DateTimeOffset RegisteredAt);
