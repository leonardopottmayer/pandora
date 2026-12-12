using System.Text.Json.Nodes;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Documents;
using Xunit;

namespace Pottmayer.Pandora.Modules.Whiteboards.Tests;

public sealed class BoardEditsTests
{
    private static readonly BoardItemTypes Types = new(BoardItemTypes.BuiltIn);

    private static JsonObject Board() => (JsonObject)JsonNode.Parse("""
        {"version":1,"items":[
          {"id":"f","type":"frame","x":0,"y":0,"w":800,"h":600,"rotation":0,"z":1,"data":{"title":"Plan"}},
          {"id":"a","type":"sticky","x":10,"y":10,"w":200,"h":200,"rotation":0,"z":2,"parent":"f","data":{"style":{"fill":"yellow"}}},
          {"id":"b","type":"sticky","x":900,"y":0,"w":200,"h":200,"rotation":0,"z":3,"data":{}},
          {"id":"g","type":"group","z":4,"data":{}},
          {"id":"c","type":"sticky","x":0,"y":900,"w":200,"h":200,"rotation":0,"z":5,"parent":"g","data":{}},
          {"id":"l","type":"connector","z":6,"data":{"from":{"item":"a"},"to":{"item":"b"}}}
        ]}
        """)!;

    private static JsonArray Array(string json) => (JsonArray)JsonNode.Parse(json)!;

    [Fact]
    public void Added_items_get_ids_and_stack_on_top_and_take_plain_text()
    {
        var board = Board();
        var ids = BoardEdits.Add(board, Array("""
            [{"id":"n","type":"sticky","x":0,"y":0,"w":200,"h":200,"data":{"text":"one\ntwo"}},
             {"type":"connector","data":{"from":{"item":"n"},"to":{"item":"b"},"label":"next"}}]
            """)).Value!;

        Assert.Null(BoardDocument.Check(board, Types));
        Assert.Equal("n", ids[0]);
        var items = board["items"]!.AsArray();
        Assert.Equal(7, items[^2]!["z"]!.GetValue<double>());
        Assert.Equal(2, items[^2]!["data"]!["text"]!.AsArray().Count);
        Assert.Equal(ids[1], items[^1]!["id"]!.GetValue<string>());
        Assert.True(BoardEdits.Add(board, Array("""[{"id":"a","type":"sticky"}]""")).IsFailure);
    }

    [Fact]
    public void An_update_merges_data_and_style_and_null_removes()
    {
        var board = Board();
        BoardEdits.Update(board, Array("""[{"id":"a","x":50,"parent":null,"data":{"text":"hi","style":{"align":"center"}}}]"""));

        Assert.Null(BoardDocument.Check(board, Types));
        var a = board["items"]![1]!;
        Assert.Equal((50d, null), (a["x"]!.GetValue<double>(), a["parent"]));
        Assert.Equal(("yellow", "center"), (a["data"]!["style"]!["fill"]!.GetValue<string>(), a["data"]!["style"]!["align"]!.GetValue<string>()));
        Assert.True(BoardEdits.Update(board, Array("""[{"id":"a","type":"shape"}]""")).IsFailure);
        Assert.True(BoardEdits.Update(board, Array("""[{"id":"zz","x":1}]""")).IsFailure);
    }

    [Fact]
    public void Deleting_takes_what_depends_on_it()
    {
        var board = Board();
        var removed = BoardEdits.Delete(board, ["f", "c"]).Value!;

        Assert.Null(BoardDocument.Check(board, Types));
        Assert.Equal(["a", "c", "f", "g", "l"], removed.Order());
        Assert.Equal(["b"], board["items"]!.AsArray().Select(i => i!["id"]!.GetValue<string>()));
        Assert.True(BoardEdits.Delete(board, ["zz"]).IsFailure);
    }

    [Fact]
    public void Deleting_a_tree_node_takes_its_branch()
    {
        var board = Board();
        BoardEdits.Add(board, Array("""
            [{"id":"r","type":"sticky","x":0,"y":0,"w":200,"h":200,"tree":{"layout":"right"},"data":{}},
             {"id":"k","type":"sticky","x":0,"y":0,"w":200,"h":200,"tree":{"parent":"r"},"data":{}},
             {"id":"kk","type":"text","x":0,"y":0,"w":200,"h":40,"tree":{"parent":"k"},"data":{}}]
            """));

        Assert.Equal(["k", "kk"], BoardEdits.Delete(board, ["k"]).Value!.Order());
        Assert.Null(BoardDocument.Check(board, Types));
    }

    [Fact]
    public void Removing_a_column_drops_its_reference_pairs()
    {
        var board = Board();
        BoardEdits.Add(board, Array("""
            [{"id":"t1","type":"dbtable","x":0,"y":0,"w":240,"h":100,"data":{"name":"customer","columns":[{"id":"p","name":"id","type":"bigint","pk":true}]}},
             {"id":"t2","type":"dbtable","x":400,"y":0,"w":240,"h":100,"data":{"name":"order","columns":[{"id":"k","name":"id","type":"bigint","pk":true},{"id":"f","name":"customer_id","type":"bigint"}]}},
             {"id":"r","type":"connector","data":{"from":{"item":"t2"},"to":{"item":"t1"},"reference":{"columns":[{"from":"f","to":"p"}]}}}]
            """));
        Assert.Null(BoardDocument.Check(board, Types));

        BoardEdits.Update(board, Array("""[{"id":"t2","data":{"columns":[{"id":"k","name":"id","type":"bigint","pk":true}]}}]"""));

        Assert.DoesNotContain(board["items"]!.AsArray(), i => i!["id"]!.GetValue<string>() == "r");
        Assert.Null(BoardDocument.Check(board, Types));
    }
}
