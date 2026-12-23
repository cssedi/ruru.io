using Amazon.SimpleEmailV2;
using Amazon.SimpleEmailV2.Model;

namespace ruru_api.email;

/// <summary>
/// Sends plain-text email through Amazon SES. It signs in as the server's own AWS role, so there's no password to keep.
/// Setting: Email:From, an address on a domain verified in SES.
/// </summary>
public class SesEmailSender : IEmailSender
{
    private readonly IAmazonSimpleEmailServiceV2 _ses;
    private readonly string _from;

    public SesEmailSender(IAmazonSimpleEmailServiceV2 ses, IConfiguration configuration)
    {
        _ses = ses;
        _from = configuration["Email:From"]!;
    }

    public Task SendAsync(string to, string subject, string body) =>
        _ses.SendEmailAsync(new SendEmailRequest
        {
            FromEmailAddress = _from,
            Destination = new Destination { ToAddresses = [to] },
            Content = new EmailContent
            {
                Simple = new Message
                {
                    Subject = new Content { Data = subject, Charset = "UTF-8" },
                    Body = new Body { Text = new Content { Data = body, Charset = "UTF-8" } },
                },
            },
        });
}
