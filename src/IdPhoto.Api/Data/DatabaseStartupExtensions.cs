using Microsoft.EntityFrameworkCore;

namespace IdPhoto.Api.Data;

public static class DatabaseStartupExtensions
{
    public static async Task ApplyDevelopmentMigrationsAsync(this WebApplication app)
    {
        if (!app.Environment.IsDevelopment())
        {
            return;
        }

        await using var scope = app.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<IdPhotoDbContext>();

        await dbContext.Database.MigrateAsync();
    }
}
