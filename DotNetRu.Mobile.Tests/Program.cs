namespace DotNetRu.Mobile.Tests;

internal static partial class Program
{
    private static async Task Main()
    {
        CheckArchive();
        await RunFeedTests();
        await CheckCalendarAsync();
        Console.WriteLine("Mobile checks passed.");
    }

    private static void Check(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException(message);
        }
    }
}
