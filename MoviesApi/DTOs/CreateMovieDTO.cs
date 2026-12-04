using System.ComponentModel.DataAnnotations;

namespace MoviesApi.DTOs
{
    public class CreateMovieDTO
    {
        public string Title { get; set; } = null!;

        public string Director { get; set; } = null!;

        public string? Country { get; set; }

        public string? Genre { get; set; }

        public int? ReleaseYear { get; set; }

        [Range(typeof(decimal), "-99.9", "99.9")]
        public decimal Rating { get; set; }

        public int Duration { get; set; }
    }
}
