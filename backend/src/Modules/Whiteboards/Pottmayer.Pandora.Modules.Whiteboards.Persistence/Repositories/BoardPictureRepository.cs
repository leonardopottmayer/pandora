using Pottmayer.Pandora.Modules.Whiteboards.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Ports.Repositories;
using Pottmayer.Tars.Data.Abstractions.DataContext;
using Pottmayer.Tars.Data.Relational.Repositories;

namespace Pottmayer.Pandora.Modules.Whiteboards.Persistence.Repositories;

public sealed class BoardPictureRepository(IDataContextAccessor accessor)
    : StandardRepository<BoardPicture, Guid>(accessor), IBoardPictureRepository;
