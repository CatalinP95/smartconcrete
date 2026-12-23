using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using MOPS.SmartConcrete.Agents;
using MOPS.SmartConcrete.OrderConstraints.Dtos;
using MOPS.SmartConcrete.Orders;
using MOPS.SmartConcrete.Permissions;
using MOPS.SmartConcrete.Statuses;
using Volo.Abp.Application.Services;
using Volo.Abp.Domain.Repositories;

namespace MOPS.SmartConcrete.OrderConstraints
{
    // ecranul manual „Mesaje clienți”; mesajele automate trec prin InboxProcessor
    [Authorize(SmartConcretePermissions.Orders.Default)]
    public class OrderConstraintsAppService : ApplicationService, IOrderConstraintsAppService
    {
        private readonly IRepository<OrderConstraint, Guid> _constraintRepository;
        private readonly IRepository<Order, Guid> _orderRepository;
        private readonly IRepository<Status, Guid> _statusRepository;
        private readonly IHubContext<OrdersHub> _hubContext;
        private readonly AgentAnalysisService _analysis;

        public OrderConstraintsAppService(
            IRepository<OrderConstraint, Guid> constraintRepository,
            IRepository<Order, Guid> orderRepository,
            IRepository<Status, Guid> statusRepository,
            IHubContext<OrdersHub> hubContext,
            AgentAnalysisService analysis)
        {
            _constraintRepository = constraintRepository;
            _orderRepository = orderRepository;
            _statusRepository = statusRepository;
            _hubContext = hubContext;
            _analysis = analysis;
        }

        public async Task<List<OrderConstraintDto>> GetAll(GetAllOrderConstraintsInput input)
        {
            var query = await _constraintRepository.WithDetailsAsync(x => x.OrderFk, x => x.OrderFk.ClientListsFk);
            if (!string.IsNullOrWhiteSpace(input.StateFilter))
                query = query.Where(x => x.State == input.StateFilter);

            var list = await AsyncExecuter.ToListAsync(query.OrderByDescending(x => x.CreationTime).Take(500));
            return list.Select(OrderConstraintDtoMapper.ToDto).ToList();
        }

        public async Task<AnalyzeMessageOutput> Analyze(AnalyzeMessageInput input)
        {
            var output = new AnalyzeMessageOutput();
            var result = await _analysis.AnalyzeAsync(new AgentAnalysisContext
            {
                Message = input.Message,
                ReceivedAt = input.ReceivedAt ?? Clock.Now,
                Mode = input.Mode,
                Channel = "manual",
                Autonomy = false,
                Fallback = true,
            });
            if (!result.Success)
            {
                output.Error = result.Error;
                return output;
            }

            output.Success = true;
            output.Proposals = result.Constraints.Select(OrderConstraintDtoMapper.ToDto).ToList();
            output.ReplyDraft = result.ReplyDraft;
            output.LlmCalls = result.LlmCalls;
            output.InputTokens = result.InputTokens;
            output.OutputTokens = result.OutputTokens;
            output.LatencyMs = result.LatencyMs;
            output.Mode = result.Mode;
            output.FallbackReason = result.FallbackReason;
            output.Trace = result.Trace;
            return output;
        }

        [Authorize(SmartConcretePermissions.Orders.Edit)]
        public async Task<OrderConstraintDto> Apply(Guid id)
        {
            var constraint = await _constraintRepository.GetAsync(id);
            var order = await _orderRepository.GetAsync(constraint.OrderId ?? Guid.Empty);

            Guid? cancelledStatusId = null;
            if (constraint.Type == OrderConstraintTypes.Cancel)
            {
                var statuses = await _statusRepository.WithDetailsAsync(x => x.StatusTypeFk);
                cancelledStatusId = (await AsyncExecuter.FirstOrDefaultAsync(
                    statuses.Where(s => s.Code == "AN" && s.StatusTypeFk.Code == "OR")))?.Id;
            }

            constraint.ApplyTo(order, cancelledStatusId);
            constraint.AppliedBy = OrderConstraintAppliers.Dispatcher;

            // confirmarea închide restricția; amânarea acceptată închide negocierea
            if (constraint.ResolvesConstraintId != null)
            {
                var resolved = await _constraintRepository.FindAsync(constraint.ResolvesConstraintId.Value);
                if (resolved?.State == OrderConstraintStates.Active)
                {
                    resolved.Resolve(order);
                    await _constraintRepository.UpdateAsync(resolved);
                }
                else if (resolved?.State == OrderConstraintStates.Negotiating)
                {
                    resolved.CloseNegotiation(true);
                    await _constraintRepository.UpdateAsync(resolved);
                }
            }
            if (constraint.Type == OrderConstraintTypes.Postpone)
            {
                var others = await _constraintRepository.GetListAsync(c =>
                    c.OrderId == order.Id && c.State == OrderConstraintStates.Negotiating && c.Id != constraint.Id);
                foreach (var neg in others.Where(n => n.State == OrderConstraintStates.Negotiating))
                {
                    neg.CloseNegotiation(true);
                    await _constraintRepository.UpdateAsync(neg);
                }
            }

            await _orderRepository.UpdateAsync(order);
            await _constraintRepository.UpdateAsync(constraint, autoSave: true);
            await _hubContext.Clients.All.SendAsync("DatabaseUpdated");
            await _hubContext.Clients.All.SendAsync("InboxUpdated");
            return OrderConstraintDtoMapper.ToDto(constraint);
        }

        [Authorize(SmartConcretePermissions.Orders.Edit)]
        public async Task<OrderConstraintDto> Reject(Guid id)
        {
            var constraint = await _constraintRepository.GetAsync(id);
            constraint.Reject();
            constraint.AppliedBy = OrderConstraintAppliers.Dispatcher;
            await _constraintRepository.UpdateAsync(constraint, autoSave: true);
            await _hubContext.Clients.All.SendAsync("InboxUpdated");
            return OrderConstraintDtoMapper.ToDto(constraint);
        }

        [Authorize(SmartConcretePermissions.Orders.Edit)]
        public async Task<OrderConstraintDto> Resolve(Guid id)
        {
            var constraint = await _constraintRepository.GetAsync(id);
            var order = constraint.OrderId == null ? null : await _orderRepository.FindAsync(constraint.OrderId.Value);
            constraint.Resolve(order);
            if (order != null)
                await _orderRepository.UpdateAsync(order);
            await _constraintRepository.UpdateAsync(constraint, autoSave: true);
            await _hubContext.Clients.All.SendAsync("DatabaseUpdated");
            return OrderConstraintDtoMapper.ToDto(constraint);
        }
    }
}
