using CampusEventPortal.Models;
using CampusEventPortal.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<MongoDbSettings>(
    builder.Configuration.GetSection("MongoDbSettings"));
builder.Services.AddSingleton<CampusDbService>();

var app = builder.Build();

app.UseDefaultFiles();
app.UseStaticFiles();

using (var scope = app.Services.CreateScope())
{
    var dbService = scope.ServiceProvider.GetRequiredService<CampusDbService>();
    await dbService.SeedIfEmptyAsync();
}

app.MapGet("/api/events", async (
    string? search,
    string? filter,
    string? sort,
    CampusDbService db) =>
{
    var events = await db.GetEventsAsync(search, filter, sort);
    return Results.Ok(events);
});

app.MapGet("/api/events/{id}", async (string id, CampusDbService db) =>
{
    var (ev, feedbacks) = await db.GetEventDetailsAsync(id);
    return ev is null ? Results.NotFound() : Results.Ok(new { @event = ev, feedbacks });
});

app.MapPost("/api/events", async (CampusEvent newEvent, CampusDbService db) =>
{
    var created = await db.CreateEventAsync(newEvent);
    return Results.Created($"/api/events/{created.Id}", created);
});

app.MapPut("/api/events/{id}", async (string id, CampusEvent updated, CampusDbService db) =>
{
    var ok = await db.UpdateEventAsync(id, updated);
    return ok ? Results.NoContent() : Results.NotFound();
});

app.MapDelete("/api/events/{id}", async (string id, CampusDbService db) =>
{
    var ok = await db.DeleteEventAsync(id);
    return ok ? Results.NoContent() : Results.NotFound();
});

app.MapPost("/api/events/{id}/feedback", async (string id, EventFeedback feedback, CampusDbService db) =>
{
    feedback.EventId = id;
    var created = await db.AddFeedbackAsync(feedback);
    return Results.Created($"/api/events/{id}/feedback/{created.Id}", created);
});

app.MapGet("/api/dashboard", async (
    string? search,
    string? status,
    CampusDbService db) =>
{
    var stats = await db.GetDashboardAsync(search, status);
    return Results.Ok(stats);
});

app.Run();