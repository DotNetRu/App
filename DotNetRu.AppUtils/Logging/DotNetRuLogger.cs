using System;
using System.Diagnostics;

namespace DotNetRu.AppUtils.Logging;

public static class DotNetRuLogger
{
    // Exceptions may contain request URLs, identifiers or search terms.
    public static void Report(Exception exception) => Debug.WriteLine($"DotNetRu: {exception.GetType().Name}");
}
