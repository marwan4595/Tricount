using System.Text.Json.Serialization;

namespace TricountApp.Models.DTO;

public class SaveOperationRepartitionDto
{
    [JsonPropertyName("user")]
    public int User { get; set; }

    [JsonPropertyName("weight")]
    public int Weight { get; set; }
}

public class SaveOperationDto
{
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("tricount_id")]
    public int TricountId { get; set; }

    [JsonPropertyName("title")]
    public string Title { get; set; } = null!;

    [JsonPropertyName("amount")]
    public decimal Amount { get; set; }

    [JsonPropertyName("operation_date")]
    public DateOnly OperationDate { get; set; }

    [JsonPropertyName("initiator")]
    public int Initiator { get; set; }

    [JsonPropertyName("repartitions")]
    public List<SaveOperationRepartitionDto> Repartitions { get; set; } = new();
}
