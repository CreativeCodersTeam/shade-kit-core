using System.Text;
using System.Text.RegularExpressions;
using AwesomeAssertions;
using CreativeCoders.ShadeKit.Core.Templates;

namespace CreativeCoders.ShadeKit.Core.UnitTests.Templates;

public class TemplateContentTests
{
    private const string BugfixMarker = "`bugfix`: ";

    private const string ReviewTemplatePath = "review.md";

    private const string ResearchTemplatePath = "research.md";

    private const string SpecTemplatePath = "spec.md";

    private const string DiagnosisTemplatePath = "diagnosis.md";

    private const string PlanTemplatePath = "plan.md";

    private const string VerificationTemplatePath = "verification.md";

    private const string ReportTemplatePath = "report.md";

    // The order of the sections is part of the contract with Create Spec, Create Dev Plan, and Implement.
    private static readonly string[] DiagnosisHeadings =
    [
        "## Reproduction", "### Environment", "### Steps", "## Observed and expected behaviour", "## Root cause",
        "## Ruled-out causes", "## Affected code", "## Regression test", "## Fix options", "## Decisions",
        "### Open topics"
    ];

    // Implement, the review, and the Definition of Done find their input under these headings.
    private static readonly string[] PlanHeadings =
    [
        "## Summary", "## Technical context", "## Code-base analysis", "## Approach", "## Affected components",
        "## Design decisions", "## Test strategy", "## Tasks", "## Coverage matrix", "## Migration and rollout",
        "## Risks", "## Deviations"
    ];

    // The Definition of Done reads its evidence under these headings (DOD-01 to DOD-03, DOD-09, DOD-10).
    private static readonly string[] VerificationHeadings =
    [
        "## Run", "## Review rounds", "## Regression test", "## Commands", "## Coverage", "## Acceptance criteria",
        "## Manual check items"
    ];

    // Every report has the same sections in every profile, so that a reader finds each part in its place.
    private static readonly string[] ReportHeadings =
    [
        "## Summary", "## Requirements and tests", "## Regression test", "## Checks", "## Review", "## Manual checks",
        "## Deviations", "## Open points", "## Approvals"
    ];

    public static TheoryData<string> ChecklistTemplatePaths =>
        new TheoryData<string>("checks/definition-of-ready.md", "checks/definition-of-done.md");

    public static TheoryData<string, string> ReviewSeverityPrefixes => new TheoryData<string, string>
    {
        { "Critical", "C" },
        { "Major", "MA" },
        { "Minor", "MI" },
        { "Suggestion", "S" },
        { "Nitpick", "N" }
    };

    [Theory]
    [Trait("Requirement", "AC-17")]
    [InlineData("reopen")]
    [InlineData("engine")]
    [InlineData("tasks.md")]
    [InlineData("playbook")]
    [InlineData("quick")]
    [InlineData("finish Implement")]
    public void ShippedTemplates_CaseInsensitiveSearch_FindsNoForbiddenTerm(string forbiddenTerm)
    {
        // Arrange
        var source = new EmbeddedTemplateSource();

        // Act
        var templates = source.GetTemplates();
        var templatesWithTerm = templates
            .Where(template => Encoding.UTF8.GetString(template.Content.Span)
                .Contains(forbiddenTerm, StringComparison.OrdinalIgnoreCase))
            .Select(template => template.RelativePath)
            .ToList();

        // Assert
        templates.Should().NotBeEmpty();
        templatesWithTerm.Should().BeEmpty($"no shipped template may contain \"{forbiddenTerm}\"");
    }

    [Theory]
    [Trait("Requirement", "checklist-copy:FR-9")]
    [MemberData(nameof(ChecklistTemplatePaths))]
    public void ChecklistTemplates_TopComment_SaysAgentCopiesAndReplacesFeatureId(string relativePath)
    {
        // Arrange
        var expectedSentence =
            $"The agent copies this template into the feature folder as {relativePath} when the gate is first " +
            "checked, and replaces the feature-id placeholder with the feature ID. " +
            "An existing copy is never overwritten.";

        // Act
        var topComment = ReadTopComment(relativePath);

        // Assert
        topComment.Should().Contain(expectedSentence);
        topComment.Should().NotContain("is copied into the feature folder");
    }

    [Theory]
    [Trait("Requirement", "checklist-copy:FR-9")]
    [MemberData(nameof(ChecklistTemplatePaths))]
    public void ChecklistTemplates_TopComment_DoesNotContainFeatureIdPlaceholder(string relativePath)
    {
        // Act
        var topComment = ReadTopComment(relativePath);

        // Assert
        topComment.Should().NotContain("{{feature-id}}",
            "the copy replaces every placeholder, so the comment must describe it without writing it");
    }

    [Theory]
    [Trait("Requirement", "checklist-copy:FR-9")]
    [MemberData(nameof(ChecklistTemplatePaths))]
    public void ChecklistTemplates_TopComment_NamesNoSkill(string relativePath)
    {
        // Act
        var topComment = ReadTopComment(relativePath);

        // Assert
        topComment.Should().NotContain("shade-kit-", "the comment names the agent, not a skill");
    }

