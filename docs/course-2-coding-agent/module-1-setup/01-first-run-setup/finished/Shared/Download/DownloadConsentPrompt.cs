// Finished code (Course 2, Lesson 1, Exercise 6 step 2): Shared/Download/DownloadConsentPrompt.cs.
namespace LocalAgent.Shared.Download;

public static class DownloadConsentPrompt
{
    // Shows four things and waits for an exact answer.
    // It returns true only for the exact text "yes". Enter, "y", "Yes ", and closed input
    // (ReadLine returns null) all cancel.
    public static bool Ask(Uri source, string fileName, long? sizeBytes, string destinationFolder,
        TextReader input, TextWriter output)
    {
        output.WriteLine($"Source:      {source.Host}");
        output.WriteLine($"Full URL:    {source}");
        output.WriteLine($"File:        {fileName}");
        output.WriteLine($"Size:        {(sizeBytes is null ? "unknown" : $"{sizeBytes / 1_000_000_000.0:F1} GB")}");
        output.WriteLine($"Destination: {destinationFolder}");
        output.Write("Type 'yes' to download, anything else to cancel: ");
        return input.ReadLine() == "yes";
    }
}
