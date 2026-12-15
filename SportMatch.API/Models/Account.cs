using System.Text.Json.Serialization;

namespace SportMatch.API.Models;

public class Account : BaseEntity
{
    public string Username { get; init; } = string.Empty;

    [JsonIgnore] public string PasswordHash { get; set; } = string.Empty;

    // profile photo, null when the user has not set one
    [JsonIgnore] public byte[]? AvatarData { get; set; }

    [JsonIgnore] public string? AvatarContentType { get; set; }

    // when the photo was last changed, used as its version so browsers can cache it
    [JsonIgnore] public DateTime? AvatarUpdatedAt { get; set; }
}
