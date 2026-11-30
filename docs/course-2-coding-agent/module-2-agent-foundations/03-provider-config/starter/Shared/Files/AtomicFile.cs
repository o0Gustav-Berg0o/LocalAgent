// Given code (Course 2, Lesson 3, Exercise 4). Copy to Shared/Files/AtomicFile.cs.
namespace LocalAgent.Shared.Files;

// Writes a file so that a crash in the middle never leaves a half-written file under the real
// name: write to a temporary file next to it, then replace the real file in one step.
// The settings store (Lesson 4) and the plan file (Lesson 14) use it, and the write tools
// (Lesson 7) build their own checks around the same idea.
public static class AtomicFile
{
    public static void Write(string path, byte[] content)
    {
        var fullPath = Path.GetFullPath(path);
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);

        // In the same folder as the target, so the move below is a rename on one drive.
        var tempPath = fullPath + ".tmp";
        try
        {
            using (var stream = new FileStream(tempPath, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                stream.Write(content);
                stream.Flush(flushToDisk: true);   // on disk before the rename, not only in a buffer
            }

            File.Move(tempPath, fullPath, overwrite: true);   // the replace is one step
        }
        catch
        {
            // The real file is untouched. Remove the partial temporary file, then report the error.
            try
            {
                if (File.Exists(tempPath))
                    File.Delete(tempPath);
            }
            catch (Exception cleanup) when (cleanup is IOException or UnauthorizedAccessException)
            {
                // Leave it; the original error below is the one that matters.
            }

            throw;
        }
    }
}
