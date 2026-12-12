using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;

var builder = WebApplication.CreateBuilder(args);

var key = new SymmetricSecurityKey(
    RandomNumberGenerator.GetBytes(32));

var hasher = new PasswordHasher<Account>();

builder.Services.AddDbContext<NotesDb>(options =>
    options.UseSqlite(
        builder.Configuration.GetConnectionString("Notes")
        ?? "Data Source=notes.db"));

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;

        options.TokenValidationParameters = new()
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = key,
            ValidIssuer = "NotesAPI",
            ValidAudience = "NotesAPI",
            ValidateLifetime = true,
            ClockSkew = TimeSpan.Zero
        };
    });

builder.Services.AddAuthorization();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider
        .GetRequiredService<NotesDb>();

    db.Database.Migrate();
}

if (app.Environment.IsDevelopment())
{
    app.UseDefaultFiles();
    app.UseStaticFiles();
}

app.UseAuthentication();
app.UseAuthorization();

// Rejestracja

app.MapPost("/register", async (Credentials input, NotesDb db) =>
{
    if (!input.Valid())
        return Results.BadRequest();

    var account = new Account
    {
        Email = input.NormalizedEmail()
    };

    if (await db.Accounts.AnyAsync(
        a => a.Email == account.Email))
    {
        return Results.Conflict();
    }

    account.Hash = hasher.HashPassword(
        account, input.Password);

    db.Accounts.Add(account);

    try
    {
        await db.SaveChangesAsync();
    }
    catch (DbUpdateException e) when (
        e.InnerException is Microsoft.Data.Sqlite.SqliteException
        { SqliteExtendedErrorCode: 2067 })
    {
        return Results.Conflict();
    }

    return Results.StatusCode(201);
});

// Logowanie

app.MapPost("/login", async (Credentials input, NotesDb db) =>
{
    if (!input.Valid())
        return Results.Unauthorized();

    var email = input.NormalizedEmail();

    var user = await db.Accounts
        .SingleOrDefaultAsync(a => a.Email == email);

    if (user == null ||
        hasher.VerifyHashedPassword(
            user, user.Hash, input.Password)
        == PasswordVerificationResult.Failed)
    {
        return Results.Unauthorized();
    }

    var token = new JwtSecurityToken(
        issuer: "NotesAPI",
        audience: "NotesAPI",
        claims: new[]
        {
            new Claim("sub", user.Id.ToString())
        },
        expires: DateTime.UtcNow.AddHours(1),
        signingCredentials: new SigningCredentials(
            key, SecurityAlgorithms.HmacSha256)
    );

    return Results.Json(
        new JwtSecurityTokenHandler().WriteToken(token));
});

// Wszystkie operacje na notatkach wymagaja zalogowania

var notes = app.MapGroup("/notes")
    .RequireAuthorization();

static int Owner(ClaimsPrincipal user)
{
    return int.Parse(user.FindFirstValue("sub")!);
}

// Pobieranie wszystkich wlasnych notatek

notes.MapGet("/", (NotesDb db, ClaimsPrincipal user) =>
{
    var owner = Owner(user);

    return db.Notes
        .Where(n => n.AccountId == owner)
        .OrderBy(n => n.Id)
        .Select(n => new
        {
            n.Id,
            n.Content
        })
        .ToListAsync();
});

// Pobieranie jednej notatki

notes.MapGet("/{id:int}", async (
    int id, NotesDb db, ClaimsPrincipal user) =>
{
    var note = await db.Notes.FindAsync(id);

    if (note == null)
        return Results.NotFound();

    if (note.AccountId != Owner(user))
        return Results.Forbid();

    return Results.Ok(new
    {
        note.Id,
        note.Content
    });
});

// Tworzenie notatki

notes.MapPost("/", async (
    NoteInput input, NotesDb db, ClaimsPrincipal user) =>
{
    if (string.IsNullOrWhiteSpace(input.Content))
        return Results.BadRequest();

    var note = new Note
    {
        Content = input.Content,
        AccountId = Owner(user)
    };

    db.Notes.Add(note);
    await db.SaveChangesAsync();

    return Results.Created(
        $"/notes/{note.Id}",
        new
        {
            note.Id,
            note.Content
        });
});

// Edycja notatki

notes.MapPut("/{id:int}", async (
    int id, NoteInput input, NotesDb db, ClaimsPrincipal user) =>
{
    var note = await db.Notes.FindAsync(id);

    if (note == null)
        return Results.NotFound();

    if (note.AccountId != Owner(user))
        return Results.Forbid();

    if (string.IsNullOrWhiteSpace(input.Content))
        return Results.BadRequest();

    note.Content = input.Content;

    await db.SaveChangesAsync();

    return Results.NoContent();
});

// Usuwanie notatki

notes.MapDelete("/{id:int}", async (
    int id, NotesDb db, ClaimsPrincipal user) =>
{
    var note = await db.Notes.FindAsync(id);

    if (note == null)
        return Results.NotFound();

    if (note.AccountId != Owner(user))
        return Results.Forbid();

    db.Notes.Remove(note);
    await db.SaveChangesAsync();

    return Results.NoContent();
});

app.Run();
