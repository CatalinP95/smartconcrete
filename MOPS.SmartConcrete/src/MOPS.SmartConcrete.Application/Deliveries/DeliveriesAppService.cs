using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading.Tasks;
using System.Linq.Dynamic.Core;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.Domain.Repositories;
using MOPS.SmartConcrete.Permissions;
using MOPS.SmartConcrete.Deliveries.Dtos;
using MOPS.SmartConcrete.Orders;
using MOPS.SmartConcrete.Orders.Dtos;
using MOPS.SmartConcrete.Stations;
using MOPS.SmartConcrete.Products;
using MOPS.SmartConcrete.Statuses;
using MOPS.SmartConcrete.Cars;
using MOPS.SmartConcrete.Drivers;
using MOPS.SmartConcrete.ClientLists;
using MOPS.SmartConcrete.ClientLists.Dtos;
using Microsoft.EntityFrameworkCore;

namespace MOPS.SmartConcrete.Deliveries
{
    [Authorize(SmartConcretePermissions.Deliveries.Default)]
    public class DeliveriesAppService : ApplicationService, IDeliveriesAppService
    {
        private readonly IRepository<Order, Guid> _orderRepository;
        private readonly IRepository<Delivery, Guid> _deliveryRepository;
        private readonly IRepository<ClientList, Guid> _lookup_clientListsRepository;
        private readonly IRepository<Product, Guid> _lookup_productRepository;
        private readonly IRepository<Car, Guid> _lookup_carRepository;
        private readonly IRepository<Driver, Guid> _lookup_driverRepository;
        private readonly IRepository<Order, Guid> _lookup_orderRepository;
        private readonly IRepository<Station, Guid> _lookup_stationRepository;
        private readonly IRepository<Status, Guid> _lookup_statusRepository;
        private readonly IHubContext<OrdersHub> _hubContext;
        private readonly IConfiguration _configuration;

        public DeliveriesAppService(
            IRepository<Order, Guid> orderRepository,
            IRepository<Delivery, Guid> deliveryRepository,
            IRepository<ClientList, Guid> lookup_clientListsRepository,
            IRepository<Product, Guid> lookup_productRepository,
            IRepository<Car, Guid> lookup_carRepository,
            IRepository<Driver, Guid> lookup_driverRepository,
            IRepository<Order, Guid> lookup_orderRepository,
            IRepository<Station, Guid> lookup_stationRepository,
            IRepository<Status, Guid> lookup_statusRepository,
            IHubContext<OrdersHub> hubContext,
            IConfiguration configuration)
        {
            _deliveryRepository = deliveryRepository;
            _lookup_clientListsRepository = lookup_clientListsRepository;
            _lookup_productRepository = lookup_productRepository;
            _lookup_carRepository = lookup_carRepository;
            _lookup_driverRepository = lookup_driverRepository;
            _lookup_orderRepository = lookup_orderRepository;
            _orderRepository = orderRepository;
            _lookup_stationRepository = lookup_stationRepository;
            _lookup_statusRepository = lookup_statusRepository;
            _hubContext = hubContext;
            _configuration = configuration;
        }

        public class ResponseNoticeNumber
        {
            public bool success { get; set; }
            public Error error { get; set; }
            public string Notice1 { get; set; }
            public string Notice2 { get; set; }
        }

        public async Task<ResponseNoticeNumber> GetNextCodes(Guid StationId, string? Series)
        {
            var result = new ResponseNoticeNumber();
            var connectionString = _configuration.GetConnectionString("Default");
            try
            {
                await using var con = new SqlConnection(connectionString);
                await using var command = new SqlCommand("GetNextCodes", con)
                {
                    CommandType = CommandType.StoredProcedure
                };

                command.Parameters.Add(new SqlParameter("@StationId", SqlDbType.UniqueIdentifier) { Value = StationId });
                command.Parameters.Add(new SqlParameter("@Series", SqlDbType.NVarChar, 50) { Value = (object?)Series ?? DBNull.Value });

                await con.OpenAsync();
                await using var reader = await command.ExecuteReaderAsync();
                if (await reader.ReadAsync())
                {
                    result.success = true;
                    result.Notice1 = reader["code1"] as string ?? reader["code1"]?.ToString();
                    result.Notice2 = reader["code2"] as string ?? reader["code2"]?.ToString();
                }
            } catch (Exception ex)
            {
                result.success = false;
                result.error = new Error { Message = "GetNextCodes", Details = ex.Message };
            }

            return result;
        }

