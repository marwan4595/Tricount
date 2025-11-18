using System.Text.Json.Serialization;

public class OperationDto
{
    public int Id { get; set; }
    public string Title { get; set; } = null!;
    public decimal Amount { get; set; }
    public DateOnly OperationDate { get; set; }
    public DateTime CreatedAt { get; set; }

    [JsonPropertyName("initiator")]
    public int InitiatorId { get; set; }

    public List<RepartitionDto> Repartitions { get; set; } = new();
}
