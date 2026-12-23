using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using MOPS.SmartConcrete.Mailbox.Dtos;
using Volo.Abp.Application.Services;

namespace MOPS.SmartConcrete.Mailbox
{
    // Centrul de coordonare
    public interface IMailboxAppService : IApplicationService
    {
        Task<List<InboundMessageDto>> GetInbound(GetInboundInput input);

        Task<InboundMessageDetailDto> Get(Guid id);

        Task<List<OutboundMessageDto>> GetOutbound();

        // intrarea mesajelor din exterior (server SMTP mock); anonim, cu cheie
        Task<InboundMessageDto> Receive(ReceiveMessageInput input);

        // simulator demo
        Task<InboundMessageDto> Simulate(SimulateScenarioInput input);

        Task<InboundMessageDto> Reprocess(Guid id);

        Task<MailboxStatusDto> GetStatus();
    }
}
