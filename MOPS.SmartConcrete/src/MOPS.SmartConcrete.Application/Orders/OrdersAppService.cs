using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using System;
using System.Collections.Generic;
using System.Dynamic;
using System.Linq;
using System.Threading.Tasks;
using System.Data;
using Microsoft.EntityFrameworkCore;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Domain.Entities;
using Volo.Abp.ObjectMapping;

using MOPS.SmartConcrete.Permissions;
using MOPS.SmartConcrete.Orders.Dtos;
using MOPS.SmartConcrete.OrderXStations;
using MOPS.SmartConcrete.OrderXStations.Dtos;
using MOPS.SmartConcrete.Deliveries;
using MOPS.SmartConcrete.Stations;
using MOPS.SmartConcrete.Products;
using MOPS.SmartConcrete.Statuses;
using MOPS.SmartConcrete.Elements;
using MOPS.SmartConcrete.Cars;
using MOPS.SmartConcrete.Drivers;
using MOPS.SmartConcrete.ClientXCodes;
using MOPS.SmartConcrete.ContactLists;
using MOPS.SmartConcrete.ContactLists.Dtos;
using MOPS.SmartConcrete.ClientLists.Dtos;
using MOPS.SmartConcrete.Deliveries.Dtos;
using Volo.Abp;
using MOPS.SmartConcrete.Mentions.Dtos;
using MOPS.SmartConcrete.Mentions;
using System.Net.Http;

namespace MOPS.SmartConcrete.Orders
{
    [Authorize(SmartConcretePermissions.Orders.Default)]
    public class OrdersAppService : ApplicationService, IOrdersAppService
    {
        private readonly IRepository<Order, Guid> _orderRepository;
        private readonly IRepository<ClientLists.ClientList, Guid> _lookup_clientListsRepository;
        private readonly IRepository<Address.Address, Guid> _lookup_AddressRepository;
        private readonly IRepository<Product, Guid> _lookup_productRepository;
        private readonly IRepository<Delivery, Guid> _deliveryRepository;
        private readonly IRepository<Car, Guid> _lookup_carRepository;
        private readonly IRepository<Driver, Guid> _lookup_driverRepository;
        private readonly IRepository<Element, Guid> _lookup_elementRepository;
        private readonly IRepository<Order, Guid> _lookup_orderRepository;
        private readonly IRepository<Status, Guid> _lookup_statusRepository;
        private readonly IRepository<ClientXCode, Guid> _lookup_clientXCodeRepository;
        private readonly IRepository<ContactList, Guid> _lookup_contactRepository;
        private readonly IRepository<OrderXStation, Guid> _orderXStationRepository;
        private readonly IRepository<Station, Guid> _stationRepository;
        private readonly IRepository<Mention, Guid> _mentionRepository;
        private readonly IRepository<ElementXProduct.ElementXProduct, Guid> _elementXProductRepository;
        private readonly IRepository <WeeklyProductConsumption , int> _weeklyProductConsumptionRepository;
        private readonly IRepository<PredictionNextWeek, int> _predictionNextWeekRepository;
        private readonly IHubContext<OrdersHub> _hubContext;
        private readonly IConfiguration _configuration;

        public OrdersAppService(
            IRepository<Order, Guid> orderRepository,
            IRepository<ClientLists.ClientList, Guid> lookup_clientListsRepository,
            IRepository<Address.Address, Guid> lookup_AddressRepository,
            IRepository<Product, Guid> lookup_productRepository,
            IRepository<Delivery, Guid> deliveryRepository,
            IRepository<Car, Guid> lookup_carRepository,
            IRepository<Driver, Guid> lookup_driverRepository,
            IRepository<Order, Guid> lookup_orderRepository,
            IRepository<Status, Guid> lookup_statusRepository,
            IRepository<ClientXCode, Guid> lookup_clientXCodeRepository,
            IRepository<OrderXStation, Guid> orderXStationRepository,
            IRepository<Element, Guid> lookup_elementRepository,
            IRepository<ContactList, Guid> lookup_contactRepository,
            IRepository<Station, Guid> stationRepository,
            IRepository<Mention, Guid> mentionRepository,
            IRepository<ElementXProduct.ElementXProduct, Guid> elementXProductRepository,
            IRepository<WeeklyProductConsumption, int> weeklyProductConsumptionRepository,
            IRepository<PredictionNextWeek, int> predictionNextWeekRepository,
            IHubContext<OrdersHub> hubContext,
            IConfiguration configuration)
        {
            _orderRepository = orderRepository;
            _lookup_clientListsRepository = lookup_clientListsRepository;
            _lookup_AddressRepository = lookup_AddressRepository;
            _lookup_productRepository = lookup_productRepository;
            _deliveryRepository = deliveryRepository;
            _lookup_carRepository = lookup_carRepository;
            _lookup_driverRepository = lookup_driverRepository;
            _lookup_orderRepository = lookup_orderRepository;
            _lookup_statusRepository = lookup_statusRepository;
            _lookup_clientXCodeRepository = lookup_clientXCodeRepository;
            _orderXStationRepository = orderXStationRepository;
            _stationRepository = stationRepository;
            _lookup_elementRepository = lookup_elementRepository;
            _lookup_contactRepository = lookup_contactRepository;
            _mentionRepository = mentionRepository;
            _elementXProductRepository = elementXProductRepository;
            _weeklyProductConsumptionRepository = weeklyProductConsumptionRepository;
            _predictionNextWeekRepository = predictionNextWeekRepository;
            _hubContext = hubContext;
            _configuration = configuration;
        }

