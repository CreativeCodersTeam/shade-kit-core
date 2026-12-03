using CreativeCoders.Cli.Core;

// Declares `shade-kit plan` as a command group, so the help lists its subcommands under one description.
[assembly: CliCommandGroup(["plan"], "Records the approval of the development plan of the current feature.")]
