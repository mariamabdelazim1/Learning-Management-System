using eLearning.Domain.Entities;
using eLearning.Infrastructure.Extensions;
using eLearning.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using eLearning.Application.Services;
using eLearning.Application.Contracts;
using System.Text.Json.Serialization;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container
builder.Services.AddControllers()
    .AddJsonOptions(options =>
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));


// Add Swagger/OpenAPI support
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Register infrastructure services 
builder.Services.AddInfrastructure(builder.Configuration);

builder.Services.AddScoped<AuthService>();


// Add JWT Authentication for securing APIs
builder.Services.AddJwtAuthentication(builder.Configuration);

// Add role-based authorization if needed
builder.Services.AddRoleBasedAuthorization();

// Register application services (LoginService, SignUpService)
builder.Services.AddScoped<ILoginService,LoginService>();
builder.Services.AddScoped<ISignUpService, SignUpService>();  // Register the SignUpService interface and implementation

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseAuthentication(); // Enable authentication
app.UseAuthorization();  // Enable authorization

app.MapControllers();  // Map API controllers

app.Run();
