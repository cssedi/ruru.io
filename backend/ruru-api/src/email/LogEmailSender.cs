namespace ruru_api.email;

/// <summary>
/// Stands in when Email:From isn't set. In Development it writes the email to the log, so links can be
/// followed without a mail provider. Anywhere else it only logs an error, because emails can hold reset links.
/// </summary>
public class LogEmailSender : IEmailSender
{
    private readonly ILogger<LogEmailSender> _logger;
    private readonly IHostEnvironment _environment;

    public LogEmailSender(ILogger<LogEmailSender> logger, IHostEnvironment environment)
    {
        _logger = logger;
        _environment = environment;
    }

    public Task SendAsync(string to, string subject, string body)
    {
        if (_environment.IsDevelopment())
        {
            _logger.LogInformation("Email to {To}: {Subject}\n{Body}", to, subject, body);
        }
        else
        {
            _logger.LogError("An email wasn't sent because Email:From isn't set.");
        }

        return Task.CompletedTask;
    }
}
