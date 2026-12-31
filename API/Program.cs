using System.Text;
using BlogApi;
using BlogApi.Common;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using Serilog;
using SqlSugar;

var builder = WebApplication.CreateBuilder(args);

// Serilog
builder.Host.UseSerilog((ctx, cfg) => cfg
    .ReadFrom.Configuration(ctx.Configuration)
    .Enrich.FromLogContext()
    .WriteTo.Console()
    .WriteTo.File("logs/blog-.log", rollingInterval: RollingInterval.Day, retainedFileCountLimit: 30));

// SqlSugar
builder.Services.AddScoped<ISqlSugarClient>(sp =>
{
    var db = new SqlSugarScope(new ConnectionConfig
    {
        ConnectionString = builder.Configuration.GetConnectionString("Default"),
        DbType = DbType.SqlServer,
        IsAutoCloseConnection = true,
        InitKeyType = InitKeyType.Attribute
    }, client =>
    {
        client.Aop.OnLogExecuting = (sql, pars) =>
            sp.GetRequiredService<ILogger<Program>>().LogDebug("SQL: {Sql}", sql);
    });
    return db;
});

builder.Services.AddSingleton<JwtHelper>();
builder.Services.AddScoped<PermissionService>();
builder.Services.AddControllers(o => o.Filters.Add<PermissionFilter>());
builder.Services.AddHttpContextAccessor();

// JWT
var jwt = builder.Configuration.GetSection("Jwt");
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwt["Issuer"],
            ValidAudience = jwt["Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt["Key"]!)),
            ClockSkew = TimeSpan.FromMinutes(1)
        };
    });
builder.Services.AddAuthorization();

// CORS（开发环境允许 Vite 前端跨域）
builder.Services.AddCors(o => o.AddPolicy("vue", p => p
    .WithOrigins("http://localhost:5173", "http://127.0.0.1:5173")
    .AllowAnyHeader().AllowAnyMethod()));

// Swagger
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "个人博客 API", Version = "v1" });
    var xml = Path.Combine(AppContext.BaseDirectory, "BlogApi.xml");
    if (File.Exists(xml)) c.IncludeXmlComments(xml);
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "输入登录接口返回的 token"
    });
    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
            },
            Array.Empty<string>()
        }
    });
});

var app = builder.Build();

// 初始化数据库（CodeFirst 自动建库建表 + 种子数据）
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ISqlSugarClient>();
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
    try
    {
        DbInitializer.Init(db, logger);
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "数据库初始化失败，请确认本机 SQL Server 已启动且连接串正确");
    }
}

app.UseSerilogRequestLogging();
app.UseSwagger();
app.UseSwaggerUI(c => c.SwaggerEndpoint("/swagger/v1/swagger.json", "个人博客 API v1"));
app.UseCors("vue");
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();
