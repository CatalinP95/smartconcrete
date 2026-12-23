using System.Threading.Tasks;
using MOPS.SmartConcrete.Planning.Dtos;
using Volo.Abp.Application.Services;

namespace MOPS.SmartConcrete.Planning
{
    // planul cu capacitate pe zilele următoare
    public interface IPlanningAppService : IApplicationService
    {
        Task<LookaheadDto> GetLookahead(GetLookaheadInput input);

        Task<CapacitySettingsDto> GetCapacity();
    }
}
