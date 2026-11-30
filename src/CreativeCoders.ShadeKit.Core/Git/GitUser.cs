namespace CreativeCoders.ShadeKit.Core.Git;

/// <summary>
/// Represents the git user that is configured for a repository.
/// </summary>
/// <param name="Name">The effective <c>user.name</c>, or <see langword="null" /> if it is not set or empty.</param>
/// <param name="Email">The effective <c>user.email</c>, or <see langword="null" /> if it is not set or empty.</param>
public sealed record GitUser(string? Name, string? Email);
