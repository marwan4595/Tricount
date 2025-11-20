using System.Text.Json.Serialization;

namespace TricountApp.Models.DTO;

public class CheckTricountTitleAvailableDto
{
    public string? Title { get; set; }

    [JsonPropertyName("tricount_id")]
    public int TricountId { get; set; }
}
