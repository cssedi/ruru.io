namespace ruru_api.email;

public interface IEmailSender
{
    Task SendAsync(string to, string subject, string body);
}
