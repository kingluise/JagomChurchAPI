using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using JAGOM.Core.Entities;
using JAGOM.Core.Interfaces;
using JAGOM.Service.DTOs;
using JAGOM.Service.Helpers;
using System;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;
using BCrypt.Net;

namespace JAGOM.Service.Services
{
    public interface IAuthService
    {
        Task<LoginResponseDto?> LoginAsync(LoginRequestDto request);
        Task<bool> ChangePasswordAsync(int userId, ChangePasswordRequestDto request);
        Task<User?> GetCurrentUserAsync(int userId);
        Task<CurrentUserResponseDto?> GetCurrentUserWithRoleStringAsync(int userId);
    }

    public class AuthService : IAuthService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly JwtSettings _jwtSettings;

        public AuthService(IUnitOfWork unitOfWork, IOptions<JwtSettings> jwtSettings)
        {
            _unitOfWork = unitOfWork;
            _jwtSettings = jwtSettings.Value;
        }

        public async Task<LoginResponseDto?> LoginAsync(LoginRequestDto request)
        {
            var user = await _unitOfWork.Users.FindAsync(u => u.Email == request.Email);
            var foundUser = user.FirstOrDefault();

            if (foundUser == null)
                return null;

            // Verify password using BCrypt
            if (!BCrypt.Net.BCrypt.Verify(request.Password, foundUser.PasswordHash))
                return null;

            var token = GenerateJwtToken(foundUser);

            // Get branch name if branch exists
            string? branchName = null;
            if (foundUser.BranchId.HasValue)
            {
                var branch = await _unitOfWork.Branches.GetByIdAsync(foundUser.BranchId.Value);
                branchName = branch?.Name;
            }

            return new LoginResponseDto
            {
                Token = token,
                Role = foundUser.Role.ToString(),
                Name = foundUser.Name,
                Email = foundUser.Email,
                BranchId = foundUser.BranchId,
                BranchName = branchName,
                ExpiresAt = DateTime.UtcNow.AddMinutes(_jwtSettings.ExpiryMinutes)
            };
        }

        public async Task<bool> ChangePasswordAsync(int userId, ChangePasswordRequestDto request)
        {
            var user = await _unitOfWork.Users.GetByIdAsync(userId);
            if (user == null)
                return false;

            if (!BCrypt.Net.BCrypt.Verify(request.CurrentPassword, user.PasswordHash))
                return false;

            user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.NewPassword);
            user.UpdatedAt = DateTime.UtcNow;
            await _unitOfWork.Users.UpdateAsync(user);
            await _unitOfWork.CompleteAsync();

            return true;
        }

        public async Task<User?> GetCurrentUserAsync(int userId)
        {
            return await _unitOfWork.Users.GetByIdAsync(userId);
        }

        public async Task<CurrentUserResponseDto?> GetCurrentUserWithRoleStringAsync(int userId)
        {
            var user = await _unitOfWork.Users.GetByIdAsync(userId);
            if (user == null) return null;

            // Get branch name if branch exists
            string? branchName = null;
            if (user.BranchId.HasValue)
            {
                var branch = await _unitOfWork.Branches.GetByIdAsync(user.BranchId.Value);
                branchName = branch?.Name;
            }

            return new CurrentUserResponseDto
            {
                Id = user.Id,
                Name = user.Name,
                Email = user.Email,
                Role = user.Role.ToString(),
                BranchId = user.BranchId,
                BranchName = branchName,
                CreatedAt = user.CreatedAt
            };
        }

        private string GenerateJwtToken(User user)
        {
            var tokenHandler = new JwtSecurityTokenHandler();
            var key = Encoding.ASCII.GetBytes(_jwtSettings.Secret);

            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Name, user.Name),
                new Claim(ClaimTypes.Email, user.Email),
                new Claim(ClaimTypes.Role, user.Role.ToString())
            };

            // Add BranchId to claims if user has a branch
            if (user.BranchId.HasValue)
            {
                claims.Add(new Claim("BranchId", user.BranchId.Value.ToString()));
            }

            var tokenDescriptor = new SecurityTokenDescriptor
            {
                Subject = new ClaimsIdentity(claims),
                Expires = DateTime.UtcNow.AddMinutes(_jwtSettings.ExpiryMinutes),
                Issuer = _jwtSettings.Issuer,
                Audience = _jwtSettings.Audience,
                SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(key), SecurityAlgorithms.HmacSha256Signature)
            };

            var token = tokenHandler.CreateToken(tokenDescriptor);
            return tokenHandler.WriteToken(token);
        }
    }
}