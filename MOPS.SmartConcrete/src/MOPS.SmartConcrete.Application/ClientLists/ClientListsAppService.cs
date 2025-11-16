using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.Domain.Repositories;
using System.Data;
using Microsoft.Extensions.Configuration;
using RestSharp;
using MOPS.SmartConcrete.ClientLists.Dtos;
using MOPS.SmartConcrete.Permissions;
using MOPS.SmartConcrete.Partners;
using MOPS.SmartConcrete.ClientAttachs;
using MOPS.SmartConcrete.Addresses;
using MOPS.SmartConcrete.ContactLists;
using MOPS.SmartConcrete.ClientXCodes;
using MOPS.SmartConcrete.NomenclatureCities;
using MOPS.SmartConcrete.Products;
using MOPS.SmartConcrete.Addresses.Dtos;
using MOPS.SmartConcrete.ClientAttachs.Dtos;
using MOPS.SmartConcrete.ClientXCodes.Dtos;
using MOPS.SmartConcrete.ContactLists.Dtos;
using MOPS.SmartConcrete.NomenclatureCities.Dtos;
using static MOPS.SmartConcrete.Permissions.SmartConcretePermissions;
using static Volo.Abp.Identity.Settings.IdentitySettingNames;
using Microsoft.Data.SqlClient;
using Volo.Abp.Identity;
using MOPS.SmartConcrete.Products.Dtos;

namespace MOPS.SmartConcrete.ClientLists
{
    [Authorize(SmartConcretePermissions.ClientLists.Default)]
    public class ClientListsAppService : ApplicationService, IClientListsAppService
    {
        private readonly IRepository<ClientList, Guid> _clientListRepository;
        private readonly IRepository<ClientAttachs.ClientAttachs, Guid> _clientAttachRepository;
        private readonly IRepository<ContactList, Guid> _contactListRepository;
        private readonly IRepository<Address.Address, Guid> _addressesRepository;
        private readonly IRepository<ClientXCode, Guid> _clientXCodeRepository;
        private readonly IRepository<Partner, Guid> _lookupPartnerRepository;
        private readonly IIdentityUserRepository _userRepository;
        private readonly IRepository<NomenclatureCity, Guid> _nomenclatureCityRepository;
        private readonly IRepository<Product, Guid> _lookupProductRepository;
        private readonly IConfiguration _configuration;

        public ClientListsAppService(
            IRepository<ClientList, Guid> clientListRepository,
            IRepository<ClientAttachs.ClientAttachs, Guid> clientAttachRepository,
            IRepository<ContactList, Guid> contactListRepository,
            IRepository<Address.Address, Guid> addressesRepository,
            IRepository<ClientXCode, Guid> clientXCodeRepository,
            IRepository<Partner, Guid> lookupPartnerRepository,
            IIdentityUserRepository userRepository,
            IRepository<NomenclatureCity, Guid> nomenclatureCityRepository,
            IRepository<Product, Guid> lookupProductRepository,
            IConfiguration configuration)
        {
            _clientListRepository = clientListRepository;
            _clientAttachRepository = clientAttachRepository;
            _contactListRepository = contactListRepository;
            _addressesRepository = addressesRepository;
            _clientXCodeRepository = clientXCodeRepository;
            _lookupPartnerRepository = lookupPartnerRepository;
            _userRepository = userRepository;
            _nomenclatureCityRepository = nomenclatureCityRepository;
            _lookupProductRepository = lookupProductRepository;
            _configuration = configuration;
        }



