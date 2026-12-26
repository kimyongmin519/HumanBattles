using Microsoft.EntityFrameworkCore;

namespace HumanBattleServer.Entities;

//C#객체와 db사이를 연결해주는 녀석 -> EF Core가 애를 통해 데이터를 조횐한다.
public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
        
    }
    
    public DbSet<User> Users => Set<User>();
    public DbSet<UserUnit> UserUnits => Set<UserUnit>();
    public DbSet<UserDeckSlot> UserDeckSlots => Set<UserDeckSlot>();
    public DbSet<UnitDefinition> UnitDefinitions => Set<UnitDefinition>();
    public DbSet<Guild> Guilds => Set<Guild>();
    public DbSet<GuildMember> GuildMembers => Set<GuildMember>();
    public DbSet<GuildJoinRequest> GuildJoinRequests => Set<GuildJoinRequest>();
    
    //이건 스키마 설계도야. 마이그레이션 시점에서 읽어서 설계도대로 만들어. 근데 마이그레이션을 읽을 때 설계도가 변경되었다면 마이그레이션을 바꿔
    //뿐만 아니라 런타임에서 linq를 SQL로 번역할 때도 여기서 넘어온 설계도를 참조해
    //OnModelCreating은 EF Core가 모델을 구성할 때 호출되는 메서드로, 엔티티의 속성, 관계, 인덱스 등들 정의할 수 있다.
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<User>().Property(user => user.GuildRevision).IsConcurrencyToken();
        modelBuilder.Entity<User>().Property(user => user.DeckRevision).IsConcurrencyToken();
        modelBuilder.Entity<UserDeckSlot>().HasKey(slot => new { slot.UserId, slot.Position });
        modelBuilder.Entity<UserDeckSlot>().HasIndex(slot => new { slot.UserId, slot.UnitDefinitionId }).IsUnique();
        modelBuilder.Entity<UserDeckSlot>().ToTable(table => table.HasCheckConstraint("CK_UserDeckSlots_Position", "`Position` BETWEEN 0 AND 2"));
        modelBuilder.Entity<UserDeckSlot>().HasOne(slot => slot.User).WithMany()
            .HasForeignKey(slot => slot.UserId).OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<UserDeckSlot>().HasOne(slot => slot.UnitDefinition).WithMany()
            .HasForeignKey(slot => slot.UnitDefinitionId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Guild>().Property(guild => guild.Revision).IsConcurrencyToken();
        modelBuilder.Entity<Guild>().HasIndex(guild => guild.NormalizedName).IsUnique();
        modelBuilder.Entity<GuildMember>().HasIndex(member => member.UserId).IsUnique();
        modelBuilder.Entity<GuildMember>()
            .HasOne(member => member.Guild).WithMany(guild => guild.Members)
            .HasForeignKey(member => member.GuildId).OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<GuildMember>()
            .HasOne(member => member.User).WithOne(user => user.GuildMembership)
            .HasForeignKey<GuildMember>(member => member.UserId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<GuildJoinRequest>()
            .HasIndex(request => new { request.GuildId, request.Status });
        modelBuilder.Entity<GuildJoinRequest>()
            .HasIndex(request => new { request.UserId, request.Status });
        modelBuilder.Entity<GuildJoinRequest>()
            .HasOne(request => request.Guild).WithMany()
            .HasForeignKey(request => request.GuildId).OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<GuildJoinRequest>()
            .HasOne(request => request.User).WithMany()
            .HasForeignKey(request => request.UserId).OnDelete(DeleteBehavior.Restrict);
        
        //Username은 로그인 아이디이므로 중복 불가(고유 인덱스)
        modelBuilder.Entity<User>()
            .HasIndex(user => user.Username)
            .IsUnique();
        
        modelBuilder.Entity<User>() //User DB를 설정합니다.
            .HasMany(user => user.Units) //user는 Units 여러명과 연결되는 관계이다. 
            .WithOne(unit => unit.User) //unit은 user 하나와 연결된다. 
            .HasForeignKey(unit => unit.UserId); //이 id는 users테이블에 실제로 존재하는 키 아이디여야한다.
        
        modelBuilder.Entity<UserUnit>()
            .HasIndex(unit => new { unit.UserId, unit.UnitDefinitionId })
            .IsUnique();

        modelBuilder.Entity<UserUnit>()
            .HasOne(unit => unit.UnitDefinition)
            .WithMany()
            .HasForeignKey(unit => unit.UnitDefinitionId)
            .OnDelete(DeleteBehavior.Restrict);
        
        //유닛의 종류
        modelBuilder.Entity<UnitDefinition>()
            .Property(unit => unit.Id)
            .ValueGeneratedNever();

        // 게임에서 사용하는 유닛 종류 (임시)
        modelBuilder.Entity<UnitDefinition>()
            .HasData(
                new UnitDefinition
                {
                    Id = 1,
                    Name = "복서"
                },
                new UnitDefinition
                {
                    Id = 2,
                    Name = "카우보이"
                }
            );
    }
}
