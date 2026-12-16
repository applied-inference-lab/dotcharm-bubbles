namespace DotCharm.Bubbles.Internal;

internal static class IdGenerator
{
    private static long _lastId;

    public static int Next() => (int)Interlocked.Increment(ref _lastId);
}
