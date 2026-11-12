using SmartX.API.Collections;
using SmartX.API.Services;
using SmartX.Shared.DTOs;
using SmartX.Shared.Models;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowBlazorClient", policy =>
    {
        policy.WithOrigins(
                "https://localhost:5002", "http://localhost:5002",
                "https://localhost:5003", "http://localhost:5003")
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddSingleton<TelemetryProcessor>();
builder.Services.AddSingleton<RecursiveValidator>();
builder.Services.AddSingleton<FileEncryptionService>();
builder.Services.AddSingleton<SmartXDataStructures>();
builder.Services.AddSingleton<SensorService>();
builder.Services.AddSingleton<CommandStreamService>();
builder.Services.AddSingleton<TelemetryTimelineService>();
builder.Services.AddSingleton<SearchHistoryStore>();
builder.Services.AddSingleton<PredictiveActionEngine>();
builder.Services.AddSingleton<BulkImportService>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors("AllowBlazorClient");

var api = app.MapGroup("/api/v1");

// ═══════════════ Sensors ═══════════════
api.MapGet("/sensors", (SensorService service) =>
    Results.Ok(service.GetAllSensors()));

api.MapGet("/sensors/stats", (SensorService service) =>
    Results.Ok(service.GetSensorStats()));

api.MapPost("/sensors", (SensorRegistrationRequest request, SensorService service) =>
{
    var sensor = new Sensor
    {
        DeviceId = request.DeviceId,
        MacAddress = request.MacAddress,
        Location = request.Location,
        Category = request.Category
    };

    try
    {
        var registered = service.RegisterSensor(sensor);
        return Results.Created($"/api/v1/sensors/{sensor.MacAddress}", registered);
    }
    catch (Exception ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
});

// ═══════════════ Telemetry ═══════════════
api.MapGet("/telemetry/{deviceId}", (string deviceId, SensorService service) =>
    Results.Ok(service.GetSensorTelemetry(deviceId)));

api.MapGet("/telemetry/alerts", (SensorService service) =>
    Results.Ok(service.GetRecentAlerts()));

api.MapPost("/telemetry/float", async (HttpContext context, SensorService service) =>
{
    var body = await context.Request.ReadFromJsonAsync<TelemetryIngestRequest>();
    if (body == null) return Results.BadRequest("Invalid telemetry data");

    try
    {
        var packet = new TelemetryPacket<double>
        {
            DeviceId = body.DeviceId,
            MacAddress = body.MacAddress,
            SensorType = body.SensorType,
            Value = body.AsDouble(),
            Location = body.Location,
            Timestamp = DateTime.UtcNow
        };

        service.IngestTelemetry(packet);

        return Results.Ok(new { status = "success", isAnomaly = packet.IsAnomaly, severity = packet.Severity });
    }
    catch (Exception ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
});

api.MapPost("/telemetry/int", async (HttpContext context, SensorService service) =>
{
    var body = await context.Request.ReadFromJsonAsync<TelemetryIngestRequest>();
    if (body == null) return Results.BadRequest("Invalid telemetry data");

    try
    {
        var packet = new TelemetryPacket<int>
        {
            DeviceId = body.DeviceId,
            MacAddress = body.MacAddress,
            SensorType = body.SensorType,
            Value = body.AsInt(),
            Location = body.Location,
            Timestamp = DateTime.UtcNow
        };

        service.IngestTelemetry(packet);

        return Results.Ok(new { status = "success", isAnomaly = packet.IsAnomaly, severity = packet.Severity });
    }
    catch (Exception ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
});

api.MapPost("/telemetry/bool", async (HttpContext context, SensorService service) =>
{
    var body = await context.Request.ReadFromJsonAsync<TelemetryIngestRequest>();
    if (body == null) return Results.BadRequest("Invalid telemetry data");

    try
    {
        var packet = new TelemetryPacket<bool>
        {
            DeviceId = body.DeviceId,
            MacAddress = body.MacAddress,
            SensorType = body.SensorType,
            Value = body.AsBool(),
            Location = body.Location,
            Timestamp = DateTime.UtcNow
        };

        service.IngestTelemetry(packet);

        return Results.Ok(new { status = "success", isAnomaly = packet.IsAnomaly, severity = packet.Severity });
    }
    catch (Exception ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
});

// ═══════════════ Attachments ═══════════════
api.MapPost("/sensors/{macAddress}/attachment", async (string macAddress, HttpContext context, SensorService service) =>
{
    var file = context.Request.Form.Files.FirstOrDefault();
    if (file == null) return Results.BadRequest("No file uploaded");

    try
    {
        await service.AttachFileToSensor(macAddress, file);
        return Results.Ok(new { status = "success", filename = file.FileName });
    }
    catch (Exception ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
});

api.MapGet("/sensors/{macAddress}/attachments", (string macAddress, SensorService service) =>
{
    try
    {
        return Results.Ok(service.GetAttachmentsForSensor(macAddress));
    }
    catch (Exception ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
});

// ═══════════════ Validation ═══════════════
api.MapGet("/validate/{facility}/{zone}/{subzone}/{node}",
    (string facility, string zone, string subzone, string node, RecursiveValidator validator) =>
    {
        var tree = RecursiveValidator.BuildSampleDeviceTree();
        var path = new List<string> { facility, zone, subzone, node };
        var isValid = validator.ValidateDeviceTree(tree, path);

        return Results.Ok(new
        {
            isValid,
            path = string.Join(" -> ", path),
            totalNodes = validator.CountNodes(tree),
            nodeCount = validator.FindNodesByType(tree, "Node").Count,
            error = isValid ? null : tree.ValidationError
        });
    });

api.MapGet("/validate/find/{deviceId}", (string deviceId, RecursiveValidator validator) =>
{
    var tree = RecursiveValidator.BuildSampleDeviceTree();
    var found = validator.FindDeviceRecursive(tree, deviceId);
    var path = found != null ? validator.GetDevicePath(tree, deviceId) : "Not found";

    return Results.Ok(new { found = found != null, deviceId, path });
});

// ═══════════════ Command Stream ═══════════════

api.MapGet("/command-stream/queue", (CommandStreamService svc) =>
    Results.Ok(new
    {
        depth = svc.QueueDepth,
        packets = svc.PeekQueue()
    }));

api.MapPost("/command-stream/queue/dequeue", (CommandStreamService svc) =>
{
    var packet = svc.DequeuePacket();
    return packet == null
        ? Results.Ok(new { message = "Queue empty" })
        : Results.Ok(packet);
});

api.MapGet("/command-stream/commands", (CommandStreamService svc) =>
    Results.Ok(svc.GetAllCommands()));

api.MapGet("/command-stream/stack", (CommandStreamService svc) =>
    Results.Ok(new
    {
        depth = svc.StackDepth,
        commands = svc.PeekCommandStack()
    }));

api.MapPost("/command-stream/issue", (DeviceCommand command, CommandStreamService svc) =>
{
    if (string.IsNullOrEmpty(command.DeviceId) || string.IsNullOrEmpty(command.CommandType))
        return Results.BadRequest("DeviceId and Action are required");

    var issued = svc.IssueCommand(command);
    return Results.Ok(issued);
});

api.MapPost("/command-stream/undo", (CommandStreamService svc) =>
{
    var undone = svc.UndoLastCommand();
    return undone == null
        ? Results.Ok(new { message = "Nothing to undo" })
        : Results.Ok(undone);
});

api.MapGet("/command-stream/stats", (CommandStreamService svc) =>
    Results.Ok(new
    {
        queueDepth = svc.QueueDepth,
        stackDepth = svc.StackDepth,
        uniqueCommandTypes = svc.UniqueCommandTypeCount,
        issuedTypes = svc.GetIssuedCommandTypes()
    }));

// ═══════════════ Priority & Timeline ═══════════════

api.MapGet("/command-stream/priority", (SensorService svc) =>
    Results.Ok(svc.GetPriorityAlerts()));

api.MapGet("/command-stream/timeline", (SensorService svc, DateTime? from, DateTime? to) =>
    Results.Ok(svc.GetTimeline(from, to)));

api.MapGet("/command-stream/disconnected", (SensorService svc) =>
    Results.Ok(new
    {
        count = svc.DisconnectedCount,
        devices = svc.GetDisconnectedDevices()
    }));

api.MapPost("/command-stream/disconnected/{macAddress}", (string macAddress, SensorService svc) =>
{
    svc.MarkDeviceDisconnected(macAddress);
    return Results.Ok(new { status = "marked", macAddress });
});

api.MapDelete("/command-stream/disconnected/{macAddress}", (string macAddress, SensorService svc) =>
{
    svc.MarkDeviceReconnected(macAddress);
    return Results.Ok(new { status = "reconnected", macAddress });
});

// ═══════════════ Predictive Engine ═══════════════

api.MapGet("/predictions/suggestions", (PredictiveActionEngine engine) =>
    Results.Ok(engine.GetSuggestions()));

api.MapGet("/predictions/top-searches", (PredictiveActionEngine engine) =>
    Results.Ok(engine.GetTopSearchTerms()));

api.MapPost("/predictions/search", (SearchRecord record, PredictiveActionEngine engine) =>
{
    engine.RecordSearch(record.Term, record.Context);
    return Results.Ok(new { status = "recorded" });
});

api.MapPost("/predictions/command", (CommandRecord record, PredictiveActionEngine engine) =>
{
    engine.RecordCommand(record.DeviceId, record.CommandType);
    return Results.Ok(new { status = "recorded" });
});

api.MapPost("/predictions/filter", (FilterRecord record, PredictiveActionEngine engine) =>
{
    engine.RecordFilter(record.Value);
    return Results.Ok(new { status = "recorded" });
});

api.MapGet("/predictions/stats", (PredictiveActionEngine engine) =>
    Results.Ok(new { eventCount = engine.HistoryEventCount }));

// ═══════════════ Data Structures Diagnostic ═══════════════

api.MapGet("/data-structures", (SmartXDataStructures data) =>
    Results.Ok(new
    {
        telemetryQueue = data.TelemetryQueue.Count,
        criticalAlertQueue = data.CriticalAlertQueue.Count,
        commandUndoStack = data.CommandUndoStack.Count,
        deviceRegistry = data.DeviceRegistry.Count,
        sensorTimeline = data.SensorTimeline.Count,
        disconnectedNodes = data.DisconnectedNodes.Count,
        activeAlertDevices = data.ActiveAlertDevices.Count,
        commandLog = data.CommandLog.Count,
        uniqueCommandTypes = data.UniqueCommandTypes.Count,
        recentTelemetry = data.RecentTelemetry.Count,
        snapshot = data.GetSnapshot()
    }));

// ═══════════════ Bulk Device Import ═══════════════
api.MapPost("/sensors/bulk-import", async (HttpContext context, BulkImportService importer) =>
{
    var file = context.Request.Form.Files.FirstOrDefault();
    if (file == null) return Results.BadRequest("No file uploaded");

    try
    {
        var result = await importer.ImportAsync(file);
        return Results.Ok(result);
    }
    catch (Exception ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
});

// ═══════════════ Part 3: Trees & Graphs ═══════════════

api.MapGet("/telemetry/range", (DateTime start, DateTime end, SensorService svc) =>
    Results.Ok(svc.GetHistoricalRange(start, end)));

api.MapGet("/topology/graph", (SensorService svc) =>
    Results.Ok(svc.GetMeshNetwork().GetAdjacencyList()));

api.MapGet("/topology/mst", (SensorService svc) =>
    Results.Ok(svc.GetMeshNetwork().GetMinimumSpanningTree().ToList()));

api.MapGet("/topology/bfs/{mac}", (string mac, SensorService svc) =>
    Results.Ok(svc.GetMeshNetwork().BFS(mac)));

app.Run();