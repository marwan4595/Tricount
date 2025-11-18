namespace TricountApp.Models.Entities;

//TODO: à compléter/modifier

public class Participation
{
    public int TricountId { get; set; }
    public Tricount Tricount { get; set; } = null!;
    public int UserId { get; set; }
    public User User { get; set; } = null!;
}
