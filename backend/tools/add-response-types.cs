#:package Microsoft.CodeAnalysis.CSharp@4.14.0

// Adds [ProducesEnvelope<TOut>] to the actions of one module's controllers (docs/architecture/en/api-docs.md §6).
// For each action that answers `(await sender.Send(new XQuery(...))).ToActionResult(...)`, TOut is read from
// X's QueryBase<TIn, TOut> / CommandBase<TIn, TOut>. Everything else is listed for a hand edit.
//
//   dotnet run backend/tools/add-response-types.cs -- <Module> [--dry-run]

using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

const string AttributeNamespace = "Pottmayer.Tars.Web.Http.AspNetCore.Attributes";
const string TarsVersion = "0.9.0";

if (args.Length == 0)
{
    Console.Error.WriteLine("usage: add-response-types.cs <Module> [--dry-run]");
    return 1;
}

var module = args[0];
var dryRun = args.Contains("--dry-run");
var src = Path.GetFullPath(Path.Combine(AppContext.GetData("EntryPointFileDirectoryPath") as string ?? ".", "..", "src"));
var moduleDir = Path.Combine(src, "Modules", module);
if (!Directory.Exists(moduleDir))
{
    Console.Error.WriteLine($"no module at {moduleDir}");
    return 1;
}

static bool IsSource(string path) =>
    !path.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}")
    && !path.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}");

// Every type declared in the solution's sources: name -> namespaces, to know which usings a TOut needs.
var trees = Directory.EnumerateFiles(src, "*.cs", SearchOption.AllDirectories)
    .Where(IsSource)
    .Select(path => CSharpSyntaxTree.ParseText(File.ReadAllText(path), path: path))
    .ToList();

var typeNamespaces = new Dictionary<string, HashSet<string>>();
var requests = new Dictionary<string, (TypeSyntax Out, CompilationUnitSyntax Unit, string Namespace)>();
foreach (var tree in trees)
{
    var unit = tree.GetCompilationUnitRoot();
    foreach (var type in unit.DescendantNodes().OfType<BaseTypeDeclarationSyntax>())
    {
        var ns = NamespaceOf(type);
        if (!typeNamespaces.TryGetValue(type.Identifier.Text, out var set))
            typeNamespaces[type.Identifier.Text] = set = [];
        set.Add(ns);

        // Only the module's own queries and commands.
        if (!tree.FilePath.StartsWith(moduleDir, StringComparison.OrdinalIgnoreCase) || type.BaseList is null)
            continue;
        foreach (var baseType in type.BaseList.Types)
        {
            if (baseType.Type is GenericNameSyntax { Identifier.Text: "QueryBase" or "CommandBase", TypeArgumentList.Arguments.Count: 2 } g)
                requests[type.Identifier.Text] = (g.TypeArgumentList.Arguments[1], unit, ns);
        }
    }
}

var controllers = Directory.EnumerateFiles(moduleDir, "*Controller.cs", SearchOption.AllDirectories).Where(IsSource).Order();
var added = 0;
var unresolved = new List<string>();

foreach (var path in controllers)
{
    var text = File.ReadAllText(path);
    var unit = CSharpSyntaxTree.ParseText(text).GetCompilationUnitRoot();
    var controllerNamespace = unit.DescendantNodes().OfType<BaseNamespaceDeclarationSyntax>().First().Name.ToString();
    var usings = unit.Usings.Select(u => u.Name!.ToString()).ToHashSet();
    var neededUsings = new SortedSet<string>(StringComparer.Ordinal);
    var inserts = new List<(int Position, string Text)>();

    foreach (var method in unit.DescendantNodes().OfType<MethodDeclarationSyntax>())
    {
        var attributes = method.AttributeLists.SelectMany(l => l.Attributes).Select(a => a.Name.ToString()).ToList();
        if (!attributes.Any(a => a.StartsWith("Http", StringComparison.Ordinal)))
            continue;
        if (attributes.Any(a => a.StartsWith("ProducesEnvelope", StringComparison.Ordinal) || a.StartsWith("ProducesResponseType", StringComparison.Ordinal) || a.StartsWith("Produces", StringComparison.Ordinal)))
            continue;

        var where = $"{Path.GetFileNameWithoutExtension(path)}.{method.Identifier.Text}";
        var (request, reason) = SentRequest(method);
        if (request is null)
        {
            unresolved.Add($"{where}: {reason}");
            continue;
        }
        if (!requests.TryGetValue(request, out var found))
        {
            unresolved.Add($"{where}: {request} is not a QueryBase/CommandBase of the module");
            continue;
        }

        var outText = found.Out.ToString();
        foreach (var name in found.Out.DescendantNodesAndSelf().OfType<SimpleNameSyntax>().Select(n => n.Identifier.Text))
        {
            if (!typeNamespaces.TryGetValue(name, out var candidates))
                continue; // System and package types: the controller's implicit usings cover them
            var visible = new HashSet<string>(found.Unit.Usings.Select(u => u.Name!.ToString())) { found.Namespace };
            var ns = candidates.Where(c => visible.Contains(c) || found.Namespace.StartsWith(c + ".", StringComparison.Ordinal)).ToList();
            if (ns.Count != 1)
            {
                unresolved.Add($"{where}: cannot tell the namespace of {name} in {outText}");
                goto next;
            }
            if (!usings.Contains(ns[0]) && controllerNamespace != ns[0] && !controllerNamespace.StartsWith(ns[0] + ".", StringComparison.Ordinal))
                neededUsings.Add(ns[0]);
        }

        // Right above the method, under its other attributes.
        var lastAttribute = method.AttributeLists.Last();
        var lineStart = text.LastIndexOf('\n', lastAttribute.SpanStart) + 1;
        var indent = text[lineStart..lastAttribute.SpanStart];
        var afterAttribute = text.IndexOf('\n', lastAttribute.Span.End) + 1;
        inserts.Add((afterAttribute, $"{indent}[ProducesEnvelope<{outText}>]\n"));
        added++;
    next:;
    }

    if (inserts.Count == 0)
        continue;

    if (!usings.Contains(AttributeNamespace))
        neededUsings.Add(AttributeNamespace);

    foreach (var (position, insert) in inserts.OrderByDescending(i => i.Position))
        text = text.Insert(position, insert);
    text = AddUsings(text, neededUsings);

    Console.WriteLine($"{Path.GetFileName(path)}: {inserts.Count} action(s)");
    if (!dryRun)
        File.WriteAllText(path, text);
}

