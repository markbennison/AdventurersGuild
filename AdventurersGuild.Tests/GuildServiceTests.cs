using AdventurersGuild.Data;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace AdventurersGuild.Tests;

public sealed class GuildServiceTests
{
    [Theory]
    [InlineData("T01", 0, false)]
    [InlineData("T02", 1, true)]
    [InlineData("T03", 20, true)]
    [InlineData("T04", 21, false)]
    public async Task T01_T04_Adventurer_level_boundaries_are_enforced(string _, int level, bool accepted)
    {
        await using var test = new GuildTestContext();
        var result = await test.Service.CreateAdventurerAsync("Aria", "Ranger", level);
        Assert.Equal(accepted, result.Succeeded);
        Assert.Equal(accepted ? 1 : 0, await test.InDatabaseAsync(db => db.Adventurers.CountAsync()));
    }

    [Fact]
    public async Task T05_Blank_adventurer_name_is_rejected_without_persistence()
    {
        await using var test = new GuildTestContext();
        var result = await test.Service.CreateAdventurerAsync(" ", "Ranger", 1);
        Assert.False(result.Succeeded);
        Assert.Empty(await test.InDatabaseAsync(db => db.Adventurers.ToListAsync()));
    }

    [Fact]
    public async Task T06_Blank_party_name_is_rejected_without_persistence()
    {
        await using var test = new GuildTestContext();
        var result = await test.Service.CreatePartyAsync(" ");
        Assert.False(result.Succeeded);
        Assert.Empty(await test.InDatabaseAsync(db => db.Parties.ToListAsync()));
    }

    [Theory]
    [InlineData("T07", "", 1, 1, false)]
    [InlineData("T08", "Quest", 0, 1, false)]
    [InlineData("T09", "Quest", 1, 1, true)]
    [InlineData("T10", "Quest", 20, 1, true)]
    [InlineData("T11", "Quest", 21, 1, false)]
    [InlineData("T12", "Quest", 1, 0, false)]
    [InlineData("T13", "Quest", 1, 1, true)]
    public async Task T07_T13_Quest_validation_is_enforced(string _, string title, int minimumLevel, int reward, bool accepted)
    {
        await using var test = new GuildTestContext();
        var result = await test.Service.CreateQuestAsync(title, minimumLevel, reward);
        Assert.Equal(accepted, result.Succeeded);
        Assert.Equal(accepted ? 1 : 0, await test.InDatabaseAsync(db => db.Quests.CountAsync()));
    }

    [Fact]
    public async Task T14_Empty_party_is_allowed()
    {
        await using var test = new GuildTestContext();
        var result = await test.Service.CreatePartyAsync("Empty");
        Assert.True(result.Succeeded);
        Assert.Empty(await test.InDatabaseAsync(db => db.PartyMembers.ToListAsync()));
    }

    [Fact]
    public async Task T15_T16_Four_members_are_allowed_but_a_fifth_is_rejected_and_not_persisted()
    {
        await using var test = new GuildTestContext();
        var partyId = await SeedPartyAsync(test, "Four");
        var adventurers = await SeedAdventurersAsync(test, 5);
        for (var i = 0; i < 4; i++) Assert.True((await test.Service.AddMemberAsync(partyId, adventurers[i])).Succeeded);
        var rejected = await test.Service.AddMemberAsync(partyId, adventurers[4]);
        Assert.False(rejected.Succeeded);
        Assert.Equal(4, await test.InDatabaseAsync(db => db.PartyMembers.CountAsync(m => m.PartyId == partyId)));
    }

    [Fact]
    public async Task T17_Duplicate_membership_is_rejected_without_change()
    {
        await using var test = new GuildTestContext();
        var partyId = await SeedPartyAsync(test, "Party");
        var adventurerId = (await SeedAdventurersAsync(test, 1))[0];
        Assert.True((await test.Service.AddMemberAsync(partyId, adventurerId)).Succeeded);
        var result = await test.Service.AddMemberAsync(partyId, adventurerId);
        Assert.False(result.Succeeded);
        Assert.Equal(1, await test.InDatabaseAsync(db => db.PartyMembers.CountAsync()));
    }

