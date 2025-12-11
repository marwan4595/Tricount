using System.Text.Json.Serialization;
public class OperationDto
{
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("title")]
    public string Title { get; set; } = null!;

    [JsonPropertyName("amount")]
    public decimal Amount { get; set; }

    [JsonPropertyName("operation_date")]
    public DateOnly OperationDate { get; set; }

    [JsonPropertyName("created_at")]
    public DateTime CreatedAt { get; set; }

    [JsonPropertyName("initiator")]
    public int InitiatorId { get; set; }

    [JsonPropertyName("repartitions")]
    public List<RepartitionDto> Repartitions { get; set; } = new();
}
