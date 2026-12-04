namespace MoviesApi.DTOs
{
    public class MovieDTO
    {
        public bool IsAvailable { get; set; }
        public List<RentalSummaryDTO> Rentals { get; set; } = [];

        public int Id { get; set; }

        public string Title { get; set; } = null!;

        public string Director { get; set; } = null!;

        public string? Country { get; set; }

        public string? Genre { get; set; }

        public int? ReleaseYear { get; set; }

        public decimal Rating { get; set; }

        public int Duration { get; set; }

        public DateTime CreatedAt { get; set; }
    }
}
