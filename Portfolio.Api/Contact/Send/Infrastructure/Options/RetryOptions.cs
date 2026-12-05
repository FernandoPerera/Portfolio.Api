using System.ComponentModel.DataAnnotations;

namespace Portfolio.Api.Contact.Send.Infrastructure.Options;

public record RetryOptions : IValidatableObject
{
    public int[] PausesInSeconds { get; init; } = [];

    public IReadOnlyList<TimeSpan> GetPauses() =>
        [.. PausesInSeconds.Select(seconds => TimeSpan.FromSeconds(seconds))];

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        var hasNegativePause = PausesInSeconds.Any(seconds => seconds < 0);
        if (hasNegativePause)
        {
            yield return new ValidationResult("A pause cannot be negative", [nameof(PausesInSeconds)]);
        }
    }
}
