namespace CreativeCoders.ShadeKit.Core.Output;

/// <summary>
/// Represents a warning that a command reports without failing.
/// </summary>
/// <param name="Code">The kebab-case warning code, one of the warning codes in <see cref="ShadeKitCodes" />.</param>
/// <param name="Message">A human-readable description of the warning.</param>
public sealed record ShadeKitWarning(string Code, string Message);
