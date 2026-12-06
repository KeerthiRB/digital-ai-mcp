using System.Text.Json;
using DigitalAi.Agility.Mcp.Core.Client;
using DigitalAi.Agility.Mcp.Core.Configuration;
using DigitalAi.Agility.Mcp.Core.Models;
using Microsoft.Extensions.Options;

namespace DigitalAi.Agility.Mcp.Core.Services;

/// <summary>
/// Implements Digital.ai Agility Scrum operations across query.v1, rest-1.v1, api/asset, and meta.v1.
/// Shared by both the STDIO and Streamable HTTP MCP hosts.
/// </summary>
public sealed class AgilityScrumService : IAgilityScrumService
{
    private static readonly JsonSerializerOptions PrettyJson = new()
    {
        WriteIndented = true
    };

    private static readonly string[] DefaultStorySelect =
    [
        "Number", "Name", "AssetState", "Status.Name", "Estimate", "ToDo",
        "Scope.Name", "Team.Name", "Timebox.Name", "Super.Name",
        "Priority.Name", "Owners.Name", "ChangeDateUTC"
    ];

    private static readonly string[] DefaultDefectSelect =
    [
        "Number", "Name", "AssetState", "Status.Name", "Priority.Name", "Estimate", "ToDo",
        "ResolutionReason.Name", "FoundBy", "FoundInBuild", "FixedInBuild",
        "Scope.Name", "Team.Name", "Timebox.Name", "Owners.Name", "ChangeDateUTC"
    ];

    private static readonly string[] DefaultEpicSelect =
    [
        "Number", "Name", "AssetState", "Status.Name", "Swag", "Risk",
        "Scope.Name", "Owners.Name", "PlannedStart", "PlannedEnd", "ChangeDateUTC"
    ];

    private static readonly string[] DefaultTaskSelect =
    [
        "Number", "Name", "AssetState", "Status.Name", "DetailEstimate", "ToDo",
        "Parent.Number", "Parent.Name", "Timebox.Name", "Owners.Name", "ChangeDateUTC"
    ];

    private static readonly string[] DefaultSprintSelect =
    [
        "Name", "AssetState", "State.Code", "BeginDate", "EndDate",
        "Schedule.Name", "ChangeDateUTC"
    ];

    private static readonly string[] DefaultSprintBacklogSelect =
    [
        "Number", "Name", "AssetType", "AssetState", "Status.Name",
        "Estimate", "ToDo", "DetailEstimate", "Team.Name", "Timebox.Name",
        "Owners.Name", "Priority.Name"
    ];

    private static readonly string[] DefaultScopeSelect =
    [
        "Name", "AssetState", "BeginDate", "EndDate", "Parent.Name", "Schedule.Name"
    ];

    private static readonly string[] DefaultTeamSelect =
    [
        "Name", "AssetState", "Description"
    ];

    private static readonly string[] DefaultMemberSelect =
    [
        "Name", "Nickname", "Username", "Email", "AssetState", "DefaultRole.Name"
    ];

    private readonly IAgilityClient _client;
    private readonly IOptionsMonitor<AgilityOptions> _optionsMonitor;
    private readonly IAgilityTokenAccessor _tokenAccessor;

    public AgilityScrumService(
        IAgilityClient client,
        IOptionsMonitor<AgilityOptions> optionsMonitor,
        IAgilityTokenAccessor tokenAccessor)
    {
        _client = client;
        _optionsMonitor = optionsMonitor;
        _tokenAccessor = tokenAccessor;
    }

    public async Task<string> TestConnectionAsync(CancellationToken cancellationToken = default)
    {
        var options = _optionsMonitor.CurrentValue;

        object metaStep;
        try
        {
            using var metaDoc = await _client.GetMetadataAsync("Story", cancellationToken);
            metaStep = new
            {
                ok = true,
                endpoint = "meta.v1/Story",
                message = "Base URL reachable and Story metadata returned."
            };
        }
        catch (Exception ex)
        {
            metaStep = new
            {
                ok = false,
                endpoint = "meta.v1/Story",
                error = ex.Message
            };
        }

        object authStep;
        try
        {
            var req = new AgilityQueryRequest
            {
                From = "Story",
                Select = ["Number", "Name"],
                Page = new AgilityQueryPage { Size = 1, Start = 0 }
            };
            using var queryDoc = await _client.QueryAsync(req, cancellationToken);
            var items = ExtractQueryItems(queryDoc.RootElement);
            authStep = new
            {
                ok = true,
                endpoint = "query.v1",
                sampleCount = items.Count,
                sample = items.FirstOrDefault()
            };
        }
        catch (Exception ex)
        {
            authStep = new
            {
                ok = false,
                endpoint = "query.v1",
                error = ex.Message
            };
        }

        return Serialize(new
        {
            baseUrlConfigured = !string.IsNullOrWhiteSpace(options.NormalizedBaseUrl),
            restEndpoint = options.RestEndpointSegment,
            readOnlyMode = options.ReadOnlyMode,
            step1_baseUrlMetaCheck = metaStep,
            step2_tokenQueryCheck = authStep
        });
    }