        public async Task<PagedResultDto<GetDeliveryForViewDto>> GetAll(GetAllDeliveriesInput input)
        {
            var qDelivery = await _deliveryRepository.GetQueryableAsync();
            var qClient = await _lookup_clientListsRepository.GetQueryableAsync();
            var qProduct = await _lookup_productRepository.GetQueryableAsync();
            var qStatus = await _lookup_statusRepository.GetQueryableAsync();
            var qOrder = await _lookup_orderRepository.GetQueryableAsync();
            var qStation = await _lookup_stationRepository.GetQueryableAsync();
      
            // Include navigații necesare
            qDelivery = qDelivery
                .Include(e => e.ClientListsFk)
                .Include(e => e.ProductFk)
                .Include(e => e.StatusFk)
                .Include(e => e.OrderFk)
                .Include(e => e.StationFk);

            // Filtre 1:1 cu logica existentă
            if (!string.IsNullOrWhiteSpace(input.Filter))
                qDelivery = qDelivery.Where(e =>
                    (e.NoticeExp ?? "").Contains(input.Filter) ||
                    (e.Notice2 ?? "").Contains(input.Filter));

            if (input.MinDateFilter != null) qDelivery = qDelivery.Where(e => e.Date >= input.MinDateFilter);
            if (input.MaxDateFilter != null) qDelivery = qDelivery.Where(e => e.Date <= input.MaxDateFilter);
            if (!string.IsNullOrWhiteSpace(input.NoticeExpFilter)) qDelivery = qDelivery.Where(e => e.NoticeExp.Contains(input.NoticeExpFilter));
            if (input.MinQttyFilter != null) qDelivery = qDelivery.Where(e => e.Qtty >= input.MinQttyFilter);
            if (input.MaxQttyFilter != null) qDelivery = qDelivery.Where(e => e.Qtty <= input.MaxQttyFilter);
            if (input.MinQttyFilter != null) qDelivery = qDelivery.Where(e => e.Qtty2 >= input.MinQttyFilter);
            if (input.MaxQttyFilter != null) qDelivery = qDelivery.Where(e => e.Qtty2 <= input.MaxQttyFilter);
            if (input.MinCrtNoFilter != null) qDelivery = qDelivery.Where(e => e.CrtNo >= input.MinCrtNoFilter);
            if (input.MaxCrtNoFilter != null) qDelivery = qDelivery.Where(e => e.CrtNo <= input.MaxCrtNoFilter);
            if (input.MinQttyOrderFilter != null) qDelivery = qDelivery.Where(e => e.QttyOrder >= input.MinQttyOrderFilter);
            if (input.MaxQttyOrderFilter != null) qDelivery = qDelivery.Where(e => e.QttyOrder <= input.MaxQttyOrderFilter);
            if (input.MinQttyDeliverFilter != null) qDelivery = qDelivery.Where(e => e.QttyDeliver >= input.MinQttyDeliverFilter);
            if (input.MaxQttyDeliverFilter != null) qDelivery = qDelivery.Where(e => e.QttyDeliver <= input.MaxQttyDeliverFilter);
            if (input.MinQttyReturnFilter != null) qDelivery = qDelivery.Where(e => e.QttyReturn >= input.MinQttyReturnFilter);
            if (input.MaxQttyReturnFilter != null) qDelivery = qDelivery.Where(e => e.QttyReturn <= input.MaxQttyReturnFilter);

            if (!string.IsNullOrWhiteSpace(input.ClientDisplayPropertyFilter))
            {
                qDelivery = qDelivery.Where(e =>
                    string.Format("{0} {1}",
                        e.ClientListsFk == null || e.ClientListsFk.NumeClient == null ? "" : e.ClientListsFk.NumeClient.ToString(),
                        e.ClientListsFk == null || e.ClientListsFk.CodFiscal_CI == null ? "" : e.ClientListsFk.CodFiscal_CI.ToString()
                    ) == input.ClientDisplayPropertyFilter);
            }

            if (!string.IsNullOrWhiteSpace(input.ProductProductFilter))
                qDelivery = qDelivery.Where(e => e.ProductFk != null && e.ProductFk.Name == input.ProductProductFilter);

            if (!string.IsNullOrWhiteSpace(input.OrderOrderCodeFilter))
                qDelivery = qDelivery.Where(e => e.OrderFk != null && e.OrderFk.OrderCode == input.OrderOrderCodeFilter);

            // Sort + Page (evităm PageBy ca să nu depindem de extensii)
            var sorting = string.IsNullOrWhiteSpace(input.Sorting) ? "Id asc" : input.Sorting;
            var paged = qDelivery.OrderBy(sorting)
                                 .Skip(input.SkipCount)
                                 .Take(input.MaxResultCount);

            var query =
                from o in paged
                join s1 in qClient on o.ClientId equals s1.Id into j1
                from _s1 in j1.DefaultIfEmpty()
                join s2 in qProduct on o.ProductId equals s2.Id into j2
                from _s2 in j2.DefaultIfEmpty()
                join s3 in qStation on o.StationId equals s3.Id into j3
                from _s3 in j3.DefaultIfEmpty()
                join s4 in qStatus on o.StatusId equals s4.Id into j4
                from _s4 in j4.DefaultIfEmpty()
                join s6 in qOrder on o.OrderId equals s6.Id into j6
                from _s6 in j6.DefaultIfEmpty()
                select new
                {
                    o.Date,
                    o.NoticeExp,
                    o.Qtty,
                    o.Qtty2,
                    o.Notice2,
                    o.CrtNo,
                    o.QttyOrder,
                    o.QttyDeliver,
                    o.QttyReturn,
                    o.StationId,
                    Id = o.Id,
                    ClientDisplayProperty = string.Format("{0} {1}",
                        _s1 == null || _s1.NumeClient == null ? "" : _s1.NumeClient.ToString(),
                        _s1 == null || _s1.CodFiscal_CI == null ? "" : _s1.CodFiscal_CI.ToString()
                    ),
                    Product = _s2 == null || _s2.Name == null ? "" : _s2.Name.ToString() + " " + _s2.Class.ToString(),
                    StatusDisplayProperty = _s4 == null || _s4.Name == null ? "" : _s4.Name.ToString(),
                    StatusColor = _s4 == null || _s4.Color == null ? "" : _s4.Color.ToString(),
                    OrderOrderCode = _s6 == null || _s6.OrderCode == null ? "" : _s6.OrderCode.ToString(),
                    OrderStation = _s3 == null || _s3.Name == null ? "" : _s3.Name.ToString()
                };

            var totalCount = await qDelivery.CountAsync();
            var dbList = await query.ToListAsync();

            var results = new List<GetDeliveryForViewDto>();
            foreach (var o in dbList)
            {
                var res = new GetDeliveryForViewDto
                {
                    Delivery = new DeliveryDto
                    {
                        StationId = o.StationId,
                        Date = o.Date,
                        NoticeExp = o.NoticeExp,
                        Qtty = o.Qtty,
                        Qtty2 = o.Qtty2,
                        Notice2 = o.Notice2,
                        CrtNo = o.CrtNo,
                        QttyOrder = o.QttyOrder,
                        QttyDeliver = o.QttyDeliver,
                        QttyReturn = o.QttyReturn,
                        Id = o.Id,
                    },
                    OrderStation = o.OrderStation,
                    ClientDisplayProperty = o.ClientDisplayProperty,
                    Product = o.Product,
                    StatusDisplayProperty = o.StatusDisplayProperty,
                    StatusColor = o.StatusColor,
                    OrderOrderCode = o.OrderOrderCode
                };
                results.Add(res);
            }

            return new PagedResultDto<GetDeliveryForViewDto>(totalCount, results);
        }

