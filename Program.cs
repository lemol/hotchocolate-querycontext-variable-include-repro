using System.Text.Json;
using GreenDonut.Data;
using HotChocolate.Execution;
using Microsoft.Extensions.DependencyInjection;

// Minimal reproduction for: QueryContext<T>.Selector drops a field when its
// @include / @skip directive uses a *variable* (even when the variable resolves
// to "keep the field"). Literal directive values work correctly.
//
// The single source row has Name = "real-value-from-source". The resolver applies
// the QueryContext selector via .With(context). If `name` is in the selector, the
// response shows the real value; if it was dropped, `name` comes back null.

var executor = await new ServiceCollection()
    .AddGraphQLServer()
    .AddQueryType<Query>()
    .AddPagingArguments()
    .AddQueryContext()
    .AddProjections()
    .BuildRequestExecutorAsync();

async Task Run(string label, string query, object? variables = null)
{
    JsonDocument? vars = variables is null ? null : JsonSerializer.SerializeToDocument(variables);
    var result = await executor.ExecuteAsync(OperationRequest.FromSourceText(query, variableValues: vars));
    Console.WriteLine($"{label,-34} {result.ToJson().ReplaceLineEndings(" ")}");
}

Console.WriteLine("Expected: name = \"real-value-from-source\" in EVERY case below.\n");

await Run("A. unconditional",
    "{ items { id name } }");

await Run("B. literal  @include(if: true)",
    "{ items { id name @include(if: true) } }");

await Run("C. variable @include(if: $v=true)",
    "query($v: Boolean!) { items { id name @include(if: $v) } }", new { v = true });

await Run("D. literal  @skip(if: false)",
    "{ items { id name @skip(if: false) } }");

await Run("E. variable @skip(if: $v=false)",
    "query($v: Boolean!) { items { id name @skip(if: $v) } }", new { v = false });

public class Item
{
    public int Id { get; set; }
    public string? Name { get; set; }
}

public class Query
{
    // The source row always has a Name. Whether it survives to the response depends
    // solely on whether QueryContext built a selector that includes the Name property.
    public IQueryable<Item> GetItems(QueryContext<Item> context) =>
        new[] { new Item { Id = 1, Name = "real-value-from-source" } }
            .AsQueryable()
            .With(context);
}
