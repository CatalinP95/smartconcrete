using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using MOPS.SmartConcrete.Supply.Dtos;
using Volo.Abp.Application.Services;

namespace MOPS.SmartConcrete.Supply
{
    // stocuri, proiecție, comenzi către furnizori
    public interface ISupplyAppService : IApplicationService
    {
        Task<List<MaterialStockDto>> GetStocks();

        Task<MaterialStockDto> UpdateStock(Guid id, UpdateMaterialStockInput input);

        Task<List<SupplyOrderDto>> GetOrders(GetSupplyOrdersInput input);

        // aprobă o comandă propusă (pleacă emailul)
        Task<SupplyOrderDto> Approve(Guid id);

        Task<SupplyOrderDto> Reject(Guid id);

        // materialul a ajuns în stoc
        Task<SupplyOrderDto> MarkDelivered(Guid id);

        // rulează agentul acum
        Task<SupplyStatusDto> Run();

        // stocuri de demo: un material rămâne aproape gol
        Task<SupplyStatusDto> SeedDemo();

        Task<SupplyStatusDto> GetStatus();
    }
}
