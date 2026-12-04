using System.ComponentModel.DataAnnotations;

namespace MoviesApi.DTOs;

public record RentalSummaryDTO(int Id, DateTime ReservedAt, DateTime? ReturnedAt);
public record MovieSummaryDTO(int Id, string Title, bool IsAvailable);

public record RentalDTO(int Id, int MovieId, int? OwnerId, MovieSummaryDTO Movie, string Customer,
    DateTime ReservedAt, DateTime? ReturnedAt);

public record CreateRentalDTO(
    [Range(1, int.MaxValue)] int MovieId,
    [Required, StringLength(120)] string Customer);

public record UpdateRentalDTO([Required, StringLength(120)] string Customer);
public record PatchRentalDTO([StringLength(120), RegularExpression(@"(?s).*\S.*")] string? Customer);
