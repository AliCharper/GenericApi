using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using GenericApi.Application.Exceptions;
using GenericApi.Application.Metadata;
using GenericApi.Domain.Common;

namespace GenericApi.Application.Validation;

/// <summary>
/// Runs the DataAnnotations ([Required], [MaxLength], [Range], ...) on an entity and on its
/// children, reporting each error under its path (<c>items[1].quantity</c>).
/// </summary>
public static class EntityValidator
{
    public static void Validate(BaseEntity entity, EntityMetadata meta)
    {
        var errors = new ValidationErrors();
        Collect(entity, meta, string.Empty, errors);
        errors.ThrowIfAny();
    }

    private static void Collect(BaseEntity entity, EntityMetadata meta, string path, ValidationErrors errors)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(entity, new ValidationContext(entity), results, validateAllProperties: true);

        foreach (var result in results)
            foreach (var member in result.MemberNames.DefaultIfEmpty("body"))
                errors.Add(path + JsonNamingPolicy.CamelCase.ConvertName(member), result.ErrorMessage ?? "Invalid value.");

        foreach (var children in meta.Children)
        {
            var index = 0;
            foreach (BaseEntity child in children.GetList(entity))
                Collect(child, children.Target, $"{path}{children.JsonName}[{index++}].", errors);
        }
    }
}
