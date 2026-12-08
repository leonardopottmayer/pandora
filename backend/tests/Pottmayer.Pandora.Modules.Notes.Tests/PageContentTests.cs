using Pottmayer.Pandora.Modules.Notes.Domain.ValueObjects;
using Xunit;

namespace Pottmayer.Pandora.Modules.Notes.Tests;

public sealed class PageContentTests
{
    [Fact]
    public void Properties_read_rich_text_chips_and_nested_blocks_without_mutating_the_document()
    {
        var content = PageContent.Parse("""
            {"version":1,"blocks":[{"id":"p","type":"properties","props":{"rows":[
              {"key":[{"text":" Status ","marks":[{"type":"bold"}]}],"value":[{"status":{"label":"In progress"}}]},
              {"key":[{"text":"Owner"}],"value":[{"item":{"label":"Ana"}},{"text":" / "},{"text":"Bob"}]},
              {"key":[{"text":"Due"}],"value":[{"date":{"value":"2026-11-15"}}]},
              {"key":[{"text":"Formula"}],"value":[{"math":{"latex":"x+y"}}]},
              {"key":[{"text":"Empty"}],"value":[]},
              {"key":[{"text":"  "}],"value":[{"text":"Unnamed"}]}
            ]}},{"id":"c","type":"callout","children":[{"id":"nested","type":"properties","props":{"rows":[
              {"key":[{"text":"Status"}],"value":[{"text":"Review"}]}
            ]}}]}]}
            """);
        var original = content.Json;
        Assert.Equal(new[] {
            new PageProperty("Status", "In progress"), new PageProperty("Owner", "Ana / Bob"),
            new PageProperty("Due", "2026-11-15"), new PageProperty("Formula", "x+y"),
            new PageProperty("Empty", ""), new PageProperty("Status", "Review")
        }, content.Properties());
        Assert.Equal(original, content.Json);
    }

    [Fact]
    public void Properties_ignore_other_block_types_and_unusable_rows()
    {
        var content = PageContent.Parse("""
            {"version":1,"blocks":[{"id":"other","type":"table","props":{"rows":[
              {"key":[{"text":"Not a property"}],"value":[{"text":"No"}]}]}},
              {"id":"p","type":"properties","props":{"rows":[null,42,{},
              {"key":"Not inlines","value":[]},{"key":[{"text":"Valid"}]}]}}]}
            """);
        Assert.Equal([new PageProperty("Valid", "")], content.Properties());
    }

    [Fact]
    public void Templates_expand_visible_text_with_independent_nested_ids_and_no_comment_anchors()
    {
        var original = PageContent.Parse("""
            {"version":1,"blocks":[{"id":"parent","type":"callout","props":{"title":"{{title}}","url":"https://example.com/{{date}}"},
              "content":[{"text":"{{date}}: {{title}}","marks":[{"type":"bold"},{"type":"comment","attrs":{"thread":"old-thread"}}]}],
              "children":[{"id":"child","type":"table","props":{"rows":[[[{"text":"{{title}}"}]]]}}]}]}
            """);
        var copy = original.InstantiateTemplate("Review", new DateOnly(2026, 11, 7));
        var another = original.InstantiateTemplate("Other", new DateOnly(2026, 11, 8));

        Assert.Equal(2, copy.BlockFingerprints().Count);
        Assert.Empty(copy.BlockFingerprints().Keys.Intersect(original.BlockFingerprints().Keys));
        Assert.Empty(copy.BlockFingerprints().Keys.Intersect(another.BlockFingerprints().Keys));
        Assert.Contains("2026-11-07: Review", copy.Text);
        Assert.DoesNotContain("{{title}}", copy.Json);
        Assert.Contains("https://example.com/{{date}}", copy.Json);
        Assert.DoesNotContain("old-thread", copy.Json);
        Assert.Contains("bold", copy.Json);
        Assert.Contains("{{title}}", original.Json);
        Assert.Contains("old-thread", original.Json);
        Assert.True(PageContent.TryParse(copy.Json, out _, out _));
    }

