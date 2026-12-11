using CampusEventPortal.Models;
using Microsoft.Extensions.Options;
using MongoDB.Driver;

namespace CampusEventPortal.Services;

public class CampusDbService
{
    private readonly IMongoCollection<CampusEvent> _events;
    private readonly IMongoCollection<EventFeedback> _feedbacks;

    public CampusDbService(IOptions<MongoDbSettings> settings)
    {
        var cfg = settings.Value;
        var client = new MongoClient(cfg.ConnectionString);
        var db = client.GetDatabase(cfg.DatabaseName);

        _events = db.GetCollection<CampusEvent>(cfg.EventsCollection);
        _feedbacks = db.GetCollection<EventFeedback>(cfg.FeedbacksCollection);
    }

    public async Task SeedIfEmptyAsync()
    {
        if (await _events.CountDocumentsAsync(_ => true) > 0) return;

        var sampleEvents = new List<CampusEvent>
        {
            new()
            {
                Title = "Undergraduate Research Expo",
                Description = "Meet student researchers and explore projects from labs and classrooms across campus.",
                Category = "Academic",
                Status = "Upcoming",
                DateText = "Oct 15, 2026",
                TimeText = "10:00 AM - 2:00 PM",
                Venue = "Innovation Hall, Atrium",
                Organizer = "Office of Undergraduate Research",
                Semester = "Fall semester 2026"
            },
            new()
            {
                Title = "Student Organizations Fair",
                Description = "Find a club, meet student leaders, and learn how to get involved on campus this semester.",
                Category = "Org Fair",
                Status = "Upcoming",
                DateText = "Oct 22, 2026",
                TimeText = "12:00 PM - 4:00 PM",
                Venue = "Student Union, Main Quad",
                Organizer = "Office of Student Engagement",
                Semester = "Fall semester 2026"
            },
            new()
            {
                Title = "Fall Internship & Career Fair",
                Description = "Meet employers, explore internships, and get advice on your next career step.",
                Category = "Career",
                Status = "Upcoming",
                DateText = "Nov 3, 2026",
                TimeText = "11:00 AM - 3:00 PM",
                Venue = "University Center, Grand Ballroom",
                Organizer = "Career Development Center",
                Semester = "Fall semester 2026"
            },
            new()
            {
                Title = "Design Thinking Lab",
                Description = "Work in small teams to frame a problem, sketch ideas, and test a quick prototype.",
                Category = "Workshop",
                Status = "Completed",
                DateText = "Oct 8, 2026",
                TimeText = "2:00 PM - 4:00 PM",
                Venue = "Design Studio, Room 204",
                Organizer = "School of Design",
                Semester = "Fall semester 2026"
            },
            new()
            {
                Title = "Faculty Lecture: AI & Ethics",
                Description = "Examine how AI shapes everyday decisions in a faculty lecture and audience Q&A.",
                Category = "Academic",
                Status = "Completed",
                DateText = "Sep 30, 2026",
                TimeText = "4:00 PM - 5:30 PM",
                Venue = "West Hall, Lecture Theatre",
                Organizer = "Department of Philosophy",
                Semester = "Fall semester 2026"
            },
            new()
            {
                Title = "Campus Arts Showcase",
                Description = "See student artwork and hear live music at an evening celebrating campus creativity.",
                Category = "Arts & Culture",
                Status = "Completed",
                DateText = "Sep 18, 2026",
                TimeText = "6:00 PM - 8:30 PM",
                Venue = "Performing Arts Center, Gallery",
                Organizer = "School of Arts & Humanities",
                Semester = "Fall semester 2026"
            }
        };

        await _events.InsertManyAsync(sampleEvents);

        var firstCompleted = sampleEvents.First(e => e.Status == "Completed");
        await _feedbacks.InsertManyAsync(new List<EventFeedback>
        {
            new() { EventId = firstCompleted.Id!, Rating = 5, ReviewerName = "Maya Patel", Comment = "Great hands-on session and clear guidance." },
            new() { EventId = firstCompleted.Id!, Rating = 4, IsAnonymous = true, ReviewerName = "Anonymous Student", Comment = "Helpful team activity and good pacing." }
        });
    }

    public async Task<List<EventSummaryDto>> GetEventsAsync(string? search, string? filter, string? sort)
    {
        var events = await _events.Find(_ => true).ToListAsync();
        var feedbacks = await _feedbacks.Find(_ => true).ToListAsync();

        var list = events.Select(ev =>
        {
            var evFb = feedbacks.Where(f => f.EventId == ev.Id).ToList();
            return new EventSummaryDto
            {
                Id = ev.Id,
                Title = ev.Title,
                Description = ev.Description,
                Category = ev.Category,
                Status = ev.Status,
                DateText = ev.DateText,
                TimeText = ev.TimeText,
                Venue = ev.Venue,
                Organizer = ev.Organizer,
                Semester = ev.Semester,
                FeedbackCount = evFb.Count,
                AverageRating = evFb.Count > 0 ? Math.Round(evFb.Average(f => f.Rating), 1) : 0
            };
        }).ToList();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var q = search.Trim().ToLowerInvariant();
            list = list.Where(e =>
                e.Title.ToLowerInvariant().Contains(q) ||
                e.Venue.ToLowerInvariant().Contains(q) ||
                e.Organizer.ToLowerInvariant().Contains(q) ||
                e.Category.ToLowerInvariant().Contains(q)).ToList();
        }

