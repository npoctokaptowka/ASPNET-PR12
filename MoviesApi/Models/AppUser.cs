namespace MoviesApi.Models;

public sealed class AppUser
{
    public int Id { get; set; }
    public string Login { get; set; } = null!;
    public string NormalizedLogin { get; set; } = null!;
    public string PasswordHash { get; set; } = null!;
    public string Role { get; set; } = "User";
    public bool IsActive { get; set; } = true;
}
