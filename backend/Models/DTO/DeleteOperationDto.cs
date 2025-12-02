using System.Text.Json.Serialization;

namespace TricountApp.Models.DTO;

public class DeleteOperationDto
{
    [JsonPropertyName("id")]
    public int Id { get; set; }
}
