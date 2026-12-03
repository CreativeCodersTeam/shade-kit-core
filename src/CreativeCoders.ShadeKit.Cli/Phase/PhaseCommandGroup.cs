using CreativeCoders.Cli.Core;

// Declares `shade-kit phase` as a command group, so the help lists its subcommands under one description.
[assembly: CliCommandGroup(["phase"], "Moves the current feature into its next phase.")]
