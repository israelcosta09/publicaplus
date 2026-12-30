using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using PublicaPlus.SharedKernel.Syntactic.Persistence;

namespace PublicaPlus.SharedKernel.Application.Identity;

public static class StudentRlsExtensions
{
    public static IServiceCollection AddStudentRlsContext(this IServiceCollection services)
    {
        services.AddScoped<StudentContext>();
        services.AddScoped<PostgresRlsConnectionInterceptor>();
        return services;
    }

    public static IApplicationBuilder UseStudentRlsContext(this IApplicationBuilder app)
        => app.UseMiddleware<StudentContextMiddleware>();
}