    [Theory]
    [Trait("Requirement", "checklist-copy:FR-5")]
    [MemberData(nameof(ChecklistTemplatePaths))]
    public void ChecklistTemplates_Heading_EndsWithFeatureIdPlaceholder(string relativePath)
    {
        // Act
        var firstLine = ReadContent(relativePath).Split('\n')[0];

        // Assert
        firstLine.Should().EndWith(": {{feature-id}}",
            "the copy gets the feature ID only where the template has the placeholder");
    }

    [Theory]
    [Trait("Requirement", "skill-checklist:FR-23")]
    [InlineData("checks/definition-of-ready.md", "DOR")]
    [InlineData("checks/definition-of-done.md", "DOD")]
    public void ChecklistTemplates_ItemIds_AreUniqueAndConsecutive(string relativePath, string prefix)
    {
        // Act
        var ids = ReadItems(relativePath).Select(item => item.Id).ToList();

        // Assert
        ids.Should().NotBeEmpty();
        ids.Should().Equal(Enumerable.Range(1, ids.Count).Select(number => $"{prefix}-{number:00}"),
            "the IDs are stable, so a new item gets the next number at the end of the table");
    }

    [Fact]
    [Trait("Requirement", "skill-checklist:FR-23")]
    public void DefinitionOfDone_RegressionTestItem_IsBugfixOnly()
    {
        // Act
        var bugfixItem = ReadItems("checks/definition-of-done.md")
            .Single(item => item.Criterion.StartsWith(BugfixMarker, StringComparison.Ordinal));

        // Assert
        bugfixItem.Id.Should().Be("DOD-10");
        bugfixItem.Criterion.Should().Contain("regression test exists")
            .And.Contain("seen failing for the diagnosed reason")
            .And.Contain("`verification.md`")
            .And.Contain("passes now");
    }

    [Fact]
    [Trait("Requirement", "skill-checklist:FR-23")]
    public void DefinitionOfReady_BugfixItem_RequiresReproductionRootCauseAndAffectedCode()
    {
        // Act
        var bugfixItem = ReadItems("checks/definition-of-ready.md")
            .Single(item => item.Criterion.StartsWith(BugfixMarker, StringComparison.Ordinal));

        // Assert
        bugfixItem.Id.Should().Be("DOR-10");
        bugfixItem.Criterion.Should().Contain("`diagnosis.md`")
            .And.Contain("reproduction")
            .And.Contain("root cause with file and line evidence")
            .And.Contain("affected code");
    }

    [Fact]
    [Trait("Requirement", "skill-review:FR-22")]
    public void ReviewTemplate_TopComment_HasNoSkeletonBanner()
    {
        // Act
        var topComment = ReadTopComment(ReviewTemplatePath);

        // Assert
        topComment.Should().NotContainEquivalentOf("Skeleton template",
            "the review template is final and carries the guidance for the reviewer and the team");
    }

    [Fact]
    [Trait("Requirement", "skill-review:FR-23")]
    public void ReviewTemplate_Finding_HasHeadingSeverityAndStatusLines()
    {
        // Act
        var reportLines = ReadReportBody(ReviewTemplatePath).Split('\n');
        var findingHeadingIndex = Array.FindIndex(reportLines,
            line => line.StartsWith("### {{ID}} – ", StringComparison.Ordinal));
        var severityLineIndex = Array.FindIndex(reportLines,
            line => line.StartsWith("- Severity: ", StringComparison.Ordinal));
        var statusLineIndex = Array.FindIndex(reportLines,
            line => line.StartsWith("- Status: ", StringComparison.Ordinal));

        // Assert
        findingHeadingIndex.Should().BeGreaterThanOrEqualTo(0, "every finding has a heading \"### <ID> – <title>\"");
        severityLineIndex.Should().BeGreaterThan(findingHeadingIndex, "the finding has a Severity line");
        statusLineIndex.Should().BeGreaterThan(findingHeadingIndex, "the finding has a Status line");
        reportLines[statusLineIndex].Should().Contain("open").And.Contain("not an issue: ");
    }

    [Theory]
    [Trait("Requirement", "skill-review:FR-23")]
    [MemberData(nameof(ReviewSeverityPrefixes))]
    public void ReviewTemplate_Severity_HasPrefixAndOverviewRow(string severity, string prefix)
    {
        // Act
        var content = ReadContent(ReviewTemplatePath);
        var overviewLines = ReadSectionLines(ReadReportBody(ReviewTemplatePath).Split('\n'), "## Overview");

        // Assert
        content.Should().Contain($"`{prefix}` {severity}",
            $"the template names the ID prefix {prefix} of the severity {severity}");
        overviewLines.Should().ContainSingle(line => line.StartsWith($"| {severity} |", StringComparison.Ordinal),
            $"the Overview table has one row for {severity}");
    }