        public async Task<List<GetDeliveryForViewDto>> getAllDeliveriesStationFilter(GetAllDeliveriesStationFilter input)
        {
            var qDelivery = await _deliveryRepository.GetQueryableAsync();
            var qClient = await _lookup_clientListsRepository.GetQueryableAsync();
            var qProduct = await _lookup_productRepository.GetQueryableAsync();
            var qStatus = await _lookup_statusRepository.GetQueryableAsync();
            var qOrder = (await _lookup_orderRepository.GetQueryableAsync())
                         .Include(t => t.AddressFk).ThenInclude(t => t.NomenclatureCityFk)
                         .Include(t => t.AddressFk).ThenInclude(t => t.NomenclatureDistrictFk);
            var qStation = await _lookup_stationRepository.GetQueryableAsync();

            qDelivery = qDelivery
                .Include(e => e.ClientListsFk)
                .Include(e => e.ProductFk)
                .Include(e => e.StatusFk)
                .Include(e => e.OrderFk)
                .Include(e => e.StationFk);

            if (input.SelectedStations != null && input.SelectedStations.Count > 0)
                qDelivery = qDelivery.Where(e => e.StationId.HasValue && input.SelectedStations.Contains(e.StationId.Value));

            if (input.DateFilter != null)
                qDelivery = qDelivery.Where(e => e.Date.Date <= input.DateFilter.Value.Date && e.Date.Date >= input.DateFilter.Value.Date);

            var q = qDelivery.OrderBy("Id desc");

            var query =
                from o in q
                join _s1 in qClient on o.ClientId equals _s1.Id into j1
                from s1 in j1.DefaultIfEmpty()
                join _s2 in qProduct on o.ProductId equals _s2.Id into j2
                from s2 in j2.DefaultIfEmpty()
                join _s3 in qStation on o.StationId equals _s3.Id into j3
                from s3 in j3.DefaultIfEmpty()
                join _s4 in qStatus on o.StatusId equals _s4.Id into j4
                from s4 in j4.DefaultIfEmpty()
                join _s6 in qOrder on o.OrderId equals _s6.Id into j6
                from s6 in j6.DefaultIfEmpty()
                select new
                {
                    o.Date,
                    o.NoticeExp,
                    o.Qtty,
                    o.Qtty2,
                    o.Notice2,
                    o.CrtNo,
                    o.QttyOrder,
                    o.QttyDeliver,
                    o.QttyReturn,
                    o.StationId,
                    Id = o.Id,
                    o.Driver,
                    o.Car,
                    o.CreationTime,
                    ClientDisplayProperty = string.Format("{0} {1}",
                        s1 == null || s1.NumeClient == null ? "" : s1.NumeClient.ToString(),
                        s1 == null || s1.CodFiscal_CI == null ? "" : s1.CodFiscal_CI.ToString()
                    ),
                    Product = s2 == null || s2.Name == null ? "" : s2.Name.ToString() + " " + s2.Class.ToString(),
                    StatusDisplayProperty = s4 == null || s4.Name == null ? "" : s4.Name.ToString(),
                    StatusColor = s4 == null || s4.Color == null ? "" : s4.Color.ToString(),
                    OrderOrderCode = s6 == null || s6.OrderCode == null ? "" : s6.OrderCode.ToString(),
                    OrderStation = s3 == null || s3.Name == null ? "" : s3.Name.ToString(),
                    AddressDisplayProperty = string.Format("{0} {1} {2} ",
                        s6.AddressFk == null || s6.AddressFk.Street == null ? "" : s6.AddressFk.Street.ToString() + " " + s6.AddressFk.No.ToString(),
                        s6.AddressFk == null || s6.AddressFk.NomenclatureCityFk == null || s6.AddressFk.NomenclatureCityFk.denumire == null ? "" : "Oras/Sec. " + s6.AddressFk.NomenclatureCityFk.denumire.ToString(),
                        s6.AddressFk == null || s6.AddressFk.NomenclatureDistrictFk == null || s6.AddressFk.NomenclatureDistrictFk.denumire == null ? "" : s6.AddressFk.NomenclatureDistrictFk.denumire.ToString()
                    ),
                };

            var dbList = await query.ToListAsync();
            var results = new List<GetDeliveryForViewDto>();

            foreach (var o in dbList)
            {
                var res = new GetDeliveryForViewDto
                {
                    Delivery = new DeliveryDto
                    {
                        StationId = o.StationId,
                        Date = o.Date.Date.Add(o.CreationTime.TimeOfDay),
                        NoticeExp = o.NoticeExp,
                        Qtty = o.Qtty,
                        Qtty2 = o.Qtty2,
                        Notice2 = o.Notice2,
                        CrtNo = o.CrtNo,
                        QttyOrder = o.QttyOrder,
                        QttyDeliver = o.QttyDeliver,
                        QttyReturn = o.QttyReturn,
                        Id = o.Id,
                        Driver = o.Driver,
                        Car = o.Car
                    },
                    OrderStation = o.OrderStation,
                    ClientDisplayProperty = o.ClientDisplayProperty,
                    AddressDisplayProperty = o.AddressDisplayProperty,
                    Product = o.Product,
                    StatusDisplayProperty = o.StatusDisplayProperty,
                    StatusColor = o.StatusColor,
                    OrderOrderCode = o.OrderOrderCode
                };
                results.Add(res);
            }

            return results.OrderByDescending(t => t.Delivery.Date).ToList();
        }

