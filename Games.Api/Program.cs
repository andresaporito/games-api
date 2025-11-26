using Dapper;
using Microsoft.Data.Sqlite;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
var app = builder.Build();
app.UseSwagger(); app.UseSwaggerUI();

var basePath = Environment.GetEnvironmentVariable("DB_PATH") ?? AppContext.BaseDirectory;
Directory.CreateDirectory(basePath);
var cs = $"Data Source={Path.Combine(basePath, "games.db")};Cache=Shared";

using (var con = new SqliteConnection(cs))
{
    con.Open();
    con.Execute("""
      CREATE TABLE IF NOT EXISTS games(
        id TEXT PRIMARY KEY,
        title TEXT NOT NULL,
        genre TEXT NOT NULL,
        tags TEXT NOT NULL,
        price REAL NOT NULL
      );
    """);
}

app.MapPost("/games/seed", async () =>
{
    using var con = new SqliteConnection(cs);
    await con.ExecuteAsync("DELETE FROM games");
    var seed = new[] {
      new { id="1", title="Elden Ring", genre="RPG",    tags="fantasy,soulslike", price=199.9 },
      new { id="2", title="Forza Horizon", genre="Racing", tags="cars",             price=149.9 },
      new { id="3", title="FC 24",       genre="Sports", tags="soccer,futebol",    price=249.9 }
    };
    foreach (var g in seed) await con.ExecuteAsync("INSERT INTO games VALUES (@id,@title,@genre,@tags,@price)", g);
    return Results.Ok(new { indexed = seed.Length });
});

app.MapGet("/games", async (string? query, string? genre) =>
{
    using var con = new SqliteConnection(cs);
    var sql = "SELECT id,title,genre,tags,price FROM games WHERE 1=1";
    var p = new DynamicParameters();
    if (!string.IsNullOrWhiteSpace(query))
    { sql += " AND (instr(lower(title),lower(@q))>0 OR instr(lower(tags),lower(@q))>0)"; p.Add("q", query); }
    if (!string.IsNullOrWhiteSpace(genre))
    { sql += " AND lower(genre)=lower(@g)"; p.Add("g", genre); }
    var rows = await con.QueryAsync(sql, p);
    return Results.Ok(rows);
});

app.Run();
