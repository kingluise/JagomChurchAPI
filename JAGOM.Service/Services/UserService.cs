using JAGOM.Core.Entities;
using JAGOM.Core.Enums;
using JAGOM.Core.Interfaces;
using JAGOM.Service.DTOs;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BCrypt.Net;

namespace JAGOM.Service.Services
{
    public interface IUserService
    {
        Task<IEnumerable<UserResponseDto>> GetAllUsersAsync(string? userRole = null, int? requesterBranchId = null);
        Task<UserResponseDto?> GetUserByIdAsync(int id);
        Task<UserResponseDto> CreateUserAsync(CreateUserDto dto);
        Task<UserResponseDto?> UpdateUserAsync(int id, UpdateUserDto dto);
        Task<bool> DeleteUserAsync(int id);
        Task<bool> ResetPasswordAsync(int id, ResetPasswordDto dto);
    }

    public class UserService : IUserService
    {
        private readonly IUnitOfWork _unitOfWork;

        public UserService(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public async Task<IEnumerable<UserResponseDto>> GetAllUsersAsync(string? userRole = null, int? requesterBranchId = null)
        {
            IEnumerable<User> users;

            // Super Admin can see all users
            if (userRole == "SuperAdmin")
            {
                users = await _unitOfWork.Users.GetAllAsync();
            }
            else
            {
                // Regular admins can only see users from their branch
                users = await _unitOfWork.Users.FindAsync(u => u.BranchId == requesterBranchId);
            }

            var branches = await _unitOfWork.Branches.GetAllAsync();
            var branchDict = branches.ToDictionary(b => b.Id, b => b.Name);

            return users.Select(u => new UserResponseDto
            {
                Id = u.Id,
                Name = u.Name,
                Email = u.Email,
                Role = u.Role.ToString(),
                BranchId = u.BranchId,
                BranchName = u.BranchId.HasValue && branchDict.ContainsKey(u.BranchId.Value) ? branchDict[u.BranchId.Value] : null,
                CreatedAt = u.CreatedAt
            });
        }

        public async Task<UserResponseDto?> GetUserByIdAsync(int id)
        {
            var user = await _unitOfWork.Users.GetByIdAsync(id);
            if (user == null) return null;

            var branch = user.BranchId.HasValue ? await _unitOfWork.Branches.GetByIdAsync(user.BranchId.Value) : null;

            return new UserResponseDto
            {
                Id = user.Id,
                Name = user.Name,
                Email = user.Email,
                Role = user.Role.ToString(),
                BranchId = user.BranchId,
                BranchName = branch?.Name,
                CreatedAt = user.CreatedAt
            };
        }

        public async Task<UserResponseDto> CreateUserAsync(CreateUserDto dto)
        {
            // Check if email exists
            var existingUser = await _unitOfWork.Users.FindAsync(u => u.Email == dto.Email);
            if (existingUser.Any())
                throw new InvalidOperationException("User with this email already exists");

            // Parse role
            if (!Enum.TryParse<UserRole>(dto.Role, true, out var role))
                role = UserRole.User;

            var user = new User
            {
                Name = dto.Name,
                Email = dto.Email,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password),
                Role = role,
                BranchId = dto.BranchId,
                CreatedAt = DateTime.UtcNow
            };

            await _unitOfWork.Users.AddAsync(user);
            await _unitOfWork.CompleteAsync();

            return new UserResponseDto
            {
                Id = user.Id,
                Name = user.Name,
                Email = user.Email,
                Role = user.Role.ToString(),
                BranchId = user.BranchId,
                CreatedAt = user.CreatedAt
            };
        }

        public async Task<UserResponseDto?> UpdateUserAsync(int id, UpdateUserDto dto)
        {
            var user = await _unitOfWork.Users.GetByIdAsync(id);
            if (user == null) return null;

            // Check email uniqueness
            var existingUser = await _unitOfWork.Users.FindAsync(u => u.Email == dto.Email && u.Id != id);
            if (existingUser.Any())
                throw new InvalidOperationException("Another user with this email already exists");

            user.Name = dto.Name;
            user.Email = dto.Email;
            if (!string.IsNullOrWhiteSpace(dto.Password))
                user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password);

            if (Enum.TryParse<UserRole>(dto.Role, true, out var role))
                user.Role = role;

            user.BranchId = dto.BranchId;
            user.UpdatedAt = DateTime.UtcNow;

            await _unitOfWork.Users.UpdateAsync(user);
            await _unitOfWork.CompleteAsync();

            return await GetUserByIdAsync(id);
        }

        public async Task<bool> DeleteUserAsync(int id)
        {
            var user = await _unitOfWork.Users.GetByIdAsync(id);
            if (user == null) return false;

            // Prevent deleting the last super admin
            if (user.Role == UserRole.SuperAdmin)
            {
                var superAdminCount = await _unitOfWork.Users.CountAsync(u => u.Role == UserRole.SuperAdmin);
                if (superAdminCount <= 1)
                    throw new InvalidOperationException("Cannot delete the last Super Admin user");
            }

            await _unitOfWork.Users.DeleteAsync(user);
            await _unitOfWork.CompleteAsync();
            return true;
        }

        public async Task<bool> ResetPasswordAsync(int id, ResetPasswordDto dto)
        {
            var user = await _unitOfWork.Users.GetByIdAsync(id);
            if (user == null) return false;

            user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.NewPassword);
            user.UpdatedAt = DateTime.UtcNow;
            await _unitOfWork.Users.UpdateAsync(user);
            await _unitOfWork.CompleteAsync();
            return true;
        }
    }
}