        // Get simplified clients list by date filter
        public async Task<List<GetClientListForViewDto>> GetClientList(int? CustomerStatusId, string DateFilter, int page)
        {
            DateTime startInterval;
            DateTime endInterval;
            if (string.IsNullOrEmpty(DateFilter))
            {
                startInterval = DateTime.UtcNow.Date.AddYears(-20);
                endInterval = DateTime.UtcNow.Date.AddYears(50);
            } else
            {
                // handle known filters
                switch (DateFilter)
                {
                    case "today":
                        startInterval = endInterval = DateTime.UtcNow.Date;
                        break;
                    case "twoweeks":
                        startInterval = DateTime.UtcNow.AddDays(-14).Date;
                        endInterval = DateTime.UtcNow.Date;
                        break;
                    case "threedays":
                        startInterval = DateTime.UtcNow.AddDays(-3).Date;
                        endInterval = DateTime.UtcNow.Date;
                        break;
                    case "sevendays":
                        startInterval = DateTime.UtcNow.AddDays(-7).Date;
                        endInterval = DateTime.UtcNow.Date;
                        break;
                    case "thirtydays":
                        startInterval = DateTime.UtcNow.AddDays(-30).Date;
                        endInterval = DateTime.UtcNow.Date;
                        break;
                    default:
                        startInterval = DateTime.UtcNow.Date.AddYears(-20);
                        endInterval = DateTime.UtcNow.Date.AddYears(50);
                        break;
                }
            }

            // Load queryable with details
            var q = await _clientListRepository.WithDetailsAsync(c => c.PartnerFk);

            // materialize and group by duplicate keys keeping latest (mirrors original behaviour)
            var listAll = await AsyncExecuter.ToListAsync(q);
            var grouped = listAll
                .GroupBy(x => new {  x.CodFiscal_CI, x.NrInreg_CNP })
                .Select(g => g.OrderByDescending(a => a.CreationTime).First())
                .Where(c => c.CreationTime.Date >= startInterval.Date && c.CreationTime.Date <= endInterval.Date)
                .ToList();

            // Fetch related lookup data (partners, users) in memory for mapping to avoid N+1
            var partnerIds = grouped.Where(g => g.PartnerId.HasValue).Select(g => (Guid)g.PartnerId).Distinct().ToList();
            var partners = partnerIds.Any() ? await AsyncExecuter.ToListAsync(_lookupPartnerRepository.GetQueryableAsync().Result.Where(p => partnerIds.Contains(p.Id))) : new List<Partner>();
            // users
            var creatorIds = grouped.Where(g => g.CreatorId.HasValue).Select(g => g.CreatorId.Value).Distinct().ToList();
            var userIds = creatorIds.ToList();
            IReadOnlyList<IdentityUser> users = new List<IdentityUser>();

            if (userIds != null && userIds.Any())
            {
                var allUsers = await _userRepository.GetListAsync(); // ia toți userii activi
                users = allUsers.Where(u => userIds.Contains(u.Id)).ToList();
            }
           

            var results = new List<GetClientListForViewDto>();
            foreach (var o in grouped)
            {
                var dto = new GetClientListForViewDto();
                var clientDto = ObjectMapper.Map<ClientList, ClientListDto>(o);
                // normalize CUI
                if (!string.IsNullOrWhiteSpace(clientDto.CodFiscal_CI))
                {
                    var cui = clientDto.CodFiscal_CI.ToUpper().Replace(" ", "");
                    if (cui.StartsWith("RO") && clientDto.PartnerId == Guid.Parse("a16b3ce8-293b-4b24-a6ff-e249be44f08e"))
                        cui = cui.Substring(2);
                    clientDto.CodFiscal_CI = cui;
                }

                dto.ClientList = clientDto;
                dto.CreationTime = o.CreationTime;
                dto.ModifyTime = o.LastModificationTime;

                var partner = partners.FirstOrDefault(p => p.Id == o.PartnerId);
                dto.PartnerName = partner?.Name ?? string.Empty;

                var createUser = users.FirstOrDefault(u => u.Id == o.CreatorId);
                dto.CreateUser = createUser != null ? $"{createUser.Name} {createUser.Surname}" : string.Empty;


                results.Add(dto);
            }

            return results;
        }

