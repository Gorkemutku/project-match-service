namespace ProjectMatch.Service.Contracts
{
    // Identity.Service'in yayınladığı mesajın bu servisteki karşılığı.
    // Ortak kod yok: iki servis yalnızca JSON'un biçiminde anlaşır.
    public record UserRegisteredEvent(Guid UserId, string FullName, DateTimeOffset RegisteredAt);
}
