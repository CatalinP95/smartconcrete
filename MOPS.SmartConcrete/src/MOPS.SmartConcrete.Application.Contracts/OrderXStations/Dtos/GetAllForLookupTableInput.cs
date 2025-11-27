

using Volo.Abp.Application.Dtos;

namespace MOPS.SmartConcrete.OrderXStations.Dtos
{
    public class GetAllForLookupTableInput : PagedAndSortedResultRequestDto
    {
        public string Filter { get; set; }
    }
}