        // ===== helper response types (ca în codul tău) =====
        public class ResponseOrderList
        {
            public bool success { get; set; }
            public Error error { get; set; }
            public List<GetOrderXStationForEditOutput> orderList { get; set; }
        }

        public class ResponseOrderNo
        {
            public bool success { get; set; }
            public Error error { get; set; }
            public string OrderNo { get; set; }
        }




        // ================== SQL stored procs ==================

        public async Task<ResponseOrderNo> GetNextOrderNo()
        {
            var result = new ResponseOrderNo();
            var connectionString = _configuration.GetConnectionString("Default");
            try
            {
                using var con = new SqlConnection(connectionString);
                using var command = new SqlCommand("GetNextOrderNo", con) { CommandType = CommandType.StoredProcedure };
                await con.OpenAsync();

                using var reader = await command.ExecuteReaderAsync();
                if (await reader.ReadAsync())
                {
                    result.success = true;
                    result.OrderNo = reader["OrderNo"] as string ?? reader["OrderNo"]?.ToString();
                }
            } catch (Exception ex)
            {
                result.success = false;
                result.error = new Error { Message = "ResponseOrderNo", Details = ex.Message };
            }

            return result;
        }

        public async Task<List<GetOrderXStationForEditOutput>> GetStationForNewOrder()
        {
            var result = new List<GetOrderXStationForEditOutput>();
            var stations = await _stationRepository.GetListAsync();

            foreach (var sta in stations)
            {
                result.Add(new GetOrderXStationForEditOutput
                {
                    StationName = sta.Name,
                    OrderXStation = new CreateOrEditOrderXStationDto
                    {
                        Qtty = 0,
                        StationId = sta.Id,
                    }
                });
            }
            return result;
        }

        public async Task<ResponseOrder> GetAll(GetAllOrdersInput input)
        {
            var result = new ResponseOrder { orders = new List<ExpandoObject>() };
            var connectionString = _configuration.GetConnectionString("Default");
            try
            {
                using var con = new SqlConnection(connectionString);
                using var command = new SqlCommand("exec [dbo].[Get_OrderGrid] @Date, @Statuses", con);

                var prm_Statuses = new SqlParameter("@Statuses", SqlDbType.VarChar) { Value = input.SelectedStatuses != null ? string.Join(",", input.SelectedStatuses) : "" };
                var prm_Date = new SqlParameter("@Date", SqlDbType.DateTime) { Value = input.DateFilter?.Date ?? (object)DBNull.Value };

                command.Parameters.Add(prm_Statuses);
                command.Parameters.Add(prm_Date);

                await con.OpenAsync();

                using var reader = await command.ExecuteReaderAsync();
                var stations = await _stationRepository.GetListAsync();

                while (await reader.ReadAsync())
                {
                    dynamic expando = new ExpandoObject();
                    var dict = (IDictionary<string, object>)expando;

                    // toate coloanele returnate
                    for (int i = 0; i < reader.FieldCount; i++)
                    {
                        var name = reader.GetName(i);
                        dict[name] = reader.IsDBNull(i) ? null : reader.GetValue(i);
                    }

                    // plus coloane dinamice pe stații
                    foreach (var station in stations)
                    {
                        var key = station.Name;
                        dict[key] = reader[key] is DBNull ? null : reader[key];
                    }

                    result.orders.Add(expando);
                }

                result.success = true;
            } catch (Exception ex)
            {
                result.success = false;
                result.error = new Error { Message = "Response getall", Details = ex.Message };
            }

            return result;
        }

        // ================== View/Edit ==================

