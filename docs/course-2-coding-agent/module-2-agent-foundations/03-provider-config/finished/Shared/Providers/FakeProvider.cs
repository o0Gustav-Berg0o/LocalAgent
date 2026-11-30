// Finished code (Course 2, Lesson 3, Exercise 2): Shared/Providers/FakeProvider.cs.
using System.Runtime.CompilerServices;
using Microsoft.Extensions.AI;

namespace LocalAgent.Shared.Providers;

// Streams a fixed answer in three pieces. Never makes a network call, so the loop can run, and be
// tested, without a model server.
public sealed class FakeProvider(string answer = "This answer comes from the fake provider.") : IChatProvider
{
    public async IAsyncEnumerable<ChatResponseUpdate> StreamAsync(
        IEnumerable<ChatMessage> history,
        IList<AITool> tools,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        foreach (var piece in Split(answer, 3))
        {
            // A short pause, so the working indicator and the streaming can be seen. The token is
            // passed on, so Esc stops the fake answer as it stops a real one.
            await Task.Delay(300, cancellationToken);
            yield return new ChatResponseUpdate(ChatRole.Assistant, piece);
        }
    }

    // "abcdefghi" in 3 pieces: "abc", "def", "ghi". The last piece takes what is left.
    private static IEnumerable<string> Split(string text, int pieces)
    {
        var size = Math.Max(1, (int)Math.Ceiling(text.Length / (double)pieces));
        for (var start = 0; start < text.Length; start += size)
            yield return text.Substring(start, Math.Min(size, text.Length - start));
    }
}
