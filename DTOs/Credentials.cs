using System.ComponentModel.DataAnnotations;

public record Credentials(string Email, string Password)
{
    public bool Valid()
    {
        return !string.IsNullOrWhiteSpace(Password)
            && !string.IsNullOrWhiteSpace(Email)
            && new EmailAddressAttribute().IsValid(Email.Trim());
    }

    public string NormalizedEmail()
    {
        return Email.Trim().ToLowerInvariant();
    }
}
