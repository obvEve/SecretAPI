namespace SecretAPI.SourceGenerators.Generators;

/// <summary>
/// Generators for IRegister
/// </summary>
public partial class CallGenerators
{
    private const string RegisterLocation = "SecretAPI.Features.IRegister";

    private static IncrementalValuesProvider<RegisterClassDetails> IRegisterProvider(IncrementalGeneratorInitializationContext context)
    {
        IncrementalValuesProvider<RegisterClassDetails> typeProvider =
            context.SyntaxProvider.CreateSyntaxProvider(
                    static (node, _) => node is TypeDeclarationSyntax { AttributeLists.Count: > 0 },
                    static (ctx, _) => ctx.SemanticModel.GetDeclaredSymbol(ctx.Node) as INamedTypeSymbol)
                .Where(static type =>
                {
                    if (type is null)
                        return false;

                    return ImplementsInterface(type, RegisterLocation) /*&& HasAttribute(type, AutoRegisterAttributeLocation)*/;
                })
                .Select(static (type, _) => new RegisterClassDetails(type!));

        return typeProvider;
    }

    private readonly record struct RegisterClassDetails(INamedTypeSymbol Symbol);
}