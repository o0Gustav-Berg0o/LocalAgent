// Given code (Course 2, Lesson 3, Exercise 7). Copy to Shared/Providers/ProviderErrors.cs.
using System.ClientModel;
using System.Net.Sockets;

namespace LocalAgent.Shared.Providers;

// The message is for the user: the endpoint, the kind of failure, and one line of advice.
// The loop catches this type and prints Message only, without a stack trace.
public sealed class ProviderException(string message, Exception inner) : Exception(message, inner);

public static class ProviderErrors
{
    // Turns an error from the model server into a ProviderException. Your provider calls it in its
    // catch block (Exercise 7). Do not call it when the user cancelled (Esc): check the
    // cancellation token first, and let that OperationCanceledException through unchanged.
    // It looks through the whole chain of inner exceptions, because the client library wraps the
    // network error in one or more layers.
    public static ProviderException Describe(Exception error, string endpoint)
    {
        var chain = Chain(error).ToList();

        if (chain.OfType<SocketException>().Any(s => s.SocketErrorCode == SocketError.ConnectionRefused))
            return new ProviderException(
                $"{endpoint}: connection refused. The server is not running, or the port is wrong. " +
                "Start llama-server, or check chatEndpoint in settings.json.", error);

        if (chain.Any(e => e is TimeoutException or TaskCanceledException))
            return new ProviderException(
                $"{endpoint}: timed out. The server is busy or still starting, or the answer is very long. " +
                "timeoutSeconds in settings.json sets the limit.", error);

        if (StatusCode(chain) == 404)
            return new ProviderException(
                $"{endpoint}: not found (404). The endpoint path is wrong, usually a missing /v1.", error);

        return new ProviderException(
            $"{endpoint}: {error.Message} Check the llama-server window for its log.", error);
    }

    // The error, then its inner error, then that one's inner error, and so on.
    private static IEnumerable<Exception> Chain(Exception error)
    {
        for (Exception? current = error; current is not null; current = current.InnerException)
            yield return current;
    }

    // The HTTP status code, if any error in the chain carries one.
    private static int? StatusCode(IEnumerable<Exception> chain)
    {
        foreach (var error in chain)
        {
            if (error is ClientResultException result && result.Status != 0)
                return result.Status;
            if (error is HttpRequestException http && http.StatusCode is { } code)
                return (int)code;
        }

        return null;
    }
}