        // Get single client (grouped by duplicates keep latest)
        public async Task<GetClientListForViewDto> GetClient(Guid clientId)
        {
            var q = await _clientListRepository.WithDetailsAsync(c => c.PartnerFk);
            var list = (await AsyncExecuter.ToListAsync(q)).Where(t => t.Id == clientId).ToList();
            var grouped = list.GroupBy(x => new {  x.CodFiscal_CI, x.NrInreg_CNP })
                              .Select(g => g.OrderByDescending(a => a.CreationTime).First())
                              .FirstOrDefault();

            if (grouped == null) return null;

            var dto = new GetClientListForViewDto
            {
                ClientList = ObjectMapper.Map<ClientList, ClientListDto>(grouped)
            };

            if (!string.IsNullOrWhiteSpace(dto.ClientList.CodFiscal_CI))
            {
                var cui = dto.ClientList.CodFiscal_CI.ToUpper().Replace(" ", "");
                if (cui.StartsWith("RO") && dto.ClientList.PartnerId == Guid.Parse("a16b3ce8-293b-4b24-a6ff-e249be44f08e"))
                    cui = cui.Substring(2);
                dto.ClientList.CodFiscal_CI = cui;
            }

            var partner = grouped.PartnerId.HasValue ? await AsyncExecuter.SingleAsync(_lookupPartnerRepository.GetQueryableAsync().Result.Where(p => p.Id == grouped.PartnerId.Value)) : null;
            dto.PartnerName = partner?.Name ?? string.Empty;

            IdentityUser? creator = grouped.CreatorId.HasValue
                                    ? await _userRepository.FindAsync(grouped.CreatorId.Value)
                                    : null;

            dto.CreateUser = creator?.Name ?? creator?.UserName ?? string.Empty;


            dto.CreationTime = grouped.CreationTime;
            dto.ModifyTime = grouped.LastModificationTime;

            return dto;
        }

        // Get all clients (no paging)
        public async Task<List<GetClientListForViewDto>> GetAll()
        {
            var q = await _clientListRepository.WithDetailsAsync(c => c.PartnerFk);
            var all = await AsyncExecuter.ToListAsync(q);

            var grouped = all.GroupBy(x => new {  x.CodFiscal_CI, x.NrInreg_CNP })
                             .Select(g => g.OrderByDescending(a => a.CreationTime).First())
                             .OrderByDescending(x => x.CreationTime)
                             .ToList();

            var partnerIds = grouped.Where(g => g.PartnerId.HasValue).Select(g => (Guid)g.PartnerId).Distinct().ToList();
            var partners = partnerIds.Any() ? await AsyncExecuter.ToListAsync(_lookupPartnerRepository.GetQueryableAsync().Result.Where(p => partnerIds.Contains(p.Id))) : new List<Partner>();

            var userIds = grouped.Where(g => g.CreatorId.HasValue).Select(g => g.CreatorId).Distinct().ToList();
            IReadOnlyList<IdentityUser> users = new List<IdentityUser>();

            if (userIds != null && userIds.Any())
            {
                var allUsers = await _userRepository.GetListAsync(); // ia toți userii activi
                users = allUsers.Where(u => userIds.Contains(u.Id)).ToList();
            }
            var results = new List<GetClientListForViewDto>();
            foreach (var o in grouped)
            {
                var dto = new GetClientListForViewDto
                {
                    ClientList = ObjectMapper.Map<ClientList, ClientListDto>(o),
                    CreateUser = users.FirstOrDefault(u => u.Id == o.CreatorId)?.Name + " " + users.FirstOrDefault(u => u.Id == o.CreatorId)?.Surname ?? string.Empty,
                    PartnerName = partners.FirstOrDefault(p => p.Id == o.PartnerId)?.Name ?? string.Empty
                };

                results.Add(dto);
            }

            return results;
        }

