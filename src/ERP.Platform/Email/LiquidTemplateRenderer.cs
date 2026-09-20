using ERP.BuildingBlocks.Domain;
using Fluid;

namespace ERP.Platform.Email;

// Real templating (conditionals, loops, filters — {% if %}, {% for %}, {{ x |
// upcase }}) instead of flat {{Placeholder}} string-replace. .NET has no
// direct Jinja2 port (Jinja is Python-specific), so this uses Fluid, a
// sandboxed Liquid engine — Liquid and Jinja share the same {{ }} / {% %}
// syntax and cover the same basics (variables, if/for, filters); Jinja's
// Python-expression forms (e.g. {% for i in range(5) %}) don't carry over,
// but every placeholder this repo actually uses does.
public static class LiquidTemplateRenderer
{
    private static readonly FluidParser Parser = new();

    // Throws DomainException with the parser's own message on bad syntax —
    // called both when an admin saves a template (fail fast, before it's ever
    // used) and when rendering one for a real send.
    public static string Render(string source, IReadOnlyDictionary<string, string> variables)
    {
        if (!Parser.TryParse(source, out var template, out var error))
            throw new DomainException($"Template syntax error: {error}");

        var context = new TemplateContext();
        foreach (var (key, value) in variables)
            context.SetValue(key, value);

        return template.Render(context);
    }

    public static void Validate(string source)
    {
        if (!Parser.TryParse(source, out _, out var error))
            throw new DomainException($"Template syntax error: {error}");
    }
}
