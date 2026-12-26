using System.Text;
using HumanBattleServer.Entities;
using HumanBattleServer.Service;
using HumanBattleServer.Hubs;
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllers();  

// OpenAPI(Swagger) 문서 — 개발 환경에서 API를 브라우저로 테스트할 수 있게 해줌.
builder.Services.AddOpenApi(options =>
{
    options.AddDocumentTransformer((document, context, ct) =>
    {
        document.Info.Title = "HumanBattle Server API";
        document.Info.Version = "0.0.1";
        document.Info.Description = "인간배틀 서버 API";
        //비동기 작업을 위한 람다이지만, 우리가 지금한건 동기작업이라 그냥 완료된 빈태스크를 리턴.
        return Task.CompletedTask;
    });
});

string? connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
                           ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
builder.Services.AddDbContext<AppDbContext>(options =>
{
    options.UseMySql(connectionString, new MySqlServerVersion(new Version(8, 0, 46)));
});

builder.Services.AddSingleton<IPasswordHasher<User>,PasswordHasher<User>>();
builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<TokenService>();
builder.Services.AddScoped<UserUnitService>();
builder.Services.AddScoped<MatchmakingService>();
builder.Services.AddScoped<UserDeckService>();
builder.Services.AddScoped<GuildService>();
builder.Services.AddOptions<GuildOptions>().BindConfiguration("Guild")
    .ValidateDataAnnotations().ValidateOnStart();
builder.Services.AddSignalR(options =>
{
    options.MaximumReceiveMessageSize = 8 * 1024;
    options.MaximumParallelInvocationsPerClient = 1;
});
builder.Services.AddSingleton<IUserIdProvider, SubUserIdProvider>();

// 들어온 요청의 Authorization: Bearer <token> 을 검증하는 미들웨어.
string jwtKey = builder.Configuration["Jwt:Key"]
                ?? throw new InvalidOperationException("Jwt:Key가 설정되지 않았습니다. dotnet user-secrets 로 설정하세요.");

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        // sub 등 표준 클레임 이름을 그대로 유지(기본은 .NET 전용 URI로 매핑되어 헷갈림).
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidateAudience = true,
            ValidAudience = builder.Configuration["Jwt:Audience"],
            ValidateLifetime = true,          // 만료 검사
            ValidateIssuerSigningKey = true,  // 서명 검사(위조 방지 핵심)
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
        };
        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                // 브라우저 WebSocket/SSE의 헤더 제약을 위해 Hub 경로에서만 허용.
                var accessToken = context.Request.Query["access_token"];
                if (context.HttpContext.Request.Path.StartsWithSegments("/hubs/chat")
                    && !string.IsNullOrEmpty(accessToken))
                    context.Token = accessToken;
                return Task.CompletedTask;
            }
        };
    });

builder.Services.AddAuthorization();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/openapi/v1.json", "CasualRpgServer");
    });
}

app.UseHttpsRedirection();

// 인증(누구인지) → 인가(권한 있는지) 순서로 파이프라인에 추가. MapControllers 앞에 와야 함.
app.UseAuthentication();
app.UseAuthorization();


//서버 동작 확인용 최소 엔드포인트.
app.MapGet("/", () => "HumanBattleServer is running");

//Controller 엔드포인트를 라우팅에 연결
app.MapControllers();
app.MapHub<ChatHub>("/hubs/chat", options => options.CloseOnAuthenticationExpiration = true)
    .RequireAuthorization();
app.Run();