    [Fact]
    public void AI_output_is_searched_and_read_as_text_without_searching_its_prompt_or_time()
    {
        var content = PageContent.Parse("""
            { "version": 1, "blocks": [ { "id": "ai1", "type": "ai", "props": {
              "prompt": "private instruction", "generatedAt": "2026-11-07T18:00:00Z",
              "output": [{ "text": "Apollo checklist\nReview tests" }]
            } } ] }
            """);
        Assert.Equal("Apollo checklist\nReview tests", content.Text);
        Assert.Equal("Apollo checklist\nReview tests", content.ToReadableText());
    }

    private static readonly Guid Linked = Guid.Parse("0198f6a2-0000-7000-8000-000000000001");
    private static readonly Guid Card = Guid.Parse("0198f6a2-0000-7000-8000-000000000002");
    private static readonly Guid Image = Guid.Parse("0198f6a2-0000-7000-8000-000000000003");

    private static readonly string Document = $$"""
        { "version": 1, "blocks": [
          { "id": "t", "type": "tags", "props": { "tags": ["DotNet", "dotnet", "Mensageria", "#123"] } },
          { "id": "h", "type": "heading", "props": { "level": 1 }, "content": [{ "text": "Outbox" }] },
          { "id": "p", "type": "paragraph", "content": [
            { "text": "Ver " }, { "mention": { "page": "{{Linked}}" } }, { "text": " hoje", "marks": [{ "type": "bold" }] } ] },
          { "id": "l", "type": "bulleted", "content": [{ "text": "Pai" }], "children": [
            { "id": "c", "type": "bulleted", "content": [{ "text": "Filho" }] } ] },
          { "id": "i", "type": "image", "props": { "mediaId": "{{Image}}", "caption": [{ "text": "Fluxo" }] } },
          { "id": "k", "type": "page-link", "props": { "pageId": "{{Card}}" } },
          { "id": "x", "type": "table", "props": { "rows": [[[{ "text": "Célula" }]]] } }
        ] }
        """;

    [Fact]
    public void Derives_text_links_tags_and_media_from_the_blocks()
    {
        Assert.True(PageContent.TryParse(Document, out var content, out var problem), problem);

        Assert.Equal("Outbox\nVer  hoje\nPai\nFilho\nFluxo\nCélula", content.Text);
        Assert.Equal([Linked], content.MentionedPageIds);
        Assert.Equal([Card], content.LinkedPageIds);
        Assert.Equal([Image], content.MediaIds);
        Assert.Equal(["dotnet", "mensageria"], content.Tags.Select(t => t.Slug));
        Assert.Equal("DotNet", content.Tags[0].Name);
    }

    [Fact]
    public void A_synced_copy_links_its_page_and_page_properties_are_searched()
    {
        var json = $$"""
            { "version": 1, "blocks": [
              { "id": "s", "type": "synced-ref", "props": { "pageId": "{{Card}}", "blockId": "b1" } },
              { "id": "p", "type": "properties", "props": { "rows": [{ "key": [{ "text": "Dono" }], "value": [{ "text": "Ana" }] }] } }
            ] }
            """;
        Assert.True(PageContent.TryParse(json, out var content, out var problem), problem);

        Assert.Equal([Card], content.LinkedPageIds);
        Assert.Equal("Dono\nAna", content.Text);
    }

    [Fact]
    public void Chips_read_as_their_words()
    {
        const string json = """
            { "version": 1, "blocks": [ { "id": "p", "type": "paragraph", "content": [
              { "text": "Entrega " }, { "date": { "value": "2026-12-01" } }, { "text": " " },
              { "status": { "label": "Bloqueado", "color": "red" } }, { "text": " " },
              { "item": { "module": "agenda", "kind": "task", "id": "x", "label": "Revisar contrato" } }, { "text": " " },
              { "math": { "latex": "x^2" } } ] } ] }
            """;
        Assert.True(PageContent.TryParse(json, out var content, out var problem), problem);
        Assert.Equal("Entrega 2026-12-01 Bloqueado Revisar contrato x^2", content.Text);
    }

