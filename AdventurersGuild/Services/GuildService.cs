using AdventurersGuild.Data;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.EntityFrameworkCore;

namespace AdventurersGuild.Services;

public sealed class GuildService(
    IDbContextFactory<ApplicationDbContext> contextFactory,
    AuthenticationStateProvider authenticationStateProvider)
{
    public async Task<OperationResult<IReadOnlyList<Adventurer>>> GetAdventurersAsync()
    {
        if (!await IsAuthenticatedAsync()) return Unauthorized<IReadOnlyList<Adventurer>>();
        await using var db = await contextFactory.CreateDbContextAsync();
        return OperationResult<IReadOnlyList<Adventurer>>.Success(await db.Adventurers.AsNoTracking().OrderBy(a => a.Name).ToListAsync());
    }

    public async Task<OperationResult<IReadOnlyList<Party>>> GetPartiesAsync()
    {
        if (!await IsAuthenticatedAsync()) return Unauthorized<IReadOnlyList<Party>>();
        await using var db = await contextFactory.CreateDbContextAsync();
        return OperationResult<IReadOnlyList<Party>>.Success(await db.Parties.AsNoTracking().Include(p => p.Members).ThenInclude(m => m.Adventurer).OrderBy(p => p.Name).ToListAsync());
    }

    public async Task<OperationResult<IReadOnlyList<Quest>>> GetQuestsAsync(QuestStatus? status = null)
    {
        if (!await IsAuthenticatedAsync()) return Unauthorized<IReadOnlyList<Quest>>();
        await using var db = await contextFactory.CreateDbContextAsync();
        var query = db.Quests.AsNoTracking().Include(q => q.AssignedParty).AsQueryable();
        if (status.HasValue) query = query.Where(q => q.Status == status.Value);
        return OperationResult<IReadOnlyList<Quest>>.Success(await query.OrderBy(q => q.Title).ToListAsync());
    }

    public async Task<OperationResult<Adventurer>> CreateAdventurerAsync(string name, string characterClass, int level)
    {
        var authorized = await RequireGuildmasterAsync();
        if (!authorized.Succeeded) return OperationResult<Adventurer>.Failure(authorized.Error!);
        var validation = ValidateAdventurer(name, characterClass, level);
        if (validation is not null) return OperationResult<Adventurer>.Failure(validation);
        await using var db = await contextFactory.CreateDbContextAsync();
        var adventurer = new Adventurer { Name = name.Trim(), CharacterClass = characterClass.Trim(), Level = level };
        db.Adventurers.Add(adventurer);
        await db.SaveChangesAsync();
        return OperationResult<Adventurer>.Success(adventurer);
    }

    public async Task<OperationResult> UpdateAdventurerAsync(int id, string name, string characterClass, int level)
    {
        var authorized = await RequireGuildmasterAsync();
        if (!authorized.Succeeded) return authorized;
        var validation = ValidateAdventurer(name, characterClass, level);
        if (validation is not null) return OperationResult.Failure(validation);
        await using var db = await contextFactory.CreateDbContextAsync();
        var adventurer = await db.Adventurers.FindAsync(id);
        if (adventurer is null) return OperationResult.Failure("The adventurer was not found.");
        adventurer.Name = name.Trim();
        adventurer.CharacterClass = characterClass.Trim();
        adventurer.Level = level;
        if (await db.PartyMembers.AnyAsync(m => m.AdventurerId == id && m.Party.Quests.Any(q => q.Status == QuestStatus.InProgress)))
            return OperationResult.Failure("This adventurer cannot change while their party has an in-progress quest.");
        await db.SaveChangesAsync();
        return OperationResult.Success();
    }

    public async Task<OperationResult<Party>> CreatePartyAsync(string name)
    {
        var authorized = await RequireGuildmasterAsync();
        if (!authorized.Succeeded) return OperationResult<Party>.Failure(authorized.Error!);
        if (string.IsNullOrWhiteSpace(name)) return OperationResult<Party>.Failure("Party name is required.");
        await using var db = await contextFactory.CreateDbContextAsync();
        var party = new Party { Name = name.Trim() };
        db.Parties.Add(party);
        await db.SaveChangesAsync();
        return OperationResult<Party>.Success(party);
    }

    public async Task<OperationResult> UpdatePartyAsync(int id, string name)
    {
        var authorized = await RequireGuildmasterAsync();
        if (!authorized.Succeeded) return authorized;
        if (string.IsNullOrWhiteSpace(name)) return OperationResult.Failure("Party name is required.");
        await using var db = await contextFactory.CreateDbContextAsync();
        var party = await db.Parties.FindAsync(id);
        if (party is null) return OperationResult.Failure("The party was not found.");
        if (await HasInProgressQuestAsync(db, id)) return OperationResult.Failure("This party cannot change while it has an in-progress quest.");
        party.Name = name.Trim();
        await db.SaveChangesAsync();
        return OperationResult.Success();
    }

    public async Task<OperationResult> AddMemberAsync(int partyId, int adventurerId)
    {
        var authorized = await RequireGuildmasterAsync();
        if (!authorized.Succeeded) return authorized;
        await using var db = await contextFactory.CreateDbContextAsync();
        var party = await db.Parties.FindAsync(partyId);
        var adventurer = await db.Adventurers.FindAsync(adventurerId);
        if (party is null || adventurer is null) return OperationResult.Failure("The party or adventurer was not found.");
        if (await HasInProgressQuestAsync(db, partyId)) return OperationResult.Failure("Party membership cannot change while the party has an in-progress quest.");
        if (await db.PartyMembers.AnyAsync(m => m.PartyId == partyId && m.AdventurerId == adventurerId)) return OperationResult.Failure("That adventurer is already a party member.");
        if (await db.PartyMembers.CountAsync(m => m.PartyId == partyId) >= 4) return OperationResult.Failure("A party can have at most four adventurers.");
        db.PartyMembers.Add(new PartyMember { PartyId = partyId, AdventurerId = adventurerId });
        await db.SaveChangesAsync();
        return OperationResult.Success();
    }

    public async Task<OperationResult> RemoveMemberAsync(int partyId, int adventurerId)
    {
        var authorized = await RequireGuildmasterAsync();
        if (!authorized.Succeeded) return authorized;
        await using var db = await contextFactory.CreateDbContextAsync();
        if (await HasInProgressQuestAsync(db, partyId)) return OperationResult.Failure("Party membership cannot change while the party has an in-progress quest.");
        var member = await db.PartyMembers.FindAsync(partyId, adventurerId);
        if (member is null) return OperationResult.Failure("The party member was not found.");
        db.PartyMembers.Remove(member);
        await db.SaveChangesAsync();
        return OperationResult.Success();
    }

    public async Task<OperationResult<Quest>> CreateQuestAsync(string title, int minimumLevel, int goldReward)
    {
        var authorized = await RequireGuildmasterAsync();
        if (!authorized.Succeeded) return OperationResult<Quest>.Failure(authorized.Error!);
        var validation = ValidateQuest(title, minimumLevel, goldReward);
        if (validation is not null) return OperationResult<Quest>.Failure(validation);
        await using var db = await contextFactory.CreateDbContextAsync();
        var quest = new Quest { Title = title.Trim(), MinimumLevel = minimumLevel, GoldReward = goldReward };
        db.Quests.Add(quest);
        await db.SaveChangesAsync();
        return OperationResult<Quest>.Success(quest);
    }

    public async Task<OperationResult> UpdateQuestAsync(int id, string title, int minimumLevel, int goldReward)
    {
        var authorized = await RequireGuildmasterAsync();
        if (!authorized.Succeeded) return authorized;
        var validation = ValidateQuest(title, minimumLevel, goldReward);
        if (validation is not null) return OperationResult.Failure(validation);
        await using var db = await contextFactory.CreateDbContextAsync();
        var quest = await db.Quests.FindAsync(id);
        if (quest is null) return OperationResult.Failure("The quest was not found.");
        if (quest.Status != QuestStatus.Available) return OperationResult.Failure("Only available quests can be edited.");
        quest.Title = title.Trim();
        quest.MinimumLevel = minimumLevel;
        quest.GoldReward = goldReward;
        await db.SaveChangesAsync();
        return OperationResult.Success();
    }

    public async Task<OperationResult> AssignQuestAsync(int questId, int partyId)
    {
        var authorized = await RequireGuildmasterAsync();
        if (!authorized.Succeeded) return authorized;
        await using var db = await contextFactory.CreateDbContextAsync();
        var quest = await db.Quests.FindAsync(questId);
        var party = await db.Parties.Include(p => p.Members).ThenInclude(m => m.Adventurer).FirstOrDefaultAsync(p => p.Id == partyId);
        if (quest is null || party is null) return OperationResult.Failure("The quest or party was not found.");
        if (quest.Status != QuestStatus.Available) return OperationResult.Failure("Only available quests can be assigned.");
        if (party.Members.Count is < 2 or > 4) return OperationResult.Failure("A questing party must have between two and four members.");
        if (party.Members.Any(m => m.Adventurer.Level < quest.MinimumLevel)) return OperationResult.Failure("Every party member must meet the quest minimum level.");
        quest.AssignedPartyId = partyId;
        quest.Status = QuestStatus.InProgress;
        await db.SaveChangesAsync();
        return OperationResult.Success();
    }

    public async Task<OperationResult> CompleteQuestAsync(int questId)
    {
        var authorized = await RequireGuildmasterAsync();
        if (!authorized.Succeeded) return authorized;
        await using var db = await contextFactory.CreateDbContextAsync();
        var quest = await db.Quests.FindAsync(questId);
        if (quest is null) return OperationResult.Failure("The quest was not found.");
        if (quest.Status != QuestStatus.InProgress) return OperationResult.Failure("Only in-progress quests can be completed.");
        quest.Status = QuestStatus.Completed;
        await db.SaveChangesAsync();
        return OperationResult.Success();
    }

    private async Task<bool> IsAuthenticatedAsync() => (await authenticationStateProvider.GetAuthenticationStateAsync()).User.Identity?.IsAuthenticated == true;

    private async Task<OperationResult> RequireGuildmasterAsync()
    {
        var user = (await authenticationStateProvider.GetAuthenticationStateAsync()).User;
        return user.Identity?.IsAuthenticated != true ? OperationResult.Failure("Authentication is required.") : user.IsInRole(GuildRoles.Guildmaster) ? OperationResult.Success() : OperationResult.Failure("Guildmaster authorization is required.");
    }

    private static async Task<bool> HasInProgressQuestAsync(ApplicationDbContext db, int partyId) => await db.Quests.AnyAsync(q => q.AssignedPartyId == partyId && q.Status == QuestStatus.InProgress);
    private static string? ValidateAdventurer(string name, string characterClass, int level) => string.IsNullOrWhiteSpace(name) ? "Adventurer name is required." : string.IsNullOrWhiteSpace(characterClass) ? "Character class is required." : level is < 1 or > 20 ? "Adventurer level must be between 1 and 20." : null;
    private static string? ValidateQuest(string title, int minimumLevel, int goldReward) => string.IsNullOrWhiteSpace(title) ? "Quest title is required." : minimumLevel is < 1 or > 20 ? "Minimum level must be between 1 and 20." : goldReward <= 0 ? "Gold reward must be positive." : null;
    private static OperationResult<T> Unauthorized<T>() => OperationResult<T>.Failure("Authentication is required.");
}
