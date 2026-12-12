using Pottmayer.Pandora.Modules.Whiteboards.Domain.Documents;
using Xunit;

namespace Pottmayer.Pandora.Modules.Whiteboards.Tests;

public sealed class DocumentTests
{
    private static readonly BoardItemTypes Types = new(BoardItemTypes.BuiltIn);

    private static string Doc(params string[] items) => $$"""{"version":1,"items":[{{string.Join(",", items)}}]}""";

    private static string Box(string id, string type, string data, string extra = "") =>
        $$"""{"id":"{{id}}","type":"{{type}}","x":0,"y":0,"w":100,"h":50,"rotation":0,"z":1{{extra}},"data":{{data}}}""";

    private static string Sticky(string id = "a", string data = """{"text":[{"type":"paragraph","content":[{"text":"hi"}]}]}""", string extra = "") =>
        Box(id, "sticky", data, extra);

    private static string Connector(string id, string from, string to, string extra = "") =>
        $$$"""{"id":"{{{id}}}","type":"connector","z":2{{{extra}}},"data":{"from":{{{from}}},"to":{{{to}}}}}""";

    private static string? Problem(string json) => BoardDocument.Parse(json, Types) is { IsSuccess: false } r ? r.Errors[0].Message : null;

    [Fact]
    public void The_empty_document_is_valid() => Assert.Null(Problem(BoardDocument.Empty));

    [Fact]
    public void A_board_with_every_builtin_type_is_valid() =>
        Assert.Null(Problem(Doc(
            Box("f", "frame", """{"title":"Ideas","order":1,"style":{"fill":"none"}}"""),
            Sticky("s", extra: ""","parent":"f","locked":true"""),
            Box("sh", "shape", """{"shape":"basic.rectangle","style":{"fill":"#aabbcc","fillOpacity":0.5,"dash":"dotted"}}""", ""","parent":"g" """),
            Box("t", "text", """{"style":{"fill":"none","fontSize":"xl"}}""", ""","parent":"g" """),
            """{"id":"g","type":"group","z":3,"data":{}}""",
            Connector("c", """{"item":"s","anchor":"top"}""", """{"x":10,"y":20}""")
                .Replace("\"to\":{\"x\":10,\"y\":20}}", "\"to\":{\"x\":10,\"y\":20},\"waypoints\":[1,2],\"style\":{\"endArrow\":\"er-many\"}}"))));

    [Theory]
    [InlineData("""{"version":2,"items":[]}""", "version must be 1")]
    [InlineData("""{"version":1,"items":[],"extra":1}""", "the document has no field extra")]
    [InlineData("""{"version":1,"items":[],"board":{"background":"plaid"}}""", "board.background")]
    [InlineData("not json", "not valid JSON")]
    public void The_document_itself_is_checked(string json, string expected) => Assert.Contains(expected, Problem(json));

    [Fact]
    public void A_doc_with_headings_todos_quotes_and_dividers_is_valid() =>
        Assert.Null(Problem(Doc(Box("d", "doc", """{"text":[{"type":"heading","props":{"level":1},"content":[{"text":"Plan"}]},{"type":"todo","props":{"checked":true},"content":[{"text":"Draft"}],"children":[{"type":"todo","content":[{"text":"Sub"}]}]},{"type":"quote","content":[{"text":"Q"}]},{"type":"divider"}],"style":{"fill":"white","fontSize":"s"}}"""))));

    [Theory]
    [InlineData("""[{"type":"heading","content":[]}]""", "heading's props")]
    [InlineData("""[{"type":"heading","props":{"level":4}}]""", "heading's props")]
    [InlineData("""[{"type":"todo","props":{"checked":"yes"}}]""", "todo's props")]
    [InlineData("""[{"type":"quote","props":{"level":1}}]""", "a quote block has no props")]
    [InlineData("""[{"type":"divider","content":[{"text":"x"}]}]""", "a divider has no content")]
    [InlineData("""[{"type":"heading","props":{"level":1},"children":[]}]""", "a heading has no children")]
    public void Bad_document_blocks_are_refused(string text, string expected) =>
        Assert.Contains(expected, Problem(Doc(Box("d", "doc", $$"""{"text":{{text}}}"""))));

    [Fact]
    public void A_slide_holds_items_and_takes_notes() =>
        Assert.Null(Problem(Doc(Box("s", "slide", """{"title":"Intro","notes":"Say hi","order":1,"style":{"fill":"white"}}"""), Sticky("n", extra: ""","parent":"s" """))));