        public async Task<GetOrderForEditOutput> GetOrderForView(Guid Id)
        {
            var order = await _orderRepository.FirstOrDefaultAsync(t=>t.Id == Id);
            var output = new GetOrderForEditOutput { Order = ObjectMapper.Map<Order, CreateOrEditOrderDto>(order) };

            // OrderXStations
            var oxsQuery = await _orderXStationRepository.WithDetailsAsync(t => t.StationFk);
            var orderXStation = oxsQuery.Where(t => t.OrderId == Id).ToList();

            var stations = await _stationRepository.GetListAsync();
            output.Order.OrderXStation = new List<GetOrderXStationForEditOutput>();

            // adaugă stații lipsă (Qtty=0)
            foreach (var sta in stations)
            {
                if (orderXStation.Find(t => t.StationId == sta.Id) == null)
                {
                    output.Order.OrderXStation.Add(new GetOrderXStationForEditOutput
                    {
                        StationName = sta.Name,
                        OrderXStation = new CreateOrEditOrderXStationDto
                        {
                            Qtty = 0,
                            OrderId = Id,
                            StationId = sta.Id,
                        }
                    });
                }
            }

            // adaugă stațiile existente
            foreach (var oxs in orderXStation)
            {
                output.Order.OrderXStation.Add(new GetOrderXStationForEditOutput
                {
                    StationName = oxs.StationFk?.Name,
                    OrderXStation = new CreateOrEditOrderXStationDto
                    {
                        Qtty = oxs.Qtty,
                        OrderId = oxs.OrderId,
                        StationId = oxs.StationId,
                        Id = oxs.Id
                    }
                });
            }

            // Status și flag-uri
            if (output.Order.StatusId != null)
            {
                var _lookupStaus = await _lookup_statusRepository.FirstOrDefaultAsync(x=>x.Id ==output.Order.StatusId);
                output.Status = _lookupStaus?.Name?.ToString();
                output.StatusColor = _lookupStaus?.Color?.ToString();
                output.StatusCode = _lookupStaus?.Code?.ToString();
                if (output.StatusCode == "ED")
                {
                    output.IsInEdit = true;
                } else if (output.StatusCode == "PA")
                {
                    output.IsPlan = true;
                } else if (output.StatusCode == "EX")
                {
                    output.IsInExec = true;
                } else if (output.StatusCode == "AN" || output.StatusCode == "FZ")
                {
                    output.IsReadOnly = true;
                }
            }

            // Deliveries (desc)
            var delivaryQuery = await _deliveryRepository.GetQueryableAsync();
            var delivList = await delivaryQuery
                .Where(t => t.OrderId == Id)
                .OrderByDescending(t => t.Id)
                .ToListAsync();

            output.Order.createOrEditDeliveryDtos = new List<GetDeliveryForEditOutput>();
            foreach (var delivery in delivList)
            {
                var outputDelivary = new GetDeliveryForEditOutput { Delivery = ObjectMapper.Map<Delivery, CreateOrEditDeliveryDto>(delivery) };

                if (outputDelivary.Delivery.ClientId != null)
                {
                    var _lookupCompany = await _lookup_clientListsRepository.FirstOrDefaultAsync(t=>t.Id == outputDelivary.Delivery.ClientId);
                    if (_lookupCompany?.PartnerId == new Guid("A16B3CE8-293B-4B24-A6FF-E249BE44F08E"))
                    {
                        outputDelivary.ClientDisplayProperty = _lookupCompany.NumeClient?.ToString();
                    } else if (_lookupCompany?.PartnerId == new Guid("0A951399-EB33-45DB-ACB2-E8E180BD43C2"))
                    {
                        outputDelivary.ClientDisplayProperty = string.Format("{0} {1}", _lookupCompany.FirstName, _lookupCompany.LastName);
                    }
                }

                if (outputDelivary.Delivery.ProductId != null)
                {
                    var _lookupProduct = await _lookup_productRepository.FirstOrDefaultAsync(x => x.Id == outputDelivary.Delivery.ProductId);
                    outputDelivary.Product = $"{_lookupProduct?.Name} {_lookupProduct?.Class}";
                }

                if (outputDelivary.Delivery.StationId != null)
                {
                    var _lookupStation = await _stationRepository.FirstOrDefaultAsync(t=>t.Id == outputDelivary.Delivery.StationId);
                    outputDelivary.StationName = _lookupStation?.Name?.ToString();
                }

                if (outputDelivary.Delivery.OrderId != null)
                {
                    var _lookupOrder = await _lookup_orderRepository.FirstOrDefaultAsync(t=>t.Id==outputDelivary.Delivery.OrderId);
                    outputDelivary.OrderOrderCode = _lookupOrder?.OrderCode?.ToString();
                }

                if (outputDelivary.Delivery.StatusId != null)
                {
                    var _lookupStat = await _lookup_statusRepository.FirstOrDefaultAsync(t=>t.Id == outputDelivary.Delivery.StatusId);
                    outputDelivary.StatusDisplayProperty = _lookupStat?.Name?.ToString();
                    outputDelivary.StatusCodeDisplayProperty = _lookupStat?.Code?.ToString();
                    if ((outputDelivary.StatusCodeDisplayProperty == "ED" || outputDelivary.StatusCodeDisplayProperty == null))
                    {
                        outputDelivary.IsReadOnly = false;
                    } else
                    {
                        outputDelivary.IsReadOnly = true;
                    }
                }

                if (output.StatusCode != "EX")
                {
                    outputDelivary.IsReadOnly = true;
                }

                output.Order.createOrEditDeliveryDtos.Add(outputDelivary);
            }

            // ClientName
            if (output.Order.ClientId != null)
            {
                var _lookupCompany = await _lookup_clientListsRepository.FirstOrDefaultAsync(t => t.Id == output.Order.ClientId);
                output.ClientName = string.Format("{0} {1} {2} ",
                    _lookupCompany?.NumeClient != null ? _lookupCompany.NumeClient.ToString() : "",
                    _lookupCompany?.FirstName != null ? _lookupCompany.FirstName.ToString() : "",
                    _lookupCompany?.LastName != null ? _lookupCompany.LastName.ToString() : "");
            }

            // AddressDisplayProperty
            if (output.Order.AddressId != null)
            {
                var addrQuery = await _lookup_AddressRepository.WithDetailsAsync(t => t.NomenclatureDistrictFk, t => t.NomenclatureCityFk);
                var _lookupCompanyAddress = addrQuery.FirstOrDefault(t => t.Id == output.Order.AddressId);
                if (_lookupCompanyAddress != null)
                {
                    output.AddressDisplayProperty = string.Format("{0} {1} {2} ",
                        $"{_lookupCompanyAddress.Street} {_lookupCompanyAddress.No}",
                        "Oras/Sec." + _lookupCompanyAddress.NomenclatureCityFk?.denumire,
                        _lookupCompanyAddress.NomenclatureDistrictFk?.denumire);
                }
            }

            // Product
            if (output.Order.ProductId != null)
            {
                var _lookupProduct = await _lookup_productRepository.FirstOrDefaultAsync(t => t.Id == output.Order.ProductId);
                output.Product = $"{_lookupProduct?.Name} {_lookupProduct?.Class}";
            }

            // Element
            if (output.Order.ElementId != null)
            {
                var _lookupElement = await _lookup_elementRepository.FirstOrDefaultAsync(t => t.Id == output.Order.ElementId);
                output.ElementDisplayProperty = _lookupElement?.Name?.ToString();
            }

            return output;
        }

