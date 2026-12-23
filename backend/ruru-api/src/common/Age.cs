namespace ruru_api.common;

/// <summary>Age rules shared by sign-up, onboarding and training plans.</summary>
public static class Age
{
    public const int Minimum = 18;

    /// <summary>Whole years between a date of birth and today (UTC).</summary>
    public static int Today(DateOnly dateOfBirth)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var age = today.Year - dateOfBirth.Year;
        if (dateOfBirth > today.AddYears(-age)) age--;
        return age;
    }

    /// <summary>Why this date of birth can't be accepted, or null when it's fine.</summary>
    public static string? Problem(DateOnly dateOfBirth) => Today(dateOfBirth) switch
    {
        < Minimum => $"ruru isn't open to under-{Minimum}s yet, but we're working on it.",
        > 120 => "Check your date of birth.",
        _ => null,
    };
}
