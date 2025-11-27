

using Volo.Abp.Application.Dtos;

namespace MOPS.SmartConcrete.Orders.Dtos
{
    public class GetAllForLookupTableInput : PagedAndSortedResultRequestDto
    {
        public string Filter { get; set; }
    }
}