using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Projects.Domain.Errors;
using Pottmayer.Tars.Core.Primitives.Outcomes;

namespace Pottmayer.Pandora.Modules.Projects.Domain.Querying;

/// <summary>
/// Reads the query text (spec §8.3) into a <see cref="Query"/> with its filter and sort. Precedence is
/// <c>not</c> &gt; <c>and</c> &gt; <c>or</c>; keywords ignore case; custom fields go by name and become
/// <c>custom:{fieldId}</c>. Whether fields, operators and values fit is checked later, by <see cref="QueryCompiler"/>.
/// </summary>
public sealed partial class QueryParser
{
    public const int MaxTextLength = 4000;

    private enum TokenKind { Word, String, Symbol, End }

    private sealed record Token(TokenKind Kind, string Text, int Position)
    {
        public bool Is(string keyword) => Kind == TokenKind.Word && string.Equals(Text, keyword, StringComparison.OrdinalIgnoreCase);
        public bool IsSymbol(string symbol) => Kind == TokenKind.Symbol && Text == symbol;
    }

    /// <summary>Thrown inside the parser only; <see cref="Parse"/> turns it into <see cref="QueryErrors.Syntax"/>.</summary>
    private sealed class SyntaxException(int position, string reason) : Exception(reason)
    {
        public int Position { get; } = position;
    }

    private static readonly Dictionary<string, string> Comparisons = new()
    {
        ["="] = "eq", ["!="] = "neq", ["<"] = "lt", ["<="] = "lte", [">"] = "gt", [">="] = "gte",
    };

    private readonly List<Token> _tokens;
    private readonly IReadOnlyList<CustomField> _customFields;
    private int _index;

    private QueryParser(List<Token> tokens, IReadOnlyList<CustomField> customFields) =>
        (_tokens, _customFields) = (tokens, customFields);

    public static Result<Query> Parse(string? text, IReadOnlyList<CustomField> customFields)
    {
        text ??= string.Empty;
        if (text.Length > MaxTextLength) return Result<Query>.Failure([QueryErrors.TooComplex]);
        try
        {
            return Result<Query>.Success(new QueryParser(Lex(text), customFields).ParseQuery());
        }
        catch (SyntaxException e)
        {
            return Result<Query>.Failure([QueryErrors.Syntax(e.Position + 1, e.Message)]);
        }
    }

    private Token Peek => _tokens[_index];

    private Token Next() => _tokens[_index++];

    private SyntaxException Unexpected(string expected) =>
        new(Peek.Position, Peek.Kind == TokenKind.End ? $"expected {expected}, found the end" : $"expected {expected}, found '{Peek.Text}'");

    private void Expect(string keyword)
    {
        if (!Peek.Is(keyword)) throw Unexpected($"'{keyword}'");
        _index++;
    }

    private void ExpectSymbol(string symbol)
    {
        if (!Peek.IsSymbol(symbol)) throw Unexpected($"'{symbol}'");
        _index++;
    }

    private Query ParseQuery()
    {
        QueryNode? filter = null;
        if (Peek.Kind != TokenKind.End && !Peek.Is("order")) filter = ParseOr();

        List<QuerySort>? sort = null;
        if (Peek.Is("order"))
        {
            Next();
            Expect("by");
            sort = [];
            do
            {
                if (Peek.Kind is not (TokenKind.Word or TokenKind.String)) throw Unexpected("a field to sort by");
                var field = FieldId(Next());
                var dir = "asc";
                if (Peek.Is("asc") || Peek.Is("desc")) dir = Next().Text.ToLowerInvariant();
                sort.Add(new QuerySort(field, dir));
            } while (Peek.IsSymbol(",") && Next() is not null);
        }

        if (Peek.Kind != TokenKind.End) throw Unexpected(sort is null ? "'and', 'or' or 'order by'" : "',' or the end");
        return new Query(filter, sort);
    }

