using System.Collections.Concurrent;
using System.ComponentModel.DataAnnotations;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Authorization;
using System.Text.Json.Serialization;
using UserManagementAPI.Services;
using UserManagementAPI.Models;
using UserManagementAPI.Models.Helpers;
using UserManagementAPI.Middlewares;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

// Bind JWT settings from appsettings.json
var jwtSettings = builder.Configuration.GetSection("Jwt");

// Add authentication services
builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,

        ValidIssuer = jwtSettings["Issuer"],
        ValidAudience = jwtSettings["Audience"],
        IssuerSigningKey = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(jwtSettings["Key"]!))
    };
});

builder.Services.AddSingleton<IPasswordHasher<User>, PasswordHasher<User>>();
builder.Services.AddSingleton<IUserService, UserService>();
builder.Services.AddAuthorization();
builder.Logging.ClearProviders();
builder.Logging.AddConsole();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

// In-memory store: key: Id, value: User
// Use a thread-safe collection to prevent race conditions
/* Fixed bugs:
 - Added missing validation for incoming user data in POST and PUT endpoints.
 - Implemented try-catch blocks to handle unhandled exceptions
 - Handled the case of failed data store lookups
 - Migrated to ConcurrentDictionary<int, User> to ensure thread-safety.
 - Introduced structured error responses in JSON format with clear messages
 - Applied validation attributes to User model properties to enforce data integrity.
 - Added Id property to User model and ensured unique Id generation on user creation.
*/

app.UseMiddleware<ErrorHandlingMiddleware>();
app.UseAuthentication();
app.UseAuthorization();
app.UseMiddleware<LoggingMiddleware>();

// Login and issue JWT
app.MapPost("/login", (UserLogin userLogin, IUserService userService) =>
{
    if (!userService.ValidateUser(userLogin.UserName, userLogin.Password))
    {
        return Results.Unauthorized();
    }

    return Results.Ok(JwtTokenHelper.GenerateToken(
        key: jwtSettings["Key"]!,
        issuer: jwtSettings["Issuer"]!,
        audience: jwtSettings["Audience"]!,
        userName: userLogin.UserName));
});

// CREATE
app.MapPost("/users", (User user, IUserService userService) =>
{ 
    var createdUser = userService.AddUser(user);
    return Results.Created($"/users/{createdUser.Id}", createdUser); 
});

// READ ALL with optional search
app.MapGet("/users", [Authorize] (string? search, IUserService userService) =>
{
    return userService.GetAllUsers(search);
});

// READ ONE
app.MapGet("/users/{id:int}", [Authorize] (int id, IUserService userService) =>
{
    var user = userService.GetUser(id);
    return user is not null
        ? Results.Ok(user)
        : Results.NotFound(new { message = $"User with Id {id} not found." });
});

// UPDATE
app.MapPut("/users/{id:int}", [Authorize] (int id, User updatedUser, IUserService userService) =>
{

    return userService.UpdateUser(id, updatedUser)
        ? Results.NoContent()
        : Results.NotFound(new { message = $"User with Id {id} not found." });
});

// DELETE
app.MapDelete("/users/{id:int}", [Authorize] (int id, IUserService userService) =>
{
    return userService.DeleteUser(id)
        ? Results.NoContent()
        : Results.NotFound(new { message = $"User with Id {id} not found." });
});

app.Run();