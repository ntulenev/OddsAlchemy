using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace BuildRules;

/// <summary>
/// Checks dependencies on the delegate bound to an ASP.NET Core endpoint.
/// </summary>
internal static class RouteHandlerRule
{
    /// <summary>
    /// Inspects the bound handler regardless of its declaration syntax.
    /// </summary>
    /// <param name="context">
    /// Compiler context for the registration call.
    /// </param>
    /// <param name="rule">
    /// Diagnostic for a route that bypasses the application boundary.
    /// </param>
    internal static void Check(OperationAnalysisContext context,
        DiagnosticDescriptor rule)
    {
        var call = (IInvocationOperation)context.Operation;
        var method = call.TargetMethod;
        if (!method.Name.StartsWith("Map", StringComparison.Ordinal)
            || method.ContainingType.ToDisplayString() != ROUTE_EXTENSIONS)
        {
            return;
        }

        foreach (var argument in call.Arguments)
        {
            var parameter = argument.Parameter?.Type;
            if (parameter?.SpecialType != SpecialType.System_Delegate
                && parameter?.TypeKind != TypeKind.Delegate)
            {
                continue;
            }

            var handler = ResolveHandler(argument.Value);
            if (handler is null || handler.Parameters.Any(p => !IsAllowed(p.Type)))
            {
                context.ReportDiagnostic(Diagnostic.Create(rule,
                    argument.Syntax.GetLocation()));
            }
        }
    }

    private static IMethodSymbol? ResolveHandler(IOperation value) => value switch
    {
        IConversionOperation conversion => ResolveHandler(conversion.Operand),
        IDelegateCreationOperation creation => ResolveHandler(creation.Target),
        IMethodReferenceOperation reference => reference.Method,
        IAnonymousFunctionOperation lambda => lambda.Symbol,
        _ => (value.Type as INamedTypeSymbol)?.DelegateInvokeMethod
    };

    private static bool IsAllowed(ITypeSymbol type) =>
        type.ToDisplayString() == CANCELLATION_TOKEN
        || type.TypeKind == TypeKind.Interface
            && type.ContainingAssembly?.Name == CONTRACT_ASSEMBLY
            && type.ContainingNamespace.ToDisplayString() == APPLICATION_NAMESPACE
        || IsTransportValue(type,
            new HashSet<ITypeSymbol>(SymbolEqualityComparer.Default));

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
        if (type is INamedTypeSymbol { IsGenericType: true } named)
        {
            if (!named.TypeArguments.All(t => IsTransportValue(t, seen)))
            {
                return false;
            }
            if (named.OriginalDefinition.SpecialType is SpecialType.System_Nullable_T
                or SpecialType.System_Collections_Generic_IEnumerable_T
                or SpecialType.System_Collections_Generic_IReadOnlyCollection_T
                or SpecialType.System_Collections_Generic_IReadOnlyList_T
                || named.OriginalDefinition.ToDisplayString() == IMMUTABLE_ARRAY)
            {
                return true;
            }
        }
        if (type.SpecialType is SpecialType.System_Boolean or SpecialType.System_Char
            or SpecialType.System_Byte or SpecialType.System_SByte
            or SpecialType.System_Int16 or SpecialType.System_UInt16
            or SpecialType.System_Int32 or SpecialType.System_UInt32
            or SpecialType.System_Int64 or SpecialType.System_UInt64
            or SpecialType.System_Single or SpecialType.System_Double
            or SpecialType.System_Decimal or SpecialType.System_String
            or SpecialType.System_DateTime)
        {
            return true;
        }
        if (type.ContainingAssembly?.Name != TRANSPORT_ASSEMBLY
            || type.TypeKind is not (TypeKind.Class or TypeKind.Struct or TypeKind.Enum))
        {
            return false;
        }
        foreach (var member in type.GetMembers())
        {
            if (member.DeclaredAccessibility != Accessibility.Public || member.IsStatic)
            {
                continue;
            }
            if (member is IPropertySymbol property
                    && !IsTransportValue(property.Type, seen)
                || member is IFieldSymbol field && !IsTransportValue(field.Type, seen))
            {
                return false;
            }
        }
        return true;
    }

    private const string ROUTE_EXTENSIONS =
        "Microsoft.AspNetCore.Builder.EndpointRouteBuilderExtensions";
    private const string CANCELLATION_TOKEN = "System.Threading.CancellationToken";
    private const string IMMUTABLE_ARRAY =
        "System.Collections.Immutable.ImmutableArray<T>";
    private const string CONTRACT_ASSEMBLY = "Abstractions";
    private const string APPLICATION_NAMESPACE = "Abstractions.Application";
    private const string TRANSPORT_ASSEMBLY = "Transport";
}
