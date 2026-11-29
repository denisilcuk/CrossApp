namespace Web.Contracts;

public sealed record ApiResult(bool Ok, string? Message = null, Dictionary<string, string[]>? Errors = null);

// Частина ProblemDetails / ValidationProblemDetails, яку читає клієнт.
public sealed record ProblemResponse(string? Title, string? Detail, Dictionary<string, string[]>? Errors);
