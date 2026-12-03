using System.ComponentModel.DataAnnotations;

namespace AdventurersGuild.Data;

public class Party
{
    public int Id { get; set; }

    [Required, StringLength(100)]
    public string Name { get; set; } = string.Empty;

    public ICollection<PartyMember> Members { get; set; } = new List<PartyMember>();
    public ICollection<Quest> Quests { get; set; } = new List<Quest>();
}
