using System.Diagnostics.CodeAnalysis;
using CreativeCoders.Cli.Core;

// Declares `shade-kit feature` as a command group, so the help lists its subcommands under one description.
[assembly: CliCommandGroup(["feature"], "Creates and deletes features and chooses the current one.")]

[assembly: SuppressMessage("Naming", "CA1716:Identifiers should not match keywords",
    Scope = "namespace", Target = "~N:CreativeCoders.ShadeKit.Cli.Feature.New",
    Justification = "The namespace follows the folder of the command `feature new`; the CLI assembly is an " +
                    "executable that no other language consumes, so the Visual Basic keyword `New` cannot get in " +
                    "the way.")]

[assembly: SuppressMessage("Naming", "CA1716:Identifiers should not match keywords",
    Scope = "namespace", Target = "~N:CreativeCoders.ShadeKit.Cli.Feature.Set",
    Justification = "The namespace follows the folder of the command `feature set`; the CLI assembly is an " +
                    "executable that no other language consumes, so the Visual Basic keyword `Set` cannot get in " +
                    "the way.")]
