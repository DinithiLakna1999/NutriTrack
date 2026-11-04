using LiteDB;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using NutriTrack.Persistence.Data;
using NutriTrack.Persistence.Repositories;

namespace NutriTrack.Persistence;

public static class PersistenceServiceCollectionExtensions
{
    public static IServiceCollection AddPersistence(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<LiteDbOptions>()
            .Bind(configuration.GetSection(LiteDbOptions.SectionName))
            .Validate(
                options => !string.IsNullOrWhiteSpace(options.FileName),
                "LiteDb:FileName must be configured.")
            .ValidateOnStart();

        BsonMapper.Global.EmptyStringToNull = false;

        services.AddSingleton<ILiteDatabase>(provider =>
        {
            LiteDbOptions options = provider.GetRequiredService<IOptions<LiteDbOptions>>().Value;
            var fileName = options.FileName;
            var directory = Path.GetDirectoryName(Path.GetFullPath(fileName));

            if (!string.IsNullOrWhiteSpace(directory))
            {
                Directory.CreateDirectory(directory);
            }

            return new LiteDatabase(fileName);
        });

        services.AddScoped(typeof(IRepository<>), typeof(LiteDbRepository<>));

        return services;
    }
}