    [Fact]
    public async Task T18_An_adventurer_can_belong_to_two_parties()
    {
        await using var test = new GuildTestContext();
        var first = await SeedPartyAsync(test, "First");
        var second = await SeedPartyAsync(test, "Second");
        var adventurer = (await SeedAdventurersAsync(test, 1))[0];
        Assert.True((await test.Service.AddMemberAsync(first, adventurer)).Succeeded);
        Assert.True((await test.Service.AddMemberAsync(second, adventurer)).Succeeded);
        Assert.Equal(2, await test.InDatabaseAsync(db => db.PartyMembers.CountAsync(m => m.AdventurerId == adventurer)));
    }

    [Theory]
    [InlineData("T19", 0, false)]
    [InlineData("T20", 1, false)]
    [InlineData("T21", 2, true)]
    [InlineData("T22", 4, true)]
    public async Task T19_T22_Party_size_controls_assignment(string _, int memberCount, bool accepted)
    {
        await using var test = new GuildTestContext();
        var partyId = await SeedEligiblePartyAsync(test, memberCount, 5);
        var questId = await SeedQuestAsync(test, 5);
        var result = await test.Service.AssignQuestAsync(questId, partyId);
        Assert.Equal(accepted, result.Succeeded);
        var stored = await test.InDatabaseAsync(db => db.Quests.SingleAsync(q => q.Id == questId));
        Assert.Equal(accepted ? QuestStatus.InProgress : QuestStatus.Available, stored.Status);
        Assert.Equal(accepted ? partyId : null, stored.AssignedPartyId);
    }

    [Fact]
    public async Task T23_Underlevel_member_rejects_assignment_and_preserves_quest()
    {
        await using var test = new GuildTestContext();
        var partyId = await SeedEligiblePartyAsync(test, 1, 5);
        var lowLevel = (await SeedAdventurersAsync(test, 1, 4))[0];
        Assert.True((await test.Service.AddMemberAsync(partyId, lowLevel)).Succeeded);
        var questId = await SeedQuestAsync(test, 5);
        Assert.False((await test.Service.AssignQuestAsync(questId, partyId)).Succeeded);
        var stored = await test.InDatabaseAsync(db => db.Quests.SingleAsync(q => q.Id == questId));
        Assert.Equal(QuestStatus.Available, stored.Status);
        Assert.Null(stored.AssignedPartyId);
    }

    [Theory]
    [InlineData("T24", 5, true)]
    [InlineData("T25", 6, true)]
    public async Task T24_T25_Eligible_level_boundaries_are_accepted(string _, int level, bool accepted)
    {
        await using var test = new GuildTestContext();
        var partyId = await SeedEligiblePartyAsync(test, 2, level);
        var questId = await SeedQuestAsync(test, 5);
        Assert.Equal(accepted, (await test.Service.AssignQuestAsync(questId, partyId)).Succeeded);
    }

    [Fact]
    public async Task T26_T27_Assignment_transitions_once_and_preserves_original_party()
    {
        await using var test = new GuildTestContext();
        var first = await SeedEligiblePartyAsync(test, 2, 5);
        var second = await SeedEligiblePartyAsync(test, 2, 5);
        var quest = await SeedQuestAsync(test, 5);
        Assert.True((await test.Service.AssignQuestAsync(quest, first)).Succeeded);
        Assert.False((await test.Service.AssignQuestAsync(quest, second)).Succeeded);
        var stored = await test.InDatabaseAsync(db => db.Quests.SingleAsync(q => q.Id == quest));
        Assert.Equal(QuestStatus.InProgress, stored.Status);
        Assert.Equal(first, stored.AssignedPartyId);
    }

    [Fact]
    public async Task T28_Available_quest_cannot_be_completed()
    {
        await using var test = new GuildTestContext();
        var quest = await test.InDatabaseAsync(async db =>
        {
            var seeded = new Quest { Title = "Member quest", MinimumLevel = 1, GoldReward = 10 };
            db.Quests.Add(seeded);
            await db.SaveChangesAsync();
            return seeded.Id;
        });
        Assert.False((await test.Service.CompleteQuestAsync(quest)).Succeeded);
        Assert.Equal(QuestStatus.Available, await test.InDatabaseAsync(db => db.Quests.Where(q => q.Id == quest).Select(q => q.Status).SingleAsync()));
    }