    [Theory]
    [Trait("Requirement", "skill-review:FR-24")]
    [InlineData("Critical")]
    [InlineData("Major")]
    [InlineData("Minor")]
    [InlineData("Suggestion")]
    [InlineData("Nitpick")]
    public void ReviewTemplate_Rubric_DefinesEverySeverity(string severity)
    {
        // Act
        var topComment = ReadTopComment(ReviewTemplatePath);
        var rubricStart = topComment.IndexOf("Severity rubric:", StringComparison.Ordinal);
        var definition = Regex.Match(topComment, $@"^- {severity}: \S.{{19,}}$", RegexOptions.Multiline);

        // Assert
        rubricStart.Should().BeGreaterThanOrEqualTo(0, "the guidance comment has a severity rubric");
        definition.Success.Should().BeTrue($"the rubric has a line \"- {severity}: <meaning>\"");
        definition.Index.Should().BeGreaterThan(rubricStart, "the definition stands in the rubric");
    }

    [Theory]
    [Trait("Requirement", "skill-research:FR-21")]
    [InlineData("gaps", "G")]
    [InlineData("security", "SEC")]
    public void ResearchTemplate_Guidance_NamesPrefixOfEveryFocus(string focus, string prefix)
    {
        // Act
        var topComment = ReadTopComment(ResearchTemplatePath);

        // Assert
        topComment.Should().Contain($"`{prefix}` for `{focus}`",
            $"the guidance names the ID prefix {prefix} of the research focus {focus}");
    }

    [Fact]
    [Trait("Requirement", "skill-research:FR-21")]
    public void ResearchTemplate_Guidance_NamesLastIdLineAndShowsItInTheExample()
    {
        // Act
        var topComment = ReadTopComment(ResearchTemplatePath);

        // Assert
        topComment.Should().Contain("`Last ID: <ID>`", "the guidance names the line that keeps the highest ID of a section");
        topComment.Should().MatchRegex(@"(?m)^Last ID: G-\d+$", "the example section ends with its Last ID line");
    }

    [Fact]
    [Trait("Requirement", "skill-research:FR-21")]
    public void ResearchTemplate_Guidance_NamesSkippedLineOfAFocusWithASection()
    {
        // Act
        var topComment = ReadTopComment(ResearchTemplatePath);

        // Assert
        topComment.Should().Contain("\"Skipped <date>: <reason>. By: <git user>.\"",
            "the guidance names the line a skipped focus with a section gets");
        topComment.Should().Contain("with or without findings",
            "every section of a skipped focus stays, so its Last ID line is never lost");
        topComment.Should().Contain("replaces an earlier Skipped line",
            "a section keeps only the latest skip, as it keeps only the latest run");
    }

    [Fact]
    [Trait("Requirement", "skill-refine:FR-23")]
    public void ResearchTemplate_Guidance_NamesRefineDecisionsSectionAndRqPrefix()
    {
        // Act
        var topComment = ReadTopComment(ResearchTemplatePath);

        // Assert
        topComment.Should().Contain("\"refine / decisions\"", "the guidance names the section the refine step owns");
        topComment.Should().Contain("prefix `RQ`", "the guidance names the ID prefix of topics raised in the interview");
        topComment.Should().Contain("(origin: proposal | alternative | own; <git user>, <date>)",
            "the guidance names the line shape of a decision, so that Create Spec can read it");
        topComment.Should().MatchRegex(@"(?m)^## refine / decisions$", "the guidance shows the refine section");
        topComment.Should().MatchRegex(@"(?m)^Last ID: RQ-\d+$", "the refine example ends with its Last ID line");
    }

    [Fact]
    [Trait("Requirement", "skill-refine:FR-23")]
    public void ResearchTemplate_Guidance_NamesDecidedAndDismissedNotesAndCarriesBoth()
    {
        // Act
        var topComment = ReadTopComment(ResearchTemplatePath);

        // Assert
        topComment.Should().Contain("\"Decided: see refine / decisions.\"",
            "the guidance names the note of a decided finding");
        topComment.Should().Contain("\"Dismissed: <reason>.\"", "the guidance names the note of a dismissed finding");
        topComment.Should().Contain("carries a finding with either note",
            "a later research run keeps decided and dismissed findings with their notes");
    }

    [Fact]
    [Trait("Requirement", "skill-refine:FR-24")]
    public void SpecTemplate_DecisionsComment_NamesRefineSectionOfResearch()
    {
        // Act
        var lines = ReadContent(SpecTemplatePath).Split('\n');
        var decisionsSection = string.Join('\n', ReadSectionLines(lines, "## Decisions"));

        // Assert
        decisionsSection.Should().Contain("research.md, section \"refine / decisions\"",
            "the comment names where Refine records its decisions");
        decisionsSection.Should().Contain("Create Spec takes them over",
            "the comment says that Create Spec carries the decisions into spec.md");
    }

    [Fact]
    [Trait("Requirement", "skill-refine:FR-8")]
    public void SpecTemplate_OpenQuestionsComment_NamesFromMarkOfARefineTopic()
    {
        // Act
        var lines = ReadContent(SpecTemplatePath).Split('\n');
        var openQuestionsSection = string.Join('\n', ReadSectionLines(lines, "## Open questions"));

        // Assert
        openQuestionsSection.Should().Contain("(from <ID>)",
            "a question taken over from an open refine topic names its source, so that Refine asks it only once");
    }

