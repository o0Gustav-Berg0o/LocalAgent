// Given code (Course 2, Lesson 1, minimum). Copy to Shared/Config/AppSettings.Folders.cs.
// Add "partial" to the RAG course's AppSettings:  public static partial class AppSettings
// If your settings class has another name, use that name here.
namespace LocalAgent.Shared.Config;

public static partial class AppSettings
{
    // The agent's own folder: sessions, logs, hooks.json, mcp-servers.json (README section 3.8).
    // A fixed default is enough while you are the only user. The full track asks for it in setup.
    public static readonly string MainFolder =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "LocalAgent");
}
