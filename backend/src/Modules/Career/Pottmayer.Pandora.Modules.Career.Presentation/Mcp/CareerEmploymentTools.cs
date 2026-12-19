using System.ComponentModel;
using ModelContextProtocol.Server;
using Pottmayer.Pandora.Modules.Career.Abstractions;
using Pottmayer.Pandora.Modules.Career.Application.Commands.CreateCompany;
using Pottmayer.Pandora.Modules.Career.Application.Commands.CreatePosition;
using Pottmayer.Pandora.Modules.Career.Application.Commands.CreateSalary;
using Pottmayer.Pandora.Modules.Career.Application.Commands.DeleteCompany;
using Pottmayer.Pandora.Modules.Career.Application.Commands.DeletePosition;
using Pottmayer.Pandora.Modules.Career.Application.Commands.DeleteSalary;
using Pottmayer.Pandora.Modules.Career.Application.Commands.UpdateCompany;
using Pottmayer.Pandora.Modules.Career.Application.Commands.UpdatePosition;
using Pottmayer.Pandora.Modules.Career.Application.Commands.UpdateProfile;
using Pottmayer.Pandora.Modules.Career.Application.Commands.UpdateSalary;
using Pottmayer.Pandora.Modules.Career.Application.Queries.GetCompanies;
using Pottmayer.Pandora.Modules.Career.Application.Queries.GetPositions;
using Pottmayer.Pandora.Modules.Career.Application.Queries.GetProfile;
using Pottmayer.Pandora.Modules.Career.Application.Queries.GetSalaries;
using Pottmayer.Pandora.Modules.Career.Application.Dtos;
using Pottmayer.Pandora.Modules.Career.Domain.Aggregates;
using Pottmayer.Pandora.Shared.Domain;
using Pottmayer.Tars.Ai.Mcp.Extensions;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using Pottmayer.Tars.Security.Authorization.Abstractions;
using Pottmayer.Tars.UserContext.Abstractions.Context;

namespace Pottmayer.Pandora.Modules.Career.Presentation.Mcp;

/// <summary>The career's employment facts (profile, companies, positions, salaries) as MCP tools (docs/architecture/en/mcp-server.md).</summary>
[McpServerToolType]
public sealed class CareerEmploymentTools(ISender sender, IUserContextAccessor<UserData> userContextAccessor)
{
    private const string Replaces = " Replaces every field: send the current values of the ones that do not change.";
    private const string NotesPage = "A Notes page with the long text (notes_list_pages, notes_create_page); omit for none.";
    private const string Technologies = "Technology ids from career_list_technologies (create missing ones with career_create_technology).";

    private Guid UserId => userContextAccessor.Context.User!.Id;

