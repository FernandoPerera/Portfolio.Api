using System.ComponentModel.DataAnnotations;
using Portfolio.Api.Contact.Send.Infrastructure.Options;
using Shouldly;

namespace Portfolio.Api.Tests.Contact.Send.Infrastructure.Options;

public class RetryOptionsShould
{
    [Fact]
    public void GiveThePausesInOrder()
    {
        new RetryOptions { PausesInSeconds = [2, 10] }
            .GetPauses()
            .ShouldBe([TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(10)]);
    }

    [Theory]
    [InlineData(0, true)]
    [InlineData(-1, false)]
    public void OnlyAllowPausesThatAreNotNegative(int seconds, bool valid)
    {
        var options = new RetryOptions { PausesInSeconds = [seconds] };

        Validator.TryValidateObject(options, new ValidationContext(options), [], true).ShouldBe(valid);
    }
}