    [Fact]
    public async Task T29_T32_Completion_is_terminal_and_retains_assignment()
    {
        await using var test = new GuildTestContext();
        var party = await SeedEligiblePartyAsync(test, 2, 5);
        var quest = await SeedQuestAsync(test, 5);
        Assert.True((await test.Service.AssignQuestAsync(quest, party)).Succeeded);
        Assert.True((await test.Service.CompleteQuestAsync(quest)).Succeeded);
        Assert.False((await test.Service.CompleteQuestAsync(quest)).Succeeded);
        Assert.False((await test.Service.AssignQuestAsync(quest, await SeedEligiblePartyAsync(test, 2, 5))).Succeeded);
        Assert.False((await test.Service.UpdateQuestAsync(quest, "Changed", 6, 99)).Succeeded);
        var stored = await test.InDatabaseAsync(db => db.Quests.SingleAsync(q => q.Id == quest));
        Assert.Equal(QuestStatus.Completed, stored.Status);
        Assert.Equal(party, stored.AssignedPartyId);
    }

    [Fact]
    public async Task T33_T39_Active_quest_blocks_membership_and_level_changes_but_completion_releases_them()
    {
        await using var test = new GuildTestContext();
        var party = await SeedEligiblePartyAsync(test, 2, 5);
        var quest = await SeedQuestAsync(test, 5);
        Assert.True((await test.Service.AssignQuestAsync(quest, party)).Succeeded);
        var extra = (await SeedAdventurersAsync(test, 1, 5))[0];
        Assert.False((await test.Service.AddMemberAsync(party, extra)).Succeeded);
        var existing = await test.InDatabaseAsync(db => db.PartyMembers.Where(m => m.PartyId == party).Select(m => m.AdventurerId).FirstAsync());
        Assert.False((await test.Service.RemoveMemberAsync(party, existing)).Succeeded);
        Assert.False((await test.Service.UpdateAdventurerAsync(existing, "Changed", "Ranger", 20)).Succeeded);
        Assert.False((await test.Service.UpdateQuestAsync(quest, "Changed", 10, 10)).Succeeded);
        Assert.True((await test.Service.CompleteQuestAsync(quest)).Succeeded);
        Assert.True((await test.Service.AddMemberAsync(party, extra)).Succeeded);
        Assert.True((await test.Service.UpdateAdventurerAsync(existing, "Changed", "Ranger", 20)).Succeeded);
        Assert.Equal(20, await test.InDatabaseAsync(db => db.Adventurers.Where(a => a.Id == existing).Select(a => a.Level).SingleAsync()));
    }

    [Fact]
    public async Task T39_An_adventurer_in_multiple_parties_cannot_change_level_when_one_party_is_active()
    {
        await using var test = new GuildTestContext();
        var activeParty = await SeedEligiblePartyAsync(test, 2, 5);
        var completedParty = await SeedEligiblePartyAsync(test, 2, 5);
        var shared = (await SeedAdventurersAsync(test, 1, 5))[0];
        Assert.True((await test.Service.AddMemberAsync(activeParty, shared)).Succeeded);
        Assert.True((await test.Service.AddMemberAsync(completedParty, shared)).Succeeded);
        var quest = await SeedQuestAsync(test, 5);
        Assert.True((await test.Service.AssignQuestAsync(quest, activeParty)).Succeeded);
        Assert.False((await test.Service.UpdateAdventurerAsync(shared, "Changed", "Ranger", 20)).Succeeded);
        Assert.Equal(5, await test.InDatabaseAsync(db => db.Adventurers.Where(a => a.Id == shared).Select(a => a.Level).SingleAsync()));
    }

    [Fact]
    public async Task T40_Authenticated_member_can_read_guild_data()
    {
        await using var test = new GuildTestContext(guildmaster: false);
        Assert.True((await test.Service.GetAdventurersAsync()).Succeeded);
        Assert.True((await test.Service.GetPartiesAsync()).Succeeded);
        Assert.True((await test.Service.GetQuestsAsync()).Succeeded);
    }

    [Fact]
    public async Task T41_T50_Unauthenticated_users_are_denied_reads_and_mutations()
    {
        await using var test = new GuildTestContext(authenticated: false);
        Assert.False((await test.Service.GetQuestsAsync()).Succeeded);
        Assert.False((await test.Service.CreatePartyAsync("Denied")).Succeeded);
        Assert.Empty(await test.InDatabaseAsync(db => db.Parties.ToListAsync()));
    }

    [Fact]
    public async Task T42_Guildmaster_can_create_valid_adventurer()
    {
        await using var test = new GuildTestContext();
        Assert.True((await test.Service.CreateAdventurerAsync("Guildmaster", "Ranger", 1)).Succeeded);
    }

