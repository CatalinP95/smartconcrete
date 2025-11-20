using System;
using System.Linq;
using System.Threading.Tasks;
using Shouldly;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Modularity;
using Xunit;
using MOPS.SmartConcrete.ClientLists;
using MOPS.SmartConcrete.ClientLists.Dtos;
using Volo.Abp.Validation;
using Autofac.Core;
using MOPS.SmartConcrete.Addresses.Dtos;
using MOPS.SmartConcrete.ClientAttachs.Dtos;
using MOPS.SmartConcrete.ClientXCodes.Dtos;
using MOPS.SmartConcrete.ContactLists.Dtos;
using System.Collections.Generic;
using System.Diagnostics.Metrics;
using MOPS.SmartConcrete.Addresses;
using MOPS.SmartConcrete.Partners;
using MOPS.SmartConcrete.Products;
using Volo.Abp.Domain.Repositories;
using System.Reflection;

namespace MOPS.SmartConcrete.Tests.ClientLists
{
    public abstract class ClientListsAppService_Tests<TStartupModule>
        : SmartConcreteApplicationTestBase<TStartupModule>
        where TStartupModule : IAbpModule
    {
        private readonly IClientListsAppService _clientService;
        private readonly IAddressesAppService _addressService;


        public ClientListsAppService_Tests()
        {
            _clientService = GetRequiredService<IClientListsAppService>();
            _addressService  = GetRequiredService<IAddressesAppService>();
        }

        [Fact]
        public async Task Should_Get_List_Of_Clients()
        {
            // Arrange
            var dto = new CreateOrEditClientListDto
            {
                NumeClient = "Test Client SRL",
                CodFiscal_CI = "RO12345678",
                E_Mail = "email@email.email",
                Telefon = "112",
                NrInreg_CNP = "1234",
            };


            // Act
            var response = await _clientService.CreateOrEdit(dto);
            var result = await _clientService.GetAll();

            // Assert
            result.ShouldNotBeNull();
            result.Count.ShouldBeGreaterThan(0);
            result.Any(x => !string.IsNullOrWhiteSpace(x.ClientList?.NumeClient)).ShouldBeTrue();
        }

        [Fact]
        public async Task Should_Create_A_New_Client()
        {


            // Arrange
            var dto = new CreateOrEditClientListDto
            {
                NumeClient = "Test Client SRL",
                CodFiscal_CI = "RO12345678",
                E_Mail = "email@email.email",
                Telefon = "112",
                NrInreg_CNP = "1234",
            };

            // Act
            var response = await _clientService.CreateOrEdit(dto);

            // Assert
            response.ShouldNotBeNull();
            response.Success.ShouldBeTrue();
            response.clientModify.ShouldNotBeNull();
            response.clientModify.ClientList.NumeClient.ShouldBe("Test Client SRL");
        }

        [Fact]
        public async Task Should_Normalize_CodFiscal_On_Create()
        {
            // Arrange
            var dto = new CreateOrEditClientListDto
            {
                NumeClient = "RO Client",
                CodFiscal_CI = "  ro 9999999  ",
                E_Mail = "email@email.email",
                Telefon = "112",
                NrInreg_CNP = "1234",
            };

            // Act
            var result = await _clientService.CreateOrEdit(dto);

            // Assert
            result.Success.ShouldBeTrue();
            result.clientModify.ClientList.CodFiscal_CI.ShouldNotContain(" ");
            result.clientModify.ClientList.CodFiscal_CI.ShouldStartWith("RO");
        }

        [Fact]
        public async Task Should_Get_Single_Client()
        {
            // Arrange
            var dto = new CreateOrEditClientListDto
            {
                NumeClient = "RO Client",
                CodFiscal_CI = "  ro 9999999  ",
                E_Mail = "email@email.email",
                Telefon = "112",
                NrInreg_CNP = "1234",
            };

            // Act
            var result = await _clientService.CreateOrEdit(dto);
            var id = result.clientModify.ClientList.Id.Value;
            var client = await _clientService.GetClientListForEdit(id);

            // Assert
            client.ShouldNotBeNull();
            client.ClientList.Id.ShouldBe(id);
        }

        [Fact]
        public async Task Should_Get_Client_For_Edit()
        {
            // Arrange
            var dto = new CreateOrEditClientListDto
            {
                NumeClient = "RO Client",
                CodFiscal_CI = "  ro 9999999  ",
                E_Mail = "email@email.email",
                Telefon = "112",
                NrInreg_CNP = "1234",
            };

            // Act
            var result = await _clientService.CreateOrEdit(dto);
            var id = result.clientModify.ClientList.Id.Value;
            var editModel = await _clientService.GetClientListForEdit(id);

            // Assert
            editModel.ShouldNotBeNull();
            editModel.ClientList.ShouldNotBeNull();
            editModel.ClientList.Id.ShouldBe(id);
        }

        [Fact]
        public async Task Should_Delete_Client()
        {
            // Arrange
            var dto = new CreateOrEditClientListDto
            {
                NumeClient = "DeleteMe Client",
                E_Mail = "email@email.email",
                CodFiscal_CI = "RO999000",
                Telefon = "112",
                NrInreg_CNP = "1234",
            };
            var created = await _clientService.CreateOrEdit(dto);
            var id = created.clientModify.ClientList.Id.Value;

            // Act
            await _clientService.DeleteAsync(id);

            // Assert
            var all = await _clientService.GetAll();
            all.Any(c => c.ClientList.Id == id).ShouldBeFalse();
        }



        [Fact]
        public async Task Should_Keep_Only_Latest_Duplicate_By_CUI_And_CNP()
        {
            // Arrange – add 2 duplicate entries with different creation times
            var dtoOlder = await _clientService.CreateOrEdit(new CreateOrEditClientListDto
            {
                NumeClient = "DupClient",
                CodFiscal_CI = "X112233",
                NrInreg_CNP = "122233",
                Telefon = "112",
                E_Mail = "emaill@email.com",
            });

            var dtoNewer = await _clientService.CreateOrEdit(new CreateOrEditClientListDto
            {
                NumeClient = "DupClient NEW",
                CodFiscal_CI = "X112233",
                NrInreg_CNP = "122233",
                Telefon = "112",
                E_Mail = "emaill@email.com",
            });

            // Act
            var result = await _clientService.GetAll();

            // Assert – only the NEW entry appears
            result.Count(x => x.ClientList.CodFiscal_CI == "X112233").ShouldBe(1);
            result.First(x => x.ClientList.CodFiscal_CI == "X112233")
                  .ClientList.NumeClient
                  .ShouldBe("DupClient NEW");
        }


    
        [Fact]
        public async Task Should_Load_Attaches_Addresses_Contacts_On_Edit()
        {
            var create = await _clientService.CreateOrEdit(new CreateOrEditClientListDto
            {
                NumeClient = "Parent",
                CodFiscal_CI = "1122X",
                E_Mail = "email@email.com",
                Telefon = "112233",
                NrInreg_CNP = "123456",
                Addresses = new List<AddressDto>
                {
                    new AddressDto
                    {
                        Street = "Test Street 1",
                        No = "5B",
                        Country = "Romania",
                        CityCodeId = null,    // ← ADĂUGAT
                        ContactLists = new List<ContactListDto>
                        {
                            new ContactListDto { FirstName = "John", Phone = "0700",LastName = "LN" }
                        }
                    }
                },
                ClientAttachList = new List<ClientAttachDto>
                {
                    new ClientAttachDto { Name = "IMG", File = "BASE64" }
                }
            });

            var edit = await _clientService.GetClientListForEdit(create.clientModify.ClientList.Id.Value);

            edit.ClientAttachList.Count.ShouldBe(1);
            edit.ClientList.Addresses.Count.ShouldBe(1);
            edit.ClientList.Addresses.First().ContactLists.Count.ShouldBe(1);
        }


        [Fact]
        public async Task Should_Remove_Attaches_That_Are_Not_In_Update_Dto()
        {
            // Arrange
            var created = await _clientService.CreateOrEdit(new CreateOrEditClientListDto
            {
                NumeClient = "AttachTest",
                CodFiscal_CI = "A123",
                E_Mail = "email@email.com",
                Telefon = "112233",
                NrInreg_CNP = "123456",
                ClientAttachList = new List<ClientAttachDto>
        {
            new ClientAttachDto { Name = "KeepMe", File = "1" },
            new ClientAttachDto { Name = "DeleteMe", File = "2" }
        }
            });

            var edit = await _clientService.GetClientListForEdit(created.clientModify.ClientList.Id.Value);

            // Remove "DeleteMe"
            edit.ClientAttachList = edit.ClientAttachList
                .Where(x => x.Name == "KeepMe")
                .ToList();

            // Very important → assign filtered list back to dto
            edit.ClientList.ClientAttachList = edit.ClientAttachList;

            // Act
            await _clientService.CreateOrEdit(edit.ClientList);

            var after = await _clientService.GetClientListForEdit(created.clientModify.ClientList.Id.Value);

            // Assert
            after.ClientAttachList.Count.ShouldBe(1);
            after.ClientAttachList.First().Name.ShouldBe("KeepMe");
        }


        [Fact]
        public async Task Should_Upsert_Children_On_Update()
        {
            var created = await _clientService.CreateOrEdit(new CreateOrEditClientListDto
            {
                NumeClient = "UpsertTest",
                LastName = "LN",
                FirstName = "FN",   
                CodFiscal_CI = "XX22",
                E_Mail = "email@email.com",
                Telefon = "112233",
                NrInreg_CNP = "123456",
                Addresses = new List<AddressDto>
                {
                    new AddressDto
                    {
                        Street = "Initial",
                        Country = "Romania",
                        No = "1A",
                           
                        ContactLists = new List<ContactListDto>
                        {
                            new ContactListDto { FirstName = "OldContact",LastName ="ln" , Phone = "123" }
                        }
                    }
                }
            });

            var edit = await _clientService.GetClientListForEdit(created.clientModify.ClientList.Id.Value);

            // modify + add children
            var addr = edit.ClientList.Addresses.First();
            addr.Street = "Updated Street";
            addr.Country = "Romania";
            addr.No = "1A";

            addr.ContactLists.Clear();
            addr.ContactLists.Add(new ContactListDto { FirstName = "NewContact", LastName = "ln", Phone = "123" });

            await _clientService.CreateOrEdit(edit.ClientList);

            var after = await _clientService.GetClientListForEdit(created.clientModify.ClientList.Id.Value);

            after.ClientList.Addresses.First().Street.ShouldBe("Updated Street");
            after.ClientList.Addresses.First().ContactLists.Count.ShouldBe(1);
            after.ClientList.Addresses.First().ContactLists.First().FirstName.ShouldBe("NewContact");
        }

        [Fact]
        public async Task Should_Cascade_Delete_Client_And_Children()
        {
            // INSERT PRODUCT FIRST
            var productRepo = GetRequiredService<IRepository<Product, Guid>>();

            var product = new Product
            {
                Name = "TestProduct",
                Class = "C20",
                IsActive = true
            };

            await productRepo.InsertAsync(product, autoSave: true);

            // NOW CREATE CLIENT WITH VALID FK
            var create = await _clientService.CreateOrEdit(new CreateOrEditClientListDto
            {
                NumeClient = "Cascade",
                CodFiscal_CI = "Y777",
                E_Mail = "email@email.com",
                Telefon = "112233",
                NrInreg_CNP = "123456",
                Addresses = new List<AddressDto>
        {
            new AddressDto
            {
                Country = "Romania",
                Street = "CascadeStreet",
                No = "10A",
                ClientXCodes = new List<ClientXCodeDto>
                {
                    new ClientXCodeDto { ProductId = product.Id }   // FIX
                }
            }
        }
            });

            var id = create.clientModify.ClientList.Id.Value;

            await _clientService.DeleteAsync(id);


            //Assert ma astept la arunce exceptie ca nu gaseste entitatea
            await Assert.ThrowsAsync<Volo.Abp.Domain.Entities.EntityNotFoundException>(async () =>
            {
                await _clientService.GetClientListForEdit(id);
            });
        }

        [Fact]
        public async Task Should_Return_All_Partners_In_Dropdown()
        {
            var partners = await _clientService.GetAllPartnerForTableDropdown();
            partners.ShouldNotBeNull();
        }



        [Fact]
        public async Task Should_Return_Active_Products()
        {

            // Arrange
            var repo = GetRequiredService<IRepository<Product, Guid>>();

            await repo.InsertAsync(new Product
            {
                Name = "B200",
                Class = "C20",
                IsActive = true
            }, autoSave: true);

            // Assert

            var products = await _clientService.GetAllProductForTableDropdown();

            // Assert
            products.ShouldNotBeEmpty();
            products.Any(p => p.Name.Contains("B200")).ShouldBeTrue();
        }




    }
}
