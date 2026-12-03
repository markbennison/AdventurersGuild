using System.ComponentModel.DataAnnotations;

namespace AdventurersGuild.Data;

public class Quest
{
    public int Id { get; set; }

    [Required, StringLength(150)]
    public string Title { get; set; } = string.Empty;

    [Range(1, 20)]
    public int MinimumLevel { get; set; }

    [Range(1, int.MaxValue)]
    public int GoldReward { get; set; }

    public QuestStatus Status { get; set; } = QuestStatus.Available;

    public int? AssignedPartyId { get; set; }
    public Party? AssignedParty { get; set; }
}