    [Theory]
    [InlineData("""{"notes":5}""", "data.notes must be a string")]
    [InlineData("""{"style":{"fill":"none"}}""", "fill")]
    [InlineData("""{"layout":"title"}""", "data has no field layout")]
    public void Bad_slides_are_refused(string data, string expected) => Assert.Contains(expected, Problem(Doc(Box("s", "slide", data))));

    private const string Journey = """{"title":"Buy","stages":[{"id":"s1","name":"Find"},{"id":"s2","name":"Pay"}],"lanes":[{"id":"a","name":"Actions","kind":"text","color":"blue"},{"id":"e","name":"Emotion","kind":"emotion"}],"cells":{"a":{"s1":"Searches"}},"scores":{"s1":1,"s2":-2},"style":{"fill":"white","fontSize":"s"}}""";

    [Fact]
    public void A_journey_map_is_valid() => Assert.Null(Problem(Doc(Box("j", "journey", Journey))));

    [Theory]
    [InlineData("\"stages\":[{\"id\":\"s1\",\"name\":\"Find\"},{\"id\":\"s2\",\"name\":\"Pay\"}]", "\"stages\":[]", "data.stages must be a list of 1 to 20")]
    [InlineData("\"kind\":\"emotion\"", "\"kind\":\"chart\"", "a lane's kind must be")]
    [InlineData("\"cells\":{\"a\":", "\"cells\":{\"e\":", "must name a text lane")]
    [InlineData("{\"s1\":\"Searches\"}", "{\"zz\":\"Searches\"}", "data.cells.a.zz must name a stage")]
    [InlineData("\"s2\":-2", "\"s2\":-3", "must be a number from -2 to 2")]
    [InlineData("{\"id\":\"s2\",", "{\"id\":\"s1\",", "the id s1 is used twice")]
    public void Bad_journey_maps_are_refused(string from, string to, string expected) =>
        Assert.Contains(expected, Problem(Doc(Box("j", "journey", Journey.Replace(from, to)))));

    private const string StoryMap = """{"title":"Shop","activities":[{"id":"a1","name":"Find","color":"blue"}],"steps":[{"id":"s1","name":"Search","activity":"a1"}],"releases":[{"id":"r1","name":"MVP"}],"stories":[{"id":"x1","step":"s1","release":"r1","text":"By name"}],"style":{"fill":"white"}}""";

    [Fact]
    public void A_story_map_is_valid() => Assert.Null(Problem(Doc(Box("m", "storymap", StoryMap))));

    [Theory]
    [InlineData("\"activity\":\"a1\"", "\"activity\":\"zz\"", "must name one of data.activities")]
    [InlineData("\"step\":\"s1\"", "\"step\":\"zz\"", "must name one of data.steps")]
    [InlineData("\"release\":\"r1\"", "\"release\":\"zz\"", "must name one of data.releases")]
    [InlineData("\"releases\":[{\"id\":\"r1\",\"name\":\"MVP\"}]", "\"releases\":[]", "data.releases must be a list of 1 to 10")]
    [InlineData("\"color\":\"blue\"", "\"color\":\"teal-ish\"", "an activity's color")]
    public void Bad_story_maps_are_refused(string from, string to, string expected) =>
        Assert.Contains(expected, Problem(Doc(Box("m", "storymap", StoryMap.Replace(from, to)))));

    [Fact]
    public void Layers_and_items_on_them_are_valid() =>
        Assert.Null(Problem($$"""{"version":1,"board":{"layers":[{"id":"l1","name":"Notes","hidden":true,"locked":false},{"id":"l2","name":"Ideas"}]},"items":[{{Sticky(extra: ""","layer":"l1" """)}}]}"""));

    [Theory]
    [InlineData("""{"layers":{}}""", "board.layers must be an array")]
    [InlineData("""{"layers":[{"id":"a b","name":"x"}]}""", "layer's id")]
    [InlineData("""{"layers":[{"id":"a","name":"x"},{"id":"a","name":"y"}]}""", "layer id a is repeated")]
    [InlineData("""{"layers":[{"id":"a","name":""}]}""", "layer's name")]
    [InlineData("""{"layers":[{"id":"a","name":"x","hidden":1}]}""", "hidden must be true or false")]
    [InlineData("""{"layers":[{"id":"a","name":"x","color":"red"}]}""", "a layer has no field color")]
    public void Bad_layers_are_refused(string board, string expected) =>
        Assert.Contains(expected, Problem($$"""{"version":1,"board":{{board}},"items":[]}"""));

    [Fact]
    public void An_item_must_name_a_layer_of_the_board() =>
        Assert.Contains("layer must name one of board.layers", Problem(Doc(Sticky(extra: ""","layer":"zz" """))));

