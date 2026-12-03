using System.ComponentModel.DataAnnotations;

namespace AdventurersGuild.Data;

public class Adventurer
{
    public int Id { get; set; }

    [Required, StringLength(100)]
    public string Name { get; set; } = string.Empty;

    [Required, StringLength(50)]
    public string CharacterClass { get; set; } = string.Empty;

    [Range(1, 20)]
    public int Level { get; set; }

    public ICollection<PartyMember> PartyMemberships { get; set; } = new List<PartyMember>();
}
