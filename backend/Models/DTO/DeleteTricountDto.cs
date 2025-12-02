using System.Text.Json.Serialization;

namespace TricountApp.Models.DTO;

public class DeleteTricountDto
{
    [JsonPropertyName("tricount_id")]
    public int TricountId { get; set; }
}
