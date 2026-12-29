namespace SecretAPI.SourceGenerators.Utils;

internal static class FieldUtils
{
    internal static FieldDeclarationSyntax CreateField(
        string fieldName,
        TypeSyntax type,
        SyntaxKind accessibility,
        SyntaxKind modifier = SyntaxKind.None,
        ExpressionSyntax? initializer = null)
    {
        VariableDeclaratorSyntax variable = VariableDeclarator(fieldName);

        if (initializer != null)
            variable = variable.WithInitializer(EqualsValueClause(initializer));

        FieldDeclarationSyntax field = FieldDeclaration(
                VariableDeclaration(type)
                    .AddVariables(variable))
            .AddModifiers(
                Token(accessibility),
                modifier != SyntaxKind.None ? Token(modifier) : default);

        return field;
    }
}