    private QueryNode ParseOr()
    {
        var nodes = new List<QueryNode> { ParseAnd() };
        while (Peek.Is("or")) { Next(); nodes.Add(ParseAnd()); }
        return nodes.Count == 1 ? nodes[0] : new OrNode(nodes);
    }

    private QueryNode ParseAnd()
    {
        var nodes = new List<QueryNode> { ParseNot() };
        while (Peek.Is("and")) { Next(); nodes.Add(ParseNot()); }
        return nodes.Count == 1 ? nodes[0] : new AndNode(nodes);
    }

    private QueryNode ParseNot()
    {
        if (Peek.Is("not")) { Next(); return new NotNode(ParseNot()); }
        if (Peek.IsSymbol("("))
        {
            Next();
            var inner = ParseOr();
            ExpectSymbol(")");
            return inner;
        }
        return OptionIds(ParseCondition());
    }

    /// <summary>A select field's values as option ids: the text names options by label.</summary>
    private QueryNode OptionIds(QueryNode node)
    {
        if (node is not ConditionNode { Value: not null } c || !c.Field.StartsWith(QueryFields.CustomPrefix, StringComparison.Ordinal)
            || _customFields.FirstOrDefault(f => QueryFields.CustomPrefix + f.Id == c.Field) is not { } field
            || QueryFields.Options(field) is not { Count: > 0 } options)
            return node;
        object? Id(object? value) => value is string s && options.FirstOrDefault(o => string.Equals(o.Label, s, StringComparison.OrdinalIgnoreCase)) is { Id: { } id }
            ? id : value;
        return c with { Value = c.Value is List<object?> list ? list.Select(Id).ToList() : Id(c.Value) };
    }

    private QueryNode ParseCondition()
    {
        if (Peek.Kind is not (TokenKind.Word or TokenKind.String)) throw Unexpected("a field");
        var field = FieldId(Next());
        var token = Peek;

        if (token.Kind == TokenKind.Symbol && Comparisons.TryGetValue(token.Text, out var comparison))
        {
            Next();
            return new ConditionNode(field, comparison, ParseValue());
        }
        if (token.Is("in"))
        {
            Next();
            if (field == "state" && Peek.Is("category"))
            {
                // state in category X / (X, Y): sugar for the category field.
                Next();
                return Peek.IsSymbol("(")
                    ? new ConditionNode("category", "in", ParseList())
                    : new ConditionNode("category", "eq", ParseValue());
            }
            return new ConditionNode(field, "in", ParseList());
        }
        if (token.Is("not"))
        {
            Next();
            if (Peek.Is("in")) { Next(); return new ConditionNode(field, "not-in", ParseList()); }
            if (Peek.Is("contains")) { Next(); return new ConditionNode(field, "not-contains", ParseValue()); }
            throw Unexpected("'in' or 'contains'");
        }
        if (token.Is("contains")) { Next(); return new ConditionNode(field, "contains", ParseValue()); }
        if (token.Is("starts")) { Next(); Expect("with"); return new ConditionNode(field, "starts-with", ParseValue()); }
        if (token.Is("is"))
        {
            Next();
            var negated = Peek.Is("not") && Next() is not null;
            Expect("empty");
            return new ConditionNode(field, negated ? "not-empty" : "empty");
        }
        if (token.Is("was")) { Next(); Expect("ever"); return new ConditionNode(field, "was-ever", ParseValue()); }
        if (token.Is("changed")) { Next(); Expect("since"); return new ConditionNode(field, "changed-since", ParseValue()); }
        if (token.Is("under")) { Next(); return new ConditionNode(field, "under", ParseValue()); }
        if (token.Is("matches"))
        {
            Next();
            ExpectSymbol("(");
            // matches () is any related item.
            var inner = Peek.IsSymbol(")") ? new AndNode([]) : ParseOr();
            ExpectSymbol(")");
            return new ConditionNode(field, "match", inner);
        }
        if (token.Is("between"))
        {
            Next();
            var from = ParseValue();
            Expect("and");
            return new ConditionNode(field, "between", new List<object?> { from, ParseValue() });
        }
        throw Unexpected("an operator");
    }

