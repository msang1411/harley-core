namespace Gateway.Api.Extensions;

public static class CorsPolicies
{
    // Referenced by name from the "CorsPolicy" property of the YARP routes.
    public const string Frontend = "frontend";
}

public static class CorsExtensions
{
    public static IServiceCollection AddGatewayCors(this IServiceCollection services, IConfiguration configuration)
    {
        var origins = configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];

        services.AddCors(options =>
        {
            options.AddPolicy(CorsPolicies.Frontend, policy => policy
                .WithOrigins(origins)
                .WithMethods("GET", "POST", "PUT", "DELETE", "OPTIONS")
                .WithHeaders("Authorization", "Content-Type")
                .SetPreflightMaxAge(TimeSpan.FromHours(1)));
        });

        return services;
    }
}