        [Authorize(SmartConcretePermissions.Orders.Edit)]
        public async Task<GetOrderForEditOutput> GetOrderForEdit(Guid input)
        {
            // păstrăm exact logica, corectând doar variabilele
            var order = await _orderRepository.FirstOrDefaultAsync(t=>t.Id == input);
            var output = new GetOrderForEditOutput { Order = ObjectMapper.Map<Order,CreateOrEditOrderDto>(order) };

            var oxsQuery = await _orderXStationRepository.WithDetailsAsync(t => t.StationFk);
            var orderXStation = oxsQuery.Where(t => t.OrderId == input).ToList();

            var stations = await _stationRepository.GetListAsync();

            output.Order.OrderXStation = new List<GetOrderXStationForEditOutput>();
            foreach (var sta in stations)
            {
                if (orderXStation.Find(t => t.StationId == sta.Id) == null)
                {
                    output.Order.OrderXStation.Add(new GetOrderXStationForEditOutput
                    {
                        StationName = sta.Name,
                        OrderXStation = new CreateOrEditOrderXStationDto
                        {
                            Qtty = 0,
                            OrderId = input,
                            StationId = sta.Id,
                        }
                    });
                }
            }

            foreach (var oxs in orderXStation)
            {
                output.Order.OrderXStation.Add(new GetOrderXStationForEditOutput
                {
                    StationName = oxs.StationFk?.Name,
                    OrderXStation = new CreateOrEditOrderXStationDto
                    {
                        Qtty = oxs.Qtty,
                        OrderId = oxs.OrderId,
                        StationId = oxs.StationId,
                        Id = oxs.Id
                    }
                });
            }

            if (output.Order.StatusId != null)
            {
                var _lookupStaus = await _lookup_statusRepository.FirstOrDefaultAsync(t=>t.Id==output.Order.StatusId);
                output.Status = _lookupStaus?.Name?.ToString();
                output.StatusColor = _lookupStaus?.Color?.ToString();
                output.StatusCode = _lookupStaus?.Code?.ToString();
                if (output.StatusCode == "ED") { output.IsInEdit = true; } else if (output.StatusCode == "PA") { output.IsPlan = true; } else if (output.StatusCode == "EX") { output.IsInExec = true; } else if (output.StatusCode == "AN" || output.StatusCode == "FZ") { output.IsReadOnly = true; }
            }

            var delivaryList = await _deliveryRepository.GetQueryableAsync();
            var delivList = await delivaryList.Where(t => t.OrderId == input).OrderByDescending(t => t.Id).ToListAsync();

            output.Order.createOrEditDeliveryDtos = new List<GetDeliveryForEditOutput>();
            foreach (var delivery in delivList)
            {
                var outputDelivary = new GetDeliveryForEditOutput { Delivery = ObjectMapper.Map<Delivery,CreateOrEditDeliveryDto>(delivery) };

                if (outputDelivary.Delivery.ClientId != null)
                {
                    var _lookupCompany = await _lookup_clientListsRepository.FirstOrDefaultAsync(t=>t.Id==outputDelivary.Delivery.ClientId);
                    if (_lookupCompany?.PartnerId == new Guid("A16B3CE8-293B-4B24-A6FF-E249BE44F08E"))
                    {
                        outputDelivary.ClientDisplayProperty = _lookupCompany.NumeClient?.ToString();
                    } else if (_lookupCompany?.PartnerId == new Guid("0A951399-EB33-45DB-ACB2-E8E180BD43C2"))
                    {
                        outputDelivary.ClientDisplayProperty = string.Format("{0} {1}", _lookupCompany.FirstName, _lookupCompany.LastName);
                    }
                }

                if (outputDelivary.Delivery.ProductId != null)
                {
                    var _lookupProduct = await _lookup_productRepository.FirstOrDefaultAsync(t=>t.Id==outputDelivary.Delivery.ProductId);
                    outputDelivary.Product = $"{_lookupProduct?.Name} {_lookupProduct?.Class}";
                }

                if (outputDelivary.Delivery.StationId != null)
                {
                    var _lookupStation = await _stationRepository.FirstOrDefaultAsync(t=>t.Id==outputDelivary.Delivery.StationId);
                    outputDelivary.StationName = _lookupStation?.Name?.ToString();
                }

                if (outputDelivary.Delivery.OrderId != null)
                {
                    var _lookupOrder = await _lookup_orderRepository.FirstOrDefaultAsync(t=>t.Id==outputDelivary.Delivery.OrderId);
                    outputDelivary.OrderOrderCode = _lookupOrder?.OrderCode?.ToString();
                }

                if (outputDelivary.Delivery.StatusId != null)
                {
                    var _lookupStat = await _lookup_statusRepository.FirstOrDefaultAsync(t=>t.Id==outputDelivary.Delivery.StatusId);
                    outputDelivary.StatusDisplayProperty = _lookupStat?.Name?.ToString();
                    outputDelivary.StatusCodeDisplayProperty = _lookupStat?.Code?.ToString();
                    outputDelivary.IsReadOnly = !(_lookupStat?.Code == "ED" || _lookupStat?.Code == null);
                }

                if (output.StatusCode != "EX")
                {
                    outputDelivary.IsReadOnly = true;
                }

                output.Order.createOrEditDeliveryDtos.Add(outputDelivary);
            }

            if (output.Order.ClientId != null)
            {
                var _lookupCompany = await _lookup_clientListsRepository.FirstOrDefaultAsync(t=>t.Id==output.Order.ClientId);
                output.ClientName = string.Format("{0} {1} {2} ",
                    _lookupCompany?.NumeClient != null ? _lookupCompany.NumeClient.ToString() : "",
                    _lookupCompany?.FirstName != null ? _lookupCompany.FirstName.ToString() : "",
                    _lookupCompany?.LastName != null ? _lookupCompany.LastName.ToString() : "");
            }

            if (output.Order.AddressId != null)
            {
                var addrQuery = await _lookup_AddressRepository.WithDetailsAsync(t => t.NomenclatureDistrictFk, t => t.NomenclatureCityFk);
                var _lookupCompanyAddress = addrQuery.FirstOrDefault(t => t.Id == output.Order.AddressId);
                if (_lookupCompanyAddress != null)
                {
                    output.AddressDisplayProperty = string.Format("{0} {1} {2} ",
                        $"{_lookupCompanyAddress.Street} {_lookupCompanyAddress.No}",
                        "Oras/Sec. " + _lookupCompanyAddress.NomenclatureCityFk?.denumire,
                        _lookupCompanyAddress.NomenclatureDistrictFk?.denumire);
                }
            }

            if (output.Order.ProductId != null)
            {
                var _lookupProduct = await _lookup_productRepository.FirstOrDefaultAsync(t=>t.Id==output.Order.ProductId);
                output.Product = $"{_lookupProduct?.Name} {_lookupProduct?.Class}";
            }

            if (output.Order.ElementId != null)
            {
                var _lookupElement = await _lookup_elementRepository.FirstOrDefaultAsync(t=>t.Id==output.Order.ElementId);
                output.ElementDisplayProperty = _lookupElement?.Name?.ToString();
            }

            return output;
        }