    private List<object?> ParseList()
    {
        ExpectSymbol("(");
        var values = new List<object?> { ParseValue() };
        while (Peek.IsSymbol(",")) { Next(); values.Add(ParseValue()); }
        ExpectSymbol(")");
        return values;
    }

    private object ParseValue()
    {
        var token = Peek;
        if (token.Kind == TokenKind.String) { Next(); return token.Text; }
        if (token.Kind != TokenKind.Word) throw Unexpected("a value");
        Next();
        return NumberPattern().IsMatch(token.Text) ? decimal.Parse(token.Text, CultureInfo.InvariantCulture) : token.Text;
    }

    /// <summary>A system id in its canonical case, <c>linked:</c> / <c>custom:</c> as given, else a custom field's name; unknown names stay as written.</summary>
    private string FieldId(Token token)
    {
        var name = token.Text;
        // A quoted name is a custom field's before a system id's, so a field named "Title" stays reachable.
        if (token.Kind == TokenKind.String && CustomByName(name) is { } quoted) return quoted;
        if (QueryFields.SystemIds.FirstOrDefault(id => string.Equals(id, name, StringComparison.OrdinalIgnoreCase)) is { } system) return system;
        if (name.StartsWith(QueryFields.CustomPrefix, StringComparison.OrdinalIgnoreCase)) return QueryFields.CustomPrefix + name[QueryFields.CustomPrefix.Length..];
        if (name.Contains(':')) return name.ToLowerInvariant();
        return CustomByName(name) ?? name;
    }

    private string? CustomByName(string name) =>
        _customFields.FirstOrDefault(f => string.Equals(f.Name, name.Trim(), StringComparison.OrdinalIgnoreCase)) is { } custom
            ? QueryFields.CustomPrefix + custom.Id
            : null;

    private static List<Token> Lex(string text)
    {
        var tokens = new List<Token>();
        var i = 0;
        while (i < text.Length)
        {
            var c = text[i];
            if (char.IsWhiteSpace(c)) { i++; continue; }
            var start = i;
            if (c is '(' or ')' or ',' or '=')
            {
                tokens.Add(new Token(TokenKind.Symbol, c.ToString(), start));
                i++;
            }
            else if (c is '<' or '>' or '!')
            {
                var symbol = i + 1 < text.Length && text[i + 1] == '=' ? $"{c}=" : c.ToString();
                if (symbol == "!") throw new SyntaxException(start, "'!' goes with '=' (!=)");
                tokens.Add(new Token(TokenKind.Symbol, symbol, start));
                i += symbol.Length;
            }
            else if (c is '"' or '\'')
            {
                var value = new StringBuilder();
                i++;
                while (true)
                {
                    if (i >= text.Length) throw new SyntaxException(start, "the text in quotes is not closed");
                    if (text[i] == '\\' && i + 1 < text.Length) { value.Append(text[i + 1]); i += 2; continue; }
                    if (text[i] == c) { i++; break; }
                    value.Append(text[i++]);
                }
                tokens.Add(new Token(TokenKind.String, value.ToString(), start));
            }
            else if (IsWordChar(c))
            {
                while (i < text.Length && IsWordChar(text[i])) i++;
                tokens.Add(new Token(TokenKind.Word, text[start..i], start));
            }
            else throw new SyntaxException(start, $"unexpected '{c}'");
        }
        tokens.Add(new Token(TokenKind.End, string.Empty, text.Length));
        return tokens;
    }

    /// <summary>Letters, digits and <c>- _ . @ + :</c>: bare values, macros (@today+3) and field ids (linked:blocks).</summary>
    public static bool IsWordChar(char c) => char.IsLetterOrDigit(c) || c is '-' or '_' or '.' or '@' or '+' or ':';

    [GeneratedRegex(@"^-?\d+(\.\d+)?$")]
    public static partial Regex NumberPattern();
}