        // Get edit model including addresses, attaches, contacts, clientxcodes
        public async Task<GetClientListForEditOutput> GetClientListForEdit(Guid Id)
        {

            var client = await _clientListRepository.GetAsync(Id);
            var output = new GetClientListForEditOutput
            {
                ClientList = ObjectMapper.Map<ClientList, CreateOrEditClientListDto>(client),
                ClientAttachList = new List<ClientAttachDto>(),
                AssignedCities = new List<NomenclatureCityDto>()
            };

            // attaches
            var attachesQ = await _clientAttachRepository.GetQueryableAsync();
            var attaches = await AsyncExecuter.ToListAsync(attachesQ.Where(t => t.ClientListId == Id));
            foreach (var att in attaches)
            {
                output.ClientAttachList.Add(new ClientAttachDto
                {
                    Id = att.Id,
                    ClientListId = att.ClientListId,
                    File = Encoding.ASCII.GetString(att.FileByte ?? Array.Empty<byte>()),
                    Name = att.Name
                });
            }

            // addresses & nested data
            var addressesQ = await _addressesRepository.GetQueryableAsync();
            var addresses = await AsyncExecuter.ToListAsync(addressesQ.Where(a => a.ClientListId == Id));
            output.ClientList.Addresses = new List<AddressDto>();
            var cityIds = new List<Guid>();
            foreach (var a in addresses)
            {
                var addrDto = ObjectMapper.Map<Address.Address, AddressDto>(a);
                addrDto.ClientXCodes = new List<ClientXCodeDto>();
                addrDto.ContactLists = new List<ContactListDto>();

                // client x codes
                var cxcQ = await _clientXCodeRepository.GetQueryableAsync();
                var cxcs = await AsyncExecuter.ToListAsync(cxcQ.Where(c => c.AddressId == a.Id));
                foreach (var cxc in cxcs)
                {
                    addrDto.ClientXCodes.Add(new ClientXCodeDto
                    {
                        Id = cxc.Id,
                        AddressId = cxc.AddressId,
                        ProductId = cxc.ProductId
                    });
                }

                // contacts
                var contactsQ = await _contactListRepository.GetQueryableAsync();
                var contacts = await AsyncExecuter.ToListAsync(contactsQ.Where(c => c.AddressId == a.Id));
                foreach (var c in contacts)
                {
                    addrDto.ContactLists.Add(new ContactListDto
                    {
                        Id = c.Id,
                        AddressId = c.AddressId,
                        FirstName = c.FirstName,
                        LastName = c.LastName,
                        Phone = c.Phone,
                        Email = c.Email,
                        Coments = c.Coments,
                        Position = c.Position
                    });
                }

                if (addrDto.CityCodeId.HasValue) cityIds.Add(addrDto.CityCodeId.Value);

                output.ClientList.Addresses.Add(addrDto);
            }

            // assigned cities
            if (cityIds.Any())
            {
                var citiesQ = await _nomenclatureCityRepository.GetQueryableAsync();
                var cities = await AsyncExecuter.ToListAsync(citiesQ.Where(c => cityIds.Contains(c.Id)));
                output.AssignedCities = ObjectMapper.Map<List<NomenclatureCity>, List<NomenclatureCityDto>>(cities.OrderBy(c => c.denumire).ToList());
            }

            // partner name lookup
            if (output.ClientList.PartnerId.HasValue)
            {
                var partner = await AsyncExecuter.SingleOrDefaultAsync(_lookupPartnerRepository.GetQueryableAsync().Result.Where(p => p.Id == output.ClientList.PartnerId.Value));
                output.PartnerName = partner?.Name ?? string.Empty;
            }

            return output;
        }


      
        // CreateOrEdit wrapper
        public async Task<Dtos.Response> CreateOrEdit(CreateOrEditClientListDto input)
        {
            if (input.Id == null || input.Id == Guid.Empty)
                return await Create(input);
            else
                return await Update(input);
        }