        public async Task<GetDeliveryForViewDto> GetDeliveryForView(Guid id)
        {
            var delivery = await _deliveryRepository.GetAsync(id);
            var output = new GetDeliveryForViewDto { Delivery = ObjectMapper.Map<Delivery, DeliveryDto>(delivery) };

            if (output.Delivery.StationId != null)
            {
                var _lookupStationId = await _lookup_stationRepository.FirstOrDefaultAsync(t => t.Id == output.Delivery.StationId);
                output.OrderStation = $"{_lookupStationId?.Name}";
            }

            if (output.Delivery.ClientId != null)
            {
                var _lookupCompany = await _lookup_clientListsRepository.FirstOrDefaultAsync(t => t.Id == output.Delivery.ClientId);
                output.ClientDisplayProperty = $"{_lookupCompany?.NumeClient} {_lookupCompany?.CodFiscal_CI}";
            }

            if (output.Delivery.ProductId != null)
            {
                var _lookupProduct = await _lookup_productRepository.FirstOrDefaultAsync(t => t.Id == output.Delivery.ProductId);
                output.Product = $"{_lookupProduct?.Name} {_lookupProduct?.Class}";
            }

            if (output.Delivery.StatusId != null)
            {
                var _lookupStatus = await _lookup_statusRepository.FirstOrDefaultAsync(t => t.Id == output.Delivery.StatusId);
                output.StatusDisplayProperty = $"{_lookupStatus?.Name}";
                output.StatusColor = $"{_lookupStatus?.Color}";
            }

            if (output.Delivery.OrderId != null)
            {
                var _lookupOrder = await _lookup_orderRepository.FirstOrDefaultAsync(t => t.Id == output.Delivery.OrderId);
                output.OrderOrderCode = _lookupOrder?.OrderCode?.ToString();
            }

            return output;
        }

