using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace AdventurersGuild.Data
{
    public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : IdentityDbContext<ApplicationUser>(options)
    {
    public DbSet<Adventurer> Adventurers => Set<Adventurer>();
    public DbSet<Party> Parties => Set<Party>();
    public DbSet<PartyMember> PartyMembers => Set<PartyMember>();
    public DbSet<Quest> Quests => Set<Quest>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<PartyMember>()
            .HasKey(member => new { member.PartyId, member.AdventurerId });

        builder.Entity<PartyMember>()
            .HasOne(member => member.Party)
            .WithMany(party => party.Members)
            .HasForeignKey(member => member.PartyId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<PartyMember>()
            .HasOne(member => member.Adventurer)
            .WithMany(adventurer => adventurer.PartyMemberships)
            .HasForeignKey(member => member.AdventurerId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<Quest>()
            .Property(quest => quest.Status)
            .HasConversion<string>()
            .HasMaxLength(20);

        builder.Entity<Quest>()
            .HasOne(quest => quest.AssignedParty)
            .WithMany(party => party.Quests)
            .HasForeignKey(quest => quest.AssignedPartyId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.Entity<Adventurer>().ToTable(table => table.HasCheckConstraint("CK_Adventurer_Level", "[Level] BETWEEN 1 AND 20"));
        builder.Entity<Quest>().ToTable(table => table.HasCheckConstraint("CK_Quest_MinimumLevel", "[MinimumLevel] BETWEEN 1 AND 20"));
        builder.Entity<Quest>().ToTable(table => table.HasCheckConstraint("CK_Quest_GoldReward", "[GoldReward] > 0"));
    }
    }
}
