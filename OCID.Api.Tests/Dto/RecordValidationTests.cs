using System.ComponentModel.DataAnnotations;
using System.Reflection;
using OCID.Domain.Dto.Passkeys;

namespace OCID.Api.Tests.Dto;

/// <summary>
/// MVC lève une InvalidOperationException (500) quand un record porte ses attributs de validation sur la propriété
/// (<c>[property: Required]</c>) au lieu du paramètre du constructeur principal : on l'interdit pour tous les DTO.
/// </summary>
public class RecordValidationTests
{
    public static TheoryData<Type> DtoRecords()
    {
        var data = new TheoryData<Type>();
        foreach (var type in typeof(PasskeyLoginRequest).Assembly.GetTypes()
                     .Where(t => t.Namespace?.StartsWith("OCID.Domain.Dto") == true)
                     .Where(t => t.GetMethod("<Clone>$") is not null))
            data.Add(type);
        return data;
    }

    [Theory]
    [MemberData(nameof(DtoRecords))]
    public void Validation_attributes_sit_on_constructor_parameters_not_properties(Type record)
    {
        var parameters = record.GetConstructors()
            .SelectMany(c => c.GetParameters())
            .Select(p => p.Name)
            .ToHashSet(StringComparer.Ordinal);

        var misplaced = record.GetProperties()
            .Where(p => parameters.Contains(p.Name))
            .Where(p => p.GetCustomAttributes<ValidationAttribute>(inherit: true).Any())
            .Select(p => p.Name)
            .ToList();

        Assert.Empty(misplaced);
    }
}