    [Fact]
    public void An_unknown_type_is_refused() =>
        Assert.Contains("type must be card, chart, code, connector, dbtable, doc, frame, grid, group, icon, image, journey, pen, records, sequence, shape, slide, sticky, storymap, swimlane or text", Problem(Doc(Box("a", "kanban", "{}"))));

    [Fact]
    public void A_type_field_outside_data_is_refused() =>
        Assert.Contains("a sticky's own fields go in data", Problem(Doc(Sticky(extra: ""","text":"hi" """))));

    [Fact]
    public void A_boxless_item_cannot_have_a_box() =>
        Assert.Contains("a group has no x", Problem(Doc(Sticky(extra: ""","parent":"g" """), """{"id":"g","type":"group","x":0,"z":1,"data":{}}""")));

    [Theory]
    [InlineData("https://example.com/a", null)]
    [InlineData("mailto:me@example.com", null)]
    [InlineData("item:b", null)]
    [InlineData("item:", "link must be")]
    [InlineData("javascript:alert(1)", "link must be")]
    [InlineData("example.com", "link must be")]
    public void An_item_link_is_an_address_or_another_item(string link, string? expected)
    {
        var problem = Problem(Doc(Sticky(extra: $$""","link":"{{link}}" """)));
        if (expected is null) Assert.Null(problem);
        else Assert.Contains(expected, problem);
    }

    [Theory]
    [InlineData("true", null)]
    [InlineData("\"yes\"", "data.highlight must be true or false")]
    public void A_pen_stroke_can_be_a_highlighter(string highlight, string? expected)
    {
        var problem = Problem(Doc(Box("p", "pen", $$"""{"points":[0,0,1,1],"highlight":{{highlight}}}""")));
        if (expected is null) Assert.Null(problem);
        else Assert.Contains(expected, problem);
    }

    [Theory]
    [InlineData("\"rotation\":360", "rotation must be a number from 0 up to 360")]
    [InlineData("\"w\":0", "w and h must be positive")]
    public void The_box_is_checked(string field, string expected) =>
        Assert.Contains(expected, Problem(Doc(Sticky().Replace(field.Split(':')[0] + ":" + (field.StartsWith("\"w") ? "100" : "0"), field))));

    [Fact]
    public void Repeated_ids_are_refused() => Assert.Contains("is repeated", Problem(Doc(Sticky(), Sticky())));

    [Theory]
    [InlineData("""{"style":{"stroke":"red"}}""", "style has no field stroke")]
    [InlineData("""{"style":{"fill":"plaid"}}""", "style.fill must be a palette color")]
    [InlineData("""{"style":{"fontSize":"auto"}}""", null)]
    [InlineData("""{"text":[{"type":"callout","content":[]}]}""", "a block's type must be")]
    [InlineData("""{"text":[{"type":"paragraph","content":[{"text":"x","marks":[{"type":"link","attrs":{"href":"javascript:x"}}]}]}]}""", "attrs.href")]
    [InlineData("""{"title":"x"}""", "data has no field title")]
    public void A_sticky_checks_its_data(string data, string? expected)
    {
        var problem = Problem(Doc(Sticky(data: data)));
        if (expected is null) Assert.Null(problem);
        else Assert.Contains(expected, problem);
    }

    [Fact]
    public void A_shape_needs_a_shape_name() =>
        Assert.Contains("data.shape", Problem(Doc(Box("a", "shape", """{"shape":"rectangle"}"""))));

    [Fact]
    public void Only_text_shrinks_to_fit_on_a_sticky() =>
        Assert.Contains("style.fontSize", Problem(Doc(Box("a", "shape", """{"shape":"basic.rectangle","style":{"fontSize":"auto"}}"""))));

    [Fact]
    public void A_frame_is_not_rotated_and_has_no_parent()
    {
        Assert.Contains("a frame is not rotated", Problem(Doc(Box("f", "frame", "{}").Replace("\"rotation\":0", "\"rotation\":45"))));
        Assert.Contains("a frame has no parent",
            Problem(Doc(Box("f", "frame", "{}"), Box("f2", "frame", "{}", ""","parent":"f" """))));
    }

    [Theory]
    [InlineData("""{"item":"zz"}""", "item zz is not on the board")]
    [InlineData("""{"item":"c"}""", "cannot attach to itself")]
    [InlineData("""{"item":"a","anchor":"middle"}""", "anchor must be")]
    [InlineData("""{"x":1}""", "must name an item or have numbers x and y")]
    public void A_connector_checks_its_ends(string from, string expected) =>
        Assert.Contains(expected, Problem(Doc(Sticky(), Connector("c", from, """{"x":0,"y":0}"""))));

