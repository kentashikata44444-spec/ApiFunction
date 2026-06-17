using Microsoft.AspNetCore.Mvc;
using Npgsql;
using System.Text.RegularExpressions;

var builder = WebApplication.CreateBuilder(args);

// 【本番仕様】外部からの直接アクセスを物理的に遮断し、Nginx経由のみに絞る
builder.WebHost.UseUrls("http://127.0.0.1:8080"); 

var app = builder.Build();

// 【本番仕様】設定の完全外部化（appsettings.jsonから取得）
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");

if (string.IsNullOrEmpty(connectionString)) {
    throw new InvalidOperationException("セキュリティ設定エラー: 接続文字列が設定されていません");
}

app.MapPost("/api/search", ([FromBody] CodeRequest request) =>
{
    try {
        using var conn = new NpgsqlConnection(connectionString);
        conn.Open();
            // 修正例：正しいテーブル名とカラム名に書き換える
            using var cmd = new NpgsqlCommand(
                @"SELECT seiban_code, product_name, seihin_no, seq 
                FROM seiban_table 
                WHERE seiban_code = @code", conn);
        cmd.Parameters.AddWithValue("code", request.Code);
        
        using var reader = cmd.ExecuteReader();
        var results = new List<object>();
        while (reader.Read()) {
            // 【修正前】
            // product_name = reader["seihin_name"], 

            // 【修正後】データベースのカラム名 "product_name" に合わせる
            results.Add(new {
                seiban_code = reader["seiban_code"],   // 念のためreaderから取得
                product_name = reader["product_name"], // ここを修正！
                seihin_no = reader["seihin_no"],
                seq = reader["seq"]
            });
        }
        return Results.Ok(results); // リストとして返却
    }
    catch { return Results.Problem("検索エラー"); }
});

app.Run();

public class CodeRequest { public string Code { get; set; } }