using HospitalManagement.Application.Abstractions.Persistence;
using HospitalManagement.Application.Abstractions.Persistence.Repositories;
using HospitalManagement.Application.Abstractions.Security;

using HospitalManagement.Application.Features.Administrators.DTO.Requests;
using HospitalManagement.Application.Features.Administrators.DTO.Responses;
using HospitalManagement.Application.Features.Administrators.Interfaces;

using HospitalManagement.Domain.UserAccounts.Aggregates;
using HospitalManagement.Domain.UserAccounts.Enums;
using HospitalManagement.Domain.UserAccounts.ValueObjects;

using HospitalManagement.Domain.Administrators.Aggregates;

namespace HospitalManagement.Application.Features.Administrators.Services;

public sealed class CreateAdministratorService : ICreateAdministratorService
{
    private readonly ICreateUserAccountRepository _createUserAccountRepository;
    private readonly ICreateAdministratorRepository _createAdministratorRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IPasswordHasher _passwordHasher;

    public CreateAdministratorService(
        ICreateUserAccountRepository createUserAccountRepository,
        ICreateAdministratorRepository createAdministratorRepository,
        IUnitOfWork unitOfWork,
        IPasswordHasher passwordHasher)
    {
        _createUserAccountRepository = createUserAccountRepository;
        _createAdministratorRepository = createAdministratorRepository;
        _unitOfWork = unitOfWork;
        _passwordHasher = passwordHasher;
    }

    public async Task<RegisterAdministratorResponse> RegisterAsync(
        RegisterAdministratorRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        await _unitOfWork.BeginTransactionAsync(cancellationToken);

        try
        {
            // 1. Create EmailAddress value object

            var accountEmail = new EmailAddress(
                request.Account.Email);

            // 2. Hash password

            var passwordHash = _passwordHasher.HashPassword(
                request.Account.Password);

            // 3. Create UserAccount aggregate

            var userAccount = new UserAccount(
                accountEmail,
                passwordHash,
                UserRole.Administrator);

            // 4. Add UserAccount

            await _createUserAccountRepository.AddAsync(
                userAccount,
                cancellationToken);

            // 5. Save UserAccount first

            await _unitOfWork.SaveChangesAsync(
                cancellationToken);

            // 6. Create Administrator aggregate

            var administrator = new Administrator(
                userAccount.Id,
                request.Administrator.FirstName,
                request.Administrator.LastName);

            // 7. Add Administrator

            await _createAdministratorRepository.AddAsync(
                administrator,
                cancellationToken);

            // 8. Save Administrator

            await _unitOfWork.SaveChangesAsync(
                cancellationToken);

            // 9. Commit transaction

            await _unitOfWork.CommitTransactionAsync(
                cancellationToken);

            // 10. Return response

            return new RegisterAdministratorResponse
            {
                AdministratorId = administrator.Id,
                UserAccountId = userAccount.Id,
                AccountEmail = userAccount.Email.Value,
                Role = userAccount.Role.ToString(),
                FirstName = administrator.FirstName,
                LastName = administrator.LastName,
                CreatedAt = administrator.CreatedAt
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