    [Fact]
    public void A_connector_does_not_attach_to_a_connector() =>
        Assert.Contains("connectors attach to other items", Problem(Doc(
            Connector("c1", """{"x":0,"y":0}""", """{"x":1,"y":1}"""),
            Connector("c2", """{"item":"c1"}""", """{"x":1,"y":1}"""))));

    [Fact]
    public void Waypoints_come_in_pairs() =>
        Assert.Contains("data.waypoints", Problem(Doc(
            Connector("c", """{"x":0,"y":0}""", """{"x":1,"y":1}""").Replace("}}}", "},\"waypoints\":[1,2,3]}}"))));

    [Fact]
    public void Parents_must_exist_hold_items_and_not_loop()
    {
        Assert.Contains("parent zz is not on the board", Problem(Doc(Sticky(extra: ""","parent":"zz" """))));
        Assert.Contains("holds no items", Problem(Doc(Sticky("a"), Sticky("b", extra: ""","parent":"a" """))));
        Assert.Contains("its parents form a cycle", Problem(Doc(
            """{"id":"g1","type":"group","z":1,"parent":"g2","data":{}}""",
            """{"id":"g2","type":"group","z":1,"parent":"g1","data":{}}""")));
        Assert.Contains("a connector's parent can only be a group", Problem(Doc(
            Box("f", "frame", "{}"), Connector("c", """{"x":0,"y":0}""", """{"x":1,"y":1}""", ""","parent":"f" """))));
    }

    [Fact]
    public void A_group_needs_a_member() =>
        Assert.Contains("a group needs at least one member", Problem(Doc("""{"id":"g","type":"group","z":1,"data":{}}""")));

    [Fact]
    public void Plain_text_round_trips_through_blocks() =>
        Assert.Equal("one\n\ntwo", RichText.PlainText(RichText.FromPlain("one\r\n\ntwo")));

    [Fact]
    public void Icons_images_and_pen_strokes_are_valid() =>
        Assert.Null(Problem(Doc(
            Box("i", "icon", """{"icon":"simple-icons.github","text":[],"style":{"fill":"#181717","fontSize":"s"}}"""),
            Box("m", "image", """{"image":"019b1f00-0000-7000-8000-000000000001","name":"diagram.png"}"""),
            Box("p", "pen", """{"points":[0,0,0.5,1,1,0.25],"style":{"stroke":"blue","strokeWidth":"l"}}"""))));

    [Theory]
    [InlineData("icon", """{"icon":"cloud"}""", "data.icon must name an icon")]
    [InlineData("icon", """{"icon":"lucide.cloud","style":{"dash":"dotted"}}""", "style has no field dash")]
    [InlineData("image", """{"image":"x"}""", "data.image must be an image id")]
    [InlineData("image", """{"image":"019b1f00-0000-7000-8000-000000000001","style":{}}""", "data has no field style")]
    [InlineData("pen", """{"points":[0,0,1]}""", "data.points must be 2 to")]
    [InlineData("pen", """{"points":[0,0,1,2]}""", "numbers from 0 to 1")]
    [InlineData("pen", """{"points":[0,0,1,1],"style":{"fill":"red"}}""", "style has no field fill")]
    public void Icon_image_and_pen_data_are_checked(string type, string data, string expected) =>
        Assert.Contains(expected, Problem(Doc(Box("a", type, data))));

    [Fact]
    public void Code_blocks_and_cards_are_valid() =>
        Assert.Null(Problem(Doc(
            Box("c", "code", """{"code":"let x = 1\n","language":"typescript","style":{"lineNumbers":true,"codeTheme":"dark"}}"""),
            Box("k", "card", """{"text":[],"back":[{"type":"paragraph","content":[{"text":"answer"}]}],"flipped":true,"style":{"fill":"white","backFill":"yellow","fontSize":"auto"}}"""))));

    [Theory]
    [InlineData("code", """{"language":"cobol"}""", "data.language must be")]
    [InlineData("code", """{"code":1}""", "data.code must be a string")]
    [InlineData("code", """{"style":{"lineNumbers":"yes"}}""", "style.lineNumbers must be true or false")]
    [InlineData("code", """{"style":{"fill":"red"}}""", "style has no field fill")]
    [InlineData("card", """{"flipped":"yes"}""", "data.flipped must be true or false")]
    [InlineData("card", """{"back":[{"type":"callout","content":[]}]}""", "back: a block's type must be")]
    [InlineData("card", """{"style":{"backFill":"plaid"}}""", "style.backFill must be a palette color")]
    public void Code_and_card_data_are_checked(string type, string data, string expected) =>
        Assert.Contains(expected, Problem(Doc(Box("a", type, data))));

