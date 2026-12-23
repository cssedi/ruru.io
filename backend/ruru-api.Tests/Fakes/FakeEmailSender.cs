using ruru_api.email;

namespace ruru_api.Tests.Fakes;

/// <summary>Keeps sent emails in memory, so tests can follow the links in them.</summary>
public class FakeEmailSender : IEmailSender
{
    public List<(string To, string Subject, string Body)> Sent { get; } = [];
    public bool Fails { get; set; }

    public Task SendAsync(string to, string subject, string body)
    {
        if (Fails) throw new InvalidOperationException("The mail server is down.");
        Sent.Add((to, subject, body));
        return Task.CompletedTask;
    }
}