        // Actual create implementation (internal)
        [Authorize(SmartConcretePermissions.ClientLists.Create)]
        protected virtual async Task<Response> Create(CreateOrEditClientListDto input)
        {
            var response = new Response();
            try
            {
                if (!string.IsNullOrWhiteSpace(input.CodFiscal_CI))
                {
                    input.CodFiscal_CI = input.CodFiscal_CI.Replace(" ", "").ToUpper();
                    if (input.CodFiscal_CI.StartsWith("RO") && input.PartnerId == Guid.Parse("a16b3ce8-293b-4b24-a6ff-e249be44f08e"))
                        input.CodFiscal_CI = input.CodFiscal_CI.Substring(2);
                    if (input.CodFiscal_CI.StartsWith("R") && input.PartnerId == Guid.Parse("a16b3ce8-293b-4b24-a6ff-e249be44f08e"))
                        input.CodFiscal_CI = input.CodFiscal_CI.Substring(1);
                }

                var entity = ObjectMapper.Map<CreateOrEditClientListDto, ClientList>(input);
                entity.CreatorId = input.CreatorId;
                entity.LastModificationTime = DateTime.Now;

                await _clientListRepository.InsertAsync(entity, autoSave: true);

                // attaches
                if (input.ClientAttachList != null)
                {
                    foreach (var att in input.ClientAttachList)
                    {
                        var newAttach = new ClientAttachs.ClientAttachs
                        {
                            ClientListId = entity.Id,
                            FileByte = Encoding.ASCII.GetBytes(att.File ?? string.Empty),
                            Name = att.Name
                        };
                        await _clientAttachRepository.InsertAsync(newAttach, autoSave: true);
                    }
                }

                // addresses + nested entries
                if (input.Addresses != null)
                {
                    foreach (var a in input.Addresses)
                    {
                        var newAddress = ObjectMapper.Map<AddressDto, Address.Address>(a);
                        newAddress.ClientListId = entity.Id;
                        await _addressesRepository.InsertAsync(newAddress, autoSave: true);

                        // clientXCodes
                        if (a.ClientXCodes != null)
                        {
                            foreach (var cxc in a.ClientXCodes)
                            {
                                var newCxc = new ClientXCode
                                {

                                    AddressId = newAddress.Id,
                                    ProductId = cxc.ProductId
                                };
                                await _clientXCodeRepository.InsertAsync(newCxc, autoSave: true);
                            }
                        }

                        // contacts
                        if (a.ContactLists != null)
                        {
                            foreach (var cont in a.ContactLists)
                            {
                                var newContact = new ContactList
                                {
                                    AddressId = newAddress.Id,
                                    FirstName = cont.FirstName,
                                    LastName = cont.LastName,
                                    Phone = cont.Phone,
                                    Email = cont.Email,
                                    Coments = cont.Coments,
                                    Position = cont.Position
                                };
                                await _contactListRepository.InsertAsync(newContact, autoSave: true);
                            }
                        }
                    }
                }

                // ANAF external check (best-effort)
                if (input.PartnerId == Guid.Parse("a16b3ce8-293b-4b24-a6ff-e249be44f08e") && !string.IsNullOrWhiteSpace(input.CodFiscal_CI))
                {
                    try
                    {
                        var anafApi = _configuration["App:APIList:WebServicespAnaf"];
                        if (!string.IsNullOrWhiteSpace(anafApi))
                        {
                            var client = new RestClient(anafApi);
                            var request = new RestRequest();
                            request.AddHeader("Content-Type", "application/json");
                            var body = "[{\"cui\": \"" + input.CodFiscal_CI + "\" ,\"data\": \"" + DateTime.Now.ToString("yyyy-MM-dd") + "\"}]";
                            request.AddParameter("application/json", body, ParameterType.RequestBody);

                            var resultAnaf = await client.PostAsync<AnafRoot>(request);
                            if (resultAnaf != null && resultAnaf.cod == 200 && resultAnaf.found?.Any() == true)
                            {
                                if (resultAnaf.found[0].inregistrare_scop_Tva?.scpTVA == true)
                                {
                                    input.CodFiscal_CI = "RO" + input.CodFiscal_CI;
                                }
                            }
                        }
                    } catch
                    {
                        // ignore ANAF failure (mirrors original best-effort behaviour)
                    }
                }

                response.clientModify = await GetClient(entity.Id);
                response.Success = true;
            } catch (Exception ex)
            {
                response.Success = false;
                response.Error = new Error { Message = ex.Message };
            }

            return response;
        }

