using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;

namespace Identity.Service.Mail;

public sealed class SmtpOptions
{
    public string Host { get; set; } = "localhost";
    public int Port { get; set; } = 1025;
    public bool UseTls { get; set; } // Gerçek mail sunucusunda true olmalı
    public string From { get; set; } = string.Empty;
    public string? UserName { get; set; }
    public string? Password { get; set; } // Yalnızca user-secrets içinde durur
}

// Maili SMTP ile gönderir. Geliştirirken karşıda Mailpit, yayında gerçek mail sunucusu olur.
public sealed class EmailSender(IOptions<SmtpOptions> options)
{
    private readonly SmtpOptions _options = options.Value;

    public async Task SendAsync(string to, string subject, string text, CancellationToken cancellationToken)
    {
        // 1) Mektubu yaz.
        var message = new MimeMessage();
        message.From.Add(MailboxAddress.Parse(_options.From));
        message.To.Add(MailboxAddress.Parse(to));
        message.Subject = subject;
        message.Body = new TextPart("plain") { Text = text };

        // 2) Postaneye bağlan, gerekiyorsa kimliğini göster.
        using var client = new SmtpClient { Timeout = 10_000 };
        await client.ConnectAsync(
            _options.Host,
            _options.Port,
            _options.UseTls ? SecureSocketOptions.StartTls : SecureSocketOptions.None,
            cancellationToken);

        if (!string.IsNullOrEmpty(_options.UserName))
        {
            await client.AuthenticateAsync(_options.UserName, _options.Password ?? string.Empty, cancellationToken);
        }

        // 3) Mektubu ver ve ayrıl.
        await client.SendAsync(message, cancellationToken);
        await client.DisconnectAsync(true, cancellationToken);
    }
}
