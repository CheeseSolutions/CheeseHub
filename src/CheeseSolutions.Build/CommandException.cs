namespace CheeseSolutions.Build;

/// <summary>A problem in the repo or its manifest that the user has to fix: reported on stderr, exit code 1.</summary>
internal sealed class CommandException(string message) : Exception(message);
