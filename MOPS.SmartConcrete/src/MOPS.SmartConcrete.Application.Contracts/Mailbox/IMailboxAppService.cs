using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using MOPS.SmartConcrete.Mailbox.Dtos;
using Volo.Abp.Application.Services;

namespace MOPS.SmartConcrete.Mailbox
{
    // Centrul de coordonare: mesajele care sosesc singure, ce au decis agenții, ce s-a trimis înapoi.
    public interface IMailboxAppService : IApplicationService
    {
        Task<List<InboundMessageDto>> GetInbound(GetInboundInput input);

        Task<InboundMessageDetailDto> Get(Guid id);

        Task<List<OutboundMessageDto>> GetOutbound();

        // Punctul de intrare al mesajelor din exterior (server SMTP mock, conector real). Anonim, cu cheie.
        Task<InboundMessageDto> Receive(ReceiveMessageInput input);

        // Simulatorul demo: creează un mesaj realist din comenzile deschise reale.
        Task<InboundMessageDto> Simulate(SimulateScenarioInput input);

        Task<InboundMessageDto> Reprocess(Guid id);

        Task<MailboxStatusDto> GetStatus();
    }
}
