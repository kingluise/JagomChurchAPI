using JAGOM.Core.Entities;
using JAGOM.Core.Interfaces;
using JAGOM.Service.DTOs;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace JAGOM.Service.Services
{
    public interface IBranchService
    {
        Task<IEnumerable<BranchResponseDto>> GetAllBranchesAsync();
        Task<BranchResponseDto?> GetBranchByIdAsync(int id);
        Task<BranchResponseDto> CreateBranchAsync(CreateBranchDto dto);
        Task<BranchResponseDto?> UpdateBranchAsync(int id, UpdateBranchDto dto);
        Task<bool> DeleteBranchAsync(int id);
    }

    public class BranchService : IBranchService
    {
        private readonly IUnitOfWork _unitOfWork;

        public BranchService(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public async Task<IEnumerable<BranchResponseDto>> GetAllBranchesAsync()
        {
            var branches = await _unitOfWork.Branches.GetAllAsync();
            var members = await _unitOfWork.Members.GetAllAsync();
            var memberCounts = members.GroupBy(m => m.BranchId).ToDictionary(g => g.Key, g => g.Count());

            return branches.Select(b => new BranchResponseDto
            {
                Id = b.Id,
                Name = b.Name,
                Location = b.Location,
                MemberCount = memberCounts.GetValueOrDefault(b.Id, 0),
                CreatedAt = b.CreatedAt
            });
        }

        public async Task<BranchResponseDto?> GetBranchByIdAsync(int id)
        {
            var branch = await _unitOfWork.Branches.GetByIdAsync(id);
            if (branch == null) return null;

            var memberCount = await _unitOfWork.Members.CountAsync(m => m.BranchId == id);

            return new BranchResponseDto
            {
                Id = branch.Id,
                Name = branch.Name,
                Location = branch.Location,
                MemberCount = memberCount,
                CreatedAt = branch.CreatedAt
            };
        }

        public async Task<BranchResponseDto> CreateBranchAsync(CreateBranchDto dto)
        {
            // Check if branch name exists
            var existingBranch = await _unitOfWork.Branches.FindAsync(b => b.Name == dto.Name);
            if (existingBranch.Any())
                throw new InvalidOperationException("Branch with this name already exists");

            var branch = new Branch
            {
                Name = dto.Name,
                Location = dto.Location,
                CreatedAt = DateTime.UtcNow
            };

            await _unitOfWork.Branches.AddAsync(branch);
            await _unitOfWork.CompleteAsync();

            return new BranchResponseDto
            {
                Id = branch.Id,
                Name = branch.Name,
                Location = branch.Location,
                MemberCount = 0,
                CreatedAt = branch.CreatedAt
            };
        }

        public async Task<BranchResponseDto?> UpdateBranchAsync(int id, UpdateBranchDto dto)
        {
            var branch = await _unitOfWork.Branches.GetByIdAsync(id);
            if (branch == null) return null;

            // Check name uniqueness
            var existingBranch = await _unitOfWork.Branches.FindAsync(b => b.Name == dto.Name && b.Id != id);
            if (existingBranch.Any())
                throw new InvalidOperationException("Another branch with this name already exists");

            branch.Name = dto.Name;
            branch.Location = dto.Location;
            branch.UpdatedAt = DateTime.UtcNow;

            await _unitOfWork.Branches.UpdateAsync(branch);
            await _unitOfWork.CompleteAsync();

            return await GetBranchByIdAsync(id);
        }

        public async Task<bool> DeleteBranchAsync(int id)
        {
            var branch = await _unitOfWork.Branches.GetByIdAsync(id);
            if (branch == null) return false;

            // Check if branch has members
            var memberCount = await _unitOfWork.Members.CountAsync(m => m.BranchId == id);
            if (memberCount > 0)
                throw new InvalidOperationException("Cannot delete branch with existing members. Reassign members first.");

            await _unitOfWork.Branches.DeleteAsync(branch);
            await _unitOfWork.CompleteAsync();
            return true;
        }
    }
}