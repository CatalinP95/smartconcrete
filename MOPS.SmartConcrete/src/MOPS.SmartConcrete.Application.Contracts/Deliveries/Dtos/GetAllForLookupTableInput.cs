

using Volo.Abp.Application.Dtos;

namespace MOPS.SmartConcrete.Deliveries.Dtos
{
    public class GetAllForLookupTableInput : PagedAndSortedResultRequestDto
    {
        public string Filter { get; set; }
    }
}