        // ================== Create/Update/Delete ==================


   


        public async Task<ResponseOrderId> CreateOrEdit(CreateOrEditOrderDto input)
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

        [Authorize(SmartConcretePermissions.Orders.Create)]
        protected virtual async Task<ResponseOrderId> Create(CreateOrEditOrderDto input)
        {
            var result = new ResponseOrderId();

            try
            {
                if (input.StatusId == null)
                {
                    input.StatusId = new Guid("73E95D15-5A71-278A-E545-3A1D342796EC");
                }

               
                var order = ObjectMapper.Map<CreateOrEditOrderDto,Order>(input);
                var inserted = await _orderRepository.InsertAsync(order, autoSave: true);
                var id = inserted.Id;

                result.OrderId = id;

                if (input.OrderXStation != null)
                {
                    foreach (var ordXSta in input.OrderXStation)
                    {
                        ordXSta.OrderXStation.OrderId = id;
                        var ordXStaNew = ObjectMapper.Map<CreateOrEditOrderXStationDto,OrderXStation>(ordXSta.OrderXStation);
                        await _orderXStationRepository.InsertAsync(ordXStaNew, autoSave: true);
                    }
                }

                result.success = true;

                await _hubContext.Clients.All.SendAsync("DatabaseUpdated", input);
            } catch (Exception ex)
            {
                result.success = false;
                result.error = new Error { Message = "Create failed", Details = ex.Message };
            }

            return result;
        }

