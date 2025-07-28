using eLearning.Domain.Interfaces.UnitOfWorkInterfaces;
using eLearning.Infrastructure.UnitOfWork;
using eLearning.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http.Features;
//3amalna this class since fe program.cs it cannot have access to
//eLearningDbContext as it is internal (el access modifier)
namespace eLearning.Infrastructure.Extensions
{
    public static class ServiceCollectionExtensions
    {
        public static void AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
        {
            // Database Configuration
            var connectionString = configuration.GetConnectionString("DefaultConnection");
            var serverVersion = ServerVersion.AutoDetect(connectionString);
            services.AddDbContext<eLearningDbContext>(options => options.UseMySql(connectionString, serverVersion));

            // Register UnitOfWork for Dependency Injection
            services.AddScoped<IUnitOfWork, UnitOfWorkImpl>();

            // File Upload Configuration (Optional)
            services.Configure<FormOptions>(options =>
            {
                options.MultipartBodyLengthLimit = 104857600; // 100 MB (adjust as needed)
            });
        }
    }
}

