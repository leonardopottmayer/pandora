using Pottmayer.Pandora.Modules.Notes.Abstractions.Study;
using Pottmayer.Pandora.Modules.Study.Abstractions;
using Pottmayer.Pandora.Modules.Study.Application.Services;
using Pottmayer.Pandora.Modules.Study.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Study.Domain.Errors;
using Pottmayer.Pandora.Modules.Study.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Study.Application.Commands.MarkPagesSeen;

public sealed class MarkPagesSeenCommandHandler(IUnitOfWorkFactory factory, INoteStudySource notes)
    : CommandHandlerBase<MarkPagesSeenCommand, int>
{
    protected override async Task<Result<int>> HandleAsync(MarkPagesSeenCommand request, CancellationToken ct)
    {
        var input = request.Input;
        var sources = await factory.ExecuteAsync(StudyModule.DatabaseKey, async (ctx, token) =>
            await ctx.AcquireRepository<ITopicRepository>().FindForUserAsync(input.TopicId, input.UserId, token) is null
                ? null
                : await ctx.AcquireRepository<ITopicSourceRepository>().ListForTopicAsync(input.TopicId, token),
            cancellationToken: ct);
        if (sources is null) return Fail([StudyErrors.TopicNotFound]);

        // The current version of each wanted page, from the sources that can be read.
        var wanted = input.PageIds.ToHashSet();
        var versions = new Dictionary<Guid, long>();
        foreach (var source in sources)
        {
            var read = await notes.ReadAsync(input.UserId, SourceReader.Ref(source), ct);
            if (read.IsFailure) continue;
            foreach (var page in read.Value!.Pages.Where(p => wanted.Contains(p.PageId)))
                versions[page.PageId] = page.Version;
        }

        await factory.ExecuteAsync(StudyModule.DatabaseKey, async (ctx, token) =>
        {
            var pages = ctx.AcquireRepository<ISourcePageRepository>();
            var marks = (await pages.ListForTopicAsync(input.TopicId, token)).ToDictionary(p => p.PageId);
            foreach (var (pageId, version) in versions)
            {
                if (marks.TryGetValue(pageId, out var mark))
                {
                    mark.Seen(version);
                    await pages.UpdateAsync(mark, token);
                }
                else await pages.AddAsync(SourcePage.Create(input.TopicId, pageId, input.UserId, version), token);
            }
        }, cancellationToken: ct);

        return Ok(versions.Count);
    }
}
