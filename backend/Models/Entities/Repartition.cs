namespace TricountApp.Models.Entities;

//TODO: à compléter/modifier

public class Repartition
{
    public int OperationId { get; set; }
    public Operation Operation { get; set; } = null!;

    public int UserId { get; set; }
    public User User { get; set; } = null!;

    public int Weight { get; set; }
}