        [Authorize(SmartConcretePermissions.Orders.Edit)]
        protected virtual async Task<ResponseOrderId> Update(CreateOrEditOrderDto input)
        {
            var result = new ResponseOrderId();
            try
            {
                var order = await _orderRepository.FirstOrDefaultAsync(t => t.Id == input.Id);

                // OrderXStation: insert/update
                if (input.OrderXStation != null)
                {
                    foreach (var elem in input.OrderXStation)
                    {
                        if (elem.OrderXStation.Id == null)
                        {
                            var ordXSta = ObjectMapper.Map<CreateOrEditOrderXStationDto,OrderXStation>(elem.OrderXStation);
                            await _orderXStationRepository.InsertAsync(ordXSta, autoSave: true);
                        } else
                        {
                            var ordXSta = await _orderXStationRepository.FirstOrDefaultAsync(t=>t.Id==elem.OrderXStation.Id.Value);
                            ObjectMapper.Map(elem.OrderXStation, ordXSta);
                            await _orderXStationRepository.UpdateAsync(ordXSta, autoSave: true);
                        }
                    }
                }

                // Delivery: logica ta de status
                if (input.createOrEditDeliveryDtos != null)
                {
                    foreach (var elem in input.createOrEditDeliveryDtos)
                    {
                        if (input.StatusId == new Guid("E9F1E89E-C3FD-40E0-889E-3A1D3427665A") && elem.Delivery.StatusId == new Guid("21C9710C-14F3-CAC2-0E6B-3A1D3427BE51"))
                        {
                            var smDelivery = await _deliveryRepository.FirstOrDefaultAsync(t=>t.Id==elem.Delivery.Id.Value);

                            elem.Delivery.StatusId = new Guid("5941FF3D-C31E-2502-5FFC-3A1D3427EE9A");

                            elem.Delivery.Date = DateTime.SpecifyKind(elem.Delivery.Date, DateTimeKind.Utc);
                            elem.Delivery.Date = input.Date;

                            ObjectMapper.Map(elem.Delivery, smDelivery);
                            await _deliveryRepository.UpdateAsync(smDelivery, autoSave: true);
                        }
                    }
                }

                // delivered qty
                var deliverdQtty = await _deliveryRepository.GetQueryableAsync();
                var deliveredValue = await deliverdQtty.Where(t => t.OrderId == input.Id).SumAsync(t => (decimal?)t.QttyDeliver) ?? 0m;

                order.DeliveredVolume = deliveredValue;

                ObjectMapper.Map(input, order);
                await _orderRepository.UpdateAsync(order, autoSave: true);

                result.OrderId = input.Id.Value;
                result.success = true;

                await _hubContext.Clients.All.SendAsync("DatabaseUpdated", input);
            } catch (Exception ex)
            {
                result.success = false;
                result.error = new Error { Message = "Update failed", Details = ex.Message };
            }

            return result;
        }

