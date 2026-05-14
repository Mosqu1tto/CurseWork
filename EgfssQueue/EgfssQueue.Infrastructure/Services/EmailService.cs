using MailKit.Net.Smtp;
using MimeKit;

namespace EgfssQueue.Infrastructure.Services;

public class EmailService
{
    private readonly string _smtpHost;
    private readonly int _smtpPort;
    private readonly string _fromEmail;
    private readonly string _fromName;
    private readonly string _password;

    public EmailService(string smtpHost, int smtpPort, string fromEmail, string fromName, string password)
    {
        _smtpHost = smtpHost;
        _smtpPort = smtpPort;
        _fromEmail = fromEmail;
        _fromName = fromName;
        _password = password;
    }

    public async Task SendTicketEmailAsync(string toEmail, string userName, string ticketNumber, string serviceName, string date, string time, string branchName, byte[] pdfAttachment)
    {
        var message = new MimeMessage();
        message.From.Add(new MailboxAddress(_fromName, _fromEmail));
        message.To.Add(new MailboxAddress(userName, toEmail));
        message.Subject = $"ЕГФСС ПМР — Ваш талон {ticketNumber}";

        var builder = new BodyBuilder();
        builder.HtmlBody = $@"
            <div style='font-family: Arial, sans-serif; max-width: 600px; margin: 0 auto;'>
                <div style='background: #1a3c6e; color: white; padding: 20px; text-align: center;'>
                    <h2 style='margin: 0;'>ЕГФСС ПМР</h2>
                    <p style='margin: 5px 0 0; opacity: 0.8; font-size: 14px;'>Электронная очередь</p>
                </div>
                <div style='padding: 25px; background: #f9f9f9;'>
                    <p>Уважаемый(ая) <strong>{userName}</strong>,</p>
                    <p>Вы успешно записаны на приём. Данные вашей записи:</p>
                    <table style='width: 100%; border-collapse: collapse; margin: 15px 0;'>
                        <tr><td style='padding: 8px; font-weight: bold; color: #555;'>Номер талона:</td><td style='padding: 8px; font-size: 18px; color: #1a3c6e; font-weight: bold;'>{ticketNumber}</td></tr>
                        <tr style='background: white;'><td style='padding: 8px; font-weight: bold; color: #555;'>Услуга:</td><td style='padding: 8px;'>{serviceName}</td></tr>
                        <tr><td style='padding: 8px; font-weight: bold; color: #555;'>Дата:</td><td style='padding: 8px;'>{date}</td></tr>
                        <tr style='background: white;'><td style='padding: 8px; font-weight: bold; color: #555;'>Время:</td><td style='padding: 8px;'>{time}</td></tr>
                        <tr><td style='padding: 8px; font-weight: bold; color: #555;'>Филиал:</td><td style='padding: 8px;'>{branchName}</td></tr>
                    </table>
                    <p style='color: #856404; background: #fff3cd; padding: 12px; border-radius: 6px;'>
                        ⚠️ Пожалуйста, не забудьте взять с собой все необходимые документы. PDF-талон прикреплён к данному письму.
                    </p>
                </div>
                <div style='padding: 15px; text-align: center; color: #999; font-size: 12px;'>
                    Данное сообщение сформировано автоматически. Пожалуйста, не отвечайте на него.
                </div>
            </div>";

        builder.Attachments.Add($"Талон_{ticketNumber}.pdf", pdfAttachment, ContentType.Parse("application/pdf"));
        message.Body = builder.ToMessageBody();

        using var client = new SmtpClient();
        try
        {
            await client.ConnectAsync(_smtpHost, _smtpPort, MailKit.Security.SecureSocketOptions.StartTls);
            await client.AuthenticateAsync(_fromEmail, _password);
            await client.SendAsync(message);
            await client.DisconnectAsync(true);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[EmailService] Error: {ex.Message}");
            // Don't throw — email failure should not break the booking flow
        }
    }

    public async Task SendVerificationCodeAsync(string toEmail, string code)
    {
        var message = new MimeMessage();
        message.From.Add(new MailboxAddress(_fromName, _fromEmail));
        message.To.Add(new MailboxAddress(toEmail, toEmail));
        message.Subject = "ЕГФСС ПМР — Код подтверждения регистрации";

        var builder = new BodyBuilder();
        builder.HtmlBody = $@"
            <div style='font-family: Arial, sans-serif; max-width: 600px; margin: 0 auto;'>
                <div style='background: #1a3c6e; color: white; padding: 20px; text-align: center;'>
                    <h2 style='margin: 0;'>ЕГФСС ПМР</h2>
                    <p style='margin: 5px 0 0; opacity: 0.8; font-size: 14px;'>Электронная очередь</p>
                </div>
                <div style='padding: 25px; background: #f9f9f9; text-align: center;'>
                    <p style='font-size: 16px; color: #333;'>Здравствуйте!</p>
                    <p style='font-size: 14px; color: #555;'>Для завершения регистрации введите следующий 4-значный код:</p>
                    <div style='margin: 20px 0;'>
                        <span style='display: inline-block; padding: 15px 30px; background: #ffffff; border: 2px dashed #1a3c6e; border-radius: 8px; font-size: 28px; font-weight: bold; color: #a3151a; letter-spacing: 4px;'>{code}</span>
                    </div>
                    <p style='font-size: 12px; color: #888; margin-top: 20px;'>Код действителен в течение 5 минут. Если вы не запрашивали этот код, просто проигнорируйте данное письмо.</p>
                </div>
                <div style='padding: 15px; text-align: center; color: #999; font-size: 12px;'>
                    Данное сообщение сформировано автоматически. Пожалуйста, не отвечайте на него.
                </div>
            </div>";

        message.Body = builder.ToMessageBody();

        using var client = new SmtpClient();
        try
        {
            await client.ConnectAsync(_smtpHost, _smtpPort, MailKit.Security.SecureSocketOptions.StartTls);
            await client.AuthenticateAsync(_fromEmail, _password);
            await client.SendAsync(message);
            await client.DisconnectAsync(true);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[EmailService] Verification Email Error: {ex.Message}");
            throw new Exception("Не удалось отправить код на указанный email.");
        }
    }
}
