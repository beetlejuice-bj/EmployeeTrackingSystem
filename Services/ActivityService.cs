using EmployeeTrackingSystem.Data;
using EmployeeTrackingSystem.Models;
using EmployeeTrackingSystem.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace EmployeeTrackingSystem.Services;

public class ActivityService : IActivityService
{
    private readonly ApplicationDbContext _ctx;
    private readonly ILogger<ActivityService> _log;

    public ActivityService(ApplicationDbContext ctx, ILogger<ActivityService> log)
    {
        _ctx = ctx; _log = log;
    }

    public async Task<WorkSession?> GetOpenSessionAsync(int employeeId) =>
        await _ctx.WorkSessions
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.EmployeeId == employeeId
                                   && s.SessionStatus == SessionStatus.Open);

    public async Task<WorkSession> StartSessionAsync(int employeeId)
    {
        // Close any stale open sessions first
        var stale = await _ctx.WorkSessions
            .Where(s => s.EmployeeId == employeeId && s.SessionStatus == SessionStatus.Open)
            .ToListAsync();
        foreach (var s in stale)
        {
            s.EndTime       = DateTime.UtcNow;
            s.SessionStatus = SessionStatus.Closed;
        }

        var session = new WorkSession
        {
            EmployeeId    = employeeId,
            StartTime     = DateTime.UtcNow,
            SessionStatus = SessionStatus.Open
        };
        _ctx.WorkSessions.Add(session);
        await _ctx.SaveChangesAsync();

        // Seed first Active log entry
        _ctx.ActivityLogs.Add(new ActivityLog
        {
            WorkSessionId     = session.WorkSessionId,
            ActivityType      = "Active",
            StartTime         = session.StartTime,
            EndTime           = session.StartTime,
            DurationInSeconds = 0
        });
        await _ctx.SaveChangesAsync();

        _log.LogInformation("WorkSession started for employee {Id}", employeeId);
        return session;
    }

    public async Task<WorkSession?> CloseSessionAsync(int employeeId)
    {
        var session = await _ctx.WorkSessions
            .Include(s => s.ActivityLogs)
            .FirstOrDefaultAsync(s => s.EmployeeId == employeeId
                                   && s.SessionStatus == SessionStatus.Open);
        if (session is null) return null;

        var now = DateTime.UtcNow;

        // Close any open activity log (the last one with EndTime == StartTime)
        var lastLog = session.ActivityLogs
            .OrderByDescending(l => l.StartTime)
            .FirstOrDefault();
        if (lastLog is not null && lastLog.EndTime == lastLog.StartTime)
        {
            lastLog.EndTime           = now;
            lastLog.DurationInSeconds = (int)(now - lastLog.StartTime).TotalSeconds;
        }

        session.EndTime       = now;
        session.SessionStatus = SessionStatus.Closed;
        await _ctx.SaveChangesAsync();

        _log.LogInformation("WorkSession closed for employee {Id}", employeeId);
        return session;
    }

    /// <summary>
    /// Called by the browser every 30 seconds with the current activity type.
    /// Closes the previous interval and opens a new one if the type changed.
    /// Never trusts client-submitted duration.
    /// </summary>
    public async Task RecordHeartbeatAsync(int employeeId, string activityType)
    {
        // Normalise
        activityType = activityType switch
        {
            "Active" or "Idle" or "Away" => activityType,
            _ => "Active"
        };

        var session = await _ctx.WorkSessions
            .Include(s => s.ActivityLogs)
            .FirstOrDefaultAsync(s => s.EmployeeId == employeeId
                                   && s.SessionStatus == SessionStatus.Open);
        if (session is null) return;

        var now     = DateTime.UtcNow;
        var lastLog = session.ActivityLogs
            .OrderByDescending(l => l.StartTime)
            .FirstOrDefault();

        if (lastLog is null)
        {
            // Should not happen after StartSession, but guard anyway
            _ctx.ActivityLogs.Add(new ActivityLog
            {
                WorkSessionId     = session.WorkSessionId,
                ActivityType      = activityType,
                StartTime         = now,
                EndTime           = now,
                DurationInSeconds = 0
            });
        }
        else if (lastLog.ActivityType == activityType)
        {
            // Same type — just extend the interval
            lastLog.EndTime           = now;
            lastLog.DurationInSeconds = (int)(now - lastLog.StartTime).TotalSeconds;
        }
        else
        {
            // Type changed — seal old interval and open new one
            lastLog.EndTime           = now;
            lastLog.DurationInSeconds = (int)(now - lastLog.StartTime).TotalSeconds;

            _ctx.ActivityLogs.Add(new ActivityLog
            {
                WorkSessionId     = session.WorkSessionId,
                ActivityType      = activityType,
                StartTime         = now,
                EndTime           = now,
                DurationInSeconds = 0
            });
        }

        await _ctx.SaveChangesAsync();
    }

    public async Task<ActivitySummaryVm> GetSessionSummaryAsync(int employeeId)
    {
        var session = await _ctx.WorkSessions
            .Include(s => s.ActivityLogs)
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.EmployeeId == employeeId
                                   && s.SessionStatus == SessionStatus.Open);

        if (session is null)
        {
            // Check last closed session for today
            var today = DateTime.UtcNow.Date;
            session = await _ctx.WorkSessions
                .Include(s => s.ActivityLogs)
                .AsNoTracking()
                .Where(s => s.EmployeeId == employeeId && s.StartTime.Date == today)
                .OrderByDescending(s => s.StartTime)
                .FirstOrDefaultAsync();
        }

        if (session is null) return new ActivitySummaryVm();

        var logs = session.ActivityLogs.OrderBy(l => l.StartTime).ToList();

        double activeSec = logs.Where(l => l.ActivityType == "Active").Sum(l => l.DurationInSeconds);
        double idleSec   = logs.Where(l => l.ActivityType == "Idle").Sum(l => l.DurationInSeconds);
        double awaySec   = logs.Where(l => l.ActivityType == "Away").Sum(l => l.DurationInSeconds);
        double totalSec  = activeSec + idleSec + awaySec;

        var currentState = session.SessionStatus == SessionStatus.Open
            ? (logs.LastOrDefault()?.ActivityType ?? "Active")
            : "Inactive";

        return new ActivitySummaryVm
        {
            WorkSessionId   = session.WorkSessionId,
            SessionOpen     = session.SessionStatus == SessionStatus.Open,
            CurrentState    = currentState,
            TotalMinutes    = totalSec  / 60.0,
            ActiveMinutes   = activeSec / 60.0,
            IdleMinutes     = idleSec   / 60.0,
            AwayMinutes     = awaySec   / 60.0,
            SessionStart    = session.StartTime,
            Timeline        = logs.Select(l => new ActivityTimelineItem
            {
                Type    = l.ActivityType,
                Start   = l.StartTime,
                End     = l.EndTime,
                Seconds = l.DurationInSeconds
            })
        };
    }
}
