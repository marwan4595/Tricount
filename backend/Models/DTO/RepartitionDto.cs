using System.Text.Json.Serialization;

public class RepartitionDto
{
    [JsonPropertyName("user")]
    public int UserId { get; set; }

    [JsonPropertyName("weight")]
    public int Weight { get; set; }
}
