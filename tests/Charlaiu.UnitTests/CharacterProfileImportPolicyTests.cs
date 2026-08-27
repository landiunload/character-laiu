using System.Globalization;
using Charlaiu.Web.Domain;
using Charlaiu.Web.Services;
using Xunit;

namespace Charlaiu.UnitTests;

public sealed class CharacterProfileImportPolicyTests
{
    [Fact]
    public void TryPrepareAsNew_КорректнаяАнкета_ВыдаётНовыеИдентификаторыИНормализуетСтроки()
    {
        var profile = DefaultQuestionnaireSchemaFactory.CreateCharacterProfile("Мири");
        var originalProfileIdentifier = profile.Identifier;
        var originalSectionIdentifier = profile.Sections[0].Identifier;
        var originalFieldIdentifier = profile.Sections[0].Fields[0].Identifier;
        profile.DisplayName = null!;
        profile.Sections[0].Fields[0].PrimaryValue = null!;

        var isValid = CharacterProfileImportPolicy.TryPrepareAsNew(profile, out var errorMessage);

        Assert.True(isValid, errorMessage);
        Assert.NotEqual(originalProfileIdentifier, profile.Identifier);
        Assert.NotEqual(originalSectionIdentifier, profile.Sections[0].Identifier);
        Assert.NotEqual(originalFieldIdentifier, profile.Sections[0].Fields[0].Identifier);
        Assert.Equal(string.Empty, profile.DisplayName);
        Assert.Equal(string.Empty, profile.Sections[0].Fields[0].PrimaryValue);
        Assert.Equal(profile.CreatedAtUtc, profile.UpdatedAtUtc);
    }

    [Fact]
    public void TryPrepareAsNew_ОтсутствуетСписокРазделов_ОтклоняетФайл()
    {
        var profile = new CharacterProfile { Sections = null! };

        var isValid = CharacterProfileImportPolicy.TryPrepareAsNew(profile, out var errorMessage);

        Assert.False(isValid);
        Assert.NotEmpty(errorMessage);
    }

    [Fact]
    public void TryPrepareAsNew_СлишкомМногоРазделов_ОтклоняетФайл()
    {
        var profile = new CharacterProfile
        {
            Sections = Enumerable.Range(0, CharacterProfileImportPolicy.MaximumSectionCount + 1)
                .Select(_ => new QuestionnaireSection())
                .ToList()
        };

        var isValid = CharacterProfileImportPolicy.TryPrepareAsNew(profile, out var errorMessage);

        Assert.False(isValid);
        Assert.Contains(
            CharacterProfileImportPolicy.MaximumSectionCount.ToString(CultureInfo.InvariantCulture),
            errorMessage);
    }
}