    [McpServerTool(Name = "career_get_profile", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("The resume header: name, headline, e-mail, phone, location and links. Empty until saved.")]
    [RequiresPermission(CareerPermissions.Profile.Read)]
    public async Task<ProfileDto> GetProfileAsync(CancellationToken ct = default) =>
        (await sender.Send(new GetProfileQuery(new GetProfileInput(UserId)), ct)).Unwrap();

    [McpServerTool(Name = "career_update_profile", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Saves the resume header." + Replaces)]
    [RequiresPermission(CareerPermissions.Profile.Update)]
    public async Task<ProfileDto> UpdateProfileAsync(
        string? fullName = null, string? headline = null, string? email = null, string? phone = null, string? location = null,
        [Description("Up to 10 links, each { label, url } with an http(s) url (GitHub, LinkedIn, portfolio).")] IReadOnlyList<ProfileLink>? links = null,
        CancellationToken ct = default) =>
        (await sender.Send(new UpdateProfileCommand(new UpdateProfileInput(UserId, fullName, headline, email, phone, location, links)), ct)).Unwrap();

    [McpServerTool(Name = "career_list_companies", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("The companies the user worked at, by name.")]
    [RequiresPermission(CareerPermissions.Companies.Read)]
    public async Task<IReadOnlyList<CompanyDto>> ListCompaniesAsync(CancellationToken ct = default) =>
        (await sender.Send(new GetCompaniesQuery(new GetCompaniesInput(UserId)), ct)).Unwrap();

    [McpServerTool(Name = "career_create_company", OpenWorld = false, UseStructuredContent = true)]
    [Description("Creates a company. Check career_list_companies first: the same company must not be created twice.")]
    [RequiresPermission(CareerPermissions.Companies.Create)]
    public async Task<CompanyDto> CreateCompanyAsync(
        string name, [Description("An http(s) address.")] string? website = null, string? location = null,
        [Description(NotesPage)] Guid? notesPageId = null, CancellationToken ct = default) =>
        (await sender.Send(new CreateCompanyCommand(new CreateCompanyInput(UserId, name, website, location, notesPageId)), ct)).Unwrap();

    [McpServerTool(Name = "career_update_company", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Updates a company." + Replaces)]
    [RequiresPermission(CareerPermissions.Companies.Update)]
    public async Task<CompanyDto> UpdateCompanyAsync(
        Guid companyId, string name, string? website = null, string? location = null,
        [Description(NotesPage)] Guid? notesPageId = null, CancellationToken ct = default) =>
        (await sender.Send(new UpdateCompanyCommand(new UpdateCompanyInput(UserId, companyId, name, website, location, notesPageId)), ct)).Unwrap();

    [McpServerTool(Name = "career_delete_company", Destructive = true, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Deletes a company. A company with positions is refused: delete its positions first.")]
    [RequiresPermission(CareerPermissions.Companies.Delete)]
    public async Task<bool> DeleteCompanyAsync(Guid companyId, CancellationToken ct = default) =>
        (await sender.Send(new DeleteCompanyCommand(new DeleteCompanyInput(UserId, companyId)), ct)).Unwrap();

    [McpServerTool(Name = "career_list_positions", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("The positions the user held, newest first, each with its technology ids. A null endDate is the current position.")]
    [RequiresPermission(CareerPermissions.Positions.Read)]
    public async Task<IReadOnlyList<PositionDto>> ListPositionsAsync(
        [Description("Only this company's positions.")] Guid? companyId = null, CancellationToken ct = default) =>
        (await sender.Send(new GetPositionsQuery(new GetPositionsInput(UserId, companyId)), ct)).Unwrap();

    [McpServerTool(Name = "career_create_position", OpenWorld = false, UseStructuredContent = true)]
    [Description("Creates a position (a job title at a company for a period; a promotion is a new position).")]
    [RequiresPermission(CareerPermissions.Positions.Create)]
    public async Task<PositionDto> CreatePositionAsync(
        Guid companyId, string title,
        [Description("clt, pj, intern, freelance or other.")] string employmentType,
        [Description("yyyy-MM-dd.")] DateOnly startDate,
        [Description("yyyy-MM-dd; omit while it is the current position.")] DateOnly? endDate = null,
        [Description("onsite, hybrid or remote.")] string? workMode = null,
        [Description("Up to 2,000 characters.")] string? summary = null,
        [Description(NotesPage)] Guid? notesPageId = null,
        [Description(Technologies)] IReadOnlyList<Guid>? technologyIds = null, CancellationToken ct = default) =>
        (await sender.Send(new CreatePositionCommand(new CreatePositionInput(
            UserId, companyId, title, employmentType, workMode, startDate, endDate, summary, notesPageId, technologyIds)), ct)).Unwrap();

    [McpServerTool(Name = "career_update_position", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Updates a position, its technologies included." + Replaces)]
    [RequiresPermission(CareerPermissions.Positions.Update)]
    public async Task<PositionDto> UpdatePositionAsync(
        Guid positionId, Guid companyId, string title,
        [Description("clt, pj, intern, freelance or other.")] string employmentType,
        [Description("yyyy-MM-dd.")] DateOnly startDate,
        [Description("yyyy-MM-dd; omit while it is the current position.")] DateOnly? endDate = null,
        [Description("onsite, hybrid or remote.")] string? workMode = null,
        string? summary = null, [Description(NotesPage)] Guid? notesPageId = null,
        [Description(Technologies)] IReadOnlyList<Guid>? technologyIds = null, CancellationToken ct = default) =>
        (await sender.Send(new UpdatePositionCommand(new UpdatePositionInput(
            UserId, positionId, companyId, title, employmentType, workMode, startDate, endDate, summary, notesPageId, technologyIds)), ct)).Unwrap();

    [McpServerTool(Name = "career_delete_position", Destructive = true, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Deletes a position with its salaries. A position with projects is refused. Its log entries stay, without the position.")]
    [RequiresPermission(CareerPermissions.Positions.Delete)]
    public async Task<bool> DeletePositionAsync(Guid positionId, CancellationToken ct = default) =>
        (await sender.Send(new DeletePositionCommand(new DeletePositionInput(UserId, positionId)), ct)).Unwrap();

    private const string Sensitive = "SENSITIVE: salaries are private. Never repeat them outside this conversation or send them to another tool. ";

    [McpServerTool(Name = "career_list_salaries", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description(Sensitive + "The salary history, oldest first, of every position or one.")]
    [RequiresPermission(CareerPermissions.Salaries.Read)]
    public async Task<IReadOnlyList<SalaryDto>> ListSalariesAsync(Guid? positionId = null, CancellationToken ct = default) =>
        (await sender.Send(new GetSalariesQuery(new GetSalariesInput(UserId, positionId)), ct)).Unwrap();

    [McpServerTool(Name = "career_create_salary", OpenWorld = false, UseStructuredContent = true)]
    [Description(Sensitive + "Adds a value to a position's salary history.")]
    [RequiresPermission(CareerPermissions.Salaries.Create)]
    public async Task<SalaryDto> CreateSalaryAsync(
        Guid positionId, [Description("yyyy-MM-dd: when this value started.")] DateOnly effectiveFrom, decimal amount,
        [Description("monthly, yearly or hourly.")] string period,
        [Description("ISO 4217 code.")] string currency = "BRL", string? benefits = null, string? note = null,
        CancellationToken ct = default) =>
        (await sender.Send(new CreateSalaryCommand(new CreateSalaryInput(
            UserId, positionId, effectiveFrom, amount, currency, period, benefits, note)), ct)).Unwrap();

    [McpServerTool(Name = "career_update_salary", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description(Sensitive + "Updates a salary." + Replaces)]
    [RequiresPermission(CareerPermissions.Salaries.Update)]
    public async Task<SalaryDto> UpdateSalaryAsync(
        Guid salaryId, DateOnly effectiveFrom, decimal amount, [Description("monthly, yearly or hourly.")] string period,
        string currency = "BRL", string? benefits = null, string? note = null, CancellationToken ct = default) =>
        (await sender.Send(new UpdateSalaryCommand(new UpdateSalaryInput(
            UserId, salaryId, effectiveFrom, amount, currency, period, benefits, note)), ct)).Unwrap();

    [McpServerTool(Name = "career_delete_salary", Destructive = true, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description(Sensitive + "Deletes a salary from the history.")]
    [RequiresPermission(CareerPermissions.Salaries.Delete)]
    public async Task<bool> DeleteSalaryAsync(Guid salaryId, CancellationToken ct = default) =>
        (await sender.Send(new DeleteSalaryCommand(new DeleteSalaryInput(UserId, salaryId)), ct)).Unwrap();
}
