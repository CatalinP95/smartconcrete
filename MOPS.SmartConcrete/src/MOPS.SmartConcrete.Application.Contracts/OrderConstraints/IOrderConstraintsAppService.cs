using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using MOPS.SmartConcrete.OrderConstraints.Dtos;
using Volo.Abp.Application.Services;

namespace MOPS.SmartConcrete.OrderConstraints
{
    public interface IOrderConstraintsAppService : IApplicationService
    {
        Task<List<OrderConstraintDto>> GetAll(GetAllOrderConstraintsInput input);

        // Trimite mesajul clientului la agenții LLM și salvează propunerile.
        Task<AnalyzeMessageOutput> Analyze(AnalyzeMessageInput input);

        Task<OrderConstraintDto> Apply(Guid id);

        Task<OrderConstraintDto> Reject(Guid id);

        Task<OrderConstraintDto> Resolve(Guid id);
    }
}
