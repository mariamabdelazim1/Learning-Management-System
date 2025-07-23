using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Configuration; // For IConfiguration
using Microsoft.IdentityModel.Tokens;     // For SymmetricSecurityKey, SigningCredentials, SecurityAlgorithms
using System.IdentityModel.Tokens.Jwt;    // For JwtSecurityToken, JwtSecurityTokenHandler
using eLearning.Domain.Entities;
using eLearning.Application.Contracts;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;



namespace eLearning.Application.Services
{
    public class AuthService : IAuthService
    {
        private readonly IConfiguration _config;
        private readonly IHttpContextAccessor _httpContextAccessor;


        public AuthService(IConfiguration config, IHttpContextAccessor httpContextAccessor)
        {
            _config = config;
            _httpContextAccessor = httpContextAccessor;

        }

        public string GenerateToken(User user)
        {
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.Name, user.Username),
                new Claim(ClaimTypes.Role, user.Role.ToString()),
                new Claim(ClaimTypes.NameIdentifier, user.UserId.ToString())
            };

            var secret = _config["JwtSettings:SecretKey"]
                ?? throw new InvalidOperationException("SecretKey is missing from configuration");

            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var token = new JwtSecurityToken(
                issuer: _config["JwtSettings:Issuer"],
                audience: _config["JwtSettings:Audience"],
                claims: claims,
                expires: DateTime.UtcNow.AddHours(1),
                signingCredentials: creds
            );

            return new JwtSecurityTokenHandler().WriteToken(token);
        }

        public string ExtractToken()
        {
            var authorizationHeader = _httpContextAccessor.HttpContext.Request.Headers["Authorization"].ToString();

            // Check if the header is in the correct format (Bearer token)
            if (string.IsNullOrEmpty(authorizationHeader) || !authorizationHeader.StartsWith("Bearer "))
            {
                return null;
            }

            // Extract the token part (remove "Bearer " prefix)
            var token = authorizationHeader.Substring("Bearer ".Length).Trim();
            return token;
        }
        public string ExtractUsernameFromToken(string token)
        {
            // Initialize the JwtSecurityTokenHandler to validate and parse the token
            var handler = new JwtSecurityTokenHandler();
            var jsonToken = handler.ReadToken(token) as JwtSecurityToken;

            // Ensure the token is valid and contains the claims
            if (jsonToken == null)
            {
                throw new UnauthorizedAccessException("Invalid token.");
            }

            // Extract the username claim from the token
            var username = jsonToken?.Claims
                .FirstOrDefault(c => c.Type == ClaimTypes.Name)?.Value;

            if (string.IsNullOrEmpty(username))
            {
                throw new UnauthorizedAccessException("Username not found in token.");
            }

            return username;
        }
        public string ExtractRoleFromToken(string token) {
            // Initialize the JwtSecurityTokenHandler to validate and parse the token
            var handler = new JwtSecurityTokenHandler();
            var jsonToken = handler.ReadToken(token) as JwtSecurityToken;

            // Ensure the token is valid and contains the claims
            if (jsonToken == null)
            {
                throw new UnauthorizedAccessException("Invalid token.");
            }

            // Extract the username claim from the token
            var role = jsonToken?.Claims
                .FirstOrDefault(c => c.Type == ClaimTypes.Role)?.Value;

            if (string.IsNullOrEmpty(role))
            {
                throw new UnauthorizedAccessException("Username not found in token.");
            }

            return role;

        }
    }
}