    [Fact]
    [Trait("Requirement", "skill-create-spec:FR-27")]
    public void SpecTemplate_DecisionsComment_NamesTopicIdLineShapeOfARefineDecision()
    {
        // Act
        var lines = ReadContent(SpecTemplatePath).Split('\n');
        var decisionsSection = string.Join('\n', ReadSectionLines(lines, "## Decisions"));

        // Assert
        decisionsSection.Should().Contain("keeps its topic ID",
            "a decision taken over from Refine keeps the ID of research.md, so that it leads back to its source");
        decisionsSection.Should().Contain("- **G-1** (REQ-001)",
            "the comment shows the line of a decision on a finding, with the requirements it affects");
        decisionsSection.Should().Contain("one line per ID",
            "a rerun of Create Spec replaces a decision line instead of adding it again");
    }

    [Fact]
    [Trait("Requirement", "skill-create-spec:FR-27")]
    public void SpecTemplate_RequirementsComment_NamesAssumptionForAChosenPriority()
    {
        // Act
        var lines = ReadContent(SpecTemplatePath).Split('\n');
        var requirementsSection = string.Join('\n', ReadSectionLines(lines, "## Requirements"));

        // Assert
        requirementsSection.Should().Contain("add an assumption (A-nnn, unconfirmed) that names the chosen priority",
            "a priority the request does not state is a choice that a human confirms before the gate (DOR-07)");
    }

    [Fact]
    [Trait("Requirement", "skill-refine:FR-8")]
    public void ResearchTemplate_Guidance_NamesFromMarkOfAQuestionInSpec()
    {
        // Act
        var topComment = ReadTopComment(ResearchTemplatePath);

        // Assert
        topComment.Should().Contain("(from <ID>)",
            "the guidance says that a question of spec.md with a from mark and its source are one topic");
    }

    [Fact]
    [Trait("Requirement", "skill-diagnose-bug:FR-26")]
    public void DefinitionOfReady_BugfixItem_AllowsSuspectedCauseAcceptedByHuman()
    {
        // Act
        var bugfixItem = ReadItems("checks/definition-of-ready.md")
            .Single(item => item.Criterion.StartsWith(BugfixMarker, StringComparison.Ordinal));

        // Assert
        bugfixItem.Criterion.Should().Contain("or a suspected cause that a human accepted as an assumption",
            "a cause the human accepted without proof must not end at the gate");
    }

    [Fact]
    [Trait("Requirement", "skill-diagnose-bug:FR-25")]
    public void DiagnosisTemplate_TopComment_HasNoSkeletonBanner()
    {
        // Act
        var topComment = ReadTopComment(DiagnosisTemplatePath);

        // Assert
        topComment.Should().NotContainEquivalentOf("Skeleton template", "the diagnosis template is final");
    }

    [Fact]
    [Trait("Requirement", "skill-diagnose-bug:FR-25")]
    public void DiagnosisTemplate_Headings_AreTheFixedSectionsInOrder()
    {
        // Act
        var headings = ReadReportBody(DiagnosisTemplatePath).Split('\n')
            .Where(line => line.StartsWith("##", StringComparison.Ordinal))
            .ToList();

        // Assert
        headings.Should().Equal(DiagnosisHeadings);
    }

    [Theory]
    [Trait("Requirement", "skill-diagnose-bug:FR-25")]
    [InlineData("## Reproduction", 2)]
    [InlineData("## Observed and expected behaviour", 2)]
    [InlineData("## Root cause", 1)]
    [InlineData("## Affected code", 1)]
    public void DiagnosisTemplate_SectionCreateSpecNeeds_HoldsPlaceholderForEveryPart(string heading,
        int expectedCount)
    {
        // Act
        var lines = ReadReportBody(DiagnosisTemplatePath).Split('\n');
        var section = string.Join('\n', ReadSectionLines(lines, heading));

        // Assert
        Regex.Count(section, @"\{\{[^}]+\}\}").Should().Be(expectedCount,
            "a part that is not proven keeps its placeholder, and Create Spec stops on it");
    }

    [Theory]
    [Trait("Requirement", "skill-diagnose-bug:FR-27")]
    [InlineData("## Open questions")]
    [InlineData("## Decisions")]
    public void SpecTemplate_Comment_NamesDecisionsOfDiagnosis(string heading)
    {
        // Act
        var lines = ReadContent(SpecTemplatePath).Split('\n');
        var section = string.Join('\n', ReadSectionLines(lines, heading));

        // Assert
        section.Should().Contain("diagnosis.md").And.Contain("DQ-n",
            "in a bug fix the open topics and decisions come from Diagnose Bug");
    }

    [Fact]
    [Trait("Requirement", "skill-diagnose-bug:FR-25")]
    public void DiagnosisTemplate_Guidance_NamesDecisionLineAndDqPrefix()
    {
        // Act
        var topComment = ReadTopComment(DiagnosisTemplatePath);

        // Assert
        topComment.Should().Contain("prefix `DQ`", "the guidance names the ID prefix of topics raised in the diagnosis");
        topComment.Should().MatchRegex(
            @"(?m)^- \*\*Q-001\*\* .+ → .+ \(origin: proposal; [^;]+, \d{4}-\d{2}-\d{2}\)$",
            "the example shows the line shape of a decision, so that Create Spec can read it");
        topComment.Should().MatchRegex(@"(?m)^Last ID: DQ-\d+$", "the example ends with its Last ID line");
    }

