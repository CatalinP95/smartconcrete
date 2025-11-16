using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.Domain.Repositories;
using MOPS.SmartConcrete.Drivers.Dtos;
using MOPS.SmartConcrete.Positions;
using MOPS.SmartConcrete.Cars;
using MOPS.SmartConcrete.Permissions;

namespace MOPS.SmartConcrete.Drivers
{
    [Authorize(SmartConcretePermissions.Drivers.Default)]
    public class DriversAppService : ApplicationService, IDriversAppService
    {
        private readonly IRepository<Driver, Guid> _driverRepository;
        private readonly IRepository<Position, Guid> _positionRepository;
        private readonly IRepository<Car, Guid> _carRepository;

        public DriversAppService(
            IRepository<Driver, Guid> driverRepository,
            IRepository<Position, Guid> positionRepository,
            IRepository<Car, Guid> carRepository)
        {
            _driverRepository = driverRepository;
            _positionRepository = positionRepository;
            _carRepository = carRepository;
        }

        public async Task<PagedResultDto<GetDriverForViewDto>> GetAll()
        {
            var query = await _driverRepository.WithDetailsAsync(x => x.PositionFk, x => x.CarFk);

            var totalCount = await AsyncExecuter.CountAsync(query);

            var items = await AsyncExecuter.ToListAsync(
                query
            );

            var dtos = items.Select(x => new GetDriverForViewDto
            {
                Driver = ObjectMapper.Map<Driver, DriverDto>(x),
                PositionName = x.PositionFk != null ? x.PositionFk.Name : string.Empty,
                CarLicensePlate = x.CarFk != null ? x.CarFk.LicensePlate : string.Empty
            }).ToList();

            return new PagedResultDto<GetDriverForViewDto>(totalCount, dtos);
        }

        public async Task<GetDriverForViewDto> GetDriverForView(Guid id)
        {
            var driver = await _driverRepository.GetAsync(id);

            return new GetDriverForViewDto
            {
                Driver = ObjectMapper.Map<Driver, DriverDto>(driver),
                PositionName = driver.PositionFk != null ? driver.PositionFk.Name : string.Empty,
                CarLicensePlate = driver.CarFk != null ? driver.CarFk.LicensePlate : string.Empty
            };
        }

        [Authorize(SmartConcretePermissions.Drivers.Edit)]
        public async Task<GetDriverForEditOutput> GetDriverForEdit(Guid Id)
        {
            var driver = await _driverRepository.GetAsync(Id);

            var dto = ObjectMapper.Map<Driver, CreateOrEditDriverDto>(driver);

            return new GetDriverForEditOutput
            {
                Driver = dto,
                PositionName = driver.PositionFk != null ? driver.PositionFk.Name : string.Empty,
                CarLicensePlate = driver.CarFk != null ? driver.CarFk.LicensePlate : string.Empty
            };
        }

        [Authorize(SmartConcretePermissions.Drivers.Create)]
        protected async Task Create(CreateOrEditDriverDto input)
        {
            var driver = ObjectMapper.Map<CreateOrEditDriverDto, Driver>(input);
            await _driverRepository.InsertAsync(driver, autoSave: true);
        }

        [Authorize(SmartConcretePermissions.Drivers.Edit)]
        protected async Task Update(CreateOrEditDriverDto input)
        {
            var driver = await _driverRepository.GetAsync(input.Id.Value);
            ObjectMapper.Map(input, driver);
            await _driverRepository.UpdateAsync(driver, autoSave: true);
        }

        public async Task CreateOrEdit(CreateOrEditDriverDto input)
        {
            if (input.Id == null || input.Id == Guid.Empty)
                await Create(input);
            else
                await Update(input);
        }

        [Authorize(SmartConcretePermissions.Drivers.Delete)]
        public async Task DeleteAsync(Guid Id)
        {
            await _driverRepository.DeleteAsync(Id);
        }

        [Authorize(SmartConcretePermissions.Drivers.Default)]
        public async Task<List<DriverPositionLookupTableDto>> GetAllPositionForTableDropdown()
        {
            var positionsQuery = await _positionRepository.GetQueryableAsync(); // sau GetAll() dacă folosești AbpRepository
            var positions = await AsyncExecuter.ToListAsync(positionsQuery.OrderBy(p => p.Name));
            return positions.Select(p => new DriverPositionLookupTableDto
            {
                Id = p.Id,
                DisplayName = p.Name ?? string.Empty
            }).ToList();
        }

        [Authorize(SmartConcretePermissions.Drivers.Default)]
        public async Task<List<DriverCarLookupTableDto>> GetAllCarForTableDropdown()
        {
            var carsQuery = await _carRepository.GetQueryableAsync(); // sau GetAll() dacă folosești AbpRepository
            var cars = await AsyncExecuter.ToListAsync(carsQuery.OrderBy(p => p.LicensePlate));
            return cars.Select(c => new DriverCarLookupTableDto
            {
                Id = c.Id,
                DisplayName = c.LicensePlate ?? string.Empty
            }).ToList();
        }
    }
}
