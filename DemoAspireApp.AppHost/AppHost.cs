using DemoAspireApp.AppHost.ApiService;
using DemoAspireApp.AppHost.CustomCommands.SqlServer;

var builder = DistributedApplication.CreateBuilder(args);

var rabbitMq = builder.AddRabbitMQ("messaging").WithLifetime(ContainerLifetime.Persistent);

var initialSqlScript = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Files", "DatabaseInitialScript.sql"));

var sqlServer = builder.AddSqlServer("sqlServer").WithLifetime(ContainerLifetime.Persistent);

sqlServer
    .WithClearTasksCommand()
    .WithAddTasksCommand();

var database = sqlServer.AddDatabase("MyDemoDatabase");

database.WithCreationScript(initialSqlScript);

var azureStorage = builder.AddAzureStorage("storage");

var blobs = azureStorage.AddBlobs("blobs");

var cache = builder.AddRedis("cache").WithLifetime(ContainerLifetime.Persistent);

var apiService = builder.AddDotnetProject("apiservice", @"..\DemoAspireApp.ApiService\DemoAspireApp.ApiService.csproj")
    .WithHttpHealthCheck("/health")
    .WaitFor(blobs)
    .WaitFor(database)
    .WaitFor(rabbitMq)
    .WithReference(blobs)
    .WithReference(database)
    .WithReference(rabbitMq)
    .WithAddContainerCommand();

builder.AddDotnetProject("webfrontend", @"..\DemoAspireApp.Web\DemoAspireApp.Web.csproj")
    .WithExternalHttpEndpoints()
    .WithHttpHealthCheck("/health")
    .WithReference(cache)
    .WaitFor(cache)
    .WithReference(apiService)
    .WaitFor(apiService);

builder.AddDotnetProject("workerservice", @"..\DemoAspireApp.WorkerService\DemoAspireApp.WorkerService.csproj")
    .WaitFor(rabbitMq)
    .WithReference(rabbitMq);

builder.Build().Run();
