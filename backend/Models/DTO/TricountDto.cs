using System.Text.Json.Serialization;
public class TricountDto
{
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("title")]
    public string Title { get; set; } = null!;

    [JsonPropertyName("description")]
    public string? Description { get; set; }

    [JsonPropertyName("created_at")]
    public DateTime CreatedAt { get; set; }

    [JsonPropertyName("creator")]
    public int CreatorId { get; set; }

    [JsonPropertyName("participants")]
    public List<UserDto> Participants { get; set; } = new();

    [JsonPropertyName("operations")]
    public List<OperationDto> Operations { get; set; } = new();
}
