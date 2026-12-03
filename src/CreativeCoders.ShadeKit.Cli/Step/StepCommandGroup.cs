using System.Diagnostics.CodeAnalysis;
using CreativeCoders.Cli.Core;

// Declares `shade-kit step` as a command group, so the help lists its subcommands under one description.
[assembly: CliCommandGroup(["step"], "Records completed workflow steps of the current feature.")]

[assembly: SuppressMessage("Naming", "CA1716:Identifiers should not match keywords",
    Scope = "namespace", Target = "~N:CreativeCoders.ShadeKit.Cli.Step.Done",
    Justification = "The namespace follows the folders of the command group `step` and its command `done`; the " +
                    "CLI assembly is an executable that no other language consumes, so the Visual Basic keyword " +
                    "`Step` cannot get in the way.")]
