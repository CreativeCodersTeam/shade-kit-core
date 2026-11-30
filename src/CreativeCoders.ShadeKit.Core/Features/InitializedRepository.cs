using CreativeCoders.ShadeKit.Core.Files;
using CreativeCoders.ShadeKit.Core.Output;

namespace CreativeCoders.ShadeKit.Core.Features;

/// <summary>
/// Represents a git working tree in which SHADE Kit has been initialised.
/// </summary>
/// <param name="Root">The absolute path of the working-tree root as git reports it.</param>
/// <param name="Files">The files below <paramref name="Root" />.</param>
internal sealed record InitializedRepository(string Root, RepositoryFiles Files);

/// <summary>
/// Represents the result of locating the initialised repository that contains a start directory.
/// </summary>
/// <remarks>
/// Exactly one of <see cref="Repository" /> and <see cref="Error" /> is set.
/// </remarks>
/// <param name="Repository">The initialised repository, or <see langword="null" /> if a precondition failed.</param>
/// <param name="Error">
/// The error of the failed precondition, or <see langword="null" /> if the repository was found.
/// </param>
internal sealed record InitializedRepositoryResult(InitializedRepository? Repository, ShadeKitError? Error);
