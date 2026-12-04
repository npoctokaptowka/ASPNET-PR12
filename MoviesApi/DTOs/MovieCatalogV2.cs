namespace MoviesApi.DTOs;

public sealed record MovieCatalogV2(IReadOnlyList<CatalogMovieV2> Items, CatalogPageV2 Pagination);
public sealed record CatalogPageV2(int Page, int PageSize, int TotalCount);
public sealed record CatalogMovieV2(int Id, MovieDetailsV2 Details, MovieMetadataV2 Metadata, MovieAvailabilityV2 Availability);
public sealed record MovieDetailsV2(string Title, string Director, string? Country, string? Genre, int? ReleaseYear);
public sealed record MovieMetadataV2(decimal Rating, int DurationMinutes, DateTime CreatedAt);
public sealed record MovieAvailabilityV2(bool IsAvailable, IReadOnlyList<RentalSummaryDTO> Rentals);
