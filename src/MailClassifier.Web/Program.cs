using MailClassifier.Web.Components;
using MailClassifier.Web.Configuration;
using MailClassifier.Web.Services;
using Microsoft.AspNetCore.Localization;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

// The content root is captured once so the store resolves a relative rules path on construction.
builder.Services.AddRulesServices(builder.Configuration, builder.Environment.ContentRootPath);

// Typed HttpClient for the local Kev server.
builder.Services.AddKevServices(builder.Configuration);

// Orchestration of a single classification, scoped to the Blazor circuit that requested it.
builder.Services.AddScoped<ClassificationService>();

// The last Kev call shown by the diagnostics panel, kept per circuit.
builder.Services.AddScoped<KevCallLog>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();
app.UseRequestLocalization(new RequestLocalizationOptions
{
    RequestCultureProviders = [new CookieRequestCultureProvider()],
}.SetDefaultCulture("en-US").AddSupportedCultures("en-US", "pl-PL").AddSupportedUICultures("en-US", "pl-PL"));

app.UseAntiforgery();

app.MapGet("/language/{language}", (string language, HttpContext context) =>
{
    var culture = language switch
    {
        "en" => "en-US",
        "pl" => "pl-PL",
        _ => null,
    };

    if (culture is null)
    {
        return Results.NotFound();
    }

    context.Response.Cookies.Append(
        CookieRequestCultureProvider.DefaultCookieName,
        CookieRequestCultureProvider.MakeCookieValue(new RequestCulture(culture)),
        new CookieOptions { HttpOnly = true, IsEssential = true, MaxAge = TimeSpan.FromDays(365), SameSite = SameSiteMode.Lax });
    return Results.LocalRedirect("/");
});

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();

public partial class Program { }
