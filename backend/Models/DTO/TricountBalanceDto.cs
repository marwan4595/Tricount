using System.Text.Json.Serialization;

namespace TricountApp.Models.DTO;

public class TricountBalanceDto
{
    [JsonPropertyName("user")]
    public int UserId { get; set; }

    [JsonPropertyName("paid")]
    public double Paid { get; set; }

    [JsonPropertyName("due")]
    public double Due { get; set; }

    [JsonPropertyName("balance")]
    public double Balance { get; set; }
}