        if (!string.IsNullOrWhiteSpace(filter) && !filter.Equals("All Events", StringComparison.OrdinalIgnoreCase))
        {
            list = list.Where(e =>
                e.Status.Equals(filter, StringComparison.OrdinalIgnoreCase) ||
                e.Category.Equals(filter, StringComparison.OrdinalIgnoreCase)).ToList();
        }

        list = sort?.ToLowerInvariant() switch
        {
            "highest_rated" => list.OrderByDescending(e => e.AverageRating).ThenBy(e => e.Title).ToList(),
            "most_reviews" => list.OrderByDescending(e => e.FeedbackCount).ThenBy(e => e.Title).ToList(),
            _ => list.OrderBy(e => e.Status == "Upcoming" ? 0 : e.Status == "Ongoing" ? 1 : 2).ThenBy(e => e.Title).ToList()
        };

        return list;
    }

    public async Task<(EventSummaryDto? Event, List<EventFeedback> Feedbacks)> GetEventDetailsAsync(string id)
    {
        var ev = await _events.Find(e => e.Id == id).FirstOrDefaultAsync();
        if (ev is null) return (null, new List<EventFeedback>());

        var fbs = await _feedbacks.Find(f => f.EventId == id).SortByDescending(f => f.CreatedAt).ToListAsync();
        var summary = new EventSummaryDto
        {
            Id = ev.Id,
            Title = ev.Title,
            Description = ev.Description,
            Category = ev.Category,
            Status = ev.Status,
            DateText = ev.DateText,
            TimeText = ev.TimeText,
            Venue = ev.Venue,
            Organizer = ev.Organizer,
            Semester = ev.Semester,
            FeedbackCount = fbs.Count,
            AverageRating = fbs.Count > 0 ? Math.Round(fbs.Average(f => f.Rating), 1) : 0
        };

        return (summary, fbs);
    }

    public async Task<CampusEvent> CreateEventAsync(CampusEvent newEvent)
    {
        newEvent.Id = null;
        newEvent.CreatedAt = DateTime.UtcNow;
        await _events.InsertOneAsync(newEvent);
        return newEvent;
    }

    public async Task<bool> UpdateEventAsync(string id, CampusEvent updated)
    {
        updated.Id = id;
        var res = await _events.ReplaceOneAsync(e => e.Id == id, updated);
        return res.MatchedCount > 0;
    }

    public async Task<bool> DeleteEventAsync(string id)
    {
        var res = await _events.DeleteOneAsync(e => e.Id == id);
        if (res.DeletedCount == 0) return false;
        await _feedbacks.DeleteManyAsync(f => f.EventId == id);
        return true;
    }

    public async Task<EventFeedback> AddFeedbackAsync(EventFeedback feedback)
    {
        feedback.Id = null;
        feedback.CreatedAt = DateTime.UtcNow;
        feedback.Rating = Math.Clamp(feedback.Rating, 1, 5);
        feedback.ReviewerName = feedback.IsAnonymous || string.IsNullOrWhiteSpace(feedback.ReviewerName)
            ? "Anonymous Student"
            : feedback.ReviewerName.Trim();

        await _feedbacks.InsertOneAsync(feedback);
        return feedback;
    }

    public async Task<DashboardStatsDto> GetDashboardAsync(string? search, string? status)
    {
        var allEvents = await _events.Find(_ => true).ToListAsync();
        var allFeedbacks = await _feedbacks.Find(_ => true).ToListAsync();

        var summaries = allEvents.Select(ev =>
        {
            var fbs = allFeedbacks.Where(f => f.EventId == ev.Id).ToList();
            return new EventSummaryDto
            {
                Id = ev.Id,
                Title = ev.Title,
                Description = ev.Description,
                Category = ev.Category,
                Status = ev.Status,
                DateText = ev.DateText,
                TimeText = ev.TimeText,
                Venue = ev.Venue,
                Organizer = ev.Organizer,
                Semester = ev.Semester,
                FeedbackCount = fbs.Count,
                AverageRating = fbs.Count > 0 ? Math.Round(fbs.Average(f => f.Rating), 1) : 0
            };
        }).ToList();

        var filtered = summaries;
        if (!string.IsNullOrWhiteSpace(search))
        {
            var q = search.Trim().ToLowerInvariant();
            filtered = filtered.Where(e =>
                e.Title.ToLowerInvariant().Contains(q) ||
                e.Category.ToLowerInvariant().Contains(q) ||
                e.Venue.ToLowerInvariant().Contains(q)).ToList();
        }
        if (!string.IsNullOrWhiteSpace(status) && !status.Equals("All statuses", StringComparison.OrdinalIgnoreCase))
        {
            filtered = filtered.Where(e => e.Status.Equals(status, StringComparison.OrdinalIgnoreCase)).ToList();
        }

        return new DashboardStatsDto
        {
            TotalEvents = allEvents.Count,
            UpcomingEvents = allEvents.Count(e => e.Status.Equals("Upcoming", StringComparison.OrdinalIgnoreCase)),
            TotalFeedbackSubmitted = allFeedbacks.Count,
            OverallEventRating = allFeedbacks.Count > 0 ? Math.Round(allFeedbacks.Average(f => f.Rating), 1) : 0,
            Events = filtered
        };
    }
}