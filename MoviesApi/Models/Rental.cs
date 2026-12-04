namespace MoviesApi.Models;

public class Rental
{
    public int Id { get; set; }
    public int? OwnerId { get; set; }

    public int MovieId { get; set; }
    public Movie Movie { get; set; } = null!;
    public string Customer { get; set; } = null!;
    public DateTime ReservedAt { get; set; }
    public DateTime? ReturnedAt { get; set; }
}
