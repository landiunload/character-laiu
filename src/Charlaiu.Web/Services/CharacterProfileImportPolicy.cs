using System.Diagnostics.CodeAnalysis;
using Charlaiu.Web.Domain;

namespace Charlaiu.Web.Services;

/// <summary>
/// Проверяет импортируемую анкету до добавления в состояние приложения.
/// Лимиты защищают интерфейс от JSON, который формально укладывается в 5 МБ,
/// но создаёт тысячи элементов DOM; внутренние идентификаторы заменяются,
/// поскольку импорт всегда создаёт независимую копию.
/// </summary>
public static class CharacterProfileImportPolicy
{
    public const int MaximumSectionCount = 128;
    public const int MaximumFieldsPerSection = 256;
    public const int MaximumTotalFieldCount = 2_048;

    /// <summary>Проверяет структуру, нормализует отсутствующие строки и выдаёт новые идентификаторы.</summary>
    public static bool TryPrepareAsNew(
        [NotNullWhen(true)] CharacterProfile? profile,
        out string errorMessage)
    {
        if (profile?.Sections is null)
        {
            errorMessage = "В файле нет корректного списка разделов.";
            return false;
        }

        if (profile.Sections.Count > MaximumSectionCount)
        {
            errorMessage = $"В анкете больше {MaximumSectionCount} разделов — импорт отменён.";
            return false;
        }

        var totalFieldCount = 0;
        foreach (var section in profile.Sections)
        {
            if (section?.Fields is null)
            {
                errorMessage = "В одном из разделов нет корректного списка полей.";
                return false;
            }

            if (section.Fields.Count > MaximumFieldsPerSection)
            {
                errorMessage = $"В одном разделе больше {MaximumFieldsPerSection} полей — импорт отменён.";
                return false;
            }

            totalFieldCount += section.Fields.Count;
            if (totalFieldCount > MaximumTotalFieldCount)
            {
                errorMessage = $"В анкете больше {MaximumTotalFieldCount} полей — импорт отменён.";
                return false;
            }

            section.Identifier = Guid.CreateVersion7();
            section.Icon ??= "star";
            section.Title ??= string.Empty;
            section.Hint ??= string.Empty;

            foreach (var field in section.Fields)
            {
                if (field is null || !Enum.IsDefined(field.FieldType))
                {
                    errorMessage = "В анкете найдено поле неизвестного типа.";
                    return false;
                }

                field.Identifier = Guid.CreateVersion7();
                field.Label ??= string.Empty;
                field.PrimaryValue ??= string.Empty;
                field.SecondaryValue ??= string.Empty;
            }
        }

        var importedAtUtc = DateTimeOffset.UtcNow;
        profile.Identifier = Guid.CreateVersion7();
        profile.DisplayName ??= string.Empty;
        profile.Category ??= string.Empty;
        profile.CreatedAtUtc = importedAtUtc;
        profile.UpdatedAtUtc = importedAtUtc;

        errorMessage = string.Empty;
        return true;
    }
}
