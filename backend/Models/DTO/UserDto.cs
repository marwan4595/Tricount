
public class UserDto
{
    public int Id { get; set; }
    public string Email { get; set; } = null!;
    public string FullName { get; set; } = null!;
    public string? Iban { get; set; }
    public string Role { get; set; } = null!;
}
