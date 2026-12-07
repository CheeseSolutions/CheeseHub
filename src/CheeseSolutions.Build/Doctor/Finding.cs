namespace CheeseSolutions.Build.Doctor;

/// <summary>
/// One way a repo differs from the standards. <paramref name="Id"/> is stable (a cheese.json exception names it);
/// <paramref name="Requirement"/> is the row in CheeseHub docs/standards/requirements.md.
/// </summary>
internal sealed record Finding(string Id, string Requirement, string Message);
