using System.Net;
using Konscious.Security.Cryptography;
using APCServer.Clients;
using APCServer.Data;
using APCServer.Services;
using APCServer.Workers;
using Microsoft.EntityFrameworkCore;
using Serilog;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.HttpOverrides;

try
{
    Log.Logger = new LoggerConfiguration()
                .MinimumLevel.Debug()
                .WriteTo.Console()
                .WriteTo.File($"Log/{DateTime.Now}.txt")
                .CreateLogger();

    WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

    var mainCorsPolicy = "_mainCorsPolicy";

    builder.Services.AddDbContext<ApcDbContext>(x 
                                            => x.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")));

    builder.Services.AddScoped<ILeaderboardService, LeaderboardService>();
    builder.Services.AddScoped<ILoginService, LoginService>();
    builder.Services.AddTransient<IHashService, Argon2HashService>();
    builder.Services.AddSerilog();
    builder.Services.AddHttpClient<CodewarsClient>(x => x.BaseAddress = new Uri("https://www.codewars.com/api/v1/"));
    builder.Services.AddHostedService<CodewarsPollingWorker>();
    builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie(x => {   
        x.Cookie.Name = "APCAuth";
        x.Cookie.HttpOnly = true;
        x.Cookie.SameSite = builder.Environment.IsDevelopment() ? SameSiteMode.Lax : SameSiteMode.None;
        x.Cookie.SecurePolicy = builder.Environment.IsDevelopment() ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;

        x.Events.OnRedirectToLogin = y =>
        {
            y.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return Task.CompletedTask;
        };

        x.Events.OnRedirectToAccessDenied = y =>
        {
            y.Response.StatusCode = StatusCodes.Status403Forbidden;
            return Task.CompletedTask;
        };
    });
    builder.Services.AddCors(x =>
    {
       x.AddPolicy(name: mainCorsPolicy, y =>
       {
           y.WithOrigins(
                "http://localhost:3000",
                "http://localhost:5000",           
                "https://*.ashesiprogrammingclub.com"
              )
              .AllowAnyHeader()
              .AllowAnyMethod()
              .SetIsOriginAllowedToAllowWildcardSubdomains()
              .AllowCredentials();
       }); 
    });
    builder.Services.AddControllers();

    builder.Services.AddEndpointsApiExplorer();
    builder.Services.AddSwaggerGen();

    var app = builder.Build();

    if(!app.Environment.IsDevelopment())
    {
        var options = new ForwardedHeadersOptions { ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto };
        
        options.KnownProxies.Add(IPAddress.Loopback);
        //options.KnownProxies.Add(IPAddress.IPv6Loopback);

        app.UseForwardedHeaders(options);
    }

    app.UseSerilogRequestLogging();

    app.UseCors(mainCorsPolicy);

    app.UseAuthentication();
    app.UseAuthorization();

    using (var scope = app.Services.CreateScope())
    {
        var db = scope.ServiceProvider.GetRequiredService<ApcDbContext>();
        db.Database.Migrate();
        db.Database.ExecuteSqlRaw("PRAGMA journal_mode=WAL;");
    }


    if (app.Environment.IsDevelopment())
    {
        app.UseSwagger();
        app.UseSwaggerUI();
    }

    app.MapControllers();

    app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "Failed to start");
}
finally
{
    
}