        // Update
        [Authorize(SmartConcretePermissions.ClientLists.Edit)]
        protected virtual async Task<Response> Update(CreateOrEditClientListDto input)
        {
            var response = new Response();
            try
            {
                var existing = await _clientListRepository.GetAsync(input.Id.Value);

                input.LastModifierId = input.LastModifierId;
                input.LastModificationTime = DateTime.Now;

                ObjectMapper.Map<CreateOrEditClientListDto, ClientList>(input, existing);
                await _clientListRepository.UpdateAsync(existing, autoSave: true);

                // Sync attaches
                var attachesQ = await _clientAttachRepository.GetQueryableAsync();
                var existingAttaches = await AsyncExecuter.ToListAsync(attachesQ.Where(a => a.ClientListId == input.Id.Value));
                // delete removed
                foreach (var e in existingAttaches)
                {
                    if (input.ClientAttachList == null || input.ClientAttachList.All(i => i.Id != e.Id))
                    {
                        await _clientAttachRepository.DeleteAsync(e.Id);
                    }
                }
                // upsert
                if (input.ClientAttachList != null)
                {
                    foreach (var att in input.ClientAttachList)
                    {
                        if (att.Id == Guid.Empty || att.Id == null)
                        {
                            var newAttach = new ClientAttachs.ClientAttachs
                            {
                                ClientListId = input.Id.Value,
                                FileByte = Encoding.ASCII.GetBytes(att.File ?? string.Empty),
                                Name = att.Name
                            };
                            await _clientAttachRepository.InsertAsync(newAttach, autoSave: true);
                        } else
                        {
                            var existingAttach = existingAttaches.FirstOrDefault(x => x.Id == att.Id);
                            if (existingAttach != null)
                            {
                                existingAttach.Name = att.Name;
                                existingAttach.FileByte = Encoding.ASCII.GetBytes(att.File ?? string.Empty);
                                await _clientAttachRepository.UpdateAsync(existingAttach, autoSave: true);
                            }
                        }
                    }
                }

                // Sync addresses (delete missing, update existing, insert new)
                var addressesQ = await _addressesRepository.GetQueryableAsync();
                var existingAddresses = await AsyncExecuter.ToListAsync(addressesQ.Where(a => a.ClientListId == input.Id.Value));
                foreach (var oldAddr in existingAddresses)
                {
                    if (input.Addresses == null || input.Addresses.All(i => i.Id != oldAddr.Id))
                    {
                        // delete child CXC and contacts
                        var cxcQ = await _clientXCodeRepository.GetQueryableAsync();
                        var cxcToDelete = await AsyncExecuter.ToListAsync(cxcQ.Where(c => c.AddressId == oldAddr.Id));
                        foreach (var c in cxcToDelete) await _clientXCodeRepository.DeleteAsync(c.Id);

                        var contactsQ = await _contactListRepository.GetQueryableAsync();
                        var contactsToDelete = await AsyncExecuter.ToListAsync(contactsQ.Where(c => c.AddressId == oldAddr.Id));
                        foreach (var contact in contactsToDelete) await _contactListRepository.DeleteAsync(contact.Id);

                        await _addressesRepository.DeleteAsync(oldAddr.Id);
                    }
                }

                // Upsert addresses
                if (input.Addresses != null)
                {
                    foreach (var addrInput in input.Addresses)
                    {
                        if (addrInput.Id == Guid.Empty || addrInput.Id == null)
                        {
                            var newAddr = ObjectMapper.Map<AddressDto,Address.Address>(addrInput);
                            newAddr.ClientListId = input.Id.Value;
                            await _addressesRepository.InsertAsync(newAddr, autoSave: true);

                            if (addrInput.ClientXCodes != null)
                            {
                                foreach (var cxc in addrInput.ClientXCodes)
                                {
                                    var newCxc = new ClientXCode
                                    {
                                        AddressId = newAddr.Id,
                                        ProductId = cxc.ProductId
                                    };
                                    await _clientXCodeRepository.InsertAsync(newCxc, autoSave: true);
                                }
                            }

                            if (addrInput.ContactLists != null)
                            {
                                foreach (var cont in addrInput.ContactLists)
                                {
                                    var newContact = new ContactList
                                    {
                                        AddressId = newAddr.Id,
                                        FirstName = cont.FirstName,
                                        LastName = cont.LastName,
                                        Phone = cont.Phone,
                                        Email = cont.Email,
                                        Coments = cont.Coments,
                                        Position = cont.Position
                                    };
                                    await _contactListRepository.InsertAsync(newContact, autoSave: true);
                                }
                            }
                        } else
                        {
                            var existingAddr = existingAddresses.FirstOrDefault(a => a.Id == addrInput.Id);
                            if (existingAddr != null)
                            {
                                ObjectMapper.Map<AddressDto, Address.Address>(addrInput, existingAddr);
                                await _addressesRepository.UpdateAsync(existingAddr, autoSave: true);

                                // Sync clientxcodes
                                var cxcQ = await _clientXCodeRepository.GetQueryableAsync();
                                var existingCxc = await AsyncExecuter.ToListAsync(cxcQ.Where(c => c.AddressId == existingAddr.Id));
                                foreach (var oldCxc in existingCxc)
                                {
                                    if (addrInput.ClientXCodes == null || addrInput.ClientXCodes.All(i => i.Id != oldCxc.Id))
                                        await _clientXCodeRepository.DeleteAsync(oldCxc.Id);
                                }
                                if (addrInput.ClientXCodes != null)
                                {
                                    foreach (var cxc in addrInput.ClientXCodes)
                                    {
                                        if (cxc.Id == Guid.Empty || cxc.Id == null)
                                        {
                                            var newCxc = new ClientXCode
                                            {
                                                AddressId = existingAddr.Id,
                                                ProductId = cxc.ProductId
                                            };
                                            await _clientXCodeRepository.InsertAsync(newCxc, autoSave: true);
                                        } else
                                        {
                                            var existingC = existingCxc.FirstOrDefault(x => x.Id == cxc.Id);
                                            if (existingC != null)
                                            {
                                                existingC.ProductId = cxc.ProductId;
                                                await _clientXCodeRepository.UpdateAsync(existingC, autoSave: true);
                                            }
                                        }
                                    }
                                }

                                // Sync contacts
                                var contactsQ = await _contactListRepository.GetQueryableAsync();
                                var existingContacts = await AsyncExecuter.ToListAsync(contactsQ.Where(c => c.AddressId == existingAddr.Id));
                                foreach (var oldContact in existingContacts)
                                {
                                    if (addrInput.ContactLists == null || addrInput.ContactLists.All(i => i.Id != oldContact.Id))
                                        await _contactListRepository.DeleteAsync(oldContact.Id);
                                }
                                if (addrInput.ContactLists != null)
                                {
                                    foreach (var cont in addrInput.ContactLists)
                                    {
                                        if (cont.Id == Guid.Empty || cont.Id == null)
                                        {
                                            var newContact = new ContactList
                                            {
                                                AddressId = existingAddr.Id,
                                                FirstName = cont.FirstName,
                                                LastName = cont.LastName,
                                                Phone = cont.Phone,
                                                Email = cont.Email,
                                                Coments = cont.Coments,
                                                Position = cont.Position
                                            };
                                            await _contactListRepository.InsertAsync(newContact, autoSave: true);
                                        } else
                                        {
                                            var existingContact = existingContacts.FirstOrDefault(c => c.Id == cont.Id);
                                            if (existingContact != null)
                                            {
                                                existingContact.FirstName = cont.FirstName;
                                                existingContact.LastName = cont.LastName;
                                                existingContact.Phone = cont.Phone;
                                                existingContact.Email = cont.Email;
                                                existingContact.Coments = cont.Coments;
                                                existingContact.Position = cont.Position;
                                                await _contactListRepository.UpdateAsync(existingContact, autoSave: true);
                                            }
                                        }
                                    }
                                }
                            }
                        }
                    }
                }

                response.clientModify = await GetClient(input.Id.Value);
                response.Success = true;
            } catch (Exception ex)
            {
                response.Success = false;
                response.Error = new Error { Message = ex.Message };
            }

            return response;
        }

