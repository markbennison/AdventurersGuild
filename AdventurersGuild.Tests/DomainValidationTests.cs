using System.ComponentModel.DataAnnotations;
using AdventurersGuild.Data;
using Xunit;

namespace AdventurersGuild.Tests;

public sealed class DomainValidationTests
{
    [Fact]
    public void AdventurerLevelMustBeBetweenOneAndTwenty()
    {
        var adventurer = new Adventurer { Name = "Test", CharacterClass = "Ranger", Level = 21 };
        Assert.Contains(Validate(adventurer), error => error.MemberNames.Contains(nameof(Adventurer.Level)));
    }

    [Fact]
    public void QuestRewardMustBePositive()
    {
        var quest = new Quest { Title = "Test", MinimumLevel = 1, GoldReward = 0 };
        Assert.Contains(Validate(quest), error => error.MemberNames.Contains(nameof(Quest.GoldReward)));
    }

    [Fact]
    public void QuestStatusStartsAvailable()
    {
        Assert.Equal(QuestStatus.Available, new Quest().Status);
    }

    private static List<ValidationResult> Validate(object value)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(value, new ValidationContext(value), results, validateAllProperties: true);
        return results;
    }
}
