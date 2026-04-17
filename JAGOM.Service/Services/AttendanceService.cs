using JAGOM.Core.Entities;
using JAGOM.Core.Interfaces;
using JAGOM.Service.DTOs;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace JAGOM.Service.Services
{
    public interface IAttendanceService
    {
        Task<IEnumerable<MemberResponseDto>> GetAllMembersAsync(int? branchId = null, string? userRole = null, int? userBranchId = null);
        Task<MemberResponseDto?> GetMemberByIdAsync(int id);
        Task<MemberResponseDto> CreateMemberAsync(CreateMemberDto dto, int userId);
        Task<MemberResponseDto?> UpdateMemberAsync(int id, UpdateMemberDto dto);
        Task<bool> DeleteMemberAsync(int id);
        Task<AttendanceResponseDto> MarkAttendanceAsync(MarkAttendanceDto dto, int userId);
        Task<IEnumerable<AttendanceResponseDto>> GetAttendanceByDateAsync(DateTime date, int? branchId = null, string? userRole = null, int? userBranchId = null);
        Task<int> GetTodaysAttendanceCountAsync(string? userRole = null, int? userBranchId = null);
    }

    public class AttendanceService : IAttendanceService
    {
        private readonly IUnitOfWork _unitOfWork;

        public AttendanceService(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public async Task<IEnumerable<MemberResponseDto>> GetAllMembersAsync(int? branchId = null, string? userRole = null, int? userBranchId = null)
        {
            IEnumerable<Member> members;

            // Super Admin can see all branches or filter by specific branch
            if (userRole == "SuperAdmin")
            {
                members = branchId.HasValue
                    ? await _unitOfWork.Members.FindAsync(m => m.BranchId == branchId.Value)
                    : await _unitOfWork.Members.GetAllAsync();
            }
            else
            {
                // Regular users can only see their own branch members
                members = await _unitOfWork.Members.FindAsync(m => m.BranchId == userBranchId);
            }

            var branches = await _unitOfWork.Branches.GetAllAsync();
            var branchDict = branches.ToDictionary(b => b.Id, b => b.Name);

            return members.Select(m => new MemberResponseDto
            {
                Id = m.Id,
                Name = m.Name,
                PhoneNumber = m.PhoneNumber,
                Unit = m.Unit,
                BranchId = m.BranchId,
                BranchName = branchDict.GetValueOrDefault(m.BranchId, string.Empty),
                CreatedAt = m.CreatedAt
            });
        }

        public async Task<MemberResponseDto?> GetMemberByIdAsync(int id)
        {
            var member = await _unitOfWork.Members.GetByIdAsync(id);
            if (member == null) return null;

            var branch = await _unitOfWork.Branches.GetByIdAsync(member.BranchId);

            return new MemberResponseDto
            {
                Id = member.Id,
                Name = member.Name,
                PhoneNumber = member.PhoneNumber,
                Unit = member.Unit,
                BranchId = member.BranchId,
                BranchName = branch?.Name ?? string.Empty,
                CreatedAt = member.CreatedAt
            };
        }

        public async Task<MemberResponseDto> CreateMemberAsync(CreateMemberDto dto, int userId)
        {
            var member = new Member
            {
                Name = dto.Name,
                PhoneNumber = dto.PhoneNumber,
                Unit = dto.Unit,
                BranchId = dto.BranchId,
                RegisteredBy = userId,
                CreatedAt = DateTime.UtcNow
            };

            await _unitOfWork.Members.AddAsync(member);
            await _unitOfWork.CompleteAsync();

            return await GetMemberByIdAsync(member.Id) ?? throw new Exception("Failed to create member");
        }

        public async Task<MemberResponseDto?> UpdateMemberAsync(int id, UpdateMemberDto dto)
        {
            var member = await _unitOfWork.Members.GetByIdAsync(id);
            if (member == null) return null;

            member.Name = dto.Name;
            member.PhoneNumber = dto.PhoneNumber;
            member.Unit = dto.Unit;
            member.BranchId = dto.BranchId;
            member.UpdatedAt = DateTime.UtcNow;

            await _unitOfWork.Members.UpdateAsync(member);
            await _unitOfWork.CompleteAsync();

            return await GetMemberByIdAsync(id);
        }

        public async Task<bool> DeleteMemberAsync(int id)
        {
            var member = await _unitOfWork.Members.GetByIdAsync(id);
            if (member == null) return false;

            await _unitOfWork.Members.DeleteAsync(member);
            await _unitOfWork.CompleteAsync();
            return true;
        }

        public async Task<AttendanceResponseDto> MarkAttendanceAsync(MarkAttendanceDto dto, int userId)
        {
            // Check if already marked today
            var existingAttendance = await _unitOfWork.Attendances.FindAsync(a =>
                a.MemberId == dto.MemberId && a.Date.Date == dto.Date.Date);

            if (existingAttendance.Any())
                throw new InvalidOperationException("Attendance already marked for this member today");

            var attendance = new Attendance
            {
                MemberId = dto.MemberId,
                BranchId = dto.BranchId,
                Date = dto.Date,
                MarkedBy = userId,
                CreatedAt = DateTime.UtcNow
            };

            await _unitOfWork.Attendances.AddAsync(attendance);
            await _unitOfWork.CompleteAsync();

            var member = await _unitOfWork.Members.GetByIdAsync(dto.MemberId);
            var branch = await _unitOfWork.Branches.GetByIdAsync(dto.BranchId);
            var marker = await _unitOfWork.Users.GetByIdAsync(userId);

            return new AttendanceResponseDto
            {
                Id = attendance.Id,
                MemberId = attendance.MemberId,
                MemberName = member?.Name ?? string.Empty,
                BranchId = attendance.BranchId,
                BranchName = branch?.Name ?? string.Empty,
                Date = attendance.Date,
                MarkedBy = marker?.Name ?? string.Empty
            };
        }

        public async Task<IEnumerable<AttendanceResponseDto>> GetAttendanceByDateAsync(DateTime date, int? branchId = null, string? userRole = null, int? userBranchId = null)
        {
            IEnumerable<Attendance> attendances;

            // Super Admin can see all branches or filter by specific branch
            if (userRole == "SuperAdmin")
            {
                attendances = branchId.HasValue
                    ? await _unitOfWork.Attendances.FindAsync(a => a.Date.Date == date.Date && a.BranchId == branchId.Value)
                    : await _unitOfWork.Attendances.FindAsync(a => a.Date.Date == date.Date);
            }
            else
            {
                // Regular users can only see their own branch attendance
                attendances = await _unitOfWork.Attendances.FindAsync(a => a.Date.Date == date.Date && a.BranchId == userBranchId);
            }

            var members = await _unitOfWork.Members.GetAllAsync();
            var branches = await _unitOfWork.Branches.GetAllAsync();
            var users = await _unitOfWork.Users.GetAllAsync();

            var memberDict = members.ToDictionary(m => m.Id, m => m.Name);
            var branchDict = branches.ToDictionary(b => b.Id, b => b.Name);
            var userDict = users.ToDictionary(u => u.Id, u => u.Name);

            return attendances.Select(a => new AttendanceResponseDto
            {
                Id = a.Id,
                MemberId = a.MemberId,
                MemberName = memberDict.GetValueOrDefault(a.MemberId, string.Empty),
                BranchId = a.BranchId,
                BranchName = branchDict.GetValueOrDefault(a.BranchId, string.Empty),
                Date = a.Date,
                MarkedBy = userDict.GetValueOrDefault(a.MarkedBy, string.Empty)
            });
        }

        public async Task<int> GetTodaysAttendanceCountAsync(string? userRole = null, int? userBranchId = null)
        {
            var today = DateTime.UtcNow.Date;

            // Super Admin can see all branches attendance count
            if (userRole == "SuperAdmin")
            {
                return await _unitOfWork.Attendances.CountAsync(a => a.Date.Date == today);
            }
            else
            {
                // Regular users can only see their own branch attendance count
                return await _unitOfWork.Attendances.CountAsync(a => a.Date.Date == today && a.BranchId == userBranchId);
            }
        }
    }
}