        [Authorize(SmartConcretePermissions.ClientLists.Delete)]
        public async Task DeleteAsync(Guid Id)
        {
            // delete addresses and nested
            var addQ = await _addressesRepository.GetQueryableAsync();
            var addresses = await AsyncExecuter.ToListAsync(addQ.Where(a => a.ClientListId == Id));
            foreach (var addr in addresses)
            {
                var cxcQ = await _clientXCodeRepository.GetQueryableAsync();
                var cxcs = await AsyncExecuter.ToListAsync(cxcQ.Where(c => c.AddressId == addr.Id));
                foreach (var c in cxcs) await _clientXCodeRepository.DeleteAsync(c.Id);

                var contQ = await _contactListRepository.GetQueryableAsync();
                var conts = await AsyncExecuter.ToListAsync(contQ.Where(c => c.AddressId == addr.Id));
                foreach (var c in conts) await _contactListRepository.DeleteAsync(c.Id);

                await _addressesRepository.DeleteAsync(addr.Id);
            }

            // delete attaches
            var attachQ = await _clientAttachRepository.GetQueryableAsync();
            var attaches = await AsyncExecuter.ToListAsync(attachQ.Where(a => a.ClientListId == Id));
            foreach (var a in attaches) await _clientAttachRepository.DeleteAsync(a.Id);

            // delete client
            await _clientListRepository.DeleteAsync(Id);
        }

