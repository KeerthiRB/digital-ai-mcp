using DigitalAi.Agility.Mcp.Core.Services;
using McpHttpServer.Attributes;

namespace DigitalAi.Agility.Mcp.Http.Handlers;

/// <summary>
/// MCP Prompt templates for Digital.ai Agility Scrum workflows over Streamable HTTP.
/// </summary>
[McpHandler]
public sealed class AgilityPromptHandlers
{
    [McpPrompt("sprint_standup_summary", "Generates a Daily Scrum standup summary prompt for an Agility sprint/timebox.", Title = "Sprint Standup Summary")]
    public string SprintStandupSummary(
        [McpArgument("Sprint/Timebox OID (e.g., 'Timebox:1042') or Sprint Name")] string timebox,
        [McpArgument("Optional Scrum Team OID or Team Name")] string? team = null)
        => AgilityPrompts.SprintStandupSummary(timebox, team);

    [McpPrompt("sprint_planning_assistant", "Generates a sprint planning prompt to select and size backlog items for an upcoming sprint.", Title = "Sprint Planning Assistant")]
    public string SprintPlanningAssistant(
        [McpArgument("Project/Scope OID or Project Name")] string scope,
        [McpArgument("Optional Scrum Team OID or Team Name")] string? team = null,
        [McpArgument("Optional target sprint story points capacity")] int? targetPoints = null)
        => AgilityPrompts.SprintPlanningAssistant(scope, team, targetPoints);

    [McpPrompt("defect_triage", "Generates a Scrum defect triage prompt for prioritizing and assigning open defects.", Title = "Defect Triage")]
    public string DefectTriage(
        [McpArgument("Project/Scope OID or Project Name")] string scope,
        [McpArgument("Optional Scrum Team OID or Team Name")] string? team = null)
        => AgilityPrompts.DefectTriage(scope, team);

    [McpPrompt("story_refinement", "Generates a backlog refinement review prompt for a specific Digital.ai Agility Story.", Title = "Story Refinement")]
    public string StoryRefinement(
        [McpArgument("Story OID (e.g., 'Story:1207') or Story Number (e.g., 'B-01001')")] string storyOidOrNumber)
        => AgilityPrompts.StoryRefinement(storyOidOrNumber);
}
