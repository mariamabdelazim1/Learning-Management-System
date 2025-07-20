using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace eLearning.Infrastructure.Extensions
{
    public static class AuthorizationServiceExtension
    {
        public static IServiceCollection AddRoleBasedAuthorization(this IServiceCollection services)
        {
            services.AddAuthorization(options =>
            {
                options.AddPolicy("AdminPolicy", policy => policy.RequireRole("admin"));
                options.AddPolicy("TeacherPolicy", policy => policy.RequireRole("teacher"));
                options.AddPolicy("StudentPolicy", policy => policy.RequireRole("student"));
            });

            return services;
        }
    }
}
