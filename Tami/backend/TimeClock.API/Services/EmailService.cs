using System.Net;
using System.Net.Mail;

namespace TimeClock.API.Services;

public interface IEmailService
{
    Task SendPasswordResetCodeAsync(string toEmail, string firstName, string code);
}

public class EmailService : IEmailService
{
    private readonly IConfiguration _config;
    private readonly ILogger<EmailService> _logger;

    public EmailService(IConfiguration config, ILogger<EmailService> logger)
    {
        _config = config;
        _logger = logger;
    }

    public async Task SendPasswordResetCodeAsync(string toEmail, string firstName, string code)
    {
        var smtpHost = _config["Email:SmtpHost"]
            ?? throw new InvalidOperationException("Email:SmtpHost is not configured.");
        var smtpPort = int.Parse(_config["Email:SmtpPort"] ?? "587");
        var smtpUser = _config["Email:SmtpUser"]
            ?? throw new InvalidOperationException("Email:SmtpUser is not configured.");
        var smtpPass = _config["Email:SmtpPassword"]
            ?? throw new InvalidOperationException("Email:SmtpPassword is not configured.");
        var fromEmail = _config["Email:FromEmail"] ?? smtpUser;
        var fromName = _config["Email:FromName"] ?? "TimeClock";
        var enableSsl = bool.Parse(_config["Email:EnableSsl"] ?? "true");

        using var client = new SmtpClient(smtpHost, smtpPort)
        {
            Credentials = new NetworkCredential(smtpUser, smtpPass),
            EnableSsl = enableSsl
        };

        var mail = new MailMessage
        {
            From = new MailAddress(fromEmail, fromName),
            Subject = "TimeClock - Password Reset Code",
            IsBodyHtml = true,
            Body = $"""
                <div style="font-family:-apple-system,BlinkMacSystemFont,'Segoe UI',Roboto,sans-serif;max-width:480px;margin:0 auto;padding:32px 24px;background:#f8fafc;border-radius:12px;">
                  <h2 style="color:#1e293b;margin-bottom:8px;">Password Reset</h2>
                  <p style="color:#475569;">Hello {firstName},</p>
                  <p style="color:#475569;">Use the code below to reset your TimeClock password. It expires in <strong>15 minutes</strong>.</p>
                  <div style="background:#fff;border:1px solid #e2e8f0;border-radius:8px;padding:24px;text-align:center;margin:24px 0;">
                    <span style="font-size:36px;font-weight:700;letter-spacing:10px;color:#3b82f6;">{code}</span>
                  </div>
                  <p style="color:#94a3b8;font-size:13px;">If you did not request a password reset, you can safely ignore this email.</p>
                </div>
                """
        };
        mail.To.Add(toEmail);

        await client.SendMailAsync(mail);
        _logger.LogInformation("Password reset code sent to {Email}", toEmail);
    }
}
