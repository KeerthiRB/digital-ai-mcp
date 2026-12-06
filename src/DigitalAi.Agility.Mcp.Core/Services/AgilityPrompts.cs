namespace DigitalAi.Agility.Mcp.Core.Services;

/// <summary>
/// Shared MCP prompt templates for Scrum workflows on Digital.ai Agility.
/// </summary>
public static class AgilityPrompts
{
    public static string SprintStandupSummary(string timebox, string? team = null)
    {
        var teamScope = string.IsNullOrWhiteSpace(team) ? "all teams in the sprint" : $"team '{team.Trim()}'";
        return $"""
            Prepare a concise Daily Scrum Standup summary for sprint '{timebox.Trim()}' ({teamScope}) using the Digital.ai Agility MCP tools:
            1. Call `agility_get_sprint_backlog` with `timebox="{timebox.Trim()}"`{(string.IsNullOrWhiteSpace(team) ? "" : $" and `team=\"{team.Trim()}\"`")}.
            2. Call `agility_list_tasks` with `timebox="{timebox.Trim()}"` to check remaining task ToDo hours and ownership.
            3. Summarize:
               - Sprint progress (total items, total Estimate points, total remaining ToDo hours, status breakdown).
               - Items currently In Progress and their owners.
               - Potential risks: unassigned items, high-priority open defects, or stories with large remaining ToDo.
               - Recently completed items.
            Keep the report structured with bullet points and include each work item's Number (e.g., B-01234 / D-00456).
            """;
    }

    public static string SprintPlanningAssistant(string scope, string? team = null, int? targetPoints = null)
    {
        var capacityLine = targetPoints.HasValue
            ? $"Target sprint velocity / capacity: {targetPoints.Value} story points."
            : "Estimate reasonable sprint commitment based on priority and story sizes.";

        return $"""
            Help plan the upcoming Scrum sprint for project/scope '{scope.Trim()}'{(string.IsNullOrWhiteSpace(team) ? "" : $" and team '{team.Trim()}'")} using the Digital.ai Agility MCP tools:
            1. Call `agility_list_sprints` (state="Future" and state="Active") to identify the upcoming Timebox OID and dates.
            2. Call `agility_search_stories` and `agility_search_defects` filtered by `scope="{scope.Trim()}"`{(string.IsNullOrWhiteSpace(team) ? "" : $" and `team=\"{team.Trim()}\"`")} to inspect unscheduled active backlog items.
            3. {capacityLine}
            4. Recommend a prioritized sprint candidate list, call out any unestimated stories or missing owners, and ask for confirmation before running any write/assignment tool (`agility_update_asset` or `agility_bulk_assets`).
            """;
    }

    public static string DefectTriage(string scope, string? team = null)
    {
        return $"""
            Perform a Scrum defect triage for project/scope '{scope.Trim()}'{(string.IsNullOrWhiteSpace(team) ? "" : $" and team '{team.Trim()}'")} using Digital.ai Agility MCP tools:
            1. Call `agility_search_defects` with `scope="{scope.Trim()}"`{(string.IsNullOrWhiteSpace(team) ? "" : $", `team=\"{team.Trim()}\"`")}, `includeClosed=false`.
            2. Group open defects by Priority, Status, and whether they are assigned to a Sprint (`Timebox.Name`) and Owner (`Owners.Name`).
            3. Highlight unscheduled high-priority defects and defects without owners.
            4. Propose concrete triage recommendations (assign owner, set priority, schedule into current/next sprint, or close duplicates). Wait for user approval before executing any updates.
            """;
    }

    public static string StoryRefinement(string storyOidOrNumber)
    {
        return $"""
            Conduct a backlog refinement review for Digital.ai Agility story '{storyOidOrNumber.Trim()}':
            1. Call `agility_get_asset` with `assetOidOrNumber="{storyOidOrNumber.Trim()}"` and `assetType="Story"`.
            2. Call `agility_list_tasks` with `parentOidOrNumber="{storyOidOrNumber.Trim()}"` to inspect existing sub-tasks.
            3. Optionally check `agility_get_asset_history` if the story has an OID to understand recent scope/estimate changes.
            4. Evaluate Definition of Ready: clarity of description, estimate present, acceptance criteria, dependencies, and task breakdown.
            5. Suggest concrete improvements and candidate sub-tasks (ready to create via `agility_create_task` once approved).
            """;
    }
}
