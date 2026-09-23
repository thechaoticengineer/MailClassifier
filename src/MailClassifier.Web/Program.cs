using MailClassifier.Web.Components;
using MailClassifier.Web.Configuration;
using MailClassifier.Web.Services;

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

app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();

public partial class Program { }
