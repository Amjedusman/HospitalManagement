using HospitalManagement.Application.Abstractions.Persistence;
using HospitalManagement.Application.Abstractions.Persistence.Repositories;
using HospitalManagement.Application.Abstractions.Security;

using HospitalManagement.Application.Features.StaffMembers.DTO.Requests;
using HospitalManagement.Application.Features.StaffMembers.DTO.Responses;
using HospitalManagement.Application.Features.StaffMembers.Interfaces;

using HospitalManagement.Domain.HealthcareProfessionals.StaffMembers.Aggregates;
using HospitalManagement.Domain.HealthcareProfessionals.StaffMembers.Enums;

using HospitalManagement.Domain.UserAccounts.Aggregates;
using HospitalManagement.Domain.UserAccounts.Enums;
using HospitalManagement.Domain.UserAccounts.ValueObjects;

namespace HospitalManagement.Application.Features.StaffMembers.Services;

public sealed class CreateStaffMemberService : ICreateStaffMemberService
{
    private readonly ICreateUserAccountRepository _createUserAccountRepository;
    private readonly ICreateStaffMemberRepository _createStaffMemberRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IPasswordHasher _passwordHasher;

    public CreateStaffMemberService(
        ICreateUserAccountRepository createUserAccountRepository,
        ICreateStaffMemberRepository createStaffMemberRepository,
        IUnitOfWork unitOfWork,
        IPasswordHasher passwordHasher)
    {
        _createUserAccountRepository = createUserAccountRepository;
        _createStaffMemberRepository = createStaffMemberRepository;
        _unitOfWork = unitOfWork;
        _passwordHasher = passwordHasher;
    }

    public async Task<RegisterStaffMemberResponse> RegisterAsync(
        RegisterStaffMemberRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        // Validate the requested StaffRole before opening the transaction.
        if (!Enum.GetNames<StaffRole>().Contains(
                request.StaffMember.StaffRole,
                StringComparer.OrdinalIgnoreCase))
        {
            throw new ArgumentException(
                $"Invalid staff role: '{request.StaffMember.StaffRole}'.",
                nameof(request));
        }

        Enum.TryParse<StaffRole>(
            request.StaffMember.StaffRole,
            ignoreCase: true,
            out var staffRole);

        await _unitOfWork.BeginTransactionAsync(cancellationToken);

        try
        {
            // 1. Create EmailAddress value object.

            var accountEmail = new EmailAddress(
                request.Account.Email);

            // 2. Hash password.

            var passwordHash = _passwordHasher.HashPassword(
                request.Account.Password);

            // 3. Create UserAccount aggregate.

            var userAccount = new UserAccount(
                accountEmail,
                passwordHash,
                UserRole.StaffMember);

            // 4. Add UserAccount.

            await _createUserAccountRepository.AddAsync(
                userAccount,
                cancellationToken);

            // 5. Save UserAccount.

            await _unitOfWork.SaveChangesAsync(
                cancellationToken);

            // 6. Create StaffMember aggregate.

            var staffMember = new StaffMember(
                userAccount.Id,
                request.StaffMember.FirstName,
                request.StaffMember.LastName,
                staffRole);

            // 7. Add StaffMember.

            await _createStaffMemberRepository.AddAsync(
                staffMember,
                cancellationToken);

            // 8. Save StaffMember.

            await _unitOfWork.SaveChangesAsync(
                cancellationToken);

            // 9. Commit transaction.

            await _unitOfWork.CommitTransactionAsync(
                cancellationToken);

            // 10. Return response.

            return new RegisterStaffMemberResponse
            {
                StaffMemberId = staffMember.Id,
                UserAccountId = userAccount.Id,
                AccountEmail = userAccount.Email.Value,
                UserRole = userAccount.Role.ToString(),
                StaffRole = staffMember.StaffRole.ToString(),
                FirstName = staffMember.FirstName,
                LastName = staffMember.LastName,
                CreatedAt = staffMember.CreatedAt
            };
        }
        catch
        {
            await _unitOfWork.RollbackTransactionAsync(
                CancellationToken.None);

            throw;
        }
    }
}