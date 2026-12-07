using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using GuildApi.Auth;
using GuildApi.Common;
using GuildApi.Data;
using GuildApi.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using MySqlConnector;
using Pomelo.EntityFrameworkCore.MySql.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Configuration.AddJsonFile("appsettings.Local.json", optional: true, reloadOnChange: true);

var jwtSection = builder.Configuration.GetSection("Jwt");
var jwt = jwtSection.Get<JwtOptions>() ?? new JwtOptions();

builder.Services.AddOptions<JwtOptions>().Bind(jwtSection).ValidateOnStart();
builder.Services.AddSingleton<IValidateOptions<JwtOptions>, JwtOptionsValidator>();

var connectionString = builder.Configuration.GetConnectionString("Default")
    ?? throw new InvalidOperationException("Thiếu ConnectionStrings:Default.");

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseMySql(
        connectionString,
        new MariaDbServerVersion(new Version(10, 4, 0)),
        mysql => mysql.DefaultDataTypeMappings(mappings =>
            mappings.WithClrBoolean(MySqlBooleanType.Bit1))));

builder.Services.AddHttpContextAccessor();
builder.Services.AddMemoryCache();

builder.Services.AddSingleton<SessionStore>();
builder.Services.AddSingleton<IJwtTokenService, JwtTokenService>();
builder.Services.AddScoped<AuthSession>();
builder.Services.AddScoped<CurrentPlayerAccessor>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IAccountService, AccountService>();
builder.Services.AddScoped<IGuildService, GuildService>();
builder.Services.AddScoped<IAdminService, AdminService>();

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwt.Issuer,
            ValidateAudience = true,
            ValidAudience = jwt.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.Zero,
            NameClaimType = JwtRegisteredClaimNames.Sub,
            RoleClaimType = "role"
        };

        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                var http = context.HttpContext;
                var token = http.Request.Cookies.TryGetValue(AuthKeys.CookieName, out var sessionId)
                    ? http.RequestServices.GetRequiredService<SessionStore>().GetToken(sessionId)
                    : null;

                if (token is null)
                {
                    // Có cookie nhưng phiên không còn (đã đăng xuất / server restart / hết hạn).
                    if (sessionId is not null)
                    {
                        http.Items[AuthKeys.FailureMessage] = Messages.SessionExpired;
                    }

                    // Chỉ chấp nhận phiên trong cookie, bỏ qua header Authorization: Bearer.
                    context.NoResult();
                }
                else
                {
                    context.Token = token;
                }

                return Task.CompletedTask;
            },

            OnTokenValidated = async context =>
            {
                var http = context.HttpContext;
                var services = http.RequestServices;
                var principal = context.Principal;

                if (principal is null
                    || !int.TryParse(principal.FindFirst(JwtRegisteredClaimNames.Sub)?.Value, out var playerId))
                {
                    http.Items[AuthKeys.FailureMessage] = Messages.SessionExpired;
                    context.Fail("Token không hợp lệ.");
                    return;
                }

                var db = services.GetRequiredService<AppDbContext>();
                var player = await db.Players
                    .AsNoTracking()
                    .FirstOrDefaultAsync(item => item.PlayerId == playerId, http.RequestAborted);

                if (player is null)
                {
                    http.Items[AuthKeys.FailureMessage] = Messages.SessionExpired;
                    context.Fail("Tài khoản không tồn tại.");
                    return;
                }

                if (player.IsLocked)
                {
                    http.Items[AuthKeys.FailureMessage] = "Tài khoản đã bị khóa.";
                    context.Fail("Tài khoản đã bị khóa.");
                    return;
                }

                var fingerprint = principal.FindFirst("pwd")?.Value;
                if (fingerprint != JwtTokenService.PasswordFingerprint(player.PasswordHash))
                {
                    http.Items[AuthKeys.FailureMessage] = Messages.SessionExpired;
                    context.Fail("Mật khẩu đã thay đổi.");
                    return;
                }

                http.Items[AuthKeys.CurrentPlayer] = player;
            },

            OnAuthenticationFailed = context =>
            {
                context.HttpContext.Items[AuthKeys.FailureMessage] = Messages.SessionExpired;
                return Task.CompletedTask;
            },

            OnChallenge = async context =>
            {
                context.HandleResponse();
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                var message = context.HttpContext.Items[AuthKeys.FailureMessage] as string
                    ?? Messages.NotAuthenticated;
                await context.Response.WriteAsJsonAsync(new MessageResponse(message));
            }
        };
    });

