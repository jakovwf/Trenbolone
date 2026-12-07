namespace TrenboloneAPI.Context;

public class ProjContext : DbContext
{
    public DbSet<FaultReports> FaultReports { get; set; }
    public DbSet<GymAccessLogs> GymAccessLogs { get; set; }
    public DbSet<GymSettings> GymSettings { get; set; }
    public DbSet<Membership> Memberships { get; set; }
    public DbSet<OrderItems> OrderItems { get; set; }
    public DbSet<Orders> Orders { get; set; }
    public DbSet<ProductCategories> ProductCategories { get; set; }
    public DbSet<Products> Products { get; set; }
    public DbSet<TrainerAvailabilities> TrainerAvailabilities { get; set; }
    public DbSet<TrainingAppointments> TrainingAppointments { get; set; }
    public DbSet<TrainerProfiles> TrainerProfiles { get; set; }
    public DbSet<TrainerRequests> TrainerRequests { get; set; }
    public DbSet<User> Users { get; set; }
    public DbSet<UserMemberships> UserMemberships { get; set; }
    public DbSet<RefreshToken> RefreshTokens { get; set; }

    public ProjContext(DbContextOptions options) : base(options) {}

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>().HasQueryFilter(u => !u.is_deleted);
        modelBuilder.Entity<Products>().HasQueryFilter(p => !p.is_deleted);
        modelBuilder.Entity<Membership>().HasQueryFilter(m => !m.IsDeleted);
        modelBuilder.Entity<ProductCategories>().HasQueryFilter(p => !p.is_deleted);
        modelBuilder.Entity<TrainerProfiles>().HasQueryFilter(t => !t.is_deleted);
        modelBuilder.Entity<TrainerAvailabilities>().HasQueryFilter(t => !t.is_deleted);
        modelBuilder.Entity<TrainingAppointments>().HasQueryFilter(t => !t.user.is_deleted && !t.trainerAvailability.is_deleted);
        modelBuilder.Entity<TrainerRequests>().HasQueryFilter(t => !t.user.is_deleted);
        modelBuilder.Entity<GymAccessLogs>().HasQueryFilter(g => !g.user.is_deleted);
        modelBuilder.Entity<GymSettings>().HasData(
            new GymSettings
            {
                Id = 1,
                Name = "Trenbolone Gym",
                Description = "Ozbiljna oprema, online clanarine i personalni treninzi na jednom mestu.",
                Address = "Aleksandra Medvedeva 4",
                City = "Nis 18000",
                Phone = "+381 061 111 1111",
                Email = "info@trenbolone.rs",
                OpenTime = "06:00",
                CloseTime = "23:00",
                MapEmbedUrl = "https://www.openstreetmap.org/export/embed.html?bbox=21.889657974243164%2C43.330067339313366%2C21.894679069519047%2C43.332720740708204&layer=mapnik&marker=43.33139405450129%2C21.892168521881104",
                UpdatedAt = new DateTime(2026, 6, 16, 0, 0, 0, DateTimeKind.Utc)
            }
        );
        modelBuilder.Entity<FaultReports>().HasQueryFilter(f => !f.is_deleted);
        modelBuilder.Entity<Orders>().HasQueryFilter(o => !o.user.is_deleted);
        modelBuilder.Entity<OrderItems>().HasQueryFilter(oi => oi.product == null || !oi.product.is_deleted);
        modelBuilder.Entity<UserMemberships>().HasQueryFilter(um => !um.user!.is_deleted);
        modelBuilder.Entity<RefreshToken>().HasQueryFilter(r => !r.User.is_deleted);
        modelBuilder.Entity<Membership>().HasData(
            new Membership { Id = 1, Name = "Mesečna",      DurationDays = 30,  Price = 2000,  Description = "Mesečna članarina",      IsActive = true, IsDeleted = false },
            new Membership { Id = 2, Name = "Tromesečna",   DurationDays = 90,  Price = 5000,  Description = "Tromesečna članarina",   IsActive = true, IsDeleted = false },
            new Membership { Id = 3, Name = "Polugodišnja", DurationDays = 180, Price = 9000,  Description = "Polugodišnja članarina", IsActive = true, IsDeleted = false },
            new Membership { Id = 4, Name = "Godišnja",     DurationDays = 365, Price = 15000, Description = "Godišnja članarina",     IsActive = true, IsDeleted = false }
        );
        modelBuilder.Entity<TrainingAppointments>()
            .Property(t => t.status)
            .HasConversion<string>();

        modelBuilder.Entity<TrainerRequests>()
            .Property(t => t.status)
            .HasConversion<string>();

        modelBuilder.Entity<TrainerRequests>()
            .Property(t => t.Specializations)
            .HasColumnType("text[]");

        modelBuilder.Entity<TrainerRequests>()
            .Property(t => t.Certifications)
            .HasColumnType("text[]");
            

        modelBuilder.Entity<User>()
            .Property(u => u.type)
            .HasConversion<string>();

        modelBuilder.Entity<GymSettings>(entity =>
        {
            entity.Property(g => g.Name).HasMaxLength(120);
            entity.Property(g => g.Description).HasMaxLength(600);
            entity.Property(g => g.Address).HasMaxLength(240);
            entity.Property(g => g.City).HasMaxLength(80);
            entity.Property(g => g.Phone).HasMaxLength(40);
            entity.Property(g => g.Email).HasMaxLength(254);
            entity.Property(g => g.OpenTime).HasMaxLength(5);
            entity.Property(g => g.CloseTime).HasMaxLength(5);
            entity.Property(g => g.MapEmbedUrl).HasMaxLength(1200);
        });

