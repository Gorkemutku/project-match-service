using System.Text.Json.Serialization;

namespace ProjectMatch.Service.Models
{
    [JsonConverter(typeof(JsonStringEnumConverter<ProjectPostStatus>))]
    public enum ProjectPostStatus
    {
        Open,   // Başvuru alıyor
        Closed  // Ekip tamamlandı ya da ilan kapatıldı
    }
}
