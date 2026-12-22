using CreativeCoders.ShadeKit.Core.Output;
using CreativeCoders.SysConsole.Cli.Parsing;
using CreativeCoders.SysConsole.Cli.Parsing.Exceptions;

namespace CreativeCoders.ShadeKit.Cli;

/// <summary>
/// Turns usage errors and framework exit codes of the CLI host into the exit codes and output of SHADE Kit.
/// </summary>
/// <remarks>
/// <para>
/// The CreativeCoders CLI host lets the exceptions of its argument parser propagate. This boundary catches them,
/// ends the run with <see cref="ShadeKitExitCodes.Usage" />, and reports a <see cref="ShadeKitCodes.UsageError" />:
/// as the only JSON envelope on standard output when <c>--json</c> is among the arguments, otherwise as one line on
/// standard error. Every other exception propagates.
/// </para>
/// <para>
/// The argument parser takes the token after a <see cref="bool" /> option as its value. Before the host runs, the
/// boundary therefore moves the flags <c>--json</c>, <c>--active</c>, <c>--yes</c>, and <c>--force</c> to the end of
/// the arguments (see <see cref="MoveFlagsToEnd" />), so a flag before a positional value or a stray argument does not
/// consume it.
/// </para>
/// </remarks>
internal static class UsageErrorBoundary
{
    private const string JsonOption = "--json";

    private const string ActiveOption = "--active";

    private const string YesOption = "--yes";

    private const string ForceOption = "--force";

    private static readonly string[] FlagOptions = [JsonOption, ActiveOption, YesOption, ForceOption];

    /// <summary>
    /// Runs the CLI host and maps its result to a SHADE Kit exit code.
    /// </summary>
    /// <param name="args">The command-line arguments.</param>
    /// <param name="runHost">
    /// The function that runs the CLI host with the arguments, reordered by <see cref="MoveFlagsToEnd" />, and returns
    /// its exit code.
    /// </param>
    /// <param name="standardOutput">The writer that receives the usage-error envelope.</param>
    /// <param name="standardError">The writer that receives the usage-error text.</param>
    /// <returns>
    /// A task that represents the asynchronous operation. The task result contains the process exit code: the
    /// result of <see cref="MapExitCode" /> for the exit code of the host, or <see cref="ShadeKitExitCodes.Usage" />
    /// if the argument parser failed.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="args" />, <paramref name="runHost" />, <paramref name="standardOutput" />, or
    /// <paramref name="standardError" /> is <see langword="null" />.
    /// </exception>
    public static async Task<int> RunAsync(string[] args, Func<string[], Task<int>> runHost,
        TextWriter standardOutput, TextWriter standardError)
    {
        ArgumentNullException.ThrowIfNull(args);
        ArgumentNullException.ThrowIfNull(runHost);
        ArgumentNullException.ThrowIfNull(standardOutput);
        ArgumentNullException.ThrowIfNull(standardError);

        try
        {
            return MapExitCode(await runHost(MoveFlagsToEnd(args)).ConfigureAwait(false));
        }
        catch (Exception exception) when (exception is NotAllArgumentsMatchException
                                              or RequiredArgumentMissingException
                                              or OptionParserException)
        {
            await ReportUsageErrorAsync(args, DescribeUsageError(exception), standardOutput, standardError)
                .ConfigureAwait(false);

            return ShadeKitExitCodes.Usage;
        }
    }

    /// <summary>
    /// Moves the flags <c>--json</c>, <c>--active</c>, <c>--yes</c>, and <c>--force</c> to the end of the specified
    /// arguments.
    /// </summary>
    /// <remarks>
    /// Only tokens that equal a flag exactly, compared ordinally, are moved; for example <c>--JSON</c> or
    /// <c>--source=--json</c> stay where they are. The moved flags keep their relative order, and so do all other
    /// arguments. A flag at the end of the arguments has no value after it, so the argument parser reads it as
    /// <see langword="true" />, and a token that followed it is parsed as a positional value or reported as an
    /// unknown argument.
    /// </remarks>
    /// <param name="args">The command-line arguments.</param>
    /// <returns>A new array with the arguments of <paramref name="args" /> and the flags last.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="args" /> is <see langword="null" />.</exception>
    public static string[] MoveFlagsToEnd(string[] args)
    {
        ArgumentNullException.ThrowIfNull(args);

        return [.. args.Where(argument => !IsFlag(argument)), .. args.Where(IsFlag)];
    }

    /// <summary>
    /// Maps an exit code of the CLI host to a SHADE Kit exit code.
    /// </summary>
    /// <remarks>
    /// The commands return only <see cref="ShadeKitExitCodes" /> values, which pass through unchanged. Every other
    /// value comes from the framework (for example <c>CliExitCodes.CommandNotFound</c>) and counts as a usage error.
    /// </remarks>
    /// <param name="hostExitCode">The exit code that the CLI host returned.</param>
    /// <returns>
    /// <paramref name="hostExitCode" /> if it is <see cref="ShadeKitExitCodes.Success" />,
    /// <see cref="ShadeKitExitCodes.Failure" />, or <see cref="ShadeKitExitCodes.Usage" />; otherwise,
    /// <see cref="ShadeKitExitCodes.Usage" />.
    /// </returns>
    public static int MapExitCode(int hostExitCode)
    {
        return hostExitCode is ShadeKitExitCodes.Success or ShadeKitExitCodes.Failure or ShadeKitExitCodes.Usage
            ? hostExitCode
            : ShadeKitExitCodes.Usage;
    }

    private static bool IsFlag(string argument)
    {
        return FlagOptions.Contains(argument, StringComparer.Ordinal);
    }

    private static Task ReportUsageErrorAsync(string[] args, string message, TextWriter standardOutput,
        TextWriter standardError)
    {
        if (args.Contains(JsonOption, StringComparer.Ordinal))
        {
            var envelope = Envelope<object>.Failure(new ShadeKitError(ShadeKitCodes.UsageError, message), []);

            return standardOutput.WriteAsync(ShadeKitJson.Serialize(envelope));
        }

        return standardError.WriteLineAsync($"Usage error: {message}");
    }

    private static string DescribeUsageError(Exception exception)
    {
        return exception switch
        {
            NotAllArgumentsMatchException notMatched =>
                $"Unknown arguments: {string.Join(' ', notMatched.NotMatchedArgs.Select(FormatArgument))}",
            RequiredArgumentMissingException missing =>
                $"Required argument missing: {FormatOption(missing)}",
            _ => $"Invalid option value: {exception.Message}"
        };
    }

    private static string FormatArgument(OptionArgument argument)
    {
        var name = argument.Kind switch
        {
            OptionArgumentKind.LongName => "--" + argument.OptionName,
            OptionArgumentKind.ShortName => "-" + argument.OptionName,
            _ => null
        };

        return string.Join(' ', new[] { name, argument.Value }.OfType<string>());
    }

    private static string FormatOption(RequiredArgumentMissingException exception)
    {
        return exception.ParameterAttribute switch
        {
            { LongName: { } longName } => "--" + longName,
            { ShortName: { } shortName } => "-" + shortName,
            _ => exception.MissingProperty.Name
        };
    }
}
