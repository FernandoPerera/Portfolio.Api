using LanguageExt;
using Portfolio.Api.Shared.Domain.Errors;

namespace Portfolio.Api.Contact.Send.Domain.Models;

public class ContactMail
{
    private const string DefaultSubject = "New message from the portfolio";

    private readonly EmailAddress _from;
    private readonly EmailAddress _to;
    private readonly EmailAddress _replyTo;
    private readonly MailSubject _subject;
    private readonly MailText _text;

    private ContactMail(EmailAddress from, EmailAddress to, EmailAddress replyTo, MailSubject subject, MailText text)
    {
        _from = from;
        _to = to;
        _replyTo = replyTo;
        _subject = subject;
        _text = text;
    }

    public static Either<DomainError, ContactMail> Create(
        ContactMessage message,
        string givenSender,
        string givenRecipient
    ) =>
        from sender in EmailAddress.Create(givenSender)
        from recipient in EmailAddress.Create(givenRecipient)
        from replyTo in EmailAddress.Create(message.GetEmail())
        from subject in MailSubject.Create(DefaultSubject)
        from text in MailText.Create(message.GetEmail(), message.GetBody())
        select new ContactMail(sender, recipient, replyTo, subject, text);

    public string GetFrom() => _from.ToString();

    public string GetTo() => _to.ToString();

    public string GetReplyTo() => _replyTo.ToString();

    public string GetSubject() => _subject.ToString();

    public string GetText() => _text.ToString();
}