        [Authorize(SmartConcretePermissions.Orders.Delete)]
        public async Task Delete(Guid Id)
        {
            try
            {
                // delete station quantities
                var stationQttyList = await _orderXStationRepository.GetListAsync(t => t.OrderId == Id);
                foreach (var delivary in stationQttyList)
                {
                    await _orderXStationRepository.DeleteAsync(delivary.Id);
                }

                // delete deliveries
                var delivaryList = await _deliveryRepository.GetListAsync(t => t.OrderId == Id);
                foreach (var delivary in delivaryList)
                {
                    await _deliveryRepository.DeleteAsync(delivary.Id);
                }

                // delete order
                await _orderRepository.DeleteAsync(Id);

                await _hubContext.Clients.All.SendAsync("DatabaseUpdated");
            } catch (Exception ex)
            {
                throw new UserFriendlyException($"Delete failed: {ex.Message}");
            }
        }

        // ================== Lookups ==================

    
        public async Task<List<ClientListDto>> GetAllCompanyForTableDropdown()
        {
            var query = await _lookup_clientListsRepository.GetQueryableAsync();
            var list = await AsyncExecuter.ToListAsync(query);

            return list.Select(t => new ClientListDto
            {
                Id = t.Id,
                FirstName = t.FirstName,
                LastName = t.LastName,
                NumeClient = t.NumeClient,
                NrInreg_CNP = t.NrInreg_CNP,
                CodFiscal_CI = t.CodFiscal_CI,
            }).ToList();
        }


        public async Task<List<OrderCompanyAddressLookupTableDto>> GetAllCompanyAddressForTableDropdown()
        {
            var query = await _lookup_AddressRepository.WithDetailsAsync(t => t.NomenclatureCityFk, t => t.NomenclatureDistrictFk);
            return query.Select(companyAddress => new OrderCompanyAddressLookupTableDto
            {
                Id = companyAddress.Id,
                DisplayName = string.Format("{0} {1} {2} ",
                    companyAddress.Street + " " + companyAddress.No,
                    "Oras/Sec. " + companyAddress.NomenclatureCityFk.denumire,
                    companyAddress.NomenclatureDistrictFk.denumire)
            }).ToList();
        }


        public async Task<List<OrderCompanyAddressLookupTableDto>> GetAllCompanyAddressForTableDropdownFiltredByCompanyId(Guid CompanyId)
        {
            var query = await _lookup_AddressRepository.WithDetailsAsync(t => t.NomenclatureCityFk, t => t.NomenclatureDistrictFk);
            var filtered = query.Where(t => t.ClientListId == CompanyId);

            return filtered.Select(companyAddress => new OrderCompanyAddressLookupTableDto
            {
                Id = companyAddress.Id,
                DisplayName = string.Format("{0} {1} {2} ",
                    companyAddress.Street + " " + companyAddress.No,
                    "Oras/Sec. " + companyAddress.NomenclatureCityFk.denumire,
                    companyAddress.NomenclatureDistrictFk.denumire)
            }).ToList();
        }


        public async Task<List<OrderProductLookupTableDto>> GetAllProductForTableDropdown()
        {
            var list = await _lookup_productRepository.GetListAsync(t => t.IsActive);
            return list.Select(product => new OrderProductLookupTableDto
            {
                Id = product.Id,
                DisplayName = (product?.Name ?? "") + " " + (product?.Class ?? "")
            }).ToList();
        }

  
        public async Task<List<OrderProductLookupTableDto>> GetAllProductForTableDropdownFiltredByCompanyId(Guid AddressId)
        {
            var codeListFilter = await _lookup_clientXCodeRepository.GetQueryableAsync();
            var allowedIds = await codeListFilter.Where(t => t.AddressId == AddressId).Select(t => t.ProductId).ToListAsync();

            var products = await _lookup_productRepository.GetQueryableAsync();
            var list = await products.Where(t => allowedIds.Contains(t.Id) && t.IsActive).ToListAsync();

            return list.Select(product => new OrderProductLookupTableDto
            {
                Id = product.Id,
                DisplayName = (product?.Name ?? "") + " " + (product?.Class ?? "")
            }).ToList();
        }

 
        public async Task<List<ContactListDto>> GetAllContactPersonDropdownFiltredByCompanyId(Guid AddressId)
        {
            var connectionString = _configuration.GetConnectionString("Default");
            var result = new List<ContactListDto>();

            using var con = new SqlConnection(connectionString);
            using var command = new SqlCommand("exec GetContactList @AddressId", con);
            command.Parameters.Add(new SqlParameter("@AddressId", SqlDbType.UniqueIdentifier) { Value = AddressId });

            await con.OpenAsync();
            using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                var contact = new ContactListDto
                {
                    FirstName = reader["Name"] as string ?? reader["Name"]?.ToString(),
                    Phone = reader["Phone"] as string ?? reader["Phone"]?.ToString()
                };
                result.Add(contact);
            }

