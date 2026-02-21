using Common.resources;
using Couchbase;
using Couchbase.Extensions.DependencyInjection;
using MudBlazor;
using MudBlazor.Services;
using StoreWeb.Components;
using StoreWeb.Components.Services;

var builder = WebApplication.CreateBuilder(args);


// Define a custom theme
var customTheme = new MudTheme
{
    PaletteLight = new PaletteLight
    {
        Primary = AppColors.PrimaryGray.ToString(),
        Secondary = AppColors.SecondaryGreen.ToString(), 
        Tertiary = "#FFFFFF",
        White = "#FFFFFF",
        Background = "#f9f9f9", 
        AppbarBackground = "#313d38", 
        TextPrimary = "#1F2830",
        TextSecondary = "#313d38",
    }
};

var endpoint = "couchbases://cb.rmnxicv7xlfw7nok.cloud.couchbase.com";
var username = "GlobalAccessMaster";
var password = "i3Vertical#123";

// Connecting to the cluster
var clusterOptions = new ClusterOptions
{
            UserName = username,
            Password = password
};

clusterOptions.ApplyProfile("wan-development");
var cluster = await Cluster.ConnectAsync(endpoint, clusterOptions);

builder.Services.AddSingleton<MudTheme>(customTheme);
builder.Services.AddMudServices();

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();

app.UseStaticFiles();
app.UseAntiforgery();

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
