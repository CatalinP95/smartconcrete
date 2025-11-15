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

namespace MOPS.SmartConcrete.Tests.ClientLists
{
    public abstract class ClientListsAppService_Tests<TStartupModule>
        : SmartConcreteApplicationTestBase<TStartupModule>
        where TStartupModule : IAbpModule
    {
        private readonly IClientListsAppService _clientService;

        public ClientListsAppService_Tests()
        {
            _clientService = GetRequiredService<IClientListsAppService>();
        }

        [Fact]
        public async Task Should_Get_List_Of_Clients()
        {
            // Act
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
                PartnerId = Guid.Parse("a16b3ce8-293b-4b24-a6ff-e249be44f08e"),
                Addresses = null,
                ClientAttachList = null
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
                PartnerId = Guid.Parse("a16b3ce8-293b-4b24-a6ff-e249be44f08e")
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
            var all = await _clientService.GetAll();
            var first = all.First();

            // Act
            var client = await _clientService.GetClientListForEdit(first.ClientList.Id.Value);

            // Assert
            client.ShouldNotBeNull();
            client.ClientList.Id.ShouldBe(first.ClientList.Id);
        }

        [Fact]
        public async Task Should_Get_Client_For_Edit()
        {
            // Arrange
            var all = await _clientService.GetAll();
            all.ShouldNotBeNull();
            all.Count.ShouldBeGreaterThan(0, "Nu există niciun client în baza de date pentru test.");

            var first = all.First();


            // Act
            var editModel = await _clientService.GetClientListForEdit(first.ClientList.Id.Value);

            // Assert
            editModel.ShouldNotBeNull();
            editModel.ClientList.ShouldNotBeNull();
            editModel.ClientAttachList.ShouldNotBeNull();
            editModel.ClientList.Id.ShouldBe(first.ClientList.Id);
        }

        [Fact]
        public async Task Should_Delete_Client()
        {
            // Arrange
            var dto = new CreateOrEditClientListDto
            {
                NumeClient = "DeleteMe Client",
                CodFiscal_CI = "RO999000",
                PartnerId = Guid.Parse("a16b3ce8-293b-4b24-a6ff-e249be44f08e")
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
            });

            var dtoNewer = await _clientService.CreateOrEdit(new CreateOrEditClientListDto
            {
                NumeClient = "DupClient NEW",
                CodFiscal_CI = "X112233",
                NrInreg_CNP = "122233",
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
        public async Task Should_Normalize_CUI_When_Partner_Requires_It()
        {
            var result = await _clientService.CreateOrEdit(new CreateOrEditClientListDto
            {
                NumeClient = "CUI Test",
                CodFiscal_CI = "  Ro12345 ",
                PartnerId = Guid.Parse("a16b3ce8-293b-4b24-a6ff-e249be44f08e")
            });

            result.clientModify.ClientList.CodFiscal_CI.ShouldBe("12345");
        }


        [Fact]
        public async Task Should_Load_Attaches_Addresses_Contacts_On_Edit()
        {
            var create = await _clientService.CreateOrEdit(new CreateOrEditClientListDto
            {
                NumeClient = "Parent",
                CodFiscal_CI = "1122X",
                Addresses = new List<AddressDto>
                {
                    new AddressDto
                    {
                        Street = "Test Street 1",
                        ClientXCodes = new List<ClientXCodeDto>
                        {
                            new ClientXCodeDto { ProductId = Guid.NewGuid() }
                        },
                        ContactLists = new List<ContactListDto>
                        {
                            new ContactListDto { FirstName = "John", Phone = "0700" }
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
            edit.ClientList.Addresses.First().ClientXCodes.Count.ShouldBe(1);
            edit.ClientList.Addresses.First().ContactLists.Count.ShouldBe(1);
        }


        [Fact]
        public async Task Should_Remove_Attaches_That_Are_Not_In_Update_Dto()
        {
            var created = await _clientService.CreateOrEdit(new CreateOrEditClientListDto
            {
                NumeClient = "AttachTest",
                CodFiscal_CI = "A123",
                ClientAttachList = new List<ClientAttachDto>
                {
                    new ClientAttachDto { Name = "KeepMe", File = "1" },
                    new ClientAttachDto { Name = "DeleteMe", File = "2" }
                }
            });

            var edit = await _clientService.GetClientListForEdit(created.clientModify.ClientList.Id.Value);

            // Remove one attach
            edit.ClientAttachList = edit.ClientAttachList
                .Where(x => x.Name == "KeepMe")
                .ToList();

            await _clientService.CreateOrEdit(edit.ClientList);

            var after = await _clientService.GetClientListForEdit(created.clientModify.ClientList.Id.Value);

            after.ClientAttachList.Count.ShouldBe(1);
            after.ClientAttachList.First().Name.ShouldBe("KeepMe");
        }


        [Fact]
        public async Task Should_Upsert_Children_On_Update()
        {
            var created = await _clientService.CreateOrEdit(new CreateOrEditClientListDto
            {
                NumeClient = "UpsertTest",
                CodFiscal_CI = "XX22",
                Addresses = new List<AddressDto>
                {
                    new AddressDto
                    {
                        Street = "Initial",
                        ContactLists = new List<ContactListDto>
                        {
                            new ContactListDto { FirstName = "OldContact" }
                        }
                    }
                }
            });

            var edit = await _clientService.GetClientListForEdit(created.clientModify.ClientList.Id.Value);

            // modify + add children
            var addr = edit.ClientList.Addresses.First();
            addr.Street = "Updated Street";

            addr.ContactLists.Clear();
            addr.ContactLists.Add(new ContactListDto { FirstName = "NewContact" });

            await _clientService.CreateOrEdit(edit.ClientList);

            var after = await _clientService.GetClientListForEdit(created.clientModify.ClientList.Id.Value);

            after.ClientList.Addresses.First().Street.ShouldBe("Updated Street");
            after.ClientList.Addresses.First().ContactLists.Count.ShouldBe(1);
            after.ClientList.Addresses.First().ContactLists.First().FirstName.ShouldBe("NewContact");
        }

        [Fact]
        public async Task Should_Cascade_Delete_Client_And_Children()
        {
            var create = await _clientService.CreateOrEdit(new CreateOrEditClientListDto
            {
                NumeClient = "Cascade",
                CodFiscal_CI = "Y777",
                Addresses = new List<AddressDto>
                {
                    new AddressDto
                    {
                        Street = "CascadeStreet",
                        ClientXCodes = new List<ClientXCodeDto>
                        {
                            new ClientXCodeDto { ProductId = Guid.NewGuid() }
                        }
                    }
                }
            });

            var id = create.clientModify.ClientList.Id.Value;

            await _clientService.DeleteAsync(id);

            var after = await _clientService.GetClientListForEdit(id);

            after.ShouldBeNull();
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
            var products = await _clientService.GetAllProductForTableDropdown();
            products.ShouldNotBeEmpty();
        }
    }
}
