using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Configuration;
using MOPS.SmartConcrete.Agents;
using MOPS.SmartConcrete.Events.Dtos;
using MOPS.SmartConcrete.Mailbox;
using MOPS.SmartConcrete.Mailbox.Dtos;
using MOPS.SmartConcrete.OrderConstraints;
using MOPS.SmartConcrete.Permissions;
using Volo.Abp;
using Volo.Abp.Application.Services;
using Volo.Abp.Authorization;
using Volo.Abp.Domain.Repositories;

namespace MOPS.SmartConcrete.Events
{
    [Authorize(SmartConcretePermissions.Orders.Default)]
    public class EventsAppService : ApplicationService, IEventsAppService
    {
        private static readonly List<EventScenarioDto> Scenarios = new()
        {
            new() { Key = "ploaie", Title = "Ploaie torențială", Description = "Avertizare meteo pe ziua cu cele mai multe livrări, 06:00–12:00: planificatorul propune mutarea turnărilor după ploaie." },
            new() { Key = "pana_statie", Title = "Pană la stație", Description = "Stația comenzilor de mâine se oprește 06:00–14:00: comenzile sunt mutate la cealaltă stație sau după repornire." },
            new() { Key = "trafic", Title = "Drum închis", Description = "Trafic blocat în jurul primei livrări: șoferii pleacă mai devreme, clientul e anunțat." },
        };

        private readonly IRepository<ExternalEvent, Guid> _eventRepository;
        private readonly IRepository<OrderConstraint, Guid> _constraintRepository;
        private readonly IRepository<OutboundMessage, Guid> _outboundRepository;
        private readonly EventProcessor _processor;
        private readonly AgentAnalysisService _analysis;
        private readonly OutboundMailer _mailer;
        private readonly IConfiguration _configuration;

        public EventsAppService(IRepository<ExternalEvent, Guid> eventRepository, IRepository<OrderConstraint, Guid> constraintRepository,
            IRepository<OutboundMessage, Guid> outboundRepository, EventProcessor processor, AgentAnalysisService analysis,
            OutboundMailer mailer, IConfiguration configuration)
        {
            _eventRepository = eventRepository;
            _constraintRepository = constraintRepository;
            _outboundRepository = outboundRepository;
            _processor = processor;
            _analysis = analysis;
            _mailer = mailer;
            _configuration = configuration;
        }

        public List<EventScenarioDto> GetScenarios() => Scenarios;

        public async Task<List<ExternalEventDto>> GetAll()
        {
            var query = await _eventRepository.GetQueryableAsync();
            var list = await AsyncExecuter.ToListAsync(query.OrderByDescending(e => e.ReceivedAt).Take(50));
            return list.Select(e => ToDto(e, null)).ToList();
        }

        public async Task<ExternalEventDto> Get(Guid id)
        {
            var ev = await _eventRepository.GetAsync(id);
            var constraints = await _constraintRepository.WithDetailsAsync(x => x.OrderFk, x => x.OrderFk.ClientListsFk);
            var list = await AsyncExecuter.ToListAsync(constraints.Where(c => c.ExternalEventId == id).OrderBy(c => c.CreationTime));
            return ToDto(ev, list);
        }

        // webhook (meteo, trafic) sau send_event.py
        [AllowAnonymous]
        public async Task<ExternalEventDto> Receive(ReceiveEventInput input)
        {
            var expected = _configuration["Mailbox:InboundApiKey"];
            if (string.IsNullOrWhiteSpace(expected) || !string.Equals(expected, input.ApiKey, StringComparison.Ordinal))
                throw new AbpAuthorizationException("Cheia API lipsește sau este greșită (Mailbox:InboundApiKey).");
            if (input.EndsAt <= input.StartsAt)
                throw new UserFriendlyException("Evenimentul trebuie să aibă un interval valid (sfârșitul după început).");
            var ev = await InsertAndAssessAsync(input.Kind ?? ExternalEventKinds.Other, input.Title, input.Description, input.StartsAt, input.EndsAt,
                input.Station, input.Severity ?? "mediu", input.Source ?? "webhook");
            return ToDto(ev, null);
        }