    [Theory]
    [Trait("Requirement", "skill-diagnose-bug:FR-25")]
    [InlineData("### Attempts")]
    [InlineData("### Suspected cause")]
    [InlineData("Suspected cause, accepted as an assumption (DQ-n)")]
    public void DiagnosisTemplate_Guidance_NamesFormOfAnUnprovenPart(string form)
    {
        // Act
        var topComment = ReadTopComment(DiagnosisTemplatePath);

        // Assert
        topComment.Should().Contain(form, "a stopped diagnosis is recorded in a form the next run can read");
    }

    [Fact]
    [Trait("Requirement", "skill-plan:FR-28")]
    public void PlanTemplate_Headings_AreTheFixedSectionsInOrder()
    {
        // Act
        var headings = ReadContent(PlanTemplatePath).Split('\n')
            .Where(line => line.StartsWith("## ", StringComparison.Ordinal))
            .ToList();

        // Assert
        headings.Should().Equal(PlanHeadings);
    }

    [Fact]
    [Trait("Requirement", "skill-plan:FR-28")]
    public void PlanTemplate_CodeBaseAnalysis_AsksForASourcePerFinding()
    {
        // Act
        var section = ReadPlanSection("## Code-base analysis");

        // Assert
        section.Should().Contain("(source: {{path:line | URL}})", "every finding names where it can be looked up");
        section.Should().Contain("unverified", "a finding without a source is marked instead of stated as a fact");
    }

    [Fact]
    [Trait("Requirement", "skill-plan:FR-28")]
    public void PlanTemplate_QualityCommandsTable_HasSourceAndBaselineColumns()
    {
        // Act
        var section = ReadPlanSection("## Test strategy");

        // Assert
        section.Should().Contain("| Check | Command | Source | Baseline |",
            "Implement must see which command was already red before the first change");

        foreach (var check in new[] { "Build", "Test", "Lint", "Coverage" })
        {
            section.Should().MatchRegex($@"(?m)^\| {check} \| `\{{\{{[^}}]+\}}\}}` \| \{{\{{[^}}]+\}}\}} \| \{{\{{[^}}]+\}}\}} \|$");
        }
    }

    [Fact]
    [Trait("Requirement", "skill-plan:FR-28")]
    public void PlanTemplate_DesignDecision_NamesWhoDecided()
    {
        // Act
        var section = ReadPlanSection("## Design decisions");

        // Assert
        section.Should().Contain("- Decided by: {{git user, yyyy-mm-dd | agent}}",
            "the human sees at the plan approval what the agent decided alone");
    }

    [Fact]
    [Trait("Requirement", "skill-plan:FR-28")]
    public void PlanTemplate_Guidance_NamesFixOptionDecisionInBugfix()
    {
        // Act
        var topComment = ReadTopComment(PlanTemplatePath);

        // Assert
        topComment.Should().Contain("Design decisions (D-001 is the choice among the fix options of diagnosis.md)",
            "the choice of the fix option is a design decision and names who made it");
    }

    [Fact]
    [Trait("Requirement", "skill-plan:FR-20")]
    public void PlanTemplate_TasksComment_AllowsManualCheckWithoutAnAutomatedRegressionTest()
    {
        // Act
        var section = ReadPlanSection("## Tasks");

        // Assert
        section.Should().Contain("When no automated test is possible, T-001 is the reproduction as a manual check",
            "the Definition of Done accepts the same (DOD-10)");
    }

    [Fact]
    [Trait("Requirement", "skill-plan:FR-28")]
    public void PlanTemplate_TasksComment_KeepsFinishedTasksWhenThePlanChanges()
    {
        // Act
        var section = ReadPlanSection("## Tasks");

        // Assert
        section.Should().Contain("a finished task stays as it is, and changed work becomes a new task",
            "a changed plan keeps the record of what was already done");
    }

    [Fact]
    [Trait("Requirement", "skill-plan:FR-29")]
    public void DefinitionOfDone_CoverageItem_AllowsApprovedNotApplicableWithoutThreshold()
    {
        // Act
        var coverageItem = ReadItems("checks/definition-of-done.md").Single(item => item.Id == "DOD-02");

        // Assert
        coverageItem.Criterion.Should().Contain("Without a threshold, it also passes when the approved `plan.md` says "
            + "`n/a` with a reason for the coverage command",
            "a repository without a coverage tool must not end at the last gate");
    }

    [Theory]
    [Trait("Requirement", "skill-plan:FR-29")]
    [InlineData("DOD-01", "A check that the approved `plan.md` marks `n/a` with a reason counts as passed.")]
    [InlineData("DOD-10", "When the approved `plan.md` says why no automated test is possible")]
    public void DefinitionOfDone_Item_AllowsWhatAnApprovedPlanAllows(string id, string allowance)
    {
        // Act
        var item = ReadItems("checks/definition-of-done.md").Single(candidate => candidate.Id == id);

        // Assert
        item.Criterion.Should().Contain(allowance, "a state the human approved with the plan must not end at the last gate");
    }

