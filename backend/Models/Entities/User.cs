namespace TricountApp.Models.Entities;

using System.ComponentModel.DataAnnotations.Schema;

//TODO: à compléter/modifier
public enum Role { BasicUser, Admin }
public class User
{
    public int Id { get; set; }
    public string Email { get; set; } = null!;
    public string Password { get; set; } = null!;
    public string Name { get; set; } = null!;
    public string? Iban { get; set; }
    public string Role { get; set; } = "basic_user";

    public ICollection<Participation> Participations { get; set; } = new List<Participation>();
    public ICollection<Operation> InitiatedOperations { get; set; } = new List<Operation>();
    public ICollection<Repartition> Repartitions { get; set; } = new List<Repartition>();
}