// The attribute ships in Tars.Web.Http.AspNetCore from the version below; its Web.Http siblings follow, or
// NuGet sees a downgrade.
foreach (var project in Directory.EnumerateFiles(moduleDir, "*.Presentation.csproj", SearchOption.AllDirectories))
{
    var csproj = File.ReadAllText(project);
    var bumped = Regex.Replace(csproj, "(\"Pottmayer\\.Tars\\.Web\\.Http(\\.[A-Za-z]+)*\" Version=\")[^\"]+\"", $"${{1}}{TarsVersion}\"");
    if (bumped != csproj && !dryRun)
        File.WriteAllText(project, bumped);
}

Console.WriteLine($"{added} action(s) annotated, {unresolved.Count} left for a hand edit{(dryRun ? " (dry run)" : "")}:");
foreach (var line in unresolved)
    Console.WriteLine($"  {line}");
return 0;

static string NamespaceOf(SyntaxNode node) =>
    string.Join('.', node.Ancestors().OfType<BaseNamespaceDeclarationSyntax>().Reverse().Select(n => n.Name.ToString()));

// The request type when the action returns `(await sender.Send(new X(...), ct)).ToActionResult(...)` and nothing else.
static (string? Request, string Reason) SentRequest(MethodDeclarationSyntax method)
{
    var body = (SyntaxNode?)method.Body ?? method.ExpressionBody;
    if (body is null)
        return (null, "no body");

    // `=> HelperAsync(...)`: the answer is the helper's, a method of the same class.
    if (method.ExpressionBody?.Expression is InvocationExpressionSyntax { Expression: IdentifierNameSyntax { Identifier.Text: var helperName } }
        && method.Parent is TypeDeclarationSyntax owner
        && owner.Members.OfType<MethodDeclarationSyntax>().SingleOrDefault(m => m.Identifier.Text == helperName) is { } helper)
        return SentRequest(helper);

    var results = body.DescendantNodes().OfType<InvocationExpressionSyntax>()
        .Where(i => i.Expression is MemberAccessExpressionSyntax { Name.Identifier.Text: "ToActionResult" })
        // An early `Result<T>.Failure(...)` answers with an error, not the success body.
        .Where(i => ((MemberAccessExpressionSyntax)i.Expression).Expression is not InvocationExpressionSyntax
        {
            Expression: MemberAccessExpressionSyntax { Name.Identifier.Text: "Failure" },
        })
        .ToList();
    if (results.Count != 1)
        return (null, results.Count == 0 ? "does not answer with ToActionResult" : "answers from more than one ToActionResult");

    // `x.ToActionResult()` where x is `await sender.Send(request)`, directly or through locals.
    var sent = Resolve(((MemberAccessExpressionSyntax)results[0].Expression).Expression, method);
    if (sent is AwaitExpressionSyntax { Expression: InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax { Name.Identifier.Text: "Send" } } send }
        && send.ArgumentList.Arguments.FirstOrDefault() is { } argument
        && Resolve(argument.Expression, method) is ObjectCreationExpressionSyntax creation)
        return (creation.Type.ToString(), "");

    return (null, "ToActionResult is not called on the sent request's result");
}

// Through parentheses and locals assigned once at their declaration.
static ExpressionSyntax Resolve(ExpressionSyntax expression, MethodDeclarationSyntax method)
{
    while (true)
    {
        while (expression is ParenthesizedExpressionSyntax p)
            expression = p.Expression;
        if (expression is not IdentifierNameSyntax { Identifier.Text: var name })
            return expression;

        var declarators = method.DescendantNodes().OfType<VariableDeclaratorSyntax>().Where(v => v.Identifier.Text == name).ToList();
        var assigned = method.DescendantNodes().OfType<AssignmentExpressionSyntax>()
            .Any(a => a.Left is IdentifierNameSyntax { Identifier.Text: var target } && target == name);
        if (declarators is not [{ Initializer.Value: var value }] || assigned)
            return expression;
        expression = value;
    }
}

static string AddUsings(string text, IEnumerable<string> namespaces)
{
    var lines = text.Split('\n').ToList();
    var usingLines = lines.Select((line, index) => (line, index)).Where(x => x.line.StartsWith("using ", StringComparison.Ordinal)).ToList();
    foreach (var ns in namespaces)
    {
        var line = $"using {ns};";
        // After the last using that sorts before it, so a block that is not fully sorted keeps its order.
        var before = usingLines.LastOrDefault(x => string.CompareOrdinal(x.line.TrimEnd('\r'), line) < 0);
        var index = before.line is null ? usingLines[0].index : before.index + 1;
        lines.Insert(index, line);
        usingLines = lines.Select((l, i) => (l, i)).Where(x => x.l.StartsWith("using ", StringComparison.Ordinal)).ToList();
    }
    return string.Join('\n', lines);
}