    public async Task<string> QueryAsync(
        string from,
        string selectFields,
        string? whereJson = null,
        string? filters = null,
        string? sortBy = null,
        string? findText = null,
        string? findInFields = null,
        int? pageSize = null,
        int? pageStart = null,
        CancellationToken cancellationToken = default)
    {
        var select = ParseStringList(selectFields);
        if (select.Count == 0)
        {
            throw new ArgumentException("selectFields is required (e.g., 'Number,Name,Status.Name').", nameof(selectFields));
        }

        var where = ParseJsonObject(whereJson, nameof(whereJson));
        var filterList = ParseFilterList(filters);
        var sortList = ParseStringList(sortBy);
        var findInList = ParseStringList(findInFields);

        var options = _optionsMonitor.CurrentValue;
        var clampedSize = options.ClampPageSize(pageSize);
        var clampedStart = options.ClampPageStart(pageStart);

        var request = new AgilityQueryRequest
        {
            From = from.Trim(),
            Select = select,
            Where = where is { Count: > 0 } ? where : null,
            Filter = filterList.Count > 0 ? filterList : null,
            Sort = sortList.Count > 0 ? sortList : null,
            Find = string.IsNullOrWhiteSpace(findText) ? null : findText.Trim(),
            FindIn = findInList.Count > 0 ? findInList : null,
            Page = new AgilityQueryPage { Size = clampedSize, Start = clampedStart }
        };

        using var doc = await _client.QueryAsync(request, cancellationToken);
        var items = ExtractQueryItems(doc.RootElement);
        return Serialize(new
        {
            from = request.From,
            pageSize = clampedSize,
            pageStart = clampedStart,
            count = items.Count,
            items
        });
    }

    public async Task<string> GetAssetAsync(
        string assetOidOrNumber,
        string? assetType = null,
        string? selectFields = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(assetOidOrNumber))
        {
            throw new ArgumentException("Provide either an OID token (e.g., 'Story:1207') or an asset Number (e.g., 'B-01001').", nameof(assetOidOrNumber));
        }

        var token = assetOidOrNumber.Trim();
        var select = ParseStringList(selectFields);

        if (token.Contains(':'))
        {
            var (parsedType, id) = AgilityClient.ParseOid(token, nameof(assetOidOrNumber));
            if (select.Count == 0)
            {
                select = GetDefaultSelectForType(parsedType);
                if (!select.Contains("Description", StringComparer.OrdinalIgnoreCase))
                {
                    select.Add("Description");
                }
            }

            var req = new AgilityQueryRequest
            {
                From = parsedType,
                Select = select,
                Where = new Dictionary<string, object?> { ["ID"] = $"{parsedType}:{id}" },
                Page = new AgilityQueryPage { Size = 1, Start = 0 }
            };

            using var doc = await _client.QueryAsync(req, cancellationToken);
            var items = ExtractQueryItems(doc.RootElement);
            return Serialize(new
            {
                assetOid = $"{parsedType}:{id}",
                found = items.Count > 0,
                asset = items.FirstOrDefault()
            });
        }

        var inferredType = string.IsNullOrWhiteSpace(assetType)
            ? InferAssetTypeFromNumber(token)
            : assetType.Trim();

        if (select.Count == 0)
        {
            select = GetDefaultSelectForType(inferredType);
            if (!select.Contains("Description", StringComparer.OrdinalIgnoreCase))
            {
                select.Add("Description");
            }
        }

        var numberReq = new AgilityQueryRequest
        {
            From = inferredType,
            Select = select,
            Where = new Dictionary<string, object?> { ["Number"] = token },
            Page = new AgilityQueryPage { Size = 1, Start = 0 }
        };

