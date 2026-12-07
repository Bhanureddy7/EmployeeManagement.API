using EmployeeManagement.BusinessLogic.Exceptions;
using EmployeeManagement.BusinessLogic.Helpers;
using EmployeeManagement.BusinessLogic.Repositories.Contracts;
using EmployeeManagement.BusinessLogic.Services.Contracts;
using EmployeeManagement.Models.DTOs.Common;
using EmployeeManagement.Models.DTOs.Designations;
using EmployeeManagement.Models.Entities;

namespace EmployeeManagement.BusinessLogic.Services.Implementations;

public class DesignationService : IDesignationService
{
    private readonly IDesignationRepository _designationRepository;

    public DesignationService(IDesignationRepository designationRepository)
    {
        _designationRepository = designationRepository;
    }

    public async Task<IReadOnlyList<Designation>> GetAllDesignationsAsync(CancellationToken cancellationToken = default)
    {
        return await _designationRepository.GetAllAsync(cancellationToken);
    }

    public async Task<PagedResult<Designation>> GetPagedDesignationsAsync(
        DesignationQueryParametersDto? queryParameters = null,
        CancellationToken cancellationToken = default)
    {
        var normalizedQuery = LookupQueryHelper.ValidateAndNormalize(queryParameters);
        return await _designationRepository.GetPagedAsync(normalizedQuery, cancellationToken);
    }

    public async Task<Designation> GetDesignationByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var designation = await _designationRepository.GetByIdAsync(id, cancellationToken);
        if (designation is null)
        {
            throw new NotFoundException($"Designation with ID {id} was not found.");
        }

        return designation;
    }

    public async Task<Designation> CreateDesignationAsync(
        Designation designation,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(designation);

        var normalized = NormalizeDesignationFields(designation);
        await ValidateDesignationAsync(normalized, excludeDesignationId: null, cancellationToken);

        var newDesignation = new Designation
        {
            Title = normalized.Title,
            Code = normalized.Code,
            Level = normalized.Level,
            Description = normalized.Description,
            IsActive = normalized.IsActive
        };

        await _designationRepository.AddAsync(newDesignation, cancellationToken);
        await _designationRepository.SaveChangesAsync(cancellationToken);

        return newDesignation;
    }

    public async Task<Designation> UpdateDesignationAsync(
        int id,
        Designation designation,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(designation);

        var existingDesignation = await _designationRepository.GetByIdAsync(id, cancellationToken);
        if (existingDesignation is null)
        {
            throw new NotFoundException($"Designation with ID {id} was not found.");
        }

        var normalized = NormalizeDesignationFields(designation);
        await ValidateDesignationAsync(normalized, excludeDesignationId: id, cancellationToken);

        existingDesignation.Title = normalized.Title;
        existingDesignation.Code = normalized.Code;
        existingDesignation.Level = normalized.Level;
        existingDesignation.Description = normalized.Description;
        existingDesignation.IsActive = normalized.IsActive;

        _designationRepository.Update(existingDesignation);
        await _designationRepository.SaveChangesAsync(cancellationToken);

        return existingDesignation;
    }

    public async Task DeactivateDesignationAsync(int id, CancellationToken cancellationToken = default)
    {
        var existingDesignation = await _designationRepository.GetByIdAsync(id, cancellationToken);
        if (existingDesignation is null)
        {
            throw new NotFoundException($"Designation with ID {id} was not found.");
        }

        if (!existingDesignation.IsActive)
        {
            return;
        }

        existingDesignation.IsActive = false;

        _designationRepository.Update(existingDesignation);
        await _designationRepository.SaveChangesAsync(cancellationToken);
    }

    private static NormalizedDesignationData NormalizeDesignationFields(Designation designation)
    {
        var title = (designation.Title ?? string.Empty).Trim();
        var code = (designation.Code ?? string.Empty).Trim().ToUpperInvariant();
        var description = string.IsNullOrWhiteSpace(designation.Description)
            ? null
            : designation.Description.Trim();

        return new NormalizedDesignationData(title, code, designation.Level, description, designation.IsActive);
    }

    private async Task ValidateDesignationAsync(
        NormalizedDesignationData designation,
        int? excludeDesignationId,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(designation.Title))
        {
            throw new BadRequestException("Designation title is required.");
        }

        if (string.IsNullOrWhiteSpace(designation.Code))
        {
            throw new BadRequestException("Designation code is required.");
        }

        if (designation.Level is < 1 or > 5)
        {
            throw new BadRequestException("Designation level must be between 1 and 5.");
        }

        if (await _designationRepository.ExistsByTitleAsync(designation.Title, excludeDesignationId, cancellationToken))
        {
            throw new ConflictException($"A designation with title '{designation.Title}' already exists.");
        }

        if (await _designationRepository.ExistsByCodeAsync(designation.Code, excludeDesignationId, cancellationToken))
        {
            throw new ConflictException($"A designation with code '{designation.Code}' already exists.");
        }
    }

    private sealed record NormalizedDesignationData(
        string Title,
        string Code,
        int Level,
        string? Description,
        bool IsActive);
}