    [Fact]
    public void Chips_in_a_property_value_or_a_table_cell_are_searched()
    {
        const string json = """
            { "version": 1, "blocks": [
              { "id": "p", "type": "properties", "props": { "rows": [
                { "key": [{ "text": "Quando" }], "value": [{ "date": { "value": "2026-11-28" } }, { "text": " a " }, { "date": { "value": "2026-11-30" } }] },
                { "key": [{ "text": "Status" }], "value": [{ "status": { "label": "Planejando", "color": "blue" } }] } ] } },
              { "id": "t", "type": "table", "props": { "rows": [[[{ "item": { "module": "finances", "kind": "card", "id": "c", "label": "Nubank" } }]]] } }
            ] }
            """;
        Assert.True(PageContent.TryParse(json, out var content, out var problem), problem);
        Assert.Equal("Quando\n2026-11-28 a 2026-11-30\nStatus\nPlanejando\nNubank", content.Text);
    }

    [Theory]
    [InlineData("""{ "blocks": "nope" }""", "blocks list")]
    [InlineData("""{ "blocks": [{ "type": "paragraph" }] }""", "needs an id")]
    [InlineData("""{ "blocks": [{ "id": "a", "type": "Bad Type" }] }""", "no valid type")]
    [InlineData("""{ "blocks": [{ "id": "a", "type": "p" }, { "id": "a", "type": "p" }] }""", "appears twice")]
    [InlineData("""{ "blocks": [{ "id": "a", "type": "p", "content": "text" }] }""", "list of objects")]
    [InlineData("not json", "not valid JSON")]
    public void Refuses_documents_with_the_wrong_shape(string json, string reason)
    {
        Assert.False(PageContent.TryParse(json, out _, out var problem));
        Assert.Contains(reason, problem);
    }

    [Fact]
    public void Empty_or_missing_content_is_an_empty_document()
    {
        Assert.True(PageContent.TryParse(null, out var content, out _));
        Assert.True(content.IsEmpty);
        Assert.Equal("""{"version":1,"blocks":[]}""", content.Json);
    }

    [Fact]
    public void Text_becomes_blocks_and_reads_back_the_same()
    {
        var content = PageContent.FromText("# Lista\n- leite\n- [x] pão\n1. um\n\n> citação\nfim");

        Assert.Equal("# Lista\n- leite\n- [x] pão\n1. um\n> citação\nfim", content.ToReadableText());
    }

    [Fact]
    public void Appending_keeps_both_documents_in_order()
    {
        var content = PageContent.FromText("um").Append(PageContent.FromText("dois"));

        Assert.Equal("um\ndois", content.Text);
    }

    private static string? PropsProblem(string blocks)
    {
        Assert.True(PageContent.TryParse($$"""{"version":1,"blocks":[{{blocks}}]}""", out var content, out var problem), problem);
        return content.PropsProblem();
    }

    [Fact]
    public void Props_accept_every_prop_the_editor_writes_and_types_it_does_not_know()
    {
        var blocks = string.Join(",", new[]
        {
            """{"id":"1","type":"paragraph","props":{"color":"red","background":"yellow","align":"center"}}""",
            """{"id":"2","type":"heading","props":{"level":2,"toggle":true,"open":false},"children":[{"id":"2a","type":"todo","props":{"checked":true}}]}""",
            """{"id":"3","type":"code","props":{"language":"csharp","align":"left"}}""",
            """{"id":"4","type":"callout","props":{"tone":"warning","title":"T","fold":"-"}}""",
            """{"id":"5","type":"toggle","props":{"open":true}}""",
            """{"id":"6","type":"columns","children":[{"id":"6a","type":"column"},{"id":"6b","type":"column"}]}""",
            """{"id":"7","type":"tags","props":{"tags":["dotnet","mcp"]}}""",
            """{"id":"8","type":"decision","props":{"status":"decided"}}""",
            """{"id":"9","type":"page-link","props":{"pageId":"3f2504e0-4f89-11d3-9a0c-0305e82c3301","look":"preview"}}""",
            """{"id":"10","type":"synced-ref","props":{"pageId":"3f2504e0-4f89-11d3-9a0c-0305e82c3301","blockId":"abc123"}}""",
            """{"id":"11","type":"table","props":{"header":true,"rows":[[[{"text":"A"}],[]],[[{"mention":{"page":"x"}}],[{"text":"B"}]]]}}""",
            """{"id":"12","type":"properties","props":{"rows":[{"key":[{"text":"K"}],"value":[{"status":{"label":"Done"}}]},{"key":[],"value":[]}]}}""",
            """{"id":"13","type":"image","props":{"mediaId":"3f2504e0-4f89-11d3-9a0c-0305e82c3301","width":320.5,"align":"right"}}""",
            """{"id":"14","type":"image","props":{"src":"https://example.com/a.png"}}""",
            """{"id":"15","type":"gallery","props":{"items":[{"mediaId":"3f2504e0-4f89-11d3-9a0c-0305e82c3301","caption":"c"},{"mediaId":"3f2504e0-4f89-11d3-9a0c-0305e82c3301"}]}}""",
            """{"id":"16","type":"bookmark","props":{"url":"https://a.dev","title":"A","description":"D","siteName":"S","imageUrl":"i","iconUrl":"f"}}""",
            """{"id":"17","type":"pdf","props":{"url":"https://a.dev/x.pdf"}}""",
            """{"id":"18","type":"mermaid","props":{"code":"flowchart LR\n A --> B"}}""",
            """{"id":"19","type":"ai","props":{"prompt":"p","output":[{"text":"o"}],"generatedAt":"2026-12-06T10:00:00Z"}}""",
            """{"id":"20","type":"agenda-list","props":{"mode":"events","days":30,"calendarId":"3f2504e0-4f89-11d3-9a0c-0305e82c3301"}}""",
            """{"id":"21","type":"finance-summary","props":{"mode":"expenses","month":"2026-12"}}""",
            """{"id":"22","type":"template-button","props":{"label":"Add"}}""",
            """{"id":"23","type":"divider"}""",
            """{"id":"24","type":"kanban","props":{"anything":[1,2]}}""",
            """{"id":"25","type":"callout","props":{"tone":null,"title":"null counts as absent"}}""",
        });

        Assert.Null(PropsProblem(blocks));
    }

