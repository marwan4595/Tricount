using System.Text.Json.Serialization;

public class TricountDto
{
    public int Id { get; set; }
    public string Title { get; set; } = null!;
    public string? Description { get; set; }
    public DateTime CreatedAt { get; set; }

    [JsonPropertyName("creator")]
    public int CreatorId { get; set; }

    public List<UserDto> Participants { get; set; } = new();
    public List<OperationDto> Operations { get; set; } = new();
}