        using var numDoc = await _client.QueryAsync(numberReq, cancellationToken);
        var numItems = ExtractQueryItems(numDoc.RootElement);
        return Serialize(new
        {
            assetType = inferredType,
            number = token,
            found = numItems.Count > 0,
            asset = numItems.FirstOrDefault()
        });
    }

    public async Task<string> SearchStoriesAsync(
        string? scope = null,
        string? team = null,
        string? timebox = null,
        string? status = null,
        string? owner = null,
        string? searchText = null,
        bool includeClosed = false,
        int? pageSize = null,
        int? pageStart = null,
        CancellationToken cancellationToken = default)
    {
        var filters = new List<string>();
        AddStateFilter(filters, includeClosed);
        AddOidOrNameFilter(filters, "Scope", scope);
        AddOidOrNameFilter(filters, "Team", team);
        AddOidOrNameFilter(filters, "Timebox", timebox);
        AddOidOrNameFilter(filters, "Status", status);
        AddOidOrNameFilter(filters, "Owners", owner);

        return await ExecuteStandardSearchAsync(
            "Story",
            DefaultStorySelect,
            filters,
            ["-ChangeDateUTC"],
            searchText,
            ["Number", "Name", "Description"],
            pageSize,
            pageStart,
            cancellationToken);
    }

    public async Task<string> SearchDefectsAsync(
        string? scope = null,
        string? team = null,
        string? timebox = null,
        string? status = null,
        string? priority = null,
        string? owner = null,
        string? searchText = null,
        bool includeClosed = false,
        int? pageSize = null,
        int? pageStart = null,
        CancellationToken cancellationToken = default)
    {
        var filters = new List<string>();
        AddStateFilter(filters, includeClosed);
        AddOidOrNameFilter(filters, "Scope", scope);
        AddOidOrNameFilter(filters, "Team", team);
        AddOidOrNameFilter(filters, "Timebox", timebox);
        AddOidOrNameFilter(filters, "Status", status);
        AddOidOrNameFilter(filters, "Priority", priority);
        AddOidOrNameFilter(filters, "Owners", owner);

        return await ExecuteStandardSearchAsync(
            "Defect",
            DefaultDefectSelect,
            filters,
            ["-ChangeDateUTC"],
            searchText,
            ["Number", "Name", "Description"],
            pageSize,
            pageStart,
            cancellationToken);
    }

    public async Task<string> SearchEpicsAsync(
        string? scope = null,
        string? status = null,
        string? owner = null,
        string? searchText = null,
        bool includeClosed = false,
        int? pageSize = null,
        int? pageStart = null,
        CancellationToken cancellationToken = default)
    {
        var filters = new List<string>();
        AddStateFilter(filters, includeClosed);
        AddOidOrNameFilter(filters, "Scope", scope);
        AddOidOrNameFilter(filters, "Status", status);
        AddOidOrNameFilter(filters, "Owners", owner);

        return await ExecuteStandardSearchAsync(
            "Epic",
            DefaultEpicSelect,
            filters,
            ["-ChangeDateUTC"],
            searchText,
            ["Number", "Name", "Description"],
            pageSize,
            pageStart,
            cancellationToken);
    }

    public async Task<string> ListTasksAsync(
        string? parentOidOrNumber = null,
        string? timebox = null,
        string? owner = null,
        string? status = null,
        bool includeClosed = false,
        int? pageSize = null,
        int? pageStart = null,
        CancellationToken cancellationToken = default)
    {
        var filters = new List<string>();
        AddStateFilter(filters, includeClosed);

        if (!string.IsNullOrWhiteSpace(parentOidOrNumber))
        {
            var p = parentOidOrNumber.Trim();
            if (p.Contains(':'))
            {
                AgilityClient.ValidateOid(p, nameof(parentOidOrNumber));
                filters.Add($"Parent='{EscapeFilterLiteral(p)}'");
            }
            else
            {
                filters.Add($"Parent.Number='{EscapeFilterLiteral(p)}'");
            }
        }

        AddOidOrNameFilter(filters, "Timebox", timebox);
        AddOidOrNameFilter(filters, "Owners", owner);
        AddOidOrNameFilter(filters, "Status", status);

        return await ExecuteStandardSearchAsync(
            "Task",
            DefaultTaskSelect,
            filters,
            ["Order", "-ChangeDateUTC"],
            searchText: null,
            findIn: null,
            pageSize,
            pageStart,
            cancellationToken);
    }

    public async Task<string> ListSprintsAsync(
        string? scheduleOrScope = null,
        string? state = "Active",
        int? pageSize = null,
        int? pageStart = null,
        CancellationToken cancellationToken = default)
    {
        var filters = new List<string> { "AssetState!='Dead'" };

        if (!string.IsNullOrWhiteSpace(state) && !state.Equals("All", StringComparison.OrdinalIgnoreCase))
        {
            filters.Add($"State.Code='{EscapeFilterLiteral(state.Trim())}'");
        }

        if (!string.IsNullOrWhiteSpace(scheduleOrScope))
        {
            var s = scheduleOrScope.Trim();
            if (s.StartsWith("Schedule:", StringComparison.OrdinalIgnoreCase))
            {
                AgilityClient.ValidateOid(s, nameof(scheduleOrScope));
                filters.Add($"Schedule='{EscapeFilterLiteral(s)}'");
            }
            else if (s.StartsWith("Scope:", StringComparison.OrdinalIgnoreCase))
            {
                AgilityClient.ValidateOid(s, nameof(scheduleOrScope));
                filters.Add($"Schedule.ScheduledScopes='{EscapeFilterLiteral(s)}'");
            }
            else
            {
                filters.Add($"Schedule.Name='{EscapeFilterLiteral(s)}'");
            }
        }

        return await ExecuteStandardSearchAsync(
            "Timebox",
            DefaultSprintSelect,
            filters,
            ["-BeginDate"],
            searchText: null,
            findIn: null,
            pageSize,
            pageStart,
            cancellationToken);
    }

    public async Task<string> GetSprintBacklogAsync(
        string timebox,
        string? team = null,
        int? pageSize = null,
        int? pageStart = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(timebox))
        {
            throw new ArgumentException("timebox (Sprint OID like 'Timebox:1042' or Sprint Name) is required.", nameof(timebox));
        }

        var filters = new List<string> { "AssetState!='Dead'" };
        AddOidOrNameFilter(filters, "Timebox", timebox);
        AddOidOrNameFilter(filters, "Team", team);

        var options = _optionsMonitor.CurrentValue;
        var clampedSize = options.ClampPageSize(pageSize);
        var clampedStart = options.ClampPageStart(pageStart);

        var request = new AgilityQueryRequest
        {
            From = "PrimaryWorkitem",
            Select = [.. DefaultSprintBacklogSelect],
            Filter = filters,
            Sort = ["Order", "Number"],
            Page = new AgilityQueryPage { Size = clampedSize, Start = clampedStart }
        };

        using var doc = await _client.QueryAsync(request, cancellationToken);
        var items = ExtractQueryItems(doc.RootElement);

        double totalEstimate = 0;
        double totalToDo = 0;
        var byStatus = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var byType = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        foreach (var item in items)
        {
            if (item.ValueKind != JsonValueKind.Object) continue;

            totalEstimate += TryGetDouble(item, "Estimate");
            totalToDo += TryGetDouble(item, "ToDo");

            var statusName = TryGetString(item, "Status.Name") ?? "(Unassigned)";
            byStatus[statusName] = byStatus.GetValueOrDefault(statusName) + 1;

            var typeName = TryGetString(item, "AssetType") ?? "PrimaryWorkitem";
            byType[typeName] = byType.GetValueOrDefault(typeName) + 1;
        }

        return Serialize(new
        {
            timebox = timebox.Trim(),
            team = string.IsNullOrWhiteSpace(team) ? null : team.Trim(),
            pageSize = clampedSize,
            pageStart = clampedStart,
            summary = new
            {
                itemCount = items.Count,
                totalEstimate,
                totalToDo,
                countByStatus = byStatus,
                countByAssetType = byType
            },
            items
        });
    }

    public async Task<string> ListProjectsAsync(
        string? searchText = null,
        bool includeClosed = false,
        int? pageSize = null,
        int? pageStart = null,
        CancellationToken cancellationToken = default)
    {
        var filters = new List<string>();
        AddStateFilter(filters, includeClosed);

        return await ExecuteStandardSearchAsync(
            "Scope",
            DefaultScopeSelect,
            filters,
            ["Name"],
            searchText,
            ["Name", "Description"],
            pageSize,
            pageStart,
            cancellationToken);
    }

    public async Task<string> ListTeamsAsync(
        string? searchText = null,
        int? pageSize = null,
        int? pageStart = null,
        CancellationToken cancellationToken = default)
    {
        var filters = new List<string> { "AssetState='Active'" };

        return await ExecuteStandardSearchAsync(
            "Team",
            DefaultTeamSelect,
            filters,
            ["Name"],
            searchText,
            ["Name", "Description"],
            pageSize,
            pageStart,
            cancellationToken);
    }

    public async Task<string> ListMembersAsync(
        string? searchText = null,
        int? pageSize = null,
        int? pageStart = null,
        CancellationToken cancellationToken = default)
    {
        var filters = new List<string> { "AssetState='Active'" };

        return await ExecuteStandardSearchAsync(
            "Member",
            DefaultMemberSelect,
            filters,
            ["Name"],
            searchText,
            ["Name", "Nickname", "Username", "Email"],
            pageSize,
            pageStart,
            cancellationToken);
    }

    public async Task<string> GetAssetHistoryAsync(
        string assetOid,
        string? selectFields = null,
        int? pageSize = null,
        int? pageStart = null,
        CancellationToken cancellationToken = default)
    {
        var (assetType, id) = AgilityClient.ParseOid(assetOid, nameof(assetOid));
        var select = ParseStringList(selectFields);
        if (select.Count == 0)
        {
            select = ["Name", "Status.Name", "Estimate", "ToDo", "Timebox.Name", "ChangeDateUTC", "ChangedBy.Name", "ChangeComment"];
        }

        using var doc = await _client.GetAssetHistoryAsync(assetType, id, select, pageSize, pageStart, cancellationToken);
        return Serialize(new
        {
            assetOid = $"{assetType}:{id}",
            history = doc.RootElement.Clone()
        });
    }

    public async Task<string> GetAssetMetadataAsync(
        string? assetType = null,
        string? attributeFilter = null,
        bool includeReadOnly = false,
        CancellationToken cancellationToken = default)
    {
        using var doc = await _client.GetMetadataAsync(assetType, cancellationToken);
        var root = doc.RootElement;

        // Compact schema summary when inspecting a specific AssetType so large instances don't overflow LLM context.
        if (!string.IsNullOrWhiteSpace(assetType) && root.ValueKind == JsonValueKind.Object)
        {
            var attrsProp = FindPropertyIgnoreCase(root, "attributes") ?? FindPropertyIgnoreCase(root, "AttributeDefinitions");
            var opsProp = FindPropertyIgnoreCase(root, "operations") ?? FindPropertyIgnoreCase(root, "Operations");

            if (attrsProp is not null && attrsProp.Value.ValueKind == JsonValueKind.Object)
            {
                var filterText = attributeFilter?.Trim();
                var attributes = new List<object>();

                foreach (var prop in attrsProp.Value.EnumerateObject())
                {
                    var attr = prop.Value;
                    var name = TryGetStringIgnoreCase(attr, "name") ?? prop.Name;
                    var isReadOnly = TryGetBoolIgnoreCase(attr, "isreadonly");

                    if (!includeReadOnly && isReadOnly) continue;
                    if (!string.IsNullOrEmpty(filterText) &&
                        !name.Contains(filterText, StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    attributes.Add(new
                    {
                        name,
                        attributeType = TryGetStringIgnoreCase(attr, "attributetype"),
                        isRequired = TryGetBoolIgnoreCase(attr, "isrequired"),
                        isReadOnly,
                        isMultiValue = TryGetBoolIgnoreCase(attr, "ismultivalue"),
                        isCustom = TryGetBoolIgnoreCase(attr, "iscustom"),
                        relatedAsset = TryGetStringIgnoreCase(attr, "relatedasset")
                    });
                }

                var operations = new List<string>();
                if (opsProp is not null)
                {
                    if (opsProp.Value.ValueKind == JsonValueKind.Array)
                    {
                        foreach (var op in opsProp.Value.EnumerateArray())
                        {
                            var opName = op.ValueKind == JsonValueKind.String
                                ? op.GetString()
                                : TryGetStringIgnoreCase(op, "name");
                            if (!string.IsNullOrWhiteSpace(opName))
                            {
                                operations.Add(opName);
                            }
                        }
                    }
                    else if (opsProp.Value.ValueKind == JsonValueKind.Object)
                    {
                        foreach (var op in opsProp.Value.EnumerateObject())
                        {
                            operations.Add(op.Name);
                        }
                    }
                }

                return Serialize(new
                {
                    assetType = assetType.Trim(),
                    baseType = TryGetStringIgnoreCase(root, "base"),
                    attributeCount = attributes.Count,
                    includeReadOnly,
                    attributeFilter = string.IsNullOrEmpty(filterText) ? null : filterText,
                    attributes,
                    operations
                });
            }
        }

        // If requesting all meta.v1 types, summarize type names to stay token-efficient.
        if (string.IsNullOrWhiteSpace(assetType) && root.ValueKind == JsonValueKind.Object)
        {
            var typeNames = root.EnumerateObject()
                .Select(p => p.Name)
                .Where(n => string.IsNullOrWhiteSpace(attributeFilter) ||
                            n.Contains(attributeFilter.Trim(), StringComparison.OrdinalIgnoreCase))
                .OrderBy(n => n, StringComparer.OrdinalIgnoreCase)
                .ToList();

            return Serialize(new
            {
                assetTypeCount = typeNames.Count,
                filter = string.IsNullOrWhiteSpace(attributeFilter) ? null : attributeFilter.Trim(),
                assetTypes = typeNames
            });
        }

        return Serialize(root.Clone());
    }

    public async Task<string> GetNewAssetTemplateAsync(
        string assetType,
        string? contextOid = null,
        CancellationToken cancellationToken = default)
    {
        using var doc = await _client.GetNewAssetTemplateAsync(assetType, contextOid, cancellationToken);
        return Serialize(new
        {
            assetType = assetType.Trim(),
            contextOid = string.IsNullOrWhiteSpace(contextOid) ? null : contextOid.Trim(),
            template = doc.RootElement.Clone()
        });
    }

    public async Task<string> CreateStoryAsync(
        string name,
        string scopeOid,
        string? description = null,
        string? teamOid = null,
        string? timeboxOid = null,
        string? epicOid = null,
        string? statusOid = null,
        string? priorityOid = null,
        double? estimate = null,
        string? ownerOids = null,
        string? extraAttributesJson = null,
        CancellationToken cancellationToken = default)
    {
        EnsureWriteAllowed();
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Story name is required.", nameof(name));
        }

        AgilityClient.ValidateOid(scopeOid, nameof(scopeOid));

        var command = new Dictionary<string, object?>
        {
            ["AssetType"] = "Story",
            ["Name"] = name.Trim(),
            ["Scope"] = scopeOid.Trim()
        };

        SetOptionalString(command, "Description", description);
        SetOptionalOid(command, "Team", teamOid, nameof(teamOid));
        SetOptionalOid(command, "Timebox", timeboxOid, nameof(timeboxOid));
        SetOptionalOid(command, "Super", epicOid, nameof(epicOid));
        SetOptionalOid(command, "Status", statusOid, nameof(statusOid));
        SetOptionalOid(command, "Priority", priorityOid, nameof(priorityOid));
        if (estimate.HasValue) command["Estimate"] = estimate.Value;
        SetOptionalOidArray(command, "Owners", ownerOids, nameof(ownerOids));
        MergeExtraAttributes(command, extraAttributesJson);

        using var doc = await _client.ExecuteBulkAsync([command], previewOnly: false, cancellationToken);
        return Serialize(new
        {
            created = "Story",
            result = doc.RootElement.Clone()
        });
    }

    public async Task<string> CreateDefectAsync(
        string name,
        string scopeOid,
        string? description = null,
        string? teamOid = null,
        string? timeboxOid = null,
        string? statusOid = null,
        string? priorityOid = null,
        double? estimate = null,
        string? foundBy = null,
        string? foundInBuild = null,
        string? ownerOids = null,
        string? extraAttributesJson = null,
        CancellationToken cancellationToken = default)
    {
        EnsureWriteAllowed();
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Defect name is required.", nameof(name));
        }

        AgilityClient.ValidateOid(scopeOid, nameof(scopeOid));

        var command = new Dictionary<string, object?>
        {
            ["AssetType"] = "Defect",
            ["Name"] = name.Trim(),
            ["Scope"] = scopeOid.Trim()
        };

        SetOptionalString(command, "Description", description);
        SetOptionalOid(command, "Team", teamOid, nameof(teamOid));
        SetOptionalOid(command, "Timebox", timeboxOid, nameof(timeboxOid));
        SetOptionalOid(command, "Status", statusOid, nameof(statusOid));
        SetOptionalOid(command, "Priority", priorityOid, nameof(priorityOid));
        if (estimate.HasValue) command["Estimate"] = estimate.Value;
        SetOptionalString(command, "FoundBy", foundBy);
        SetOptionalString(command, "FoundInBuild", foundInBuild);
        SetOptionalOidArray(command, "Owners", ownerOids, nameof(ownerOids));
        MergeExtraAttributes(command, extraAttributesJson);

        using var doc = await _client.ExecuteBulkAsync([command], previewOnly: false, cancellationToken);
        return Serialize(new
        {
            created = "Defect",
            result = doc.RootElement.Clone()
        });
    }

    public async Task<string> CreateTaskAsync(
        string name,
        string parentOid,
        string? description = null,
        string? statusOid = null,
        double? detailEstimate = null,
        double? toDo = null,
        string? ownerOids = null,
        string? extraAttributesJson = null,
        CancellationToken cancellationToken = default)
    {
        EnsureWriteAllowed();
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Task name is required.", nameof(name));
        }

        AgilityClient.ValidateOid(parentOid, nameof(parentOid));

        var command = new Dictionary<string, object?>
        {
            ["AssetType"] = "Task",
            ["Name"] = name.Trim(),
            ["Parent"] = parentOid.Trim()
        };

        SetOptionalString(command, "Description", description);
        SetOptionalOid(command, "Status", statusOid, nameof(statusOid));
        if (detailEstimate.HasValue) command["DetailEstimate"] = detailEstimate.Value;
        if (toDo.HasValue) command["ToDo"] = toDo.Value;
        SetOptionalOidArray(command, "Owners", ownerOids, nameof(ownerOids));
        MergeExtraAttributes(command, extraAttributesJson);

        using var doc = await _client.ExecuteBulkAsync([command], previewOnly: false, cancellationToken);
        return Serialize(new
        {
            created = "Task",
            parentOid = parentOid.Trim(),
            result = doc.RootElement.Clone()
        });
    }

    public async Task<string> UpdateAssetAsync(
        string assetOid,
        string attributesJson,
        CancellationToken cancellationToken = default)
    {
        EnsureWriteAllowed();
        var (assetType, id) = AgilityClient.ParseOid(assetOid, nameof(assetOid));
        var updates = ParseJsonObject(attributesJson, nameof(attributesJson));
        if (updates is null || updates.Count == 0)
        {
            throw new ArgumentException("attributesJson must be a non-empty JSON object of attribute names and values.", nameof(attributesJson));
        }

        var normalizedOid = $"{assetType}:{id}";
        var command = new Dictionary<string, object?>
        {
            ["from"] = assetType,
            ["where"] = new Dictionary<string, object?> { ["ID"] = normalizedOid },
            ["update"] = updates
        };

        using var doc = await _client.ExecuteBulkAsync([command], previewOnly: false, cancellationToken);
        return Serialize(new
        {
            updated = normalizedOid,
            result = doc.RootElement.Clone()
        });
    }

    public async Task<string> ExecuteOperationAsync(
        string assetOid,
        string operation,
        CancellationToken cancellationToken = default)
    {
        EnsureWriteAllowed();
        var (assetType, id) = AgilityClient.ParseOid(assetOid, nameof(assetOid));
        AgilityClient.ValidateIdentifier(operation, nameof(operation));

        using var doc = await _client.ExecuteOperationAsync(assetType, id, operation.Trim(), cancellationToken);
        return Serialize(new
        {
            assetOid = $"{assetType}:{id}",
            operation = operation.Trim(),
            result = doc.RootElement.Clone()
        });
    }

    public async Task<string> ExecuteBulkAssetsAsync(
        string commandsJson,
        bool previewOnly = false,
        CancellationToken cancellationToken = default)
    {
        if (!previewOnly)
        {
            EnsureWriteAllowed();
        }

        if (string.IsNullOrWhiteSpace(commandsJson))
        {
            throw new ArgumentException("commandsJson must be a JSON array of api/asset command objects.", nameof(commandsJson));
        }

        using var parsed = JsonDocument.Parse(commandsJson);
        if (parsed.RootElement.ValueKind != JsonValueKind.Array || parsed.RootElement.GetArrayLength() == 0)
        {
            throw new ArgumentException("commandsJson must be a non-empty JSON array ([ ... ]).", nameof(commandsJson));
        }

        var commands = parsed.RootElement.EnumerateArray().Select(e => (object)e.Clone()).ToArray();
        using var doc = await _client.ExecuteBulkAsync(commands, previewOnly, cancellationToken);
        return Serialize(new
        {
            previewOnly,
            commandCount = commands.Length,
            result = doc.RootElement.Clone()
        });
    }

    public string GetConfigStatusJson()
    {
        var options = _optionsMonitor.CurrentValue;
        string? baseHost = null;
        if (Uri.TryCreate(options.NormalizedBaseUrl, UriKind.Absolute, out var uri))
        {
            baseHost = $"{uri.Scheme}://{uri.Host}{uri.AbsolutePath}";
        }

        return Serialize(new
        {
            baseUrlConfigured = !string.IsNullOrWhiteSpace(options.NormalizedBaseUrl),
            baseUrl = baseHost,
            hasAccessToken = !string.IsNullOrWhiteSpace(_tokenAccessor.GetAccessToken()),
            restEndpoint = options.RestEndpointSegment,
            useOAuthRestEndpoint = options.UseOAuthRestEndpoint,
            defaultPageSize = options.DefaultPageSize,
            maxPageSize = options.MaxPageSize,
            timeoutSeconds = options.TimeoutSeconds,
            maxRetries = options.MaxRetries,
            readOnlyMode = options.ReadOnlyMode,
            allowHeaderTokenOverride = options.AllowHeaderTokenOverride
        });
    }

    public string GetCommonAssetTypesGuideJson()
    {
        return Serialize(new
        {
            platform = "Digital.ai Agility (formerly VersionOne)",
            apis = new
            {
                query = "POST /query.v1 (read queries with explicit select & enforced pagination)",
                rest = "GET/POST /rest-1.v1 (or /rest-1.oauth.v1 for IIS Windows Auth) — Data, Hist, New, ?op=...",
                bulk = "POST /api/asset (batch JSON creates, updates, queries, lifecycle execute, ?previewonly=true)",
                meta = "GET /meta.v1/{AssetType}?accept=application/json (schema discovery, no auth required)"
            },
            assetTypes = new object[]
            {
                new { assetType = "Story", numberPrefix = "B- / S-", description = "Scrum user story / backlog item", keyFields = DefaultStorySelect },
                new { assetType = "Defect", numberPrefix = "D-", description = "Bug or defect work item", keyFields = DefaultDefectSelect },
                new { assetType = "Epic", numberPrefix = "E-", description = "Portfolio item / Epic", keyFields = DefaultEpicSelect },
                new { assetType = "Task", numberPrefix = "TK-", description = "Sub-task under a Story or Defect", keyFields = DefaultTaskSelect },
                new { assetType = "PrimaryWorkitem", numberPrefix = "B-/S-/D-", description = "Abstract parent of Story and Defect (ideal for Sprint Backlog queries)", keyFields = DefaultSprintBacklogSelect },
                new { assetType = "Timebox", numberPrefix = "N/A", description = "Sprint or Iteration", keyFields = DefaultSprintSelect },
                new { assetType = "Scope", numberPrefix = "N/A", description = "Project / Planning Level", keyFields = DefaultScopeSelect },
                new { assetType = "Team", numberPrefix = "N/A", description = "Scrum Team", keyFields = DefaultTeamSelect },
                new { assetType = "Member", numberPrefix = "N/A", description = "User / Team Member", keyFields = DefaultMemberSelect }
            },
            commonLifecycleOperations = new[] { "Inactivate", "Activate", "QuickClose", "Delete" }
        });
    }

    private async Task<string> ExecuteStandardSearchAsync(
        string from,
        string[] select,
        List<string> filters,
        string[] sort,
        string? searchText,
        string[]? findIn,
        int? pageSize,
        int? pageStart,
        CancellationToken cancellationToken)
    {
        var options = _optionsMonitor.CurrentValue;
        var clampedSize = options.ClampPageSize(pageSize);
        var clampedStart = options.ClampPageStart(pageStart);

        var request = new AgilityQueryRequest
        {
            From = from,
            Select = [.. select],
            Filter = filters.Count > 0 ? filters : null,
            Sort = sort.Length > 0 ? [.. sort] : null,
            Find = string.IsNullOrWhiteSpace(searchText) ? null : searchText.Trim(),
            FindIn = !string.IsNullOrWhiteSpace(searchText) && findIn is { Length: > 0 } ? [.. findIn] : null,
            Page = new AgilityQueryPage { Size = clampedSize, Start = clampedStart }
        };

        using var doc = await _client.QueryAsync(request, cancellationToken);
        var items = ExtractQueryItems(doc.RootElement);
        return Serialize(new
        {
            from,
            pageSize = clampedSize,
            pageStart = clampedStart,
            count = items.Count,
            items
        });
    }

    private void EnsureWriteAllowed()
    {
        if (_optionsMonitor.CurrentValue.ReadOnlyMode)
        {
            throw new InvalidOperationException("Write operation blocked because the Digital.ai Agility MCP server is running in ReadOnlyMode (AGILITY_READ_ONLY=true).");
        }
    }

    private static void AddStateFilter(List<string> filters, bool includeClosed)
    {
        filters.Add(includeClosed ? "AssetState!='Dead'" : "AssetState='Active'");
    }

    private static void AddOidOrNameFilter(List<string> filters, string relation, string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return;
        var trimmed = value.Trim();
        if (trimmed.Contains(':'))
        {
            AgilityClient.ValidateOid(trimmed, relation);
            filters.Add($"{relation}='{EscapeFilterLiteral(trimmed)}'");
        }
        else
        {
            filters.Add($"{relation}.Name='{EscapeFilterLiteral(trimmed)}'");
        }
    }

    public static string EscapeFilterLiteral(string value) => value.Replace("'", "''");

    private static List<string> GetDefaultSelectForType(string assetType) => assetType.ToLowerInvariant() switch
    {
        "story" => [.. DefaultStorySelect],
        "defect" => [.. DefaultDefectSelect],
        "epic" => [.. DefaultEpicSelect],
        "task" => [.. DefaultTaskSelect],
        "timebox" => [.. DefaultSprintSelect],
        "scope" => [.. DefaultScopeSelect],
        "team" => [.. DefaultTeamSelect],
        "member" => [.. DefaultMemberSelect],
        _ => ["Number", "Name", "AssetState", "ChangeDateUTC"]
    };

    private static string InferAssetTypeFromNumber(string number)
    {
        var upper = number.ToUpperInvariant();
        if (upper.StartsWith("TK-", StringComparison.Ordinal)) return "Task";
        if (upper.StartsWith("D-", StringComparison.Ordinal)) return "Defect";
        if (upper.StartsWith("E-", StringComparison.Ordinal)) return "Epic";
        if (upper.StartsWith("B-", StringComparison.Ordinal) || upper.StartsWith("S-", StringComparison.Ordinal)) return "Story";
        return "PrimaryWorkitem";
    }

    private static List<JsonElement> ExtractQueryItems(JsonElement root)
    {
        var items = new List<JsonElement>();
        if (root.ValueKind != JsonValueKind.Array)
        {
            if (root.ValueKind == JsonValueKind.Object)
            {
                items.Add(root.Clone());
            }

            return items;
        }

        // Standard query.v1 returns [[{...}, {...}]] for a single query.
        if (root.GetArrayLength() > 0 && root[0].ValueKind == JsonValueKind.Array)
        {
            foreach (var elem in root[0].EnumerateArray())
            {
                items.Add(elem.Clone());
            }

            return items;
        }

        foreach (var elem in root.EnumerateArray())
        {
            items.Add(elem.Clone());
        }

        return items;
    }

    public static List<string> ParseStringList(string? input)
    {
        if (string.IsNullOrWhiteSpace(input)) return [];
        var trimmed = input.Trim();
        if (trimmed.StartsWith('['))
        {
            using var doc = JsonDocument.Parse(trimmed);
            if (doc.RootElement.ValueKind == JsonValueKind.Array)
            {
                return doc.RootElement.EnumerateArray()
                    .Select(e => e.ValueKind == JsonValueKind.String ? e.GetString() : e.GetRawText())
                    .Where(s => !string.IsNullOrWhiteSpace(s))
                    .Select(s => s!.Trim())
                    .ToList();
            }
        }

        return trimmed
            .Split([',', ';', '\n', '\r'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .ToList();
    }

    public static List<string> ParseFilterList(string? input)
    {
        if (string.IsNullOrWhiteSpace(input)) return [];
        var trimmed = input.Trim();
        if (trimmed.StartsWith('['))
        {
            using var doc = JsonDocument.Parse(trimmed);
            if (doc.RootElement.ValueKind == JsonValueKind.Array)
            {
                return doc.RootElement.EnumerateArray()
                    .Select(e => e.ValueKind == JsonValueKind.String ? e.GetString() : e.GetRawText())
                    .Where(s => !string.IsNullOrWhiteSpace(s))
                    .Select(s => s!.Trim())
                    .ToList();
            }
        }

        return trimmed
            .Split([';', '\n', '\r'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .ToList();
    }

    public static Dictionary<string, object?>? ParseJsonObject(string? json, string paramName)
    {
        if (string.IsNullOrWhiteSpace(json)) return null;
        try
        {
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.ValueKind != JsonValueKind.Object)
            {
                throw new ArgumentException($"{paramName} must be a JSON object ({{ ... }}).", paramName);
            }

            var result = new Dictionary<string, object?>(StringComparer.Ordinal);
            foreach (var prop in doc.RootElement.EnumerateObject())
            {
                result[prop.Name] = ConvertJsonElement(prop.Value);
            }

            return result;
        }
        catch (JsonException ex)
        {
            throw new ArgumentException($"Invalid JSON in '{paramName}': {ex.Message}", paramName, ex);
        }
    }

    private static object? ConvertJsonElement(JsonElement element) => element.ValueKind switch
    {
        JsonValueKind.String => element.GetString(),
        JsonValueKind.Number => element.TryGetInt64(out var l) ? l : element.GetDouble(),
        JsonValueKind.True => true,
        JsonValueKind.False => false,
        JsonValueKind.Null or JsonValueKind.Undefined => null,
        _ => element.Clone()
    };

    private static void SetOptionalString(Dictionary<string, object?> target, string key, string? value)
    {
        if (!string.IsNullOrWhiteSpace(value))
        {
            target[key] = value.Trim();
        }
    }

    private static void SetOptionalOid(Dictionary<string, object?> target, string key, string? oid, string paramName)
    {
        if (!string.IsNullOrWhiteSpace(oid))
        {
            AgilityClient.ValidateOid(oid, paramName);
            target[key] = oid.Trim();
        }
    }

    private static void SetOptionalOidArray(Dictionary<string, object?> target, string key, string? oids, string paramName)
    {
        var list = ParseStringList(oids);
        if (list.Count == 0) return;
        foreach (var oid in list)
        {
            AgilityClient.ValidateOid(oid, paramName);
        }

        target[key] = list;
    }

    private static void MergeExtraAttributes(Dictionary<string, object?> target, string? extraAttributesJson)
    {
        var extra = ParseJsonObject(extraAttributesJson, nameof(extraAttributesJson));
        if (extra is null) return;
        foreach (var kvp in extra)
        {
            if (kvp.Key.Equals("AssetType", StringComparison.OrdinalIgnoreCase)) continue;
            target[kvp.Key] = kvp.Value;
        }
    }

    private static double TryGetDouble(JsonElement obj, string property)
    {
        if (!obj.TryGetProperty(property, out var val)) return 0;
        if (val.ValueKind == JsonValueKind.Number && val.TryGetDouble(out var d)) return d;
        if (val.ValueKind == JsonValueKind.String && double.TryParse(val.GetString(), out var parsed)) return parsed;
        return 0;
    }

    private static string? TryGetString(JsonElement obj, string property)
    {
        if (!obj.TryGetProperty(property, out var val)) return null;
        return val.ValueKind == JsonValueKind.String ? val.GetString() : val.ValueKind == JsonValueKind.Null ? null : val.GetRawText();
    }

    private static JsonElement? FindPropertyIgnoreCase(JsonElement obj, string name)
    {
        foreach (var prop in obj.EnumerateObject())
        {
            if (prop.Name.Equals(name, StringComparison.OrdinalIgnoreCase))
            {
                return prop.Value;
            }
        }

        return null;
    }

    private static string? TryGetStringIgnoreCase(JsonElement obj, string name)
    {
        if (obj.ValueKind != JsonValueKind.Object) return null;
        var found = FindPropertyIgnoreCase(obj, name);
        if (found is null) return null;
        return found.Value.ValueKind == JsonValueKind.String ? found.Value.GetString() : found.Value.GetRawText();
    }

    private static bool TryGetBoolIgnoreCase(JsonElement obj, string name)
    {
        if (obj.ValueKind != JsonValueKind.Object) return false;
        var found = FindPropertyIgnoreCase(obj, name);
        if (found is null) return false;
        if (found.Value.ValueKind == JsonValueKind.True) return true;
        if (found.Value.ValueKind == JsonValueKind.False) return false;
        return found.Value.ValueKind == JsonValueKind.String && bool.TryParse(found.Value.GetString(), out var b) && b;
    }

    private static string Serialize(object value) => JsonSerializer.Serialize(value, PrettyJson);
}
