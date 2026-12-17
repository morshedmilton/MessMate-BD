using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using MimeKit;

namespace MessMate.BLL.Services;

public class EmailService : IEmailService
{
    private readonly string _host;
    private readonly int _port;
    private readonly string _username;
    private readonly string _password;
    private readonly string _fromEmail;
    private readonly string _fromName;
    private readonly ILogger<EmailService> _logger;

    public EmailService(IConfiguration configuration, ILogger<EmailService> logger)
    {
        _logger = logger;

        // SmtpSettings is read once here so every send uses the same config values.
        var smtpSettings = configuration.GetSection("SmtpSettings");
        _host = smtpSettings["Host"] ?? string.Empty;
        _username = smtpSettings["Username"] ?? string.Empty;
        _password = smtpSettings["Password"] ?? string.Empty;
        _fromEmail = smtpSettings["FromEmail"] ?? string.Empty;

        // The name the recipient sees in their inbox; "MessMate" is a safe default.
        _fromName = smtpSettings["FromName"] ?? "MessMate";

        // TryParse keeps us off the configuration binder package; 587 is the usual submission port.
        _port = 587;
        var portText = smtpSettings["Port"];
        if (int.TryParse(portText, out var port) && port > 0)
        {
            _port = port;
        }
    }

    public async Task SendOtpEmailAsync(string toEmail, string otpCode, string purpose)
    {
        // Developers have no real app password, so the code must still reach the test runner.
        if (IsSmtpConfigured() == false)
        {
            _logger.LogWarning("SMTP is not configured. Write a real app password in appsettings to send real mail.");
            // One exact line so automated tests can read the code from the process output.
            Console.WriteLine($"[OTP] {toEmail} {otpCode} {purpose}");
            return;
        }

        var message = new MimeMessage();
        message.From.Add(new MailboxAddress(_fromName, _fromEmail));
        message.To.Add(MailboxAddress.Parse(toEmail));
        message.Subject = $"MessMate {purpose} code";

        var body = new TextPart("plain");
        body.Text = $"Your MessMate {purpose} code is {otpCode}.\n\n" +
                    "It expires in 10 minutes. If you did not ask for it, ignore this email.";
        message.Body = body;

        using (var client = new SmtpClient())
        {
            // Auto picks SSL on 465 and STARTTLS on 587, so one setting works for both hosts.
            await client.ConnectAsync(_host, _port, SecureSocketOptions.Auto);
            await client.AuthenticateAsync(_username, _password);
            await client.SendAsync(message);
            await client.DisconnectAsync(true);
        }
    }

    private bool IsSmtpConfigured()
    {
        // An empty host can never be connected to, so that also counts as "not configured".
        if (string.IsNullOrWhiteSpace(_host))
        {
            return false;
        }

        if (string.IsNullOrWhiteSpace(_password))
        {
            return false;
        }

        // The repo's appsettings still ships "replace-with-smtp-password", so catch that too.
        var lowered = _password.ToLowerInvariant();
        if (lowered.Contains("your") ||
            lowered.Contains("placeholder") ||
            lowered.Contains("change_me") ||
            lowered.Contains("replace-with"))
        {
            return false;
        }

        return true;
    }
}
