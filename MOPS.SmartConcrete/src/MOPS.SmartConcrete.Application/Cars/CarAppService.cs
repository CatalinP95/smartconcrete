using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using MOPS.SmartConcrete.Permissions;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.Domain.Repositories;
using System.Linq.Dynamic.Core;


namespace MOPS.SmartConcrete.Cars;

[Authorize(SmartConcretePermissions.Cars.Default)]
public class CarAppService : ApplicationService, ICarAppService
{
    private readonly IRepository<Car, Guid> _repository;

    public CarAppService(IRepository<Car, Guid> repository)
    {
        _repository = repository;
    }

    public async Task<CarDto> GetAsync(Guid id)
    {
        var car = await _repository.GetAsync(id);
        return ObjectMapper.Map<Car, CarDto>(car);
    }

    public async Task<List<CarDto>> GetListAsync()
    {
        var queryable = await _repository.GetQueryableAsync();
     
        var cars = await AsyncExecuter.ToListAsync(queryable);

        return ObjectMapper.Map<List<Car>, List<CarDto>>(cars);
       
    }

    [Authorize(SmartConcretePermissions.Cars.Create)]
    public async Task<CarDto> CreateAsync(CreateUpdateCarDto input)
    {
        var car = ObjectMapper.Map<CreateUpdateCarDto, Car>(input);
        await _repository.InsertAsync(car);
        return ObjectMapper.Map<Car, CarDto>(car);
    }

    [Authorize(SmartConcretePermissions.Cars.Edit)]
    public async Task<CarDto> UpdateAsync(Guid id, CreateUpdateCarDto input)
    {
        var car = await _repository.GetAsync(id);
        ObjectMapper.Map(input, car);
        await _repository.UpdateAsync(car);
        return ObjectMapper.Map<Car, CarDto>(car);
    }

    [Authorize(SmartConcretePermissions.Cars.Delete)]
    public async Task DeleteAsync(Guid id)
    {
        await _repository.DeleteAsync(id);
    }

}