    [Fact]
    public void Grids_and_swimlanes_are_valid() =>
        Assert.Null(Problem(Doc(
            Box("g", "grid", """{"title":"Plan","columns":[1,2],"header":true,"cells":[[{"text":[{"type":"paragraph","content":[{"text":"a"}]}]},{"fill":"yellow"}],[{},{}]],"style":{"fill":"white"}}"""),
            Box("f", "frame", "{}"),
            Box("s", "swimlane", """{"title":"Pool","direction":"vertical","lanes":[{"title":"A","size":1},{"title":"B","size":2}]}""", ",\"parent\":\"f\""),
            Box("n", "sticky", "{}", ",\"parent\":\"s\""))));

    [Theory]
    [InlineData("grid", """{"columns":[1],"cells":[[{},{}]]}""", "data.cells[0] must be a row of 1 cells")]
    [InlineData("grid", """{"columns":[0],"cells":[[{}]]}""", "data.columns must be 1 to 20 widths")]
    [InlineData("grid", """{"columns":[1],"cells":[]}""", "data.cells must be 1 to 50 rows")]
    [InlineData("grid", """{"columns":[1],"cells":[[{"color":"red"}]]}""", "data.cells[0][0]: a cell has no field color")]
    [InlineData("grid", """{"columns":[1],"cells":[[{"fill":"plaid"}]]}""", "fill must be a palette color")]
    [InlineData("swimlane", """{"lanes":[]}""", "data.lanes must be 1 to 20 lanes")]
    [InlineData("swimlane", """{"lanes":[{"title":"A","size":0}]}""", "data.lanes[0] must be { title, size }")]
    [InlineData("swimlane", """{"direction":"diagonal","lanes":[{"size":1}]}""", "data.direction must be horizontal or vertical")]
    public void Grid_and_swimlane_data_are_checked(string type, string data, string expected) =>
        Assert.Contains(expected, Problem(Doc(Box("a", type, data))));

    [Fact]
    public void A_swimlane_sits_only_in_a_frame() =>
        Assert.Contains("a swimlane can only sit in a frame", Problem(Doc(
            Box("p", "swimlane", """{"lanes":[{"size":1}]}"""),
            Box("q", "swimlane", """{"lanes":[{"size":1}]}""", ",\"parent\":\"p\""))));

    [Fact]
    public void Trees_are_valid() =>
        Assert.Null(Problem(Doc(
            Sticky("r", extra: ""","tree":{"layout":"both","collapsed":true}"""),
            Sticky("a", extra: ""","tree":{"parent":"r"}"""),
            Box("b", "text", "{}", ""","tree":{"parent":"a"}"""))));

    [Theory]
    [InlineData(""","tree":{"parent":"zz"}""", "tree.parent zz is not on the board")]
    [InlineData(""","tree":{"parent":"a"}""", "its tree parents form a cycle")]
    [InlineData(""","tree":{"parent":"r","layout":"down"}""", "only a tree's root has a layout")]
    [InlineData(""","tree":{"layout":"left"}""", "tree.layout must be")]
    [InlineData(""","tree":{"collapsed":1}""", "tree.collapsed must be true or false")]
    [InlineData(""","tree":{"color":"red"}""", "tree has no field color")]
    public void Tree_fields_are_checked(string tree, string expected) =>
        Assert.Contains(expected, Problem(Doc(Sticky("r"), Sticky("a", extra: tree))));

    [Fact]
    public void Only_stickies_shapes_and_texts_are_nodes() =>
        Assert.Contains("only a shape, sticky or text can be in a tree", Problem(Doc(Box("f", "frame", "{}", ""","tree":{}"""))));

    [Theory]
    [InlineData("""{"shape":"uml.class","sections":{"attributes":[{"type":"paragraph","content":[{"text":"id: int"}]}],"methods":[]}}""", null)]
    [InlineData("""{"shape":"uml.class","sections":[]}""", "data.sections must be an object")]
    [InlineData("""{"shape":"uml.class","sections":{"Bad Key":[]}}""", "bad key")]
    [InlineData("""{"shape":"uml.class","sections":{"methods":"x"}}""", "sections.methods")]
    public void Shape_sections_hold_rich_text(string data, string? problem)
    {
        var found = Problem(Doc(Box("s", "shape", data)));
        if (problem is null) Assert.Null(found);
        else Assert.Contains(problem, found);
    }

    private const string Customer = """{"id":"t1","type":"dbtable","x":0,"y":0,"w":240,"h":100,"rotation":0,"z":1,"data":{"name":"customer","columns":[{"id":"p","name":"id","type":"bigint","pk":true,"identity":true}]}}""";

