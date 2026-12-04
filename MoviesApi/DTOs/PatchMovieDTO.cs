using System.ComponentModel.DataAnnotations;

namespace MoviesApi.DTOs
{
    // Все поля nullable: null означает «это поле не трогаем»
    public class PatchMovieDTO
    {
        public string? Title { get; set; }

        public string? Director { get; set; }

        public string? Country { get; set; }

        public string? Genre { get; set; }

        public int? ReleaseYear { get; set; }

        [Range(typeof(decimal), "-99.9", "99.9")]
        public decimal? Rating { get; set; }

        public int? Duration { get; set; }
    }
}
