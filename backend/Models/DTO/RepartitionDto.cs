using System.Text.Json.Serialization;

public class RepartitionDto
{
    [JsonPropertyName("user")]
    public int UserId { get; set; }

    public int Weight { get; set; }
}
