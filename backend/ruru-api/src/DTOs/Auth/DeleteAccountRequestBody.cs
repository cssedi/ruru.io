namespace ruru_api.DTOs.Auth;

public class DeleteAccountRequestBody
{
    /// <summary>Asked for again, so a phone left unlocked isn't enough to delete someone's account.</summary>
    public string Password { get; set; } = null!;
}
