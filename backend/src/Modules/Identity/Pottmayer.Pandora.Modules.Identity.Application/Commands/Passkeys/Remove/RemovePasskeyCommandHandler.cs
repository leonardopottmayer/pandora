using Pottmayer.Pandora.Modules.Identity.Abstractions;
using Pottmayer.Pandora.Modules.Identity.Contracts.IntegrationEvents;
using Pottmayer.Pandora.Modules.Identity.Domain.Errors;
using Pottmayer.Pandora.Modules.Identity.Domain.Ports.Repositories;
using Pottmayer.Pandora.Modules.Identity.Domain.Ports.Services;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;
using Pottmayer.Tars.Messaging.Abstractions;
using System.Globalization;

namespace Pottmayer.Pandora.Modules.Identity.Application.Commands.Passkeys.Remove;

public sealed class RemovePasskeyCommandHandler(IUnitOfWorkFactory factory, IPasswordHasher passwordHasher, IIntegrationEventBus integrationEventBus, TimeProvider timeProvider)
    : CommandHandlerBase<RemovePasskeyCommand, bool>
{
    protected override async Task<Result<bool>> HandleAsync(RemovePasskeyCommand request, CancellationToken ct)
    {
        var input = request.Input;

        var result = await factory.ExecuteAsync(IdentityModule.DatabaseKey, async (ctx, token) =>
        {
            var user = await ctx.AcquireRepository<IUserRepository>().GetByIdAsync(input.UserId, token);
            if (user is null || !user.VerifyPassword(input.Password, passwordHasher))
                return Result<bool>.Failure([IdentityErrors.InvalidCredentials]);

            var passkeys = ctx.AcquireRepository<IPasskeyRepository>();
            var passkey = await passkeys.GetByIdAsync(input.PasskeyId, token);
            if (passkey is null || passkey.UserId != user.Id)
                return Result<bool>.Failure([IdentityErrors.PasskeyNotFound]);

            await passkeys.RemoveAsync(passkey, token);

            // Inside the unit of work: the outbox row commits with the removal.
            await integrationEventBus.PublishAsync(new PasskeyRemoved(
                EventId: Guid.CreateVersion7(),
                OccurredAt: timeProvider.GetUtcNow(),
                UserId: user.Id,
                Email: user.Email.Value,
                Locale: CultureInfo.CurrentUICulture.Name,
                PasskeyName: passkey.Name), token);

            return Result<bool>.Success(true);
        }, cancellationToken: ct);

        return result.IsFailure ? Fail([.. result.Errors]) : Ok(true);
    }
}