    private static string Order(string extra = "") =>
        $$$"""{"id":"t2","type":"dbtable","x":400,"y":0,"w":240,"h":100,"rotation":0,"z":2,"data":{"name":"order","schema":"sales","columns":[{"id":"k","name":"id","type":"bigint","pk":true},{"id":"f","name":"customer_id","type":"bigint","nn":true,"default":"0","check":"customer_id > 0","comment":"who"}]{{{extra}}}}}""";

    private static string Reference(string reference) =>
        $$$"""{"id":"r","type":"connector","z":3,"data":{"from":{"item":"t2"},"to":{"item":"t1"},"reference":{{{reference}}}}}""";

    [Fact]
    public void Database_tables_and_references_are_valid()
    {
        Assert.Null(Problem(Doc(Customer,
            Order(""","uniques":[{"id":"u","name":"uq","columns":["k","f"]}],"checks":[{"id":"c","expression":"id > 0"}],"indexes":[{"id":"i","columns":["f"],"unique":false}]"""),
            Reference("""{"columns":[{"from":"f","to":"p"}],"name":"fk_order_customer","onDelete":"cascade"}"""))));
    }

    [Theory]
    [InlineData(""","uniques":[{"id":"u","columns":["zz"]}]""", "is not a column of this table")]
    [InlineData(""","checks":[{"id":"c"}]""", "expression must be text")]
    [InlineData(""","indexes":[{"id":"i","columns":[]}]""", "must name at least one column")]
    [InlineData(""","comment":5""", "data.comment must be text")]
    public void Table_constraints_are_checked(string extra, string problem) =>
        Assert.Contains(problem, Problem(Doc(Customer, Order(extra))));

    [Theory]
    [InlineData("""{"name":"t","columns":[{"id":"a","name":"x"},{"id":"a","name":"y"}]}""", "used twice")]
    [InlineData("""{"name":"t","columns":[{"id":"a","name":"x"},{"id":"b","name":"X"}]}""", "used twice")]
    [InlineData("""{"name":"t","columns":[{"id":"a","name":"x","pk":"yes"}]}""", "pk must be true or false")]
    [InlineData("""{"columns":[]}""", "data.name is required")]
    [InlineData("""{"name":"t","columns":[{"id":"a b","name":"x"}]}""", "id must be")]
    public void Columns_are_checked(string data, string problem) =>
        Assert.Contains(problem, Problem(Doc(Box("t", "dbtable", data))));

    [Theory]
    [InlineData("""{"columns":[{"from":"k","to":"zz"}]}""", "not a column of the parent table")]
    [InlineData("""{"columns":[{"from":"zz","to":"p"}]}""", "not a column of the child table")]
    [InlineData("""{"columns":[]}""", "at least one child column")]
    [InlineData("""{"columns":[{"from":"f","to":"p"}],"onDelete":"explode"}""", "onDelete must be")]
    public void References_are_checked(string reference, string problem) =>
        Assert.Contains(problem, Problem(Doc(Customer, Order(), Reference(reference))));

    [Fact]
    public void A_reference_needs_tables_at_both_ends() =>
        Assert.Contains("both ends must be attached to database tables",
            Problem(Doc(Customer, Sticky("s"), """{"id":"r","type":"connector","z":3,"data":{"from":{"item":"s"},"to":{"item":"t1"},"reference":{"columns":[{"from":"x","to":"p"}]}}}""")));

    [Theory]
    [InlineData("mysql", null)]
    [InlineData("cobol", "board.dialect must be")]
    public void The_board_dialect_is_one_of_five(string dialect, string? problem)
    {
        var found = Problem($$"""{"version":1,"board":{"dialect":"{{dialect}}"},"items":[]}""");
        if (problem is null) Assert.Null(found);
        else Assert.Contains(problem, found);
    }

    private const string People = """[{"id":"u","name":"User","kind":"actor"},{"id":"api","name":"API"}]""";

    private static string Sequence(string steps, string fragments = "") =>
        Box("q", "sequence", $$$"""{"participants":{{{People}}},"steps":{{{steps}}}{{{fragments}}},"style":{"fill":"blue"}}""");

    [Fact]
    public void A_sequence_diagram_with_messages_notes_and_fragments_is_valid() =>
        Assert.Null(Problem(Doc(Sequence(
            """[{"id":"s1","kind":"sync","from":"u","to":"api","text":"POST /signin"},{"id":"s2","kind":"sync","from":"api","to":"api","text":"check"},{"id":"s3","kind":"reply","from":"api","to":"u","text":"token"},{"id":"n","kind":"note","from":"u","to":"api","text":"15 min"}]""",
            ""","fragments":[{"id":"f","kind":"alt","label":"valid","from":"s1","to":"s3","branches":[{"step":"s3","label":"else"}]}]"""))));

