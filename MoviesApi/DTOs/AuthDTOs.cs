using System.ComponentModel.DataAnnotations;

namespace MoviesApi.DTOs;

public sealed record RegisterDTO(
    [Required, RegularExpression("[a-zA-Z0-9._-]{3,100}")] string Login,
    [Required, StringLength(128, MinimumLength = 8)] string Password);

public sealed record LoginDTO(
    [Required, StringLength(100)] string Login,
    [Required, StringLength(128)] string Password);

public sealed record UserDTO(int Id, string Login, string Role);
public sealed record TokenDTO(string AccessToken, DateTime ExpiresAt, UserDTO User);
