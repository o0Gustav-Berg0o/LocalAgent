// Finished code (Course 2, Lesson 1, Exercise 2 Part E): Features/FirstRun/LastScan.cs.
namespace LocalAgent.Features.FirstRun;

// The verified scan from the last completed setup, kept in %LOCALAPPDATA%\LocalAgent\last-scan.json.
public record LastScan(
    int Version,                // 1; read the same way as settings.json's version
    DateTimeOffset ScannedAt,   // shown to the user: "Earlier scan from 2026-11-20"
    string MainFolder,          // the main folder the user confirmed in that setup
    MachineInfo Info,           // the facts after the user's corrections
    string[] UserSetValues);    // the keys the user corrected, as in settings.json
