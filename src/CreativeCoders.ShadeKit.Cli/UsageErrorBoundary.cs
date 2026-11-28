using CreativeCoders.ShadeKit.Core.Output;
using CreativeCoders.SysConsole.Cli.Parsing;
using CreativeCoders.SysConsole.Cli.Parsing.Exceptions;

namespace CreativeCoders.ShadeKit.Cli;

/// <summary>
/// Turns usage errors and framework exit codes of the CLI host into the exit codes and output of SHADE Kit.
/// </summary>
/// <remarks>
/// The CreativeCoders CLI host lets the exceptions of its argument parser propagate. This boundary catches them,
/// ends the run with <see cref="ShadeKitExitCodes.Usage" />, and reports a <see cref="ShadeKitCodes.UsageError" />:
/// as the only JSON envelope on standard output when <c>--json</c> is among the arguments, otherwise as one line on
/// standard error. Every other exception propagates.
/// </remarks>
internal static class UsageErrorBoundary
{
    private const string JsonOption = "--json";

    /// <summary>
    /// Runs the CLI host and maps its result to a SHADE Kit exit code.
    /// </summary>
    /// <param name="args">The command-line arguments.</param>
    /// <param name="runHost">The function that runs the CLI host with the arguments and returns its exit code.</param>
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
            return MapExitCode(await runHost(args).ConfigureAwait(false));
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
