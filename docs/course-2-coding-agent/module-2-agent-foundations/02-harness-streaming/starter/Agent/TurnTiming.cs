// Given code (Course 2, Lesson 2, Exercise 7). Copy to Agent/TurnTiming.cs.
using System.Globalization;

namespace LocalAgent.Agent;

// One per turn. You measure the three values with Stopwatch in AgentLoop; this record only
// prints them. FirstToken is null for a tool-only answer. Tools is the sum of the time measured
// around each tool call.
public record TurnTiming(TimeSpan? FirstToken, TimeSpan Total, TimeSpan Tools)
{
    // "[timing] first token 1.8s, total 14.2s, tools 3.1s". A part that is null or zero is left out.
    public override string ToString()
    {
        var parts = new List<string>();
        if (FirstToken is { } first)
            parts.Add(string.Create(CultureInfo.InvariantCulture, $"first token {first.TotalSeconds:F1}s"));
        parts.Add(string.Create(CultureInfo.InvariantCulture, $"total {Total.TotalSeconds:F1}s"));
        if (Tools > TimeSpan.Zero)
            parts.Add(string.Create(CultureInfo.InvariantCulture, $"tools {Tools.TotalSeconds:F1}s"));
        return "[timing] " + string.Join(", ", parts);
    }
}
