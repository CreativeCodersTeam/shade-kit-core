using CreativeCoders.Cli.Core;

// Declares `shade-kit feature` as a command group, so the help lists its subcommands under one description.
[assembly: CliCommandGroup(["feature"], "Creates features and chooses the current one.")]