    [Theory]
    [InlineData("""{"participants":[]}""", "data.participants must be a list of 1 to 20")]
    [InlineData("""{"participants":[{"id":"a","name":"A"},{"id":"a","name":"B"}]}""", "data.participants[1].id a is used twice")]
    [InlineData("""{"participants":[{"id":"a","name":"A","kind":"robot"}]}""", "data.participants[0].kind must be")]
    [InlineData("""{"participants":[{"id":"a","name":""}]}""", "data.participants[0].name must be text of 1 to 100")]
    [InlineData("""{"participants":[{"id":"a","name":"A"}],"steps":[{"id":"s","kind":"sync","from":"a","to":"b"}]}""", "data.steps[0].to must name a participant")]
    [InlineData("""{"participants":[{"id":"a","name":"A"}],"steps":[{"id":"s","from":"a","to":"a"}]}""", "data.steps[0].kind must be")]
    [InlineData("""{"participants":[{"id":"a","name":"A"}],"steps":[{"id":"s","kind":"sync","from":"a"}]}""", "data.steps[0].to must name a participant")]
    [InlineData("""{"participants":[{"id":"a","name":"A"}],"steps":[{"id":"s","kind":"note","from":"a"}],"fragments":[{"id":"f","kind":"loop","from":"s","to":"x"}]}""", "data.fragments[0].to must name a step")]
    [InlineData("""{"participants":[{"id":"a","name":"A"}],"steps":[{"id":"s","kind":"note","from":"a"},{"id":"t","kind":"note","from":"a"}],"fragments":[{"id":"f","kind":"loop","from":"t","to":"s"}]}""", "data.fragments[0].to must not come before")]
    [InlineData("""{"participants":[{"id":"a","name":"A"}],"steps":[{"id":"s","kind":"note","from":"a"},{"id":"t","kind":"note","from":"a"}],"fragments":[{"id":"f","kind":"alt","from":"s","to":"t","branches":[{"step":"s"}]}]}""", "data.fragments[0].branches[0].step must name a step after")]
    [InlineData("""{"participants":[{"id":"a","name":"A"}],"lifelines":1}""", "data has no field lifelines")]
    public void A_bad_sequence_diagram_is_refused(string data, string problem) =>
        Assert.Contains(problem, Problem(Doc(Box("q", "sequence", data))));

    private const string Quarters = """
        "categories":["Q1","Q2"],"series":[{"id":"a","name":"2025","values":[12,null],"color":"blue"},{"id":"b","name":"2026","values":[-3,4.5]}]
        """;

    [Fact]
    public void A_chart_with_two_series_is_valid() =>
        Assert.Null(Problem(Doc(Box("c", "chart", $$$"""{"kind":"column","stacked":true,"title":"Revenue",{{{Quarters}}},"legend":true,"labels":false,"style":{"fontSize":"s"}}"""))));

    [Theory]
    [InlineData("""{"kind":"radar","categories":["a"],"series":[{"id":"a","name":"A","values":[1]}]}""", "data.kind must be")]
    [InlineData("""{"categories":["a"],"series":[{"id":"a","name":"A","values":[1]}]}""", "data.kind must be")]
    [InlineData("""{"kind":"pie","categories":[],"series":[{"id":"a","name":"A","values":[]}]}""", "data.categories must be a list of 1 to 50")]
    [InlineData("""{"kind":"pie","categories":["a"],"series":[]}""", "data.series must be a list of 1 to 10")]
    [InlineData("""{"kind":"pie","categories":["a","b"],"series":[{"id":"a","name":"A","values":[1]}]}""", "data.series[0].values must be a list of 2 values")]
    [InlineData("""{"kind":"pie","categories":["a"],"series":[{"id":"a","name":"A","values":["1"]}]}""", "data.series[0].values[0] must be a number or null")]
    [InlineData("""{"kind":"pie","categories":["a"],"series":[{"id":"a","name":"A","values":[1]},{"id":"a","name":"B","values":[2]}]}""", "data.series[1].id a is used twice")]
    [InlineData("""{"kind":"pie","categories":["a"],"series":[{"id":"a","name":"A","values":[1],"color":"rainbow"}]}""", "data.series[0].color must be")]
    [InlineData("""{"kind":"pie","stacked":"yes","categories":["a"],"series":[{"id":"a","name":"A","values":[1]}]}""", "data.stacked must be true or false")]
    [InlineData("""{"kind":"pie","categories":["a"],"series":[{"id":"a","name":"A","values":[1]}],"axis":1}""", "data has no field axis")]
    public void A_bad_chart_is_refused(string data, string problem) =>
        Assert.Contains(problem, Problem(Doc(Box("c", "chart", data))));

