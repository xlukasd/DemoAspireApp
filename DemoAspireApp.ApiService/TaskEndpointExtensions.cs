using DemoAspireApp.ApiService.Domain.Model;
using Microsoft.EntityFrameworkCore;

namespace DemoAspireApp.ApiService
{
    internal static class TaskEndpointExtensions
    {
        internal static void MapTaskEndpoints(this WebApplication app)
        {
            app.MapGet("/tasks", async (MyDbContext dbContext) =>
            {
                var tasks = await dbContext.Tasks.ToListAsync();
                return tasks;
            })
                .WithName("GetTasks");
        }
    }
}
