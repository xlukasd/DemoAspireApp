using DemoAspireApp.WorkerService;

var builder = Host.CreateApplicationBuilder(args);

builder.AddRabbitMQClient("messaging");

builder.AddServiceDefaults();
builder.Services.AddHostedService<Worker>();

var host = builder.Build();
host.Run();