        [Authorize(SmartConcretePermissions.Deliveries.Edit)]
        public async Task<GetDeliveryForEditOutput> GetDeliveryForEdit(Guid Id)
        {
            var delivery = await _deliveryRepository.FirstOrDefaultAsync(t => t.Id == Id);
            var output = new GetDeliveryForEditOutput { Delivery = ObjectMapper.Map<Delivery, CreateOrEditDeliveryDto>(delivery) };

            if (output.Delivery.StationId != null)
            {
                var _lookupStationId = await _lookup_stationRepository.FirstOrDefaultAsync(t => t.Id == output.Delivery.StationId);
                output.OrderStation = $"{_lookupStationId?.Name}";
            }

            if (output.Delivery.ClientId != null)
            {
                var _lookupCompany = await _lookup_clientListsRepository.FirstOrDefaultAsync(t => t.Id == output.Delivery.ClientId);
                output.ClientDisplayProperty = $"{_lookupCompany?.NumeClient} {_lookupCompany?.CodFiscal_CI}";
            }

            if (output.Delivery.ProductId != null)
            {
                var _lookupProduct = await _lookup_productRepository.FirstOrDefaultAsync(t => t.Id == output.Delivery.ProductId);
                output.Product = $"{_lookupProduct?.Name} {_lookupProduct?.Class}";
            }

            if (output.Delivery.StatusId != null)
            {
                var _lookupStatus = await _lookup_statusRepository.FirstOrDefaultAsync(t => t.Id == output.Delivery.StatusId);
                output.StatusDisplayProperty = $"{_lookupStatus?.Name}";
            }

            if (output.Delivery.OrderId != null)
            {
                var _lookupOrder = await _lookup_orderRepository.FirstOrDefaultAsync(t => t.Id == output.Delivery.OrderId);
                output.OrderOrderCode = _lookupOrder?.OrderCode?.ToString();
            }

            return output;
        }

