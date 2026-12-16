namespace GenericApi.Application.Exceptions;

/// <summary>Base of every expected failure. The API turns it into a ProblemDetails response.</summary>
public abstract class AppException(string message, int statusCode, string code) : Exception(message)
{
    public int StatusCode { get; } = statusCode;
    public string Code { get; } = code;
}

public sealed class NotFoundException(string entity, object id)
    : AppException($"{entity} with id '{id}' was not found.", 404, "not_found");

public sealed class ConflictException(string message) : AppException(message, 409, "conflict");

/// <summary>A business rule rejected an otherwise well-formed request.</summary>
public sealed class BusinessRuleException(string message) : AppException(message, 422, "business_rule");

public sealed class ValidationException : AppException
{
    public ValidationException(IReadOnlyDictionary<string, string[]> errors)
        : base("One or more fields are invalid.", 400, "validation")
        => Errors = errors;

    public ValidationException(string field, string message)
        : this(new Dictionary<string, string[]> { [field] = [message] })
    {
    }

    /// <summary>Messages per field (camelCase field name).</summary>
    public IReadOnlyDictionary<string, string[]> Errors { get; }
}

/// <summary>Collects field errors and throws once.</summary>
public sealed class ValidationErrors
{
    private readonly Dictionary<string, List<string>> _errors = new(StringComparer.OrdinalIgnoreCase);

    public bool Any => _errors.Count > 0;

    public void Add(string field, string message)
    {
        if (!_errors.TryGetValue(field, out var list))
            _errors[field] = list = [];
        list.Add(message);
    }

    public void ThrowIfAny()
    {
        if (Any)
            throw new ValidationException(_errors.ToDictionary(e => e.Key, e => e.Value.ToArray()));
    }
}
