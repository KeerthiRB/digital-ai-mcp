using DigitalAi.Agility.Mcp.Core.Services;
using MCPServer.Attributes;

namespace DigitalAi.Agility.Mcp.Stdio.Features;

/// <summary>
/// MCP Prompt templates for Digital.ai Agility Scrum workflows over STDIO.
/// </summary>
public static class AgilityPromptHandlers
{
    [McpPrompt("sprint_standup_summary", "Generates a Daily Scrum standup summary prompt for an Agility sprint/timebox.")]
    public static string SprintStandupSummary(
        [McpParameter("Sprint/Timebox OID (e.g., 'Timebox:1042') or Sprint Name")] string timebox,
        [McpParameter("Optional Scrum Team OID or Team Name", required: false)] string? team = null)
        => AgilityPrompts.SprintStandupSummary(timebox, team);

    [McpPrompt("sprint_planning_assistant", "Generates a sprint planning prompt to select and size backlog items for an upcoming sprint.")]
    public static string SprintPlanningAssistant(
        [McpParameter("Project/Scope OID or Project Name")] string scope,
        [McpParameter("Optional Scrum Team OID or Team Name", required: false)] string? team = null,
        [McpParameter("Optional target sprint story points capacity", required: false)] int? targetPoints = null)
        => AgilityPrompts.SprintPlanningAssistant(scope, team, targetPoints);

    [McpPrompt("defect_triage", "Generates a Scrum defect triage prompt for prioritizing and assigning open defects.")]
    public static string DefectTriage(
        [McpParameter("Project/Scope OID or Project Name")] string scope,
        [McpParameter("Optional Scrum Team OID or Team Name", required: false)] string? team = null)
        => AgilityPrompts.DefectTriage(scope, team);

    [McpPrompt("story_refinement", "Generates a backlog refinement review prompt for a specific Digital.ai Agility Story.")]
    public static string StoryRefinement(
        [McpParameter("Story OID (e.g., 'Story:1207') or Story Number (e.g., 'B-01001')")] string storyOidOrNumber)
        => AgilityPrompts.StoryRefinement(storyOidOrNumber);
}
