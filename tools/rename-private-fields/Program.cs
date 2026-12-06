// Renames private instance fields (and private non-readonly statics) to _camelCase across a solution with Roslyn's renamer.
using Microsoft.Build.Locator;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.MSBuild;
using Microsoft.CodeAnalysis.Rename;

MSBuildLocator.RegisterDefaults();
await Run(args[0]);

static async Task Run(string slnPath)
{
    using var ws = MSBuildWorkspace.Create();
    ws.RegisterWorkspaceFailedHandler(e => { if (e.Diagnostic.Kind == WorkspaceDiagnosticKind.Failure) Console.Error.WriteLine("ws: " + e.Diagnostic.Message); });
    var solution = await ws.OpenSolutionAsync(slnPath);
    var renamed = 0;
    while (true)
    {
        IFieldSymbol? next = null;
        foreach (var project in solution.Projects)
        {
            var comp = await project.GetCompilationAsync();
            if (comp is null) continue;
            foreach (var tree in comp.SyntaxTrees)
            {
                if (tree.FilePath.Contains("/obj/")) continue;
                var model = comp.GetSemanticModel(tree);
                foreach (var decl in (await tree.GetRootAsync()).DescendantNodes().OfType<Microsoft.CodeAnalysis.CSharp.Syntax.VariableDeclaratorSyntax>())
                {
                    if (model.GetDeclaredSymbol(decl) is not IFieldSymbol f) continue;
                    if (f.DeclaredAccessibility != Accessibility.Private || f.IsConst || (f.IsStatic && f.IsReadOnly) || f.IsImplicitlyDeclared) continue;
                    if (f.Name.StartsWith('_')) continue;
                    next = f; break;
                }
                if (next != null) break;
            }
            if (next != null) break;
        }
        if (next is null) break;
        var name = "_" + char.ToLowerInvariant(next.Name[0]) + next.Name[1..];
        solution = await Renamer.RenameSymbolAsync(solution, next, new SymbolRenameOptions(), name);
        renamed++;
        Console.WriteLine($"{next.ContainingType.Name}.{next.Name} -> {name}");
    }
    if (!ws.TryApplyChanges(solution)) throw new Exception("apply failed");
    Console.WriteLine($"renamed {renamed}");
}
