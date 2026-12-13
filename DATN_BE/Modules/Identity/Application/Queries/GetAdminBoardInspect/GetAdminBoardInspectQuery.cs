using DATN_BE.Modules.Identity.Application.DTOs;
using MediatR;

namespace DATN_BE.Modules.Identity.Application.Queries.GetAdminBoardInspect
{
    public class GetAdminBoardInspectQuery : IRequest<AdminBoardInspectDto>
    {
        public Guid BoardId { get; set; }

        public GetAdminBoardInspectQuery(Guid boardId)
        {
            BoardId = boardId;
        }
    }
}
