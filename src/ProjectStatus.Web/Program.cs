using Microsoft.EntityFrameworkCore;
using ProjectStatus.Data;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddDbContext<AppDbContext>(o => o.UseSqlite("Data Source=projectstatus.db"));
var app = builder.Build();
app.Run();
