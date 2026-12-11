using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using DATN_BE.Modules.ProjectManagement.Application.DTOs;
using MediatR;

namespace DATN_BE.Modules.ProjectManagement.Application.Queries.GetProjectProductivity
{
    public class GetProjectProductivityQuery : IRequest<ProjectProductivityReportDto>
    {
        public Guid ProjectId;
        public Guid? BoardId = null;
        public Guid? SprintId = null;
        public DateTimeOffset? FromDate = null;
        public DateTimeOffset? ToDate = null;
        public GetProjectProductivityQuery(Guid projectId, Guid? boardId = null, Guid? sprintId = null, DateTimeOffset? fromDate = null, DateTimeOffset? toDate = null)
        {
            ProjectId = projectId;
            BoardId = boardId;
            SprintId = sprintId;
            FromDate = fromDate;
            ToDate = toDate;
        }
    }
}