        [Authorize(SmartConcretePermissions.Orders.Edit)]
        public async Task<ExternalEventDto> Simulate(SimulateEventInput input)
        {
            var orders = (await _analysis.GetOpenOrdersAsync(Clock.Now)).Where(o => o.Date.Date >= Clock.Now.Date).OrderBy(o => o.Date).ThenBy(o => o.Time).ToList();
            if (orders.Count == 0)
                throw new UserFriendlyException("Nu există comenzi deschise în zilele următoare. Rulați scriptul docs/demo_comenzi.sql sau creați o comandă.");
            var stations = await _analysis.GetStationCodesAsync(orders);
            ExternalEvent ev;
            switch (input.Scenario)
            {
                case "ploaie":
                {
                    var day = orders.GroupBy(o => o.Date.Date).OrderByDescending(g => g.Count()).ThenBy(g => g.Key).First().Key;
                    ev = await InsertAndAssessAsync(ExternalEventKinds.Weather, "Ploaie torențială",
                        "Cod portocaliu de ploi abundente și descărcări electrice (ANM).", day.AddHours(6), day.AddHours(12), null, "ridicat", "simulator");
                    break;
                }
                case "pana_statie":
                {
                    var first = orders.First(o => o.Date.Date > Clock.Now.Date);
                    var station = stations.GetValueOrDefault(first.Id, "");
                    ev = await InsertAndAssessAsync(ExternalEventKinds.Station, $"Pană la stația {station}".Trim(),
                        "Defecțiune la malaxor; producția se reia după intervenție.", first.Date.Date.AddHours(6), first.Date.Date.AddHours(14), station, "ridicat", "simulator");
                    break;
                }
                case "trafic":
                {
                    var first = orders.First();
                    var start = first.Date.Date.Add(TimeSpan.TryParse(first.Time ?? "08:00", out var t) ? t : TimeSpan.FromHours(8));
                    ev = await InsertAndAssessAsync(ExternalEventKinds.Traffic, "Drum închis",
                        "Lucrări la carosabil pe traseul principal spre șantier; devierea adaugă circa 30 de minute.", start.AddHours(-2), start.AddHours(2), null, "mediu", "simulator");
                    break;
                }
                default:
                    throw new UserFriendlyException($"Scenariu necunoscut: {input.Scenario}");
            }
            return await Get(ev.Id);
        }

        // înștiințarea clienților afectați, la cererea dispecerului
        [Authorize(SmartConcretePermissions.Orders.Edit)]
        public async Task<ExternalEventDto> Notify(Guid id)
        {
            var ev = await _eventRepository.GetAsync(id);
            if (string.IsNullOrWhiteSpace(ev.ClientNoticeDraft))
                throw new UserFriendlyException("Evenimentul nu are o înștiințare redactată.");
            var constraints = await _constraintRepository.WithDetailsAsync(x => x.OrderFk, x => x.OrderFk.ClientListsFk);
            var list = await AsyncExecuter.ToListAsync(constraints.Where(c => c.ExternalEventId == id && c.OrderFk != null && c.OrderFk.ClientListsFk != null));
            var sent = 0;
            foreach (var group in list.GroupBy(c => c.OrderFk!.ClientId))
            {
                var client = group.First().OrderFk!.ClientListsFk!;
                var codes = string.Join(", ", group.Select(c => c.OrderCode).Distinct());
                var message = new OutboundMessage
                {
                    Kind = OutboundMessageKinds.ClientNotice,
                    ToAddress = string.IsNullOrWhiteSpace(client.E_Mail) ? $"office@{ClientMatcher.Normalize(client.NumeClient).Replace(' ', '-')}.ro" : client.E_Mail,
                    ToName = client.NumeClient,
                    Subject = $"Livrarea de beton {codes}: {ev.Title}",
                    Body = ev.ClientNoticeDraft.Trim() + $"\n\nComenzi vizate: {codes}\n\n" + OutboundMailer.Signature,
                    SentAt = Clock.Now,
                };
                await _mailer.SendAsync(message);
                await _outboundRepository.InsertAsync(message, autoSave: true);
                sent++;
                foreach (var c in group.Where(c => c.Type == OrderConstraintTypes.Risk && c.State == OrderConstraintStates.Proposed))
                {
                    c.State = OrderConstraintStates.Applied;
                    c.AppliedBy = OrderConstraintAppliers.Dispatcher;
                    await _constraintRepository.UpdateAsync(c);
                }
            }
            ev.NotifiedAt = Clock.Now;
            ev.NotifiedClients = sent;
            ev.State = ExternalEventStates.Notified;
            await _eventRepository.UpdateAsync(ev, autoSave: true);
            await _processor.NotifyAsync();
            return await Get(id);
        }

        [Authorize(SmartConcretePermissions.Orders.Edit)]
        public async Task<ExternalEventDto> Close(Guid id)
        {
            var ev = await _eventRepository.GetAsync(id);
            ev.State = ExternalEventStates.Closed;
            await _eventRepository.UpdateAsync(ev, autoSave: true);
            var open = await _constraintRepository.GetListAsync(c => c.ExternalEventId == id && c.State == OrderConstraintStates.Proposed);
            foreach (var c in open)
            {
                c.Reject();
                c.AppliedBy = OrderConstraintAppliers.Dispatcher;
                await _constraintRepository.UpdateAsync(c);
            }
            await _processor.NotifyAsync();
            return await Get(id);
        }

        private async Task<ExternalEvent> InsertAndAssessAsync(string kind, string title, string? description, DateTime startsAt, DateTime endsAt,
            string? station, string severity, string source)
        {
            var ev = new ExternalEvent
            {
                Kind = kind, Title = title, Description = description, StartsAt = startsAt, EndsAt = endsAt, Station = string.IsNullOrWhiteSpace(station) ? null : station,
                Severity = severity, Source = source, ReceivedAt = Clock.Now, State = ExternalEventStates.New,
            };
            await _eventRepository.InsertAsync(ev, autoSave: true);
            await CurrentUnitOfWork!.SaveChangesAsync();
            await _processor.AssessAsync(ev.Id);
            return await _eventRepository.GetAsync(ev.Id);
        }

        private static ExternalEventDto ToDto(ExternalEvent e, List<OrderConstraint>? constraints)
        {
            var dto = new ExternalEventDto
            {
                Id = e.Id, Kind = e.Kind, Title = e.Title, Description = e.Description, StartsAt = e.StartsAt, EndsAt = e.EndsAt, Station = e.Station,
                Severity = e.Severity, Source = e.Source, ReceivedAt = e.ReceivedAt, State = e.State, Error = e.Error, Mode = e.Mode,
                FallbackReason = e.FallbackReason, AffectedCount = e.AffectedCount, ClientNoticeDraft = e.ClientNoticeDraft, LlmCalls = e.LlmCalls,
                AssessedAt = e.AssessedAt, NotifiedAt = e.NotifiedAt, NotifiedClients = e.NotifiedClients,
                Constraints = constraints?.Select(OrderConstraintDtoMapper.ToDto).ToList() ?? new(),
            };
            if (!string.IsNullOrWhiteSpace(e.ImpactsJson))
            {
                try
                {
                    var impacts = JsonSerializer.Deserialize<List<EventImpactJson>>(e.ImpactsJson, AgentAnalysisService.SnakeCase) ?? new();
                    dto.Impacts = impacts.Select(i => new EventImpactDto
                    {
                        OrderCode = i.OrderCode, Client = i.Client, Date = i.Date, Time = i.Time, Risk = i.Risk, Recommendation = i.Recommendation,
                        SuggestedDate = i.SuggestedSlot?.Date, SuggestedTime = i.SuggestedSlot?.Time, SuggestedStation = i.SuggestedSlot?.Station, Reason = i.Reason,
                    }).ToList();
                }
                catch (JsonException) { }
            }
            if (!string.IsNullOrWhiteSpace(e.TraceJson))
            {
                try { dto.Trace = JsonSerializer.Deserialize<List<TraceStepDto>>(e.TraceJson) ?? new(); }
                catch (JsonException) { }
            }
            return dto;
        }
    }
}