        public async Task<ResponseOrderId> CreateOrEdit(CreateOrEditDeliveryDto input)
        {
            ResponseOrderId result;
            if (input.Id == null)
            {
                result = await Create(input);
            } else
            {
                result = await Update(input);
            }
            return result;
        }

        [Authorize(SmartConcretePermissions.Deliveries.Create)]
        protected virtual async Task<ResponseOrderId> Create(CreateOrEditDeliveryDto input)
        {
            var result = new ResponseOrderId();
            input.Date = DateTime.SpecifyKind(input.Date, DateTimeKind.Utc);

            var avize = new List<string>();
            if (!string.IsNullOrEmpty(input.NoticeExp)) { avize.Add(input.NoticeExp); }
            if (!string.IsNullOrEmpty(input.Notice2)) { avize.Add(input.Notice2); }

            var resultCheck = await CheckIfExistSeriesAviz(avize, input.StationId.Value);
            if (!resultCheck.success)
            {
                result.error = new Error { Message = resultCheck.error?.Message };
                result.success = false;
                return result;
            }

            if (input.StatusId == null)
            {
                input.StatusId = new Guid("21C9710C-14F3-CAC2-0E6B-3A1D3427BE51");
            }

            var delivery = ObjectMapper.Map<CreateOrEditDeliveryDto, Delivery>(input);
            await _deliveryRepository.InsertAsync(delivery, autoSave: true);

            var order = await _orderRepository.GetAsync(delivery.OrderId.Value);
            order.DeliveredVolume = order.DeliveredVolume + delivery.QttyDeliver;
            await _orderRepository.UpdateAsync(order, autoSave: true);

            await _hubContext.Clients.All.SendAsync("DatabaseUpdated", input);

            result.success = true;
            return result;
        }

