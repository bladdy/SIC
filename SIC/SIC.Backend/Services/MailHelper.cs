using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Configuration;
using MimeKit;
using SIC.Shared.Response;
using System.Diagnostics;
using System.Net.Sockets;

namespace SIC.Backend.Services;

public class MailHelper : IMailHelper
{
    private readonly IConfiguration _configuration;
    private readonly ILogger<MailHelper> _logger;

    public MailHelper(IConfiguration configuration, ILogger<MailHelper> logger)
    {
        _configuration = configuration;
        _logger = logger;
    }

    public async Task<ActionResponse<string>> SendMailGmailAsync(string toName, string toEmail, string subject, string body)
    {
        var stopwatch = Stopwatch.StartNew();

        _logger.LogInformation(
            "[SendMail] Inicio. To='{ToEmail}' Subject='{Subject}' BodyLength={BodyLength}",
            toEmail,
            subject,
            body?.Length ?? 0);

        try
        {
            var from = _configuration["Mail:From"];
            var name = _configuration["Mail:NameEs"];
            var smtp = _configuration["Mail:Smtp"];
            var port = _configuration["Mail:Port"];
            var password = _configuration["Mail:Password"];

            _logger.LogInformation(
                "[SendMail] Config SMTP: From={From} Name={Name} Smtp={Smtp} Port={Port} PasswordSet={PasswordSet}",
                string.IsNullOrWhiteSpace(from) ? "(vacío)" : from,
                string.IsNullOrWhiteSpace(name) ? "(vacío)" : name,
                string.IsNullOrWhiteSpace(smtp) ? "(vacío)" : smtp,
                string.IsNullOrWhiteSpace(port) ? "(vacío)" : port,
                !string.IsNullOrWhiteSpace(password));

            if (string.IsNullOrWhiteSpace(from) || string.IsNullOrWhiteSpace(password))
            {
                _logger.LogError(
                    "[SendMail] Configuración de correo incompleta. Mail:From definido={FromDefined} Mail:Password definido={PasswordDefined}. No se intenta conectar.",
                    !string.IsNullOrWhiteSpace(from),
                    !string.IsNullOrWhiteSpace(password));

                return new ActionResponse<string>
                {
                    Success = false,
                    Message = "La configuración de correo (Mail:From / Mail:Password) no está definida."
                };
            }

            var message = new MimeMessage();

            message.From.Add(new MailboxAddress(name, from));
            message.To.Add(new MailboxAddress(toName, toEmail));
            message.Subject = subject;

            var bodyBuilder = new BodyBuilder
            {
                HtmlBody = body
            };

            message.Body = bodyBuilder.ToMessageBody();

            using var client = new SmtpClient();

            // Gmail SMTP: puerto 587 + STARTTLS
            _logger.LogInformation(
                "[SendMail] Conectando a {Smtp}:{Port} con StartTls (timeout por defecto={Timeout} ms)...",
                smtp,
                port,
                client.Timeout);

            await client.ConnectAsync(
                smtp!,
                int.Parse(port!),
                MailKit.Security.SecureSocketOptions.StartTls
            );

            _logger.LogInformation(
                "[SendMail] Conexión establecida. IsConnected={IsConnected} IsSecure={IsSecure} SslProtocol={SslProtocol}",
                client.IsConnected,
                client.IsSecure,
                client.SslProtocol);

            // Debe ser la cuenta Gmail + App Password
            _logger.LogInformation("[SendMail] Autenticando como {From}...", from);
            await client.AuthenticateAsync(from, password);
            _logger.LogInformation("[SendMail] Autenticación SMTP correcta.");

            _logger.LogInformation("[SendMail] Enviando mensaje...");
            await client.SendAsync(message);
            _logger.LogInformation("[SendMail] Mensaje aceptado por el servidor. MessageId={MessageId}", message.MessageId);

            await client.DisconnectAsync(true);
            stopwatch.Stop();

            _logger.LogInformation(
                "[SendMail] Correo enviado a '{ToEmail}' en {ElapsedMs} ms.",
                toEmail,
                stopwatch.ElapsedMilliseconds);

            return new ActionResponse<string>
            {
                Success = true,
                Result = toEmail
            };
        }
        catch (SmtpCommandException ex)
        {
            stopwatch.Stop();
            _logger.LogError(
                ex,
                "[SendMail] SmtpCommandException enviando a '{ToEmail}' en {ElapsedMs} ms. StatusCode={StatusCode} ErrorCode={ErrorCode}",
                toEmail,
                stopwatch.ElapsedMilliseconds,
                ex.StatusCode,
                ex.ErrorCode);

            return new ActionResponse<string>
            {
                Success = false,
                Message = ex.Message
            };
        }
        catch (SmtpProtocolException ex)
        {
            stopwatch.Stop();
            _logger.LogError(
                ex,
                "[SendMail] SmtpProtocolException enviando a '{ToEmail}' en {ElapsedMs} ms (fallo de protocolo/TLS).",
                toEmail,
                stopwatch.ElapsedMilliseconds);

            return new ActionResponse<string>
            {
                Success = false,
                Message = ex.Message
            };
        }
        catch (MailKit.Security.AuthenticationException ex)
        {
            stopwatch.Stop();
            _logger.LogError(
                ex,
                "[SendMail] AuthenticationException (credenciales SMTP) enviando a '{ToEmail}' en {ElapsedMs} ms.",
                toEmail,
                stopwatch.ElapsedMilliseconds);

            return new ActionResponse<string>
            {
                Success = false,
                Message = ex.Message
            };
        }
        catch (System.Security.Authentication.AuthenticationException ex)
        {
            stopwatch.Stop();
            _logger.LogError(
                ex,
                "[SendMail] AuthenticationException (TLS) enviando a '{ToEmail}' en {ElapsedMs} ms.",
                toEmail,
                stopwatch.ElapsedMilliseconds);

            return new ActionResponse<string>
            {
                Success = false,
                Message = ex.Message
            };
        }
        catch (SocketException ex)
        {
            stopwatch.Stop();
            _logger.LogError(
                ex,
                "[SendMail] SocketException enviando a '{ToEmail}' en {ElapsedMs} ms. SocketErrorCode={SocketErrorCode} (posible puerto bloqueado o DNS).",
                toEmail,
                stopwatch.ElapsedMilliseconds,
                ex.SocketErrorCode);

            return new ActionResponse<string>
            {
                Success = false,
                Message = ex.Message
            };
        }
        catch (Exception ex) when (ex is TimeoutException or OperationCanceledException)
        {
            stopwatch.Stop();
            _logger.LogError(
                ex,
                "[SendMail] Timeout/Cancelación enviando a '{ToEmail}' tras {ElapsedMs} ms.",
                toEmail,
                stopwatch.ElapsedMilliseconds);

            return new ActionResponse<string>
            {
                Success = false,
                Message = ex.Message
            };
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            _logger.LogError(
                ex,
                "[SendMail] Excepción no controlada enviando a '{ToEmail}' en {ElapsedMs} ms. Tipo={ExceptionType} Inner={InnerMessage}",
                toEmail,
                stopwatch.ElapsedMilliseconds,
                ex.GetType().FullName,
                ex.InnerException?.Message);

            return new ActionResponse<string>
            {
                Success = false,
                Message = ex.Message
            };
        }
    }
}