    [Fact]
    public async Task T43_T49_Guild_member_cannot_mutate_any_guild_resource()
    {
        await using var test = new GuildTestContext(guildmaster: false);
        var party = await SeedPartyAsync(test, "Member party");
        var adventurer = (await SeedAdventurersAsync(test, 2))[0];
        var quest = await test.InDatabaseAsync(async db =>
        {
            var seeded = new Quest { Title = "Member quest", MinimumLevel = 1, GoldReward = 10 };
            db.Quests.Add(seeded);
            await db.SaveChangesAsync();
            return seeded.Id;
        });
        Assert.False((await test.Service.CreateAdventurerAsync("No", "Rogue", 1)).Succeeded);
        Assert.False((await test.Service.UpdateAdventurerAsync(adventurer, "No", "Rogue", 1)).Succeeded);
        Assert.False((await test.Service.CreatePartyAsync("No")).Succeeded);
        Assert.False((await test.Service.AddMemberAsync(party, adventurer)).Succeeded);
        Assert.False((await test.Service.CreateQuestAsync("No", 1, 1)).Succeeded);
        Assert.False((await test.Service.UpdateQuestAsync(quest, "No", 1, 1)).Succeeded);
        Assert.False((await test.Service.AssignQuestAsync(quest, party)).Succeeded);
        Assert.False((await test.Service.CompleteQuestAsync(quest)).Succeeded);
    }

    [Fact]
    public async Task T52_T55_Successful_operations_persist_in_a_new_context()
    {
        await using var test = new GuildTestContext();
        var adventurer = (await test.Service.CreateAdventurerAsync("Persisted", "Wizard", 7)).Value!.Id;
        var party = (await test.Service.CreatePartyAsync("Persisted party")).Value!.Id;
        Assert.True((await test.Service.AddMemberAsync(party, adventurer)).Succeeded);
        var second = (await SeedAdventurersAsync(test, 1, 7))[0];
        Assert.True((await test.Service.AddMemberAsync(party, second)).Succeeded);
        var quest = (await test.Service.CreateQuestAsync("Persisted quest", 7, 100)).Value!.Id;
        Assert.True((await test.Service.AssignQuestAsync(quest, party)).Succeeded);
        var stored = await test.InDatabaseAsync(async db => new
        {
            Adventurer = await db.Adventurers.SingleAsync(a => a.Id == adventurer),
            Party = await db.Parties.Include(p => p.Members).SingleAsync(p => p.Id == party),
            Quest = await db.Quests.SingleAsync(q => q.Id == quest)
        });
        Assert.Equal("Persisted", stored.Adventurer.Name);
        Assert.Equal(2, stored.Party.Members.Count);
        Assert.Equal(QuestStatus.InProgress, stored.Quest.Status);
        Assert.Equal(party, stored.Quest.AssignedPartyId);
    }

    [Fact]
    public async Task T56_T60_Rejected_missing_or_ineligible_operations_preserve_state()
    {
        await using var test = new GuildTestContext();
        var party = await SeedPartyAsync(test, "Empty");
        var quest = await SeedQuestAsync(test, 10);
        Assert.False((await test.Service.AssignQuestAsync(quest, party)).Succeeded);
        Assert.False((await test.Service.UpdateAdventurerAsync(999, "Missing", "Ranger", 1)).Succeeded);
        Assert.False((await test.Service.AssignQuestAsync(quest, 999)).Succeeded);
        Assert.False((await test.Service.CompleteQuestAsync(999)).Succeeded);
        Assert.False((await test.Service.AddMemberAsync(party, 999)).Succeeded);
        var stored = await test.InDatabaseAsync(db => db.Quests.SingleAsync(q => q.Id == quest));
        Assert.Equal(QuestStatus.Available, stored.Status);
        Assert.Null(stored.AssignedPartyId);
        Assert.Empty(await test.InDatabaseAsync(db => db.PartyMembers.ToListAsync()));
    }

