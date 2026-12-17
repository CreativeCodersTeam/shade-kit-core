using CreativeCoders.ShadeKit.Core.Output;
using Spectre.Console;

namespace CreativeCoders.ShadeKit.Cli.Output;

/// <summary>
/// Asks the human at the terminal to confirm an action.
/// </summary>
/// <remarks>
/// The question is asked only if the console is interactive (<see cref="IReadOnlyCapabilities.Interactive" />); the
/// composition root turns that off when standard input or standard output is redirected. The default answer is no.
/// </remarks>
/// <param name="console">The console to ask on.</param>
internal sealed class ConsoleConfirmationPrompt(IAnsiConsole console) : IConfirmationPrompt
{
    /// <inheritdoc />
    public async Task<bool> ConfirmAsync(string question, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(question);

        if (!console.Profile.Capabilities.Interactive)
        {
            return false;
        }

        return await console.ConfirmAsync(Markup.Escape(question), defaultValue: false, cancellationToken)
            .ConfigureAwait(false);
    }
}