        modelBuilder.Entity<User>(entity =>
        {
            entity.Property(u => u.username).HasMaxLength(32);
            entity.Property(u => u.normalized_username).HasMaxLength(32);
            entity.Property(u => u.email).HasMaxLength(254);
            entity.Property(u => u.normalized_email).HasMaxLength(254);
            entity.Property(u => u.first_name).HasMaxLength(80);
            entity.Property(u => u.last_name).HasMaxLength(80);
            entity.Property(u => u.phonenumber).HasMaxLength(32);
            entity.Property(u => u.adresa).HasMaxLength(200);
            entity.Property(u => u.password).HasMaxLength(256);
            entity.Property(u => u.qr_code_token).HasMaxLength(100);
            entity.Property(u => u.profile_img_url).HasMaxLength(1000);
        });

        modelBuilder.Entity<User>()
            .HasMany(u => u.user_memberships)
            .WithOne(um => um.user)
            .HasForeignKey(um => um.user_id)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Orders>()
            .Property(o => o.order_status)
            .HasConversion<string>();

        modelBuilder.Entity<Orders>()
            .Property(o => o.delivery_type)
            .HasConversion<string>();

        modelBuilder.Entity<Orders>()
            .HasIndex(o => o.payment_intent_id)
            .IsUnique()
            .HasFilter("payment_intent_id IS NOT NULL");

        modelBuilder.Entity<FaultReports>()
            .Property(f => f.fault_status)
            .HasConversion<string>();

        modelBuilder.Entity<OrderItems>(entity =>
        {
            entity.HasOne(oi => oi.product)
                .WithMany()
                .HasForeignKey(oi => oi.productID)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(oi => oi.membership)
                .WithMany()
                .HasForeignKey(oi => oi.membershipID)
                .OnDelete(DeleteBehavior.Restrict);

            entity.ToTable(t => t.HasCheckConstraint(
                "CK_OrderItems_ProductOrMembership",
                "(\"productID\" IS NOT NULL AND \"membershipID\" IS NULL) OR (\"productID\" IS NULL AND \"membershipID\" IS NOT NULL)"));
        });

        modelBuilder.Entity<TrainerAvailabilities>()
            .HasOne(t => t.trainerProfile)
            .WithMany()
            .HasForeignKey(t => t.trainerProfileID)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<TrainingAppointments>()
            .HasOne(t => t.trainerAvailability)
            .WithMany()
            .HasForeignKey(t => t.trainerAvailabilityID)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<TrainingAppointments>()
            .HasOne(t => t.user)
            .WithMany()
            .HasForeignKey(t => t.userID)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<TrainerRequests>()
            .HasOne(t => t.user)
            .WithMany()
            .HasForeignKey(t => t.userID)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<TrainerRequests>()
            .HasOne(t => t.reviewed_by)
            .WithMany()
            .HasForeignKey(t => t.reviewed_byID)
            .OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<TrainerRequests>()
            .HasIndex(t => new { t.userID, t.status });

        modelBuilder.Entity<TrainerProfiles>()
            .Property(t => t.Specializations)
            .HasColumnType("text[]");

        modelBuilder.Entity<TrainerProfiles>()
            .Property(t => t.Certifications)
            .HasColumnType("text[]");

        modelBuilder.Entity<User>()
            .HasIndex(u => u.normalized_email)
            .IsUnique()
            .HasFilter("NOT is_deleted");

        modelBuilder.Entity<User>()
            .HasIndex(u => u.normalized_username)
            .IsUnique()
            .HasFilter("NOT is_deleted");

        modelBuilder.Entity<Products>()
            .HasIndex(p => p.slug)
            .IsUnique()
            .HasFilter("NOT is_deleted");

        modelBuilder.Entity<ProductCategories>()
            .HasIndex(p => p.slug)
            .IsUnique()
            .HasFilter("NOT is_deleted");

        modelBuilder.Entity<Products>()
            .ToTable(t =>
            {
                t.HasCheckConstraint("CK_Products_Price_NonNegative", "price >= 0");
                t.HasCheckConstraint("CK_Products_Stock_NonNegative", "stock_quantity >= 0");
            });

        modelBuilder.Entity<Membership>()
            .ToTable(t =>
            {
                t.HasCheckConstraint("CK_Memberships_Price_Positive", "\"Price\" > 0");
                t.HasCheckConstraint("CK_Memberships_Duration_Positive", "\"DurationDays\" > 0");
            });

        modelBuilder.Entity<UserMemberships>()
            .ToTable(t => t.HasCheckConstraint(
                "CK_UserMemberships_End_After_Start",
                "end_date > start_date"));

        modelBuilder.Entity<TrainerAvailabilities>()
            .ToTable(t => t.HasCheckConstraint(
                "CK_TrainerAvailabilities_End_After_Start",
                "end_time > start_time"));

        modelBuilder.Entity<TrainingAppointments>()
            .HasIndex(t => t.trainerAvailabilityID)
            .IsUnique()
            .HasFilter("status IN ('Zakazano', 'Prihvaceno')");

        modelBuilder.Entity<GymAccessLogs>()
            .HasIndex("userID")
            .IsUnique()
            .HasFilter("access_granted = TRUE AND exited_at IS NULL");
    }
}