builder.Services.AddAuthorization(options =>
{
    // Không dùng FallbackPolicy: nó chặn cả request không khớp route (trả 401 thay vì 404).
    // Mọi controller đều được yêu cầu đăng nhập qua MapControllers().RequireAuthorization().
    options.AddPolicy("GuildMember", policy => policy
        .RequireAuthenticatedUser()
        .AddRequirements(new GuildRankRequirement(Ranks.Member)));
    options.AddPolicy("GuildOfficer", policy => policy
        .RequireAuthenticatedUser()
        .AddRequirements(new GuildRankRequirement(Ranks.Officer)));
    options.AddPolicy("GuildLeader", policy => policy
        .RequireAuthenticatedUser()
        .AddRequirements(new GuildRankRequirement(Ranks.Leader)));
});

builder.Services.AddScoped<IAuthorizationHandler, GuildRankAuthorizationHandler>();
builder.Services.AddSingleton<IAuthorizationMiddlewareResultHandler, ApiAuthorizationResultHandler>();

// Middleware UseExceptionHandler cần IProblemDetailsService để dựng pipeline (.NET 9);
// GlobalExceptionHandler luôn xử lý mọi exception nên không có response ProblemDetails nào được trả.
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

builder.Services
    .AddControllers(options => options.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true)
    .ConfigureApiBehaviorOptions(options =>
    {
        // Không để MVC tự bọc lỗi 415/404 thành ProblemDetails; StatusCodePages sẽ trả {"message": ...}.
        options.SuppressMapClientErrors = true;
        options.InvalidModelStateResponseFactory = context =>
        {
            var (key, error) = context.ModelState
                .Where(entry => entry.Value?.Errors.Count > 0)
                .Select(entry => (entry.Key, Error: entry.Value!.Errors[0]))
                .FirstOrDefault();

            var message = Messages.InvalidPayload;
            var isJsonIssue = string.IsNullOrEmpty(key) || key == "$" || error?.Exception is not null;
            var isVietnamese = error?.ErrorMessage is not null && error.ErrorMessage.Any(character => character > 127);

            if (!isJsonIssue && isVietnamese)
            {
                message = error!.ErrorMessage;
            }

            return new BadRequestObjectResult(new MessageResponse(message));
        };
    });

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.AddSecurityDefinition("cookieAuth", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.ApiKey,
        In = ParameterLocation.Cookie,
        Name = AuthKeys.CookieName,
        Description = "Cookie HttpOnly chứa mã phiên, được set tự động sau khi gọi POST /api/auth/login."
    });
    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "cookieAuth" }
            },
            Array.Empty<string>()
        }
    });
});

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    try
    {
        await db.Database.MigrateAsync();
    }
    catch (Exception ex) when (ex is MySqlException || ex.InnerException is MySqlException)
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;
        Console.Error.WriteLine($"Không thể khởi tạo CSDL: {(ex.InnerException ?? ex).Message}");
        Console.Error.WriteLine("Cần MySQL 8.0 trở lên hoặc MariaDB 10.4 trở lên.");
        Environment.ExitCode = 1;
        return;
    }

    await DatabaseSeeder.SeedAsync(db);
}

app.UseExceptionHandler();

app.UseStatusCodePages(async context =>
{
    var response = context.HttpContext.Response;
    var message = response.StatusCode switch
    {
        StatusCodes.Status404NotFound => "Không tìm thấy đường dẫn.",
        StatusCodes.Status405MethodNotAllowed => "Phương thức không được hỗ trợ.",
        StatusCodes.Status415UnsupportedMediaType => "Định dạng nội dung không được hỗ trợ.",
        _ => null
    };

    if (message is not null)
    {
        await response.WriteAsJsonAsync(new MessageResponse(message));
    }
});

app.UseSwagger();
app.UseSwaggerUI();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers().RequireAuthorization();

app.Run();
