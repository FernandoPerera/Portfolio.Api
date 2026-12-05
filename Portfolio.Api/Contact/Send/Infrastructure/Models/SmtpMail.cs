using MimeKit;
using Portfolio.Api.Contact.Send.Domain.Models;

namespace Portfolio.Api.Contact.Send.Infrastructure.Models;

public static class SmtpMail
{
    public static MimeMessage ToMimeMessage(ContactMail mail)
    {
        var message = new MimeMessage
        {
            Subject = mail.GetSubject(),
            Body = new TextPart("plain") { Text = mail.GetText() }
        };
        message.From.Add(new MailboxAddress(string.Empty, mail.GetFrom()));
        message.To.Add(new MailboxAddress(string.Empty, mail.GetTo()));
        message.ReplyTo.Add(new MailboxAddress(string.Empty, mail.GetReplyTo()));

        return message;
    }
}