        [Authorize(SmartConcretePermissions.Deliveries.Edit)]
        protected virtual async Task<ResponseOrderId> Update(CreateOrEditDeliveryDto input)
        {
            var result = new ResponseOrderId();
            input.Date = DateTime.SpecifyKind(input.Date, DateTimeKind.Utc);

            var delivery = await _deliveryRepository.FirstOrDefaultAsync(t => t.Id == input.Id);

            var avize = new List<string>();
            if (!string.IsNullOrEmpty(input.NoticeExp) && delivery.NoticeExp != input.NoticeExp) avize.Add(input.NoticeExp);
            if (!string.IsNullOrEmpty(input.Notice2) && delivery.Notice2 != input.Notice2) avize.Add(input.Notice2);

            if (avize.Count > 0)
            {
                var resultCheck = await CheckIfExistSeriesAviz(avize, input.StationId.Value);
                if (!resultCheck.success)
                {
                    result.error = new Error { Message = resultCheck.error?.Message };
                    result.success = false;
                    return result;
                }
            }

            ObjectMapper.Map(input, delivery);
            await _deliveryRepository.UpdateAsync(delivery, autoSave: true);

            var order = await _orderRepository.GetAsync(delivery.OrderId.Value);
            order.DeliveredVolume = order.DeliveredVolume + delivery.QttyDeliver;
            await _orderRepository.UpdateAsync(order, autoSave: true);

            await _hubContext.Clients.All.SendAsync("DatabaseUpdated", input);

            result.success = true;
            return result;
        }

        [Authorize(SmartConcretePermissions.Deliveries.Delete)]
        public async Task Delete(Guid Id)
        {
            await _deliveryRepository.DeleteAsync(Id);
            await _hubContext.Clients.All.SendAsync("DatabaseUpdated");
        }


        public async Task<List<DeliveryCompanyLookupTableDto>> GetAllCompanyForTableDropdown()
        {
            var q = await _lookup_clientListsRepository.GetQueryableAsync();
            return await q.Select(company => new DeliveryCompanyLookupTableDto
            {
                Id = company.Id,
                DisplayName = string.Format("{0} {1} {2} ",
                    company.NumeClient == null ? "" : company.NumeClient.ToString(),
                    company.FirstName == null ? "" : company.FirstName.ToString(),
                    company.LastName == null ? "" : company.LastName.ToString())
            }).ToListAsync();
        }


        public async Task<List<DeliveryProductLookupTableDto>> GetAllProductForTableDropdown()
        {
            var q = await _lookup_productRepository.GetQueryableAsync();
            return await q.Where(t => t.IsActive)
                .Select(product => new DeliveryProductLookupTableDto
                {
                    Id = product.Id,
                    DisplayName = (product == null || product.Name == null) ? "" : product.Name.ToString() + " " + product.Class.ToString()
                }).ToListAsync();
        }

        [Authorize(SmartConcretePermissions.Stations.Default)]
        public async Task<List<DeliveryStationLookupTableDto>> GetAllStationForTableDropdown()
        {
            var q = await _lookup_stationRepository.GetQueryableAsync();
            return await q.Select(station => new DeliveryStationLookupTableDto
            {
                Id = station.Id,
                DisplayName = (station == null || station.Name == null) ? "" : station.Name.ToString()
            }).ToListAsync();
        }


        public async Task<List<DeliveryOrderLookupTableDto>> GetAllOrderForTableDropdown()
        {
            var q = await _lookup_orderRepository.GetQueryableAsync();
            return await q.Select(order => new DeliveryOrderLookupTableDto
            {
                Id = order.Id,
                DisplayName = (order == null || order.OrderCode == null) ? "" : order.OrderCode.ToString()
            }).ToListAsync();
        }

        public async Task<List<OrderStatusLookupTableDto>> GetAllStatusForDeliveryTableDropdown()
        {
            var q = (await _lookup_statusRepository.GetQueryableAsync()).Include(t => t.StatusTypeFk);
            return await q.Where(t => t.StatusTypeFk != null && t.StatusTypeFk.Code == "DL")
                .Select(status => new OrderStatusLookupTableDto
                {
                    Id = status.Id,
                    DisplayName = status == null || status.Name == null ? "" : status.Name.ToString(),
                    Color = status == null || status.Color == null ? "" : status.Color.ToString()
                }).ToListAsync();
        }

 
        public async Task<List<DeliveryDriverCarLookupTableDto>> GetAllCombinationOfDriverCarForDeliveryTableDropdown()
        {
            var connectionString = _configuration.GetConnectionString("Default");
            var result = new List<DeliveryDriverCarLookupTableDto>();

            await using var con = new SqlConnection(connectionString);
            await using var command = new SqlCommand("GetDriverCarList", con) { CommandType = CommandType.StoredProcedure };
            await con.OpenAsync();

            await using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                var dto = new DeliveryDriverCarLookupTableDto
                {
                    Driver = reader["Driver"] as string ?? reader["Driver"]?.ToString(),
                    Car = reader["Car"] as string ?? reader["Car"]?.ToString()
                };
                result.Add(dto);
            }

