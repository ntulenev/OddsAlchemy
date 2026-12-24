using System.Collections.Immutable;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace BuildRules;

/// <summary>
/// Checks handwritten C# conventions in the compiler and in the IDE.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class ProjectRules : DiagnosticAnalyzer
{
    /// <inheritdoc />
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
        [_docs, _parameter, _layout, _types, _order, _literal,
            _configuration, _logger, _route];

    /// <inheritdoc />
    public override void Initialize(AnalysisContext context)
    {
        if (context is null)
        {
            throw new ArgumentNullException(nameof(context));
        }
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterCompilationStartAction(start =>
        {
            var options = start.Options.AnalyzerConfigOptionsProvider.GlobalOptions;
            bool test = options.TryGetValue("build_property.IsTestProject", out var flag)
                && bool.TryParse(flag, out bool enabled) && enabled;
            start.RegisterSyntaxNodeAction(c => InspectFile(c, test),
                SyntaxKind.CompilationUnit);
            start.RegisterSyntaxNodeAction(CheckBoundary, SyntaxKind.IdentifierName,
                SyntaxKind.GenericName);
            start.RegisterSyntaxNodeAction(CheckLogger, SyntaxKind.Parameter);
            start.RegisterSyntaxNodeAction(CheckHandler, SyntaxKind.InvocationExpression);
        });
    }

    private static void InspectFile(SyntaxNodeAnalysisContext context, bool test)
    {
        bool seenType = false;
        foreach (var member in context.Node.DescendantNodes()
            .OfType<MemberDeclarationSyntax>())
        {
            bool isType = member is BaseTypeDeclarationSyntax
                or DelegateDeclarationSyntax;
            if (isType && seenType)
            {
                Report(context, _types, member);
            }
            seenType |= isType;

            if (member is TypeDeclarationSyntax type)
            {
                bool fields = false;
                foreach (var item in type.Members)
                {
                    if (item is BaseFieldDeclarationSyntax)
                    {
                        fields = true;
                    }
                    else if (fields && item is BaseMethodDeclarationSyntax)
                    {
                        Report(context, _order, item);
                    }
                }
            }

            if (test || member is BaseNamespaceDeclarationSyntax or GlobalStatementSyntax)
            {
                continue;
            }

            SyntaxNode target = member is BaseFieldDeclarationSyntax field
                ? field.Declaration.Variables.First() : member;
            var symbol = context.SemanticModel.GetDeclaredSymbol(target,
                context.CancellationToken);
            bool visible = symbol?.DeclaredAccessibility is Accessibility.Public
                or Accessibility.Internal or Accessibility.ProtectedOrInternal;
            CheckDocs(context, member, isType || visible);
        }

        if (!test)
        {
            foreach (var literal in context.Node.DescendantNodes()
                .OfType<LiteralExpressionSyntax>())
            {
                CheckLiteral(context, literal);
            }
        }
    }

    private static void CheckDocs(SyntaxNodeAnalysisContext context,
        MemberDeclarationSyntax member, bool required)
    {
        var doc = member.GetLeadingTrivia().Select(t => t.GetStructure())
            .OfType<DocumentationCommentTriviaSyntax>().LastOrDefault();
        var elements = doc?.Content.OfType<XmlElementSyntax>().ToArray() ?? [];
        bool inherited = doc?.Content.OfType<XmlEmptyElementSyntax>()
            .Any(e => e.Name.LocalName.ValueText == "inheritdoc") == true;
        if (required && !inherited && !elements.Any(e => HasContent(e, "summary")))
        {
            Report(context, _docs, member);
        }
        if (doc is null)
        {
            return;
        }

        if (!inherited)
        {
            var parameters = member.ChildNodes().OfType<BaseParameterListSyntax>()
                .SelectMany(list => list.Parameters);
            foreach (var parameter in parameters)
            {
                if (!elements.Any(e => HasContent(e, "param")
                    && e.StartTag.Attributes.OfType<XmlNameAttributeSyntax>()
                        .Any(a => a.Identifier.Identifier.ValueText
                            == parameter.Identifier.ValueText)))
                {
                    Report(context, _parameter, parameter);
                }
            }
        }

        var tree = member.SyntaxTree;
        var lines = tree.GetText(context.CancellationToken).Lines;
        var declaration = member.GetLocation().GetLineSpan().StartLinePosition;
        var settings = context.Options.AnalyzerConfigOptionsProvider.GetOptions(tree);
        int limit = settings.TryGetValue("max_line_length", out var value)
            && int.TryParse(value, out int parsed) ? parsed : 90;
        int first = lines.GetLineFromPosition(doc.FullSpan.Start).LineNumber;
        for (int i = first; i < declaration.Line; i++)
        {
            string line = lines[i].ToString();
            if (line.Length > limit
                || line.IndexOf("///", StringComparison.Ordinal) != declaration.Character)
            {
                Report(context, _layout, member);
                return;
            }
        }
        foreach (var element in doc.DescendantNodes().OfType<XmlElementSyntax>())
        {
            if (!OnOwnLine(element.StartTag) || !OnOwnLine(element.EndTag))
            {
                Report(context, _layout, element);
            }
        }

        bool OnOwnLine(SyntaxNode tag)
        {
            string text = lines.GetLineFromPosition(tag.SpanStart).ToString().Trim();
            return text.StartsWith("///", StringComparison.Ordinal)
                && text.Substring(3).Trim() == tag.ToString().Trim();
        }
    }

    private static bool HasContent(XmlElementSyntax element, string name) =>
        element.StartTag.Name.LocalName.ValueText == name
        && element.Content.Any(c => c is XmlEmptyElementSyntax or XmlElementSyntax
            || c is XmlTextSyntax text && text.TextTokens.Any(t =>
                !string.IsNullOrWhiteSpace(t.ValueText)));

    private static void CheckLiteral(SyntaxNodeAnalysisContext context,
        LiteralExpressionSyntax literal)
    {
        if (literal.IsKind(SyntaxKind.NumericLiteralExpression)
            && literal.Token.ValueText is "0" or "1"
            || !literal.IsKind(SyntaxKind.NumericLiteralExpression)
            && !literal.IsKind(SyntaxKind.CharacterLiteralExpression)
            && !(literal.IsKind(SyntaxKind.StringLiteralExpression)
                && literal.Token.ValueText.Length is > 0 and <= 2))
        {
            return;
        }

        if (!literal.Ancestors().Any(n => n is AttributeSyntax or EqualsValueClauseSyntax
            or EnumDeclarationSyntax or SwitchExpressionArmSyntax))
        {
            Report(context, _literal, literal);
        }
    }

    private static void CheckBoundary(SyntaxNodeAnalysisContext context)
    {
        var name = (SimpleNameSyntax)context.Node;
        var symbol = context.SemanticModel.GetSymbolInfo(name,
            context.CancellationToken).Symbol;
        var type = symbol as INamedTypeSymbol ?? symbol?.ContainingType;
        if (type?.ContainingNamespace.ToDisplayString()
            == "Microsoft.Extensions.Logging.Abstractions"
            && type.Name is "NullLogger" or "NullLoggerFactory")
        {
            Report(context, _logger, name);
        }

        if (context.Compilation.AssemblyName == "OddsAlchemy"
            && (name.Ancestors().Any(a => a is GlobalStatementSyntax)
                || context.ContainingSymbol?.ContainingType?.ContainingNamespace
                    .ToDisplayString() == "OddsAlchemy.Hosting"))
        {
            return;
        }

        var result = context.SemanticModel.GetTypeInfo(name,
            context.CancellationToken).Type;
        if (IsConfiguration(type) || IsConfiguration(result)
            || type?.ToDisplayString()
                == "Microsoft.Extensions.Configuration.ConfigurationBinder")
        {
            Report(context, _configuration, name);
        }
    }

    private static bool IsConfiguration(ITypeSymbol? type) =>
        type?.ToDisplayString() == CONFIGURATION_TYPE
        || type?.AllInterfaces.Any(i =>
            i.ToDisplayString() == CONFIGURATION_TYPE) == true;

    private static void CheckLogger(SyntaxNodeAnalysisContext context)
    {
        var param = (ParameterSyntax)context.Node;
        var symbol = context.SemanticModel.GetDeclaredSymbol(param,
            context.CancellationToken);
        if (symbol?.Type.Name != "ILogger"
            || symbol.Type.ContainingNamespace.ToDisplayString()
                != "Microsoft.Extensions.Logging")
        {
            return;
        }

        if (symbol.IsOptional
            || symbol.NullableAnnotation == NullableAnnotation.Annotated)
        {
            Report(context, _logger, param);
            return;
        }

        var owner = param.Parent?.Parent;
        if (owner is ConstructorDeclarationSyntax ctor
            && ctor.Initializer?.ThisOrBaseKeyword.IsKind(SyntaxKind.ThisKeyword) == true
            && ctor.Initializer.ArgumentList.Arguments.Any(a =>
                a.Expression is IdentifierNameSyntax id
                && id.Identifier.ValueText == symbol.Name))
        {
            return;
        }
        if (owner is BaseMethodDeclarationSyntax { Body: null, ExpressionBody: null }
            or DelegateDeclarationSyntax)
        {
            return;
        }

        if (owner is BaseMethodDeclarationSyntax { Body: { } body })
        {
            foreach (var statement in body.Statements)
            {
                if (statement is not ExpressionStatementSyntax expression
                    || expression.Expression is not InvocationExpressionSyntax call
                    || context.SemanticModel.GetSymbolInfo(call,
                        context.CancellationToken).Symbol
                       is not IMethodSymbol { Name: "ThrowIfNull" } method
                    || method.ContainingType.ToDisplayString()
                        != "System.ArgumentNullException")
                {
                    break;
                }

                var argument = call.ArgumentList.Arguments.FirstOrDefault()?.Expression;
                if (argument is not null && SymbolEqualityComparer.Default.Equals(symbol,
                    context.SemanticModel.GetSymbolInfo(argument,
                        context.CancellationToken).Symbol))
                {
                    return;
                }
            }
        }
        Report(context, _logger, param);
    }

    private static void CheckHandler(SyntaxNodeAnalysisContext context)
    {
        var call = (InvocationExpressionSyntax)context.Node;
        if (call.Expression is not MemberAccessExpressionSyntax access
            || !access.Name.Identifier.ValueText.StartsWith("Map",
                StringComparison.Ordinal)
            || context.SemanticModel.GetSymbolInfo(call,
                        context.CancellationToken).Symbol
                is not IMethodSymbol method
            || method.ContainingType.Name != "EndpointRouteBuilderExtensions")
        {
            return;
        }

        foreach (var arg in call.ArgumentList.Arguments)
        {
            var handler = context.SemanticModel.GetSymbolInfo(arg.Expression,
                context.CancellationToken).Symbol as IMethodSymbol;
            if (handler is null)
            {
                continue;
            }
            foreach (var p in handler.Parameters)
            {
                var type = p.Type;
                if (IsTransportValue(type, new HashSet<ITypeSymbol>(
                        SymbolEqualityComparer.Default))
                    || type.ToDisplayString() == "System.Threading.CancellationToken"
                    || type.ContainingAssembly?.Name == "Abstractions"
                    && type.TypeKind == TypeKind.Interface
                    && type.ContainingNamespace.ToDisplayString()
                        == "Abstractions.Application")
                {
                    continue;
                }
                Report(context, _route, arg);
            }
        }
    }

    private static bool IsTransportValue(ITypeSymbol type, HashSet<ITypeSymbol> seen)
    {
        if (!seen.Add(type))
        {
            return true;
        }
        if (type is IArrayTypeSymbol array)
        {
            return IsTransportValue(array.ElementType, seen);
        }
        if (type.SpecialType is not (SpecialType.None or SpecialType.System_Object))
        {
            return true;
        }
        if (type is INamedTypeSymbol { IsGenericType: true } named
            && !named.TypeArguments.All(t => IsTransportValue(t, seen)))
        {
            return false;
        }
        if (type.ContainingAssembly?.Name != "Transport")
        {
            return false;
        }
        return type.GetMembers().OfType<IPropertySymbol>()
            .Where(p => p.DeclaredAccessibility == Accessibility.Public && !p.IsStatic)
            .All(p => IsTransportValue(p.Type, seen));
    }

    private static void Report(SyntaxNodeAnalysisContext context,
        DiagnosticDescriptor descriptor, SyntaxNode node) =>
        context.ReportDiagnostic(Diagnostic.Create(descriptor, node.GetLocation()));

    private static DiagnosticDescriptor Rule(string id, string message) =>
        new(id, message, message, "Conventions", DiagnosticSeverity.Error, true);

    private const string CONFIGURATION_TYPE =
        "Microsoft.Extensions.Configuration.IConfiguration";
    private static readonly DiagnosticDescriptor _docs =
        Rule("OA001", "Provide a meaningful XML summary or inherit the contract");
    private static readonly DiagnosticDescriptor _parameter =
        Rule("OA002", "Document this parameter by name with nonempty text");
    private static readonly DiagnosticDescriptor _layout =
        Rule("OA003", "Align XML comments and place paired tags on separate lines");
    private static readonly DiagnosticDescriptor _types =
        Rule("OA004", "Declare one type per file including nested types");
    private static readonly DiagnosticDescriptor _order =
        Rule("OA005", "Place fields and constants after methods and constructors");
    private static readonly DiagnosticDescriptor _literal =
        Rule("OA006", "Name numeric values, characters and short protocol literals");
    private static readonly DiagnosticDescriptor _configuration =
        Rule("OA007", "Bind configuration only in host composition");
    private static readonly DiagnosticDescriptor _logger =
        Rule("OA008", "Guard a required logger with ThrowIfNull before work");
    private static readonly DiagnosticDescriptor _route =
        Rule("OA009", "Resolve only application service interfaces in HTTP handlers");
}
