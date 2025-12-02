namespace TricountApp.Models.Entities;

//TODO: à compléter/modifier

public class Operation
{
    public int Id { get; set; }
    public string Title { get; set; } = null!;
    public decimal Amount { get; set; }
    public DateOnly OperationDate { get; set; }
    public DateTime CreatedAt { get; set; }

    public int TricountId { get; set; }
    public Tricount Tricount { get; set; } = null!;

    public int InitiatorId { get; set; }
    public User Initiator { get; set; } = null!;

    public ICollection<Repartition> Repartitions { get; set; } = new List<Repartition>();
}
