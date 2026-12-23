using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using MOPS.SmartConcrete.Events.Dtos;
using Volo.Abp.Application.Services;

namespace MOPS.SmartConcrete.Events
{
    // evenimente externe (vreme, trafic, stație)
    public interface IEventsAppService : IApplicationService
    {
        Task<List<ExternalEventDto>> GetAll();

        Task<ExternalEventDto> Get(Guid id);

        // webhook, anonim, cu cheie
        Task<ExternalEventDto> Receive(ReceiveEventInput input);

        Task<ExternalEventDto> Simulate(SimulateEventInput input);

        // trimite înștiințarea redactată de agent (decizia dispecerului)
        Task<ExternalEventDto> Notify(Guid id);

        Task<ExternalEventDto> Close(Guid id);

        List<EventScenarioDto> GetScenarios();
    }
}
