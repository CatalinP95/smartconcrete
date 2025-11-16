using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace MOPS.SmartConcrete.Cars;

public interface ICarAppService : IApplicationService
{
    Task<CarDto> GetAsync(Guid id);
    Task<List<CarDto>> GetListAsync();
    Task<CarDto> CreateAsync(CreateUpdateCarDto input);
    Task<CarDto> UpdateAsync(Guid id, CreateUpdateCarDto input);
    Task DeleteAsync(Guid id);
}