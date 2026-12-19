using Pottmayer.Pandora.Modules.Career.Abstractions;
using Pottmayer.Pandora.Modules.Career.Application.Dtos;
using Pottmayer.Pandora.Modules.Career.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Career.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Career.Application.Commands.UpdateProfile;

public sealed class UpdateProfileCommandHandler(IUnitOfWorkFactory factory, TimeProvider timeProvider)
    : CommandHandlerBase<UpdateProfileCommand, ProfileDto>
{
    protected override async Task<Result<ProfileDto>> HandleAsync(UpdateProfileCommand request, CancellationToken ct)
    {
        var input = request.Input;
        return await factory.ExecuteAsync(CareerModule.DatabaseKey, async (ctx, token) =>
        {
            var profiles = ctx.AcquireRepository<IProfileRepository>();
            var existing = await profiles.FindForUserAsync(input.UserId, token);
            var profile = existing ?? Profile.Empty(input.UserId, timeProvider);

            var updated = profile.Update(
                new ProfileFields(input.FullName, input.Headline, input.Email, input.Phone, input.Location, input.Links ?? []), timeProvider);
            if (updated.IsFailure) return Fail([.. updated.Errors]);

            if (existing is null) await profiles.AddAsync(profile, token);
            else await profiles.UpdateAsync(profile, token);
            return Ok(ProfileDto.From(profile));
        }, cancellationToken: ct);
    }
}
