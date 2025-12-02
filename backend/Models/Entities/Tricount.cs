namespace TricountApp.Models.Entities;

//TODO: à compléter/modifier

public class Tricount
{
    public int Id { get; set; }
    public string Title { get; set; } = null!;
    public string? Description { get; set; }
    public DateTime CreatedAt { get; set; }
    public int CreatorId { get; set; }
    public User Creator { get; set; } = null!;

    public ICollection<Participation> Participants { get; set; } = new List<Participation>();
    public ICollection<Operation> Operations { get; set; } = new List<Operation>();
}
