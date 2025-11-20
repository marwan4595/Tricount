namespace TricountApp.Models.Dtos;

public class SaveTricountDto {
    public int Id { get; set; }                    // 0 = création, >0 = update
    public string Title { get; set; } = null!;
    public string? Description { get; set; }
    public List<int> Participants { get; set; } = new();
}
