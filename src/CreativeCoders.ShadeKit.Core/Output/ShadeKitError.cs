namespace CreativeCoders.ShadeKit.Core.Output;

/// <summary>
/// Represents the error of a failed command in the JSON envelope.
/// </summary>
/// <param name="Code">The kebab-case error code, one of the error codes in <see cref="ShadeKitCodes" />.</param>
/// <param name="Message">A human-readable description of the error.</param>
public sealed record ShadeKitError(string Code, string Message);