            return result;
        }

        [Authorize(SmartConcretePermissions.Status.Default)]
        public async Task<List<OrderStatusLookupTableDto>> GetAllStatusForTableDropdown()
        {
            var query = await _lookup_statusRepository.WithDetailsAsync(t => t.StatusTypeFk);
            return query
                .Where(t => t.StatusTypeFk != null && t.StatusTypeFk.Code == "OR")
                .Select(status => new OrderStatusLookupTableDto
                {
                    Id = status.Id,
                    DisplayName = status.Name ?? "",
                    Color = status.Color ?? ""
                }).ToList();
        }

        public async Task<List<OrderElementLookupTableDto>> GetAllElementForTableDropdown(Guid productId)
        {

            var query = await _elementXProductRepository.WithDetailsAsync(t => t.ProductFk , t=>t.ElementFk);
            var exp = query.Where(t=>t.ProductId == productId && t.ElementFk.IsActive);

            return exp.Select(t => new OrderElementLookupTableDto
            {
                Id = t.ElementFk.Id,
                DisplayName = t.ElementFk.Name ?? "",
            }).ToList();
        }

        [AllowAnonymous]
        public async Task<List<PredictionByItem>> GetConsumtionLastWeek()
        {
            List<PredictionByItem> result = new List<PredictionByItem>();

            var query = await _weeklyProductConsumptionRepository.WithDetailsAsync();

            // Găsim ultima săptămână din tabel
            var lastWeekStart = await query
                .MaxAsync(x => x.WeekStart);

            if (lastWeekStart == null)
                return new List<PredictionByItem>();

            var lastWeekEnd = lastWeekStart.AddDays(6);

            // Selectăm consumul pentru acea săptămână
            var data = await query
                .Where(x => x.WeekStart == lastWeekStart && x.WeekEnd == lastWeekEnd)
                .Select(x => new PredictionByItem
                {
                    ProductId = x.ProductId,
                    ProductName = x.ProductName,
                    PredictedConsumption = x.TotalConsumed
                })
                .ToListAsync();


            return data;

        }
        [AllowAnonymous]
        public async Task<List<WeeklyProductConsumption>> GetWeeklyProductConsumption()
        {
            var query = await _weeklyProductConsumptionRepository.GetQueryableAsync();
            var exp = query;
            return exp.ToList();
        }
        [AllowAnonymous]
        public async void PredictionNextWeek(GetPredictionNextWeek input)
        {
            DateTime dateTime = DateTime.Now;
           foreach(var prod in input.PredictionByItem)
            {
                var newprd = ObjectMapper.Map<PredictionByItem, PredictionNextWeek>(prod);
                newprd.Moment = dateTime;
                newprd.TotalConsumed = prod.PredictedConsumption;
                await _predictionNextWeekRepository.InsertAsync(newprd);
            }
        }



        public async Task<GetPredictionNextWeek> GetPredictionForNextWeek()
        {
            GetPredictionNextWeek result = new GetPredictionNextWeek();
            result.PredictionByItem = new List<PredictionByItem>();

            var query = await _predictionNextWeekRepository.GetQueryableAsync();
            var maxDate = query.Max(t => t.Moment);

            var exp = query.Where(t=>t.Moment == maxDate);
            result.PredictionByItem = exp.Select(t => new PredictionByItem
            {
                ProductId = t.ProductId,
                ProductName = t.ProductName,
                PredictedConsumption = t.TotalConsumed
            }).ToList();

            return result;
        }


        public async Task<List<MentionDto>> GetMentionByStation(Guid stationId)
        {
            // Obținem data curentă (doar data, fără timp)
            var today = DateTime.Today;

            // Interogăm repository-ul cu relația StationFk inclusă
            var query = await _mentionRepository.WithDetailsAsync(x => x.StationFk);

            // Filtrăm după stație și după data mențiunii (presupunem că ai un câmp Date sau CreatedDate)
            var mentions = await AsyncExecuter.ToListAsync(
                query
                    .Where(x => x.StationId == stationId &&
                                x.Date.Date.Date == today.Date)
            );

            // Dacă nu s-au găsit mențiuni, poți returna o listă goală
            if (mentions == null || !mentions.Any())
            {
                return new List<MentionDto>();
            }

            // Mapăm toate mențiunile la DTO
            var result = mentions.Select(m => new MentionDto
            {
                Id = m.Id,
                Text = m.Text,
                StationId = m.StationId,
            }).ToList();

            return result;
        }

      
    }
}
