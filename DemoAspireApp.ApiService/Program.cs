using DemoAspireApp.ApiService;
using DemoAspireApp.ApiService.Domain.Model;

var builder = WebApplication.CreateBuilder(args);

builder.AddRabbitMQClient("messaging");

// Add service defaults & Aspire client integrations.
builder.AddServiceDefaults();

// Add services to the container.
builder.Services.AddProblemDetails();

// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

builder.AddAzureBlobServiceClient(connectionName: "blobs", options => options.DisableHealthChecks = true);
builder.AddSqlServerDbContext<MyDbContext>(connectionName: "MyDemoDatabase");

var app = builder.Build();

// Configure the HTTP request pipeline.
app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.MapGet("/", () => "API service is running. Navigate to /weatherforecast to see sample data.");

app.MapTaskEndpoints();
app.MapWeatherForecastEndpoints();
app.MapContainerEndpoints();

app.MapDefaultEndpoints();

app.Run();