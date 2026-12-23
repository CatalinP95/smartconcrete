using System;
using System.Net.Mail;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Volo.Abp.DependencyInjection;

namespace MOPS.SmartConcrete.Mailbox
{
    // trimite prin SMTP dacă e configurat, altfel rămâne Mock
    public class OutboundMailer : ITransientDependency
    {
        public const string Signature = "Dispeceratul stației de betoane SmartConcrete\n(mesaj generat de sistemul de agenți; un dispecer verifică modificările escaladate)";

        private readonly IConfiguration _configuration;
        private readonly ILogger<OutboundMailer> _logger;

        public OutboundMailer(IConfiguration configuration, ILogger<OutboundMailer> logger)
        {
            _configuration = configuration;
            _logger = logger;
        }

        public string PlantAddress => _configuration["Mailbox:PlantAddress"] ?? "dispecerat@smartconcrete.local";
        public string? DispatcherEmail => _configuration["Mailbox:DispatcherEmail"];

        // inReplyTo = Message-ID-ul emailului primit, ca răspunsul să intre în același fir
        public async Task SendAsync(OutboundMessage message, string? inReplyTo = null)
        {
            var smtp = _configuration.GetSection("Mailbox:Smtp");
            if (!smtp.GetValue("Enabled", false) || string.IsNullOrWhiteSpace(message.ToAddress))
            {
                message.State = OutboundMessageStates.Mock;
                return;
            }
            try
            {
                using var client = new SmtpClient(smtp["Host"] ?? "localhost", smtp.GetValue("Port", 1025)) { Timeout = 5000 };
                var from = new MailAddress(smtp["From"] ?? PlantAddress, smtp["FromName"] ?? "SmartConcrete Dispecerat", Encoding.UTF8);
                using var mail = new MailMessage(from, new MailAddress(message.ToAddress, message.ToName, Encoding.UTF8))
                {
                    Subject = message.Subject,
                    SubjectEncoding = Encoding.UTF8,
                    Body = message.Body,
                    BodyEncoding = Encoding.UTF8,
                    IsBodyHtml = false,
                };
                if (!string.IsNullOrWhiteSpace(inReplyTo))
                {
                    mail.Headers.Add("In-Reply-To", inReplyTo);
                    mail.Headers.Add("References", inReplyTo);
                }
                await client.SendMailAsync(mail);
                message.State = OutboundMessageStates.Sent;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Trimiterea prin SMTP a eșuat; mesajul rămâne în aplicație");
                message.State = OutboundMessageStates.Mock;
                message.Error = $"SMTP indisponibil: {ex.Message}";
            }
        }
    }
}