            return result;
        }

        public async Task<ResponseNoticeNumber> CheckIfExistSeriesAviz(List<string> avize, Guid StationId)
        {
            var response = new ResponseNoticeNumber();

            if (avize.Any(t => t.StartsWith("FN.")))
            {
                response.success = true;
                return response;
            }

            var q = (await _deliveryRepository.GetQueryableAsync())
                .Include(t => t.OrderFk)
                .Where(d => avize.Contains(d.NoticeExp) || avize.Contains(d.Notice2));

            var deliveries = await q.ToListAsync();

            var deliveryOrder = new Dictionary<string, string>();

            foreach (var delivery in deliveries)
            {
                if (!string.IsNullOrEmpty(delivery.NoticeExp) && avize.Contains(delivery.NoticeExp) && !deliveryOrder.ContainsKey(delivery.NoticeExp))
                    deliveryOrder.Add(delivery.NoticeExp, delivery.OrderFk?.OrderCode);

                if (!string.IsNullOrEmpty(delivery.Notice2) && avize.Contains(delivery.Notice2) && !deliveryOrder.ContainsKey(delivery.Notice2))
                    deliveryOrder.Add(delivery.Notice2, delivery.OrderFk?.OrderCode);
            }

            var messages = new List<string>();

            if (avize.Count == 1)
            {
                string aviz = avize[0];
                if (deliveryOrder.ContainsKey(aviz))
                {
                    messages.Add($"Avizul {aviz} este folosit în comanda {deliveryOrder[aviz]}.");
                }
            } else if (avize.Count == 2)
            {
                string aviz1 = avize[0];
                string aviz2 = avize[1];

                bool aviz1Exists = deliveryOrder.ContainsKey(aviz1);
                bool aviz2Exists = deliveryOrder.ContainsKey(aviz2);

                if (aviz1 != aviz2)
                {
                    if (aviz1Exists && aviz2Exists)
                    {
                        string order1 = deliveryOrder[aviz1];
                        string order2 = deliveryOrder[aviz2];

                        if (order1 == order2)
                            messages.Add($"Avizele cu seriile {aviz1} și {aviz2} sunt folosite in comanda {order1}.");
                        else
                            messages.Add($"Avizul cu seria {aviz1} este folosit in comanda {order1}, iar avizul cu seria {aviz2} este folosit in comanda {order2}.");
                    } else if (aviz1Exists && !aviz2Exists)
                    {
                        messages.Add($"Avizul cu seria {aviz1} este folosit in comanda {deliveryOrder[aviz1]}, dar avizul cu seria {aviz2} nu este utilizat.");
                    } else if (!aviz1Exists && aviz2Exists)
                    {
                        messages.Add($"Avizul cu seria {aviz2} este folosit in comanda {deliveryOrder[aviz2]}, dar avizul cu seria {aviz1} nu este utilizat.");
                    }
                } else if (aviz1Exists)
                {
                    messages.Add($"Avizul cu seria {aviz1} este folosit în comanda {deliveryOrder[aviz1]}, iar Aviz2 are aceeasi valoare.");
                }
            }

            if (messages.Any())
            {
                response.success = false;
                response.error = new Error { Message = string.Join("\n", messages) };
            } else
            {
                response.success = true;
            }

            return response;
        }
    }
}