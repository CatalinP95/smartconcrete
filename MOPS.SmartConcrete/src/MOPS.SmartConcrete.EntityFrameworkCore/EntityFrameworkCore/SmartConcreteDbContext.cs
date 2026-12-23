using Microsoft.EntityFrameworkCore;
using Volo.Abp.AuditLogging.EntityFrameworkCore;
using Volo.Abp.BackgroundJobs.EntityFrameworkCore;
using Volo.Abp.BlobStoring.Database.EntityFrameworkCore;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore.Modeling;
using Volo.Abp.FeatureManagement.EntityFrameworkCore;
using Volo.Abp.Identity;
using Volo.Abp.Identity.EntityFrameworkCore;
using Volo.Abp.PermissionManagement.EntityFrameworkCore;
using Volo.Abp.SettingManagement.EntityFrameworkCore;
using Volo.Abp.OpenIddict.EntityFrameworkCore;
using Volo.Abp.TenantManagement;
using Volo.Abp.TenantManagement.EntityFrameworkCore;
using MOPS.SmartConcrete.Anafs;
using MOPS.SmartConcrete.Cars;
using MOPS.SmartConcrete.Deliveries;
using MOPS.SmartConcrete.Orders;
using MOPS.SmartConcrete.OrderXStations;

namespace MOPS.SmartConcrete.EntityFrameworkCore;

[ReplaceDbContext(typeof(IIdentityDbContext))]
[ReplaceDbContext(typeof(ITenantManagementDbContext))]
[ConnectionStringName("Default")]
public class SmartConcreteDbContext :
    AbpDbContext<SmartConcreteDbContext>,
    ITenantManagementDbContext,
    IIdentityDbContext
{
    /* Add DbSet properties for your Aggregate Roots / Entities here. */

    public DbSet<PredictionNextWeek> PredictionNextWeek { get; set; }
    public DbSet<WeeklyProductConsumption> WeeklyProductConsumption { get; set; }
    public DbSet<ElementXProduct.ElementXProduct> ElementXProduct { get; set; }
    public DbSet<Order> Order { get; set; }
    public DbSet<Delivery> Delivery { get; set; }
    public DbSet<OrderXStation> OrderXStation { get; set; }
    public DbSet<AnafRegistru> AnafRegistru { get; set; }
    public DbSet<Car> Cars { get; set; }
    public DbSet<Address.Address> Addresses { get; set; }
    public DbSet<Drivers.Driver> Drivers { get; set; }
    public DbSet<ClientAttachs.ClientAttachs> ClientAttachs { get; set; }
    public DbSet<ClientLists.ClientList> ClientLists { get; set; }
    public DbSet<ClientTypes.ClientType> ClientTypes { get; set; }
    public DbSet<ClientXCodes.ClientXCode> ClientXCodes { get; set; }
    public DbSet<ContactLists.ContactList> ContactLists { get; set; }
    public DbSet<ItemTypes.ItemType> ItemTypes { get; set; }
    public DbSet<MeasuringUnits.MeasuringUnit> MeasuringUnits { get; set; }
    public DbSet<NomenclatureCities.NomenclatureCity> NomenclatureCities { get; set; }
    public DbSet<NomenclatureDistricts.NomenclatureDistrict> NomenclatureDistricts { get; set; }
    public DbSet<Positions.Position> Positions { get; set; }
    public DbSet<Products.Product> Products { get; set; }
    public DbSet<Partners.Partner> Partners { get; set; }
    public DbSet<ProductBillOfMaterials.ProductBillOfMaterial> ProductBillOfMaterials { get; set; }
    public DbSet<Series.Serie> Series { get; set; }
    public DbSet<Stations.Station> Stations { get; set; }
    public DbSet<StatusTypes.StatusType> StatusTypes { get; set; }
    public DbSet<Statuses.Status> Status { get; set; }
    public DbSet<Mentions.Mention> Mention { get; set; }
    public DbSet<Elements.Element> Element { get; set; }
    public DbSet<OrderConstraints.OrderConstraint> OrderConstraint { get; set; }
    public DbSet<Mailbox.InboundMessage> InboundMessage { get; set; }
    public DbSet<Mailbox.OutboundMessage> OutboundMessage { get; set; }
    public DbSet<Supply.MaterialStock> MaterialStock { get; set; }
    public DbSet<Supply.SupplyOrder> SupplyOrder { get; set; }
    public DbSet<Events.ExternalEvent> ExternalEvent { get; set; }
    #region Entities from the modules

    /* Notice: We only implemented IIdentityProDbContext and ISaasDbContext
     * and replaced them for this DbContext. This allows you to perform JOIN
     * queries for the entities of these modules over the repositories easily. You
     * typically don't need that for other modules. But, if you need, you can
     * implement the DbContext interface of the needed module and use ReplaceDbContext
     * attribute just like IIdentityProDbContext and ISaasDbContext.
     *
     * More info: Replacing a DbContext of a module ensures that the related module
     * uses this DbContext on runtime. Otherwise, it will use its own DbContext class.
     */

    // Identity
    public DbSet<IdentityUser> Users { get; set; }
    public DbSet<IdentityRole> Roles { get; set; }
    public DbSet<IdentityClaimType> ClaimTypes { get; set; }
    public DbSet<OrganizationUnit> OrganizationUnits { get; set; }
    public DbSet<IdentitySecurityLog> SecurityLogs { get; set; }
    public DbSet<IdentityLinkUser> LinkUsers { get; set; }
    public DbSet<IdentityUserDelegation> UserDelegations { get; set; }
    public DbSet<IdentitySession> Sessions { get; set; }

    // Tenant Management
    public DbSet<Tenant> Tenants { get; set; }
    public DbSet<TenantConnectionString> TenantConnectionStrings { get; set; }

    #endregion

    public SmartConcreteDbContext(DbContextOptions<SmartConcreteDbContext> options)
        : base(options)
    {

    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        /* Include modules to your migration db context */

        builder.ConfigurePermissionManagement();
        builder.ConfigureSettingManagement();
        builder.ConfigureBackgroundJobs();
        builder.ConfigureAuditLogging();
        builder.ConfigureFeatureManagement();
        builder.ConfigureIdentity();
        builder.ConfigureOpenIddict();
        builder.ConfigureTenantManagement();
        builder.ConfigureBlobStoring();
        
        /* Configure your own tables/entities inside here */

        builder.Entity<Mailbox.InboundMessage>(b =>
        {
            b.HasIndex(x => x.State);
            b.HasIndex(x => x.ExternalId);
            b.HasIndex(x => x.ReceivedAt);
        });
        builder.Entity<Mailbox.OutboundMessage>(b =>
        {
            b.HasIndex(x => x.InReplyToId);
        });
        builder.Entity<OrderConstraints.OrderConstraint>(b =>
        {
            b.HasIndex(x => x.InboundMessageId);
            b.HasIndex(x => x.ExternalEventId);
            b.HasIndex(x => x.State);
        });
        builder.Entity<Supply.MaterialStock>(b =>
        {
            b.HasIndex(x => x.ProductId).IsUnique();
            b.HasIndex(x => x.Code);
        });
        builder.Entity<Supply.SupplyOrder>(b =>
        {
            b.HasIndex(x => x.MaterialStockId);
            b.HasIndex(x => x.State);
        });
        builder.Entity<Events.ExternalEvent>(b =>
        {
            b.HasIndex(x => x.State);
            b.HasIndex(x => x.ReceivedAt);
        });

        //builder.Entity<YourEntity>(b =>
        //{
        //    b.ToTable(SmartConcreteConsts.DbTablePrefix + "YourEntities", SmartConcreteConsts.DbSchema);
        //    b.ConfigureByConvention(); //auto configure for the base class props
        //    //...
        //});
    }
}