    [Fact]
    public async Task T61_T64_Valid_updates_persist()
    {
        await using var test = new GuildTestContext();
        var adventurer = (await test.Service.CreateAdventurerAsync("Original", "Ranger", 1)).Value!.Id;
        var party = (await test.Service.CreatePartyAsync("Original party")).Value!.Id;
        var quest = (await test.Service.CreateQuestAsync("Original quest", 1, 1)).Value!.Id;
        Assert.True((await test.Service.UpdateAdventurerAsync(adventurer, "Updated", "Wizard", 20)).Succeeded);
        Assert.True((await test.Service.UpdatePartyAsync(party, "Updated party")).Succeeded);
        Assert.True((await test.Service.UpdateQuestAsync(quest, "Updated quest", 20, 200)).Succeeded);
        Assert.Equal("Updated", await test.InDatabaseAsync(db => db.Adventurers.Where(a => a.Id == adventurer).Select(a => a.Name).SingleAsync()));
        Assert.Equal("Updated party", await test.InDatabaseAsync(db => db.Parties.Where(p => p.Id == party).Select(p => p.Name).SingleAsync()));
        Assert.Equal("Updated quest", await test.InDatabaseAsync(db => db.Quests.Where(q => q.Id == quest).Select(q => q.Title).SingleAsync()));
    }

    [Fact]
    public async Task T63_Remove_member_without_active_quest_is_persisted()
    {
        await using var test = new GuildTestContext();
        var party = await SeedPartyAsync(test, "Party");
        var adventurer = (await SeedAdventurersAsync(test, 1))[0];
        Assert.True((await test.Service.AddMemberAsync(party, adventurer)).Succeeded);
        Assert.True((await test.Service.RemoveMemberAsync(party, adventurer)).Succeeded);
        Assert.Empty(await test.InDatabaseAsync(db => db.PartyMembers.ToListAsync()));
    }

    [Theory]
    [InlineData("T65", QuestStatus.Available)]
    [InlineData("T66", QuestStatus.InProgress)]
    [InlineData("T67", QuestStatus.Completed)]
    public async Task T65_T67_Status_filter_returns_only_requested_status(string _, QuestStatus status)
    {
        await using var test = new GuildTestContext();
        var party = await SeedEligiblePartyAsync(test, 2, 1);
        var available = await SeedQuestAsync(test, 1);
        var active = await SeedQuestAsync(test, 1);
        Assert.True((await test.Service.AssignQuestAsync(active, party)).Succeeded);
        var completed = await SeedQuestAsync(test, 1);
        var completedParty = await SeedEligiblePartyAsync(test, 2, 1);
        Assert.True((await test.Service.AssignQuestAsync(completed, completedParty)).Succeeded);
        Assert.True((await test.Service.CompleteQuestAsync(completed)).Succeeded);
        var result = await test.Service.GetQuestsAsync(status);
        Assert.All(result.Value!, quest => Assert.Equal(status, quest.Status));
        Assert.Contains(result.Value!, quest => quest.Id == (status == QuestStatus.Available ? available : status == QuestStatus.InProgress ? active : completed));
    }

    [Fact]
    public async Task T68_No_status_filter_returns_all_quests()
    {
        await using var test = new GuildTestContext();
        await SeedQuestAsync(test, 1);
        await SeedQuestAsync(test, 1);
        Assert.Equal(2, (await test.Service.GetQuestsAsync()).Value!.Count);
    }

    private static async Task<int> SeedPartyAsync(GuildTestContext test, string name)
    {
        return await test.InDatabaseAsync(async db => { var party = new Party { Name = name }; db.Parties.Add(party); await db.SaveChangesAsync(); return party.Id; });
    }

    private static async Task<int[]> SeedAdventurersAsync(GuildTestContext test, int count, int level = 1)
    {
        return await test.InDatabaseAsync(async db => { var adventurers = Enumerable.Range(1, count).Select(i => new Adventurer { Name = $"Adventurer {i}-{Guid.NewGuid()}", CharacterClass = "Ranger", Level = level }).ToArray(); db.Adventurers.AddRange(adventurers); await db.SaveChangesAsync(); return adventurers.Select(a => a.Id).ToArray(); });
    }

    private static async Task<int> SeedEligiblePartyAsync(GuildTestContext test, int memberCount, int level)
    {
        var party = await SeedPartyAsync(test, $"Party-{Guid.NewGuid()}");
        foreach (var adventurer in await SeedAdventurersAsync(test, memberCount, level))
            Assert.True((await test.Service.AddMemberAsync(party, adventurer)).Succeeded);
        return party;
    }

    private static async Task<int> SeedQuestAsync(GuildTestContext test, int minimumLevel)
    {
        return (await test.Service.CreateQuestAsync($"Quest-{Guid.NewGuid()}", minimumLevel, 10)).Value!.Id;
    }
}