    private const string Plan = """
        "fields":[{"id":"name","name":"Task","type":"text"},{"id":"status","name":"Status","type":"select","options":[{"id":"todo","name":"To do","color":"gray"},{"id":"done","name":"Done"}]},{"id":"start","name":"Start","type":"date"},{"id":"end","name":"End","type":"date"},{"id":"effort","name":"Effort","type":"number"},{"id":"labels","name":"Labels","type":"tags","options":[{"id":"web","name":"Web"}]},{"id":"ok","name":"Checked","type":"checkbox"}],
        "records":[{"id":"r1","values":{"name":"Write the spec","status":"todo","start":"2026-12-14","end":"2026-12-18","effort":3,"labels":["web"],"ok":false}},{"id":"r2","values":{}}]
        """;

    [Fact]
    public void Records_with_every_field_type_and_view_settings_are_valid() =>
        Assert.Null(Problem(Doc(Box("r", "records", $$$"""{"view":"kanban","title":"Launch",{{{Plan}}},"kanban":{"group":"status"},"timeline":{"start":"start","end":"end","group":"status","scale":"week"},"matrix":{"x":"effort","y":"effort","max":10,"labels":["a","b","c","d"]},"style":{"fontSize":"s"}}"""))));

    [Theory]
    [InlineData("""{"view":"list","fields":[{"id":"n","name":"N","type":"text"}],"records":[]}""", "data.view must be")]
    [InlineData("""{"view":"table","fields":[],"records":[]}""", "data.fields must be a list of 1 to 20")]
    [InlineData("""{"view":"table","fields":[{"id":"n","name":"N","type":"number"}],"records":[]}""", "data.fields[0] must be a text field")]
    [InlineData("""{"view":"table","fields":[{"id":"n","name":"N","type":"text"},{"id":"n","name":"M","type":"date"}],"records":[]}""", "data.fields[1].id n is used twice")]
    [InlineData("""{"view":"table","fields":[{"id":"n","name":"N","type":"text"},{"id":"s","name":"S","type":"select"}],"records":[]}""", "data.fields[1].options must be a list of 1 to 30")]
    [InlineData("""{"view":"table","fields":[{"id":"n","name":"N","type":"text","options":[{"id":"a","name":"A"}]}],"records":[]}""", "data.fields[0].options are only for select and tags")]
    [InlineData("""{"view":"table","fields":[{"id":"n","name":"N","type":"text"}],"records":[{"id":"r","values":{"x":"1"}}]}""", "data.records[0].values has no field x")]
    [InlineData("""{"view":"table","fields":[{"id":"n","name":"N","type":"text"},{"id":"d","name":"D","type":"date"}],"records":[{"id":"r","values":{"d":"2026-02-30"}}]}""", "data.records[0].values.d must be a date")]
    [InlineData("""{"view":"table","fields":[{"id":"n","name":"N","type":"text"},{"id":"s","name":"S","type":"select","options":[{"id":"a","name":"A"}]}],"records":[{"id":"r","values":{"s":"b"}}]}""", "data.records[0].values.s must be one of the field's option ids")]
    [InlineData("""{"view":"table","fields":[{"id":"n","name":"N","type":"text"},{"id":"t","name":"T","type":"tags","options":[{"id":"a","name":"A"}]}],"records":[{"id":"r","values":{"t":["a","a"]}}]}""", "data.records[0].values.t must be a list of the field's option ids")]
    [InlineData("""{"view":"table","fields":[{"id":"n","name":"N","type":"text"}],"records":[{"id":"r","values":{}},{"id":"r","values":{}}]}""", "data.records[1].id r is used twice")]
    [InlineData("""{"view":"kanban","fields":[{"id":"n","name":"N","type":"text"}],"records":[],"kanban":{"group":"n"}}""", "data.kanban.group must be the id of a select field")]
    [InlineData("""{"view":"timeline","fields":[{"id":"n","name":"N","type":"text"}],"records":[],"timeline":{"scale":"year"}}""", "data.timeline.scale must be")]
    [InlineData("""{"view":"matrix","fields":[{"id":"n","name":"N","type":"text"}],"records":[],"matrix":{"max":0}}""", "data.matrix.max must be a number above 0")]
    [InlineData("""{"view":"matrix","fields":[{"id":"n","name":"N","type":"text"}],"records":[],"matrix":{"labels":["a"]}}""", "data.matrix.labels must be a list of 4 names")]
    public void Bad_records_are_refused(string data, string problem) =>
        Assert.Contains(problem, Problem(Doc(Box("r", "records", data))));
}
