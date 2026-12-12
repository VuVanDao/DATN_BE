using DATN_BE.Modules.Task.Application.DTOs;
using MediatR;

namespace DATN_BE.Modules.Task.Application.Queries.GetProjectProductBacklogItems
{
    public class GetProjectProductBacklogItemsQuery : IRequest<List<CardDto>>
    {
        public Guid ProjectId { get; set; }
        public Guid? BoardId { get; set; }

        public GetProjectProductBacklogItemsQuery(Guid projectId, Guid? boardId = null)
        {
            ProjectId = projectId;
            BoardId = boardId;
        }
    }
}
