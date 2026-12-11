using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace CampusEventPortal.Models;

public class MongoDbSettings
{
    public string ConnectionString { get; set; } = string.Empty;
    public string DatabaseName { get; set; } = string.Empty;
    public string EventsCollection { get; set; } = "Events";
    public string FeedbacksCollection { get; set; } = "Feedbacks";
}

public class CampusEvent
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string? Id { get; set; }

    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Category { get; set; } = "Academic";
    public string Status { get; set; } = "Upcoming";
    public string DateText { get; set; } = string.Empty;
    public string TimeText { get; set; } = string.Empty;
    public string Venue { get; set; } = string.Empty;
    public string Organizer { get; set; } = string.Empty;
    public string Semester { get; set; } = "Fall semester 2026";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class EventFeedback
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string? Id { get; set; }

    [BsonRepresentation(BsonType.ObjectId)]
    public string EventId { get; set; } = string.Empty;

    public int Rating { get; set; }
    public bool IsAnonymous { get; set; } = false;
    public string ReviewerName { get; set; } = string.Empty;
    public string Comment { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class EventSummaryDto
{
    public string? Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string DateText { get; set; } = string.Empty;
    public string TimeText { get; set; } = string.Empty;
    public string Venue { get; set; } = string.Empty;
    public string Organizer { get; set; } = string.Empty;
    public string Semester { get; set; } = string.Empty;
    public double AverageRating { get; set; }
    public int FeedbackCount { get; set; }
}

public class DashboardStatsDto
{
    public int TotalEvents { get; set; }
    public int UpcomingEvents { get; set; }
    public int TotalFeedbackSubmitted { get; set; }
    public double OverallEventRating { get; set; }
    public List<EventSummaryDto> Events { get; set; } = new();
}