    [Fact]
    [Trait("Requirement", "skill-implement:FR-40")]
    public void VerificationTemplate_TopComment_HasNoSkeletonBanner()
    {
        // Act
        var topComment = ReadTopComment(VerificationTemplatePath);

        // Assert
        topComment.Should().NotContainEquivalentOf("Skeleton template",
            "the verification template is final and carries the guidance for the agent and the team");
    }

    [Fact]
    [Trait("Requirement", "skill-implement:FR-40")]
    public void VerificationTemplate_Headings_AreTheFixedSectionsInOrder()
    {
        // Act
        var headings = RemoveComments(ReadContent(VerificationTemplatePath)).Split('\n')
            .Where(line => line.StartsWith("## ", StringComparison.Ordinal))
            .ToList();

        // Assert
        headings.Should().Equal(VerificationHeadings);
    }

    [Fact]
    [Trait("Requirement", "skill-implement:FR-40")]
    public void VerificationTemplate_CommandsTable_HasBaselineColumn()
    {
        // Act
        var topComment = ReadTopComment(VerificationTemplatePath);
        var section = ReadVerificationSection("## Commands");

        // Assert
        section.Should().Contain("| Check | Command | Baseline | Result |",
            "the result of a check is read against its baseline from plan.md");

        foreach (var check in new[] { "Build", "Test", "Lint", "Coverage" })
        {
            section.Should().MatchRegex($@"(?m)^\| {check} \| `\{{\{{[^}}]+\}}\}}` \| \{{\{{[^}}]+\}}\}} \| \{{\{{[^}}]+\}}\}} \|$");
        }

        topComment.Should().Contain("Baseline").And.Contain("\"passed\"")
            .And.Contain("\"red, as in baseline: <names>\"")
            .And.Contain("\"n/a (approved plan: <reason>)\"",
                "the guidance names the result forms, so that an old failure is told apart from a new one");
    }

    [Fact]
    [Trait("Requirement", "skill-implement:FR-40")]
    public void VerificationTemplate_Guidance_NamesNotRunAndTaskNotDoneResults()
    {
        // Act
        var topComment = ReadTopComment(VerificationTemplatePath);

        // Assert
        topComment.Should().Contain("\"not run: <reason>\"",
            "a command that may not run here is no regression and is visible before Done (DOD-01)");
        topComment.Should().Contain("\"red, task not done: <T-nnn> (<names>)\"",
            "the red regression test of a fix that is not done is no regression");
        topComment.Should().Contain("joined with \"; \"",
            "every failure is judged on its own, so one row can hold several forms");
        topComment.Should().Contain("\"not proven: <T-nnn> not done\"",
            "a criterion whose task is not done has no passing test (DOD-03)");
    }

    [Fact]
    [Trait("Requirement", "skill-implement:FR-40")]
    public void VerificationTemplate_Guidance_NamesModeReportAndBlockingOfARound()
    {
        // Act
        var topComment = ReadTopComment(VerificationTemplatePath);

        // Assert
        topComment.Should().Contain("main agent | subagent per task", "the round entry records who built the code");
        topComment.Should().Contain("simplify result", "the round entry records what the simplification changed");
        topComment.Should().Contain("reviews/review-<n>.md", "the round entry names the report of its review");
        topComment.Should().Contain("Blocking:", "the round entry records whether the review blocks");
    }

    [Fact]
    [Trait("Requirement", "skill-implement:FR-40")]
    public void VerificationTemplate_Guidance_NamesCoverageSourceAndThreshold()
    {
        // Act
        var topComment = ReadTopComment(VerificationTemplatePath);

        // Assert
        topComment.Should().Contain("output | report file <path>", "the value names where it was read");
        topComment.Should().Contain("coverageThreshold").And.Contain("\"reaches\"").And.Contain("\"does not reach\"",
            "the Definition of Done reads the comparison with the threshold (DOD-02)");
        topComment.Should().Contain("\"not measured: <reason>\"", "a missing value is visible before Done");
    }

    [Fact]
    [Trait("Requirement", "skill-implement:FR-40")]
    public void VerificationTemplate_Guidance_NamesWhoLeftAFailingCheck()
    {
        // Act
        var topComment = ReadTopComment(VerificationTemplatePath);

        // Assert
        topComment.Should().Contain("\"red, as in baseline: <names> (left by <git user>, <yyyy-mm-dd>)\"",
            "the file says who left a failure of the baseline");
        topComment.Should().Contain("\"does not reach (left by <git user>, <yyyy-mm-dd>)\"",
            "the file says who left a coverage below the threshold");
        topComment.Should().Contain("DOD-01 still fails").And.Contain("DOD-02 still fails",
            "the note is a record and no approval");
    }

    [Fact]
    [Trait("Requirement", "skill-implement:FR-40")]
    public void VerificationTemplate_Guidance_NamesRegressionTestBeforeAndAfter()
    {
        // Act
        var topComment = ReadTopComment(VerificationTemplatePath);

        // Assert
        topComment.Should().Contain("Before the first production change").And.Contain("diagnosed reason",
            "the failing run before the fix proves the test (DOD-10)");
        topComment.Should().Contain("After the fix", "the passing run after the fix is recorded too (DOD-10)");
        topComment.Should().Contain("T-001 is a manual check").And.Contain("both manual results",
            "a manual check of the reproduction takes the place of the test (DOD-10)");
    }

    [Fact]
    [Trait("Requirement", "skill-implement:FR-40")]
    public void VerificationTemplate_Guidance_SaysAgentNeverChecksManualItems()
    {
        // Act
        var topComment = ReadTopComment(VerificationTemplatePath);
        var section = ReadVerificationSection("## Manual check items");

        // Assert
        topComment.Should().Contain("The agent never checks a manual check item",
            "only a human checks them off at Done (DOD-09)");
        section.Should().Contain("- [ ] {{AC-nnn.n}} {{what the human checks}}",
            "every manual criterion starts as an unchecked item");
    }

    [Fact]
    [Trait("Requirement", "skill-done:FR-27")]
    public void ReportTemplate_TopComment_HasNoSkeletonBanner()
    {
        // Act
        var topComment = ReadTopComment(ReportTemplatePath);

        // Assert
        topComment.Should().NotContainEquivalentOf("Skeleton template",
            "the report template is final and carries the guidance for the agent and the team");
    }

    [Fact]
    [Trait("Requirement", "skill-done:FR-27")]
    public void ReportTemplate_Headings_AreTheFixedSectionsInOrder()
    {
        // Act
        var headings = RemoveComments(ReadContent(ReportTemplatePath)).Split('\n')
            .Where(line => line.StartsWith("## ", StringComparison.Ordinal))
            .ToList();

        // Assert
        headings.Should().Equal(ReportHeadings);
    }

    [Fact]
    [Trait("Requirement", "skill-done:FR-18")]
    [Trait("Requirement", "skill-done:FR-27")]
    public void ReportTemplate_SummarySection_NamesAMissingLastPieceInsteadOfAUsableFeature()
    {
        // Act
        var section = ReadReportTemplateSection("## Summary");

        // Assert
        section.Should().Contain("It says what was built.").And.Contain(
            "When a source says that the last piece for the users is missing", "a built part is not yet a usable feature");
        section.Should().Contain("name that piece and do not say that users can do it");
    }

    [Fact]
    [Trait("Requirement", "skill-done:FR-27")]
    public void ReportTemplate_RegressionTestSection_SaysNotApplicableInFeature()
    {
        // Act
        var section = ReadReportTemplateSection("## Regression test");

        // Assert
        section.Should().Contain("\"n/a in feature\"",
            "the section stays in every profile, and a feature has no regression test");
        section.Should().Contain("diagnosis.md", "the root cause of a bugfix comes from the diagnosis");

        RemoveComments(section).Should().Contain("- Root cause: {{")
            .And.Contain("- Before the fix – {{")
            .And.Contain("- After the fix – {{", "the two runs together prove the fix (DOD-10)");
    }

    [Fact]
    [Trait("Requirement", "skill-done:FR-18")]
    [Trait("Requirement", "skill-done:FR-27")]
    public void ReportTemplate_ManualResults_SayOnlyWhatTheBoxSays()
    {
        // Act
        var rule = ReadReportTemplateSection("## Requirements and tests").Split('\n')
            .Single(line => line.StartsWith("Result: ", StringComparison.Ordinal));
        var marked = ReadReportTemplateSection("## Review");

        // Assert
        rule.Should().Contain("\"checked off\" or \"not checked off\", as its box says");
        ReadContent(ReportTemplatePath).Should().NotContain("checked off by",
            "the file does not record who checked an item off");
        marked.Should().Contain("(\"Reported before\") counts with its status there");
        ReadReportTemplateSection("## Manual checks").Should().Contain(
            "Every item with its box exactly as it stands there; never check a box here",
            "only a human checks off a manual item (DOD-09)");
    }

    [Fact]
    [Trait("Requirement", "skill-done:FR-18")]
    [Trait("Requirement", "skill-done:FR-27")]
    public void ReportTemplate_ReviewSection_TakesMarkedFindingsFromAllReports()
    {
        // Act
        var section = ReadReportTemplateSection("## Review");

        // Assert
        section.Should().Contain("Marked as \"not an issue\": every finding with this status in any review report",
            "a later report does not repeat a finding that a human marked");
        RemoveComments(section).Should().Contain("- **{{ID}}** {{title}} (`reviews/review-{{n}}.md`) – not an issue: {{reason}}",
            "the ID alone is not unique across the reports");
    }

    [Fact]
    [Trait("Requirement", "skill-done:FR-27")]
    public void ReportTemplate_OpenPointsSection_NamesNotDoneTasksOpenFindingsAndWhatUsersLack()
    {
        // Act
        var section = ReadReportTemplateSection("## Open points");

        // Assert
        section.Should().Contain("Every task of plan.md that is marked \"Not done\"",
            "a reader of the report alone must see what was not built");
        section.Should().Contain("the acceptance criteria it leaves open",
            "a reason alone does not say what the user of the feature misses");
        section.Should().Contain("Every open finding of the newest review report",
            "findings below Critical do not block Done and would be forgotten otherwise");
        section.Should().Contain("What users still lack before they get the feature: every entry under \"Migration and rollout\" "
                                 + "and \"Risks\" of plan.md that says so", "a closed feature is not always one that users can "
                                                                           + "reach");
        section.Should().Contain("with its source. Not every risk belongs here.");
        section.Should().Contain("\"None.\" only when none of the three kinds exists",
            "the section stays when nothing is open, and \"None.\" must not hide a missing last piece");
        RemoveComments(section).Should().Contain("- {{what users still lack}} – missing for the users (`plan.md`, ");
    }

    [Fact]
    [Trait("Requirement", "skill-done:FR-19")]
    [Trait("Requirement", "skill-done:FR-27")]
    public void ReportTemplate_ApprovalsSection_MarksEntriesWithoutGitUser()
    {
        // Act
        var section = ReadReportTemplateSection("## Approvals");
        var sectionWithoutComments = RemoveComments(section);

        // Assert
        sectionWithoutComments.Should().Contain("| What | Who | When |");
        sectionWithoutComments.Should().Contain("not recorded (git user not set)",
            "an approval whose history entry has no user is marked and not guessed");
        sectionWithoutComments.Should().Contain("{{n}} of {{m}} approvals have no name",
            "the sentence below the table says how many approvals nobody can be named for");
        ReadCommentRule(section, "Who").Should().Contain("the name in \"by\"")
            .And.Contain("When \"by\" is null, write \"not recorded (git user not set)\"",
                "without this rule an agent does not know when the marking applies")
            .And.Contain("Never guess a name");
    }

    [Fact]
    [Trait("Requirement", "skill-checklist:FR-23")]
    public void DefinitionOfDone_QualityBarItem_AcceptsAMarkFromAnyReviewReport()
    {
        // Act
        var item = ReadItems("checks/definition-of-done.md").Single(candidate => candidate.Id == "DOD-06");

        // Assert
        item.Criterion.Should().Contain("finding marked `not an issue` in any review report, unless a later report raises it "
                                        + "again as open", "a later report does not repeat a finding that a human marked");
    }

    private static string ReadReportTemplateSection(string heading)
    {
        return string.Join('\n', ReadSectionLines(ReadContent(ReportTemplatePath).Split('\n'), heading));
    }

    // One rule of a guidance comment: the line that starts with its name and a colon.
    private static string ReadCommentRule(string section, string name)
    {
        return section.Split('\n').Single(line => line.StartsWith(name + ": ", StringComparison.Ordinal));
    }

    private static string ReadVerificationSection(string heading)
    {
        return string.Join('\n', ReadSectionLines(ReadContent(VerificationTemplatePath).Split('\n'), heading));
    }

    private static string RemoveComments(string content)
    {
        return Regex.Replace(content, "<!--.*?-->", string.Empty, RegexOptions.Singleline);
    }

    private static string ReadPlanSection(string heading)
    {
        return string.Join('\n', ReadSectionLines(ReadContent(PlanTemplatePath).Split('\n'), heading));
    }

    private static List<(string Id, string Criterion)> ReadItems(string relativePath)
    {
        return ReadContent(relativePath).Split('\n')
            .Where(line => line.StartsWith("| DO", StringComparison.Ordinal))
            .Select(line => line.Split('|', StringSplitOptions.TrimEntries))
            .Select(cells => (cells[1], cells[2]))
            .ToList();
    }

    private static string ReadContent(string relativePath)
    {
        var template = new EmbeddedTemplateSource().GetTemplates()
            .Single(template => template.RelativePath == relativePath);

        return Encoding.UTF8.GetString(template.Content.Span);
    }

    private static string ReadTopComment(string relativePath)
    {
        var content = ReadContent(relativePath);

        var start = content.IndexOf("<!--", StringComparison.Ordinal);
        var end = content.IndexOf("-->", start + 1, StringComparison.Ordinal);
        start.Should().BeGreaterThanOrEqualTo(0, $"{relativePath} starts with a guidance comment");
        end.Should().BeGreaterThan(start, $"the first comment of {relativePath} is closed");

        return content[start..end];
    }

    private static string ReadReportBody(string relativePath)
    {
        var content = ReadContent(relativePath);
        var end = content.IndexOf("-->", StringComparison.Ordinal);
        end.Should().BeGreaterThanOrEqualTo(0, $"{relativePath} starts with a closed guidance comment");

        return content[(end + "-->".Length)..];
    }

    private static List<string> ReadSectionLines(string[] lines, string heading)
    {
        return lines
            .SkipWhile(line => line != heading)
            .Skip(1)
            .TakeWhile(line => !line.StartsWith("## ", StringComparison.Ordinal))
            .ToList();
    }
}
