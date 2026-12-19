using System.Text;
using System.Text.Json;
using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using MimeKit;

namespace MessMate.BLL.Services;

public class EmailService : IEmailService
{
    // One static HttpClient for the whole app; Render's free instance should not open a new socket pool per email.
    private static readonly HttpClient BrevoHttpClient = new HttpClient();
    private const string BrevoEndpoint = "https://api.brevo.com/v3/smtp/email";

    private readonly string _host;
    private readonly int _port;
    private readonly string _username;
    private readonly string _password;
    private readonly string _fromEmail;
    private readonly string _fromName;
    private readonly string _brevoApiKey;
    private readonly string _brevoSenderEmail;
    private readonly string _brevoSenderName;
    private readonly ILogger<EmailService> _logger;
    // Only local Development may print the OTP; deployed logs (Render) must never hold a live code.
    private readonly bool _isDevelopment;

    public EmailService(IConfiguration configuration, ILogger<EmailService> logger)
    {
        _logger = logger;

        // Both env vars are absent in production, so anything other than Development counts as production.
        string environmentName = configuration["ASPNETCORE_ENVIRONMENT"] ?? configuration["DOTNET_ENVIRONMENT"] ?? "Production";
        _isDevelopment = string.Equals(environmentName, "Development", StringComparison.OrdinalIgnoreCase);

        // SmtpSettings is read once here so every send uses the same config values.
        var smtpSettings = configuration.GetSection("SmtpSettings");
        _host = smtpSettings["Host"] ?? string.Empty;
        _username = smtpSettings["Username"] ?? string.Empty;
        _password = smtpSettings["Password"] ?? string.Empty;
        _fromEmail = smtpSettings["FromEmail"] ?? string.Empty;

        // The name the recipient sees in their inbox; "MessMate" is a safe default.
        _fromName = smtpSettings["FromName"] ?? "MessMate";

        // Brevo HTTP settings; Render blocks outbound SMTP, so this path is used when a key is present.
        var brevoSettings = configuration.GetSection("BrevoSettings");
        _brevoApiKey = brevoSettings["ApiKey"] ?? string.Empty;
        _brevoSenderEmail = brevoSettings["SenderEmail"] ?? string.Empty;
        _brevoSenderName = brevoSettings["SenderName"] ?? "MessMate BD";

        // Fall back to the SMTP FromEmail so a missing SenderEmail does not silently disable Brevo.
        if (string.IsNullOrWhiteSpace(_brevoSenderEmail))
        {
            _brevoSenderEmail = _fromEmail;
        }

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
        var subject = $"MessMate {purpose} code";
        var bodyText = $"Your MessMate {purpose} code is {otpCode}.\n\n" +
                       "It expires in 10 minutes. If you did not ask for it, ignore this email.";

        // Prefer Brevo HTTP when configured because Render blocks outbound SMTP ports.
        if (IsBrevoConfigured() == true)
        {
            var brevoSent = await SendViaBrevoAsync(toEmail, subject, bodyText);
            if (brevoSent == true)
            {
                return;
            }
            // A failed Brevo call already logged a warning; fall through to the old path below.
        }

        // Developers have no real app password, so the code must still reach the test runner.
        if (IsSmtpConfigured() == false)
        {
            _logger.LogWarning("SMTP is not configured. Write a real app password in appsettings to send real mail.");
            WriteDevelopmentOtpLine(toEmail, otpCode, purpose);
            return;
        }

        var message = new MimeMessage();
        message.From.Add(new MailboxAddress(_fromName, _fromEmail));
        message.To.Add(MailboxAddress.Parse(toEmail));
        message.Subject = subject;

        var body = new TextPart("plain");
        body.Text = bodyText;
        message.Body = body;

        // Render free blocks outbound SMTP, so a connect can hang forever; 10 seconds keeps register and login fast.
        using var sendTimeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        try
        {
            using var client = new SmtpClient();
            client.Timeout = 10_000;
            // Auto picks SSL on 465 and STARTTLS on 587, so one setting works for both hosts.
            await client.ConnectAsync(_host, _port, SecureSocketOptions.Auto, sendTimeout.Token);
            await client.AuthenticateAsync(_username, _password, sendTimeout.Token);
            await client.SendAsync(message, sendTimeout.Token);
            await client.DisconnectAsync(true, sendTimeout.Token);
        }
        catch (Exception ex)
        {
            // The account and OTP row are already saved, so a blocked mail server must not fail the request.
            _logger.LogWarning(ex, "SMTP send failed for {Email}.", toEmail);
            WriteDevelopmentOtpLine(toEmail, otpCode, purpose);
        }
    }

    private async Task<bool> SendViaBrevoAsync(string toEmail, string subject, string bodyText)
    {
        // Brevo expects its own JSON shape; anonymous objects keep this file free of extra DTO classes.
        var payload = new
        {
            sender = new { email = _brevoSenderEmail, name = _brevoSenderName },
            to = new[] { new { email = toEmail } },
            subject = subject,
            textContent = bodyText
        };

        using var request = new HttpRequestMessage(HttpMethod.Post, BrevoEndpoint);
        request.Headers.Add("api-key", _brevoApiKey);
        var json = JsonSerializer.Serialize(payload);
        request.Content = new StringContent(json, Encoding.UTF8, "application/json");

        using var sendTimeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        try
        {
            using var response = await BrevoHttpClient.SendAsync(request, sendTimeout.Token);
            if (response.IsSuccessStatusCode == true)
            {
                return true;
            }

            // Log only the status code; never log the key, the OTP, or the request body.
            _logger.LogWarning("Brevo send failed for {Email} with status {StatusCode}.", toEmail, (int)response.StatusCode);
            return false;
        }
        catch (Exception ex)
        {
            // Never let an email outage fail the register or login request; the caller falls back to SMTP.
            _logger.LogWarning(ex, "Brevo send failed for {Email}.", toEmail);
            return false;
        }
    }

    private bool IsBrevoConfigured()
    {
        if (string.IsNullOrWhiteSpace(_brevoApiKey))
        {
            return false;
        }

        if (LooksLikePlaceholder(_brevoApiKey) == true)
        {
            return false;
        }

        if (string.IsNullOrWhiteSpace(_brevoSenderEmail))
        {
            return false;
        }

        return true;
    }

    private bool LooksLikePlaceholder(string value)
    {
        var lowered = value.ToLowerInvariant();
        if (lowered.Contains("your") ||
            lowered.Contains("placeholder") ||
            lowered.Contains("change_me") ||
            lowered.Contains("replace-with"))
        {
            return true;
        }

        return false;
    }

    private void WriteDevelopmentOtpLine(string toEmail, string otpCode, string purpose)
    {
        // One exact line so local automated tests can read the code from the process output.
        if (_isDevelopment)
        {
            Console.WriteLine($"[OTP] {toEmail} {otpCode} {purpose}");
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
        if (LooksLikePlaceholder(_password) == true)
        {
            return false;
        }

        return true;
    }
}
