using System.Net;
using System.Net.Mail;

namespace ruru_api.email;

/// <summary>
/// Sends plain-text email through any SMTP provider (Amazon SES included).
/// Settings: Email:Host, Email:Port, Email:Username, Email:Password, Email:From.
/// </summary>
public class SmtpEmailSender : IEmailSender
{
    private readonly IConfigurationSection _settings;

    public SmtpEmailSender(IConfiguration configuration)
    {
        _settings = configuration.GetSection("Email");
    }

    public async Task SendAsync(string to, string subject, string body)
    {
        using var client = new SmtpClient(_settings["Host"], _settings.GetValue("Port", 587))
        {
            EnableSsl = true,
            Credentials = new NetworkCredential(_settings["Username"], _settings["Password"]),
        };
        using var message = new MailMessage(_settings["From"]!, to, subject, body);
        await client.SendMailAsync(message);
    }
}
