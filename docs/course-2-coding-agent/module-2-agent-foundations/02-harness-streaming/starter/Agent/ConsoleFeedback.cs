// Given code (Course 2, Lesson 2, Exercises 5 and 6). Copy to Agent/ConsoleFeedback.cs.
using System.Diagnostics;

namespace LocalAgent.Agent;

// Screen code for the time an answer streams: the working indicator, and the Esc watcher.
// This is the only code that draws the indicator or reads keys during a stream (README
// section 4.5). Module 7, Lesson 21 moves it out of Agent/.
//
// What you write in AgentLoop is when to start and stop them, and what the history holds
// after a cancel. The usual shape:
//
//   using var answer = new CancellationTokenSource();       // Esc cancels this one
//   using var indicatorStop = new CancellationTokenSource();
//   using var watcherStop = new CancellationTokenSource();
//   var indicator = ConsoleFeedback.ShowWorkingIndicator(indicatorStop.Token);
//   var watcher = ConsoleFeedback.WatchForEscapeAsync(answer, watcherStop.Token);
//   try
//   {
//       // stream with answer.Token; on the first text: indicatorStop.Cancel(); await indicator;
//   }
//   finally
//   {
//       indicatorStop.Cancel(); watcherStop.Cancel();
//       await indicator; await watcher;
//   }
internal static class ConsoleFeedback
{
    // Writes "working Ns" on the current line once a second, until the token is cancelled.
    // On cancel it clears the line and returns. Cancel, then await the task before you write
    // the first token: the line is cleared on the way out, so the token starts on a clean line.
    public static async Task ShowWorkingIndicator(CancellationToken cancellationToken)
    {
        var watch = Stopwatch.StartNew();
        var written = 0;
        try
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                var text = $"working {watch.Elapsed.TotalSeconds:F0}s";
                Console.Write("\r" + text);
                written = text.Length;
                await Task.Delay(1000, cancellationToken);
            }
        }
        catch (OperationCanceledException)
        {
            // Cancelled while waiting: the normal way to stop.
        }
        finally
        {
            // Overwrite what was written with spaces, and go back to the start of the line.
            if (written > 0)
                Console.Write("\r" + new string(' ', written) + "\r");
        }
    }

    // Watches for Esc while an answer streams. It checks Console.KeyAvailable, so it never blocks.
    // Esc cancels answer, and the watcher returns. It also returns when stop is cancelled, which
    // the caller does when the answer ends. Await it before you dispose answer.
    // Other keys pressed during the stream are read and dropped, so they do not appear in the
    // next prompt.
    public static async Task WatchForEscapeAsync(CancellationTokenSource answer, CancellationToken stop)
    {
        // With redirected input (a test, or a pipe) there is no keyboard to watch.
        if (Console.IsInputRedirected)
            return;

        try
        {
            while (!stop.IsCancellationRequested)
            {
                while (Console.KeyAvailable)
                {
                    if (Console.ReadKey(intercept: true).Key == ConsoleKey.Escape)
                    {
                        answer.Cancel();
                        return;
                    }
                }

                await Task.Delay(50, stop);
            }
        }
        catch (OperationCanceledException)
        {
            // stop was cancelled: the answer ended.
        }
    }
}