        [Authorize(SmartConcretePermissions.ClientLists.Default)]
        public async Task<List<ClientListPartnerLookupTableDto>> GetAllPartnerForTableDropdown()
        {
            var q = await _lookupPartnerRepository.GetQueryableAsync();
            var list = await AsyncExecuter.ToListAsync(q);
            return list.Select(p => new ClientListPartnerLookupTableDto
            {
                Id = p.Id,
                DisplayName = p?.Name ?? string.Empty
            }).ToList();
        }


        // Example: Get products for dropdown
        public async Task<List<ProductLookupTableDto>> GetAllProductForTableDropdown()
        {
            var query = await _lookupProductRepository.GetQueryableAsync();
            var list = await AsyncExecuter.ToListAsync(query.Where(p => p.IsActive));
            return list.Select(product => new ProductLookupTableDto
            {
                Id = product.Id,
                Name = (product?.Name ?? string.Empty) + " " + (product?.Class ?? string.Empty)
            }).ToList();
        }

    }



    // ANAF root simplified placeholder
    public class AnafRoot
    {
        public int cod { get; set; }
        public List<AnafFound> found { get; set; }
    }
    public class AnafFound
    {
        public AnafTVA inregistrare_scop_Tva { get; set; }
    }
    public class AnafTVA
    {
        public bool scpTVA { get; set; }
    }
}
