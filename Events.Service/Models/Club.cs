using System.Globalization;

namespace Events.Service.Models;

public class Club
{
    private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; private set; } = string.Empty;

    // Karşılaştırma için: "Tiyatro  kulübü" ile "TİYATRO KULÜBÜ" aynı kulüp sayılır.
    public string NameKey { get; private set; } = string.Empty;

    public DateTimeOffset CreatedAt { get; set; }
    public List<ClubManager> Managers { get; set; } = [];

    public void Rename(string name)
    {
        Name = string.Join(' ', name.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        NameKey = Name.ToUpper(Turkish);
    }
}
