namespace MedSync.BlazorApp.Services;

public class TokenProvider
{
    public string? AccessToken { get; set; }
    public string? Role { get; set; }
    public bool IsAuthenticated => !string.IsNullOrEmpty(AccessToken);
    public bool IsAdmin => Role == "Admin";
}
