using MimeKit;
using Portfolio.Api.Contact.Send.Infrastructure.Models;
using Portfolio.Api.Tests.Contact.Send.Domain.Builders;
using Shouldly;

namespace Portfolio.Api.Tests.Contact.Send.Infrastructure.Models;

public class SmtpMailShould
{
    [Fact]
    public void KeepEveryPartOfTheMail()
    {
        var contactMail = ContactMailBuilder.Build();

        var message = SmtpMail.ToMimeMessage(contactMail);

        message.From.Mailboxes.ShouldHaveSingleItem().Address.ShouldBe(contactMail.GetFrom());
        message.To.Mailboxes.ShouldHaveSingleItem().Address.ShouldBe(contactMail.GetTo());
        message.ReplyTo.Mailboxes.ShouldHaveSingleItem().Address.ShouldBe(contactMail.GetReplyTo());
        message.Subject.ShouldBe(contactMail.GetSubject());
        message.TextBody.ShouldBe(contactMail.GetText());
    }
}