    [Theory]
    [InlineData("""{"id":"c","type":"callout","props":{"calloutType":"info"}}""", "The block \"c\" (callout) takes no prop \"calloutType\"; its props are: tone, title, fold, color, background, align.")]
    [InlineData("""{"id":"d","type":"divider","props":{"color":"red"}}""", "The block \"d\" (divider) takes no props, but has \"color\".")]
    [InlineData("""{"id":"h","type":"heading","props":{"level":4}}""", "The prop \"level\" of block \"h\" (heading) must be one of: 1, 2, 3.")]
    [InlineData("""{"id":"t","type":"todo","props":{"checked":"yes"}}""", "The prop \"checked\" of block \"t\" (todo) must be true or false.")]
    [InlineData("""{"id":"p","type":"paragraph","props":{"color":"#ff0000"}}""", "The prop \"color\" of block \"p\" (paragraph) must be one of: gray, orange, yellow, green, blue, purple, magenta, red.")]
    [InlineData("""{"id":"l","type":"page-link","props":{"pageId":"my-page"}}""", "The prop \"pageId\" of block \"l\" (page-link) must be an id (a GUID).")]
    [InlineData("""{"id":"x","type":"table","props":{"rows":[["A","B"]]}}""", "The prop \"rows\" of block \"x\" (table) must be rows of cells, each cell a list of inlines.")]
    [InlineData("""{"id":"f","type":"finance-summary","props":{"month":"2026-13"}}""", "The prop \"month\" of block \"f\" (finance-summary) must be a month, yyyy-MM.")]
    [InlineData("""{"id":"g","type":"gallery","props":{"items":[{"mediaId":"3f2504e0-4f89-11d3-9a0c-0305e82c3301","alt":"a"}]}}""", "The prop \"items\" of block \"g\" (gallery) must be a list of { \"mediaId\": \"<id>\", \"caption\": \"...\" }.")]
    [InlineData("""{"id":"o","type":"toggle","children":[{"id":"in","type":"quote","props":{"align":"justify"}}]}""", "The prop \"align\" of block \"in\" (quote) must be one of: left, center, right.")]
    public void Props_refuse_a_prop_the_type_does_not_take_or_a_wrong_value_at_any_depth(string block, string problem) =>
        Assert.Equal(problem, PropsProblem(block));

    [Fact]
    public void Stored_content_is_not_held_to_the_props_rules()
    {
        var stored = PageContent.Parse("""{"version":1,"blocks":[{"id":"c","type":"callout","props":{"calloutType":"info"}}]}""");

        Assert.False(stored.IsEmpty);
    }
}
