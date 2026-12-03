namespace AdventurersGuild.Data;

public class PartyMember
{
    public int PartyId { get; set; }
    public Party Party { get; set; } = null!;

    public int AdventurerId { get; set; }
    public Adventurer Adventurer { get; set; } = null!;
}
