using System.Text.Json.Serialization;

namespace Pottmayer.Pandora.Modules.Projects.Domain.Querying;

/// <summary>
/// A node of a query's filter tree: <c>{ "and": [..] }</c>, <c>{ "or": [..] }</c>, <c>{ "not": node }</c> or a
/// condition <c>{ "field", "op", "value"? }</c>. The JSON has no discriminator, so <see cref="QueryNodeJsonConverter"/>
/// reads the shape.
/// </summary>
[JsonConverter(typeof(QueryNodeJsonConverter))]
public abstract record QueryNode;

/// <summary>Every child matches; an empty group matches everything.</summary>
public sealed record AndNode(IReadOnlyList<QueryNode> Nodes) : QueryNode;

/// <summary>Any child matches; an empty group matches everything, like an empty <see cref="AndNode"/>.</summary>
public sealed record OrNode(IReadOnlyList<QueryNode> Nodes) : QueryNode;

public sealed record NotNode(QueryNode Node) : QueryNode;

/// <param name="Value">
/// A string, a <see cref="decimal"/>, a <see cref="bool"/>, a list of those (<c>in</c>, <c>between</c>), a
/// <see cref="QueryNode"/> (<c>match</c>) or null (<c>empty</c>).
/// </param>
public sealed record ConditionNode(string Field, string Op, object? Value = null) : QueryNode;
