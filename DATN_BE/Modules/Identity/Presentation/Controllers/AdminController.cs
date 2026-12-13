using DATN_BE.Modules.Identity.Application.Commands.AdminCreateUser;
using DATN_BE.Modules.Identity.Application.Commands.AdminDeleteUser;
using DATN_BE.Modules.Identity.Application.Commands.AdminDeleteWorkspace;
using DATN_BE.Modules.Identity.Application.Commands.AdminRestoreWorkspace;
using DATN_BE.Modules.Identity.Application.Commands.AdminTransferWorkspaceOwner;
using DATN_BE.Modules.Identity.Application.Commands.AdminUpdateUser;
using DATN_BE.Modules.Identity.Application.Commands.AdminUpdateWorkspace;
using DATN_BE.Modules.Identity.Application.Commands.AssignUserRoles;
using DATN_BE.Modules.Identity.Application.Commands.RevokeUserSessions;
using DATN_BE.Modules.Identity.Application.Commands.UpdateUserStatus;
using DATN_BE.Modules.Identity.Application.DTOs;
using DATN_BE.Modules.Identity.Application.Queries.GetAdminBoardInspect;
using DATN_BE.Modules.Identity.Application.Queries.GetAdminLoginHistories;
using DATN_BE.Modules.Identity.Application.Queries.GetAdminOverview;
using DATN_BE.Modules.Identity.Application.Queries.GetAdminWorkspaceDetail;
using DATN_BE.Modules.Identity.Application.Queries.GetAdminWorkspaces;
using DATN_BE.Modules.Identity.Application.Queries.GetRoles;
using DATN_BE.Modules.Identity.Application.Queries.GetUsers;
using DATN_BE.Shared.Application.Models;
using DATN_BE.Shared.Domain.Constants;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DATN_BE.Modules.Identity.Presentation.Controllers
{
    [Authorize(Roles = RoleConstants.SystemAdmin)]
    [ApiController]
    [Route("api/admin")]
    public class AdminController : ControllerBase
    {
        private readonly IMediator _mediator;

        public AdminController(IMediator mediator)
        {
            _mediator = mediator;
        }

        #region --- 1. User Management ---

        /// <summary>
        /// [Admin] Lấy danh sách người dùng toàn hệ thống (Phân trang, tìm kiếm, lọc)
        /// </summary>
        [HttpGet("users")]
        public async Task<ActionResult<ApiResponse<PagedResult<UserManagementDto>>>> GetUsers([FromQuery] GetUsersQuery query)
        {
            var result = await _mediator.Send(query);
            return Ok(ApiResponse<PagedResult<UserManagementDto>>.Ok(result, "Lấy danh sách người dùng thành công."));
        }

        /// <summary>
        /// [Admin] Khóa hoặc Mở khóa tài khoản người dùng
        /// </summary>
        [HttpPatch("users/{id:guid}/status")]
        public async Task<ActionResult<ApiResponse<bool>>> UpdateUserStatus(Guid id, [FromBody] UpdateUserStatusCommand command)
        {
            command.UserId = id;
            await _mediator.Send(command);
            var message = command.IsActive ? "Mở khóa tài khoản thành công." : "Khóa tài khoản thành công.";
            return Ok(ApiResponse<bool>.Ok(true, message));
        }

        /// <summary>
        /// [Admin] Gán vai trò (Role) cho một người dùng
        /// </summary>
        [HttpPost("users/{id:guid}/role")]
        public async Task<ActionResult<ApiResponse<bool>>> AssignRole(Guid id, [FromBody] AssignUserRoleCommand command)
        {
            command.UserId = id;
            await _mediator.Send(command);
            return Ok(ApiResponse<bool>.Ok(true, "Cập nhật vai trò cho người dùng thành công."));
        }

        /// <summary>
        /// [Admin] Tạo mới một tài khoản người dùng (Role mặc định: User)
        /// </summary>
        [HttpPost("users")]
        public async Task<ActionResult<ApiResponse<Guid>>> CreateUser([FromBody] AdminCreateUserCommand command)
        {
            var userId = await _mediator.Send(command);
            return Ok(ApiResponse<Guid>.Ok(userId, "Tạo người dùng thành công."));
        }

        /// <summary>
        /// [Admin] Cập nhật thông tin người dùng (Username, Bio)
        /// </summary>
        [HttpPut("users/{id:guid}")]
        public async Task<ActionResult<ApiResponse<UserManagementDto>>> UpdateUser(Guid id, [FromBody] AdminUpdateUserCommand command)
        {
            command.UserId = id;
            var result = await _mediator.Send(command);
            return Ok(ApiResponse<UserManagementDto>.Ok(result, "Cập nhật thông tin người dùng thành công."));
        }

        /// <summary>
        /// [Admin] Xóa mềm tài khoản người dùng (IsDeleted = true)
        /// </summary>
        [HttpDelete("users/{id:guid}")]
        public async Task<ActionResult<ApiResponse<bool>>> DeleteUser(Guid id)
        {
            await _mediator.Send(new AdminDeleteUserCommand { UserId = id });
            return Ok(ApiResponse<bool>.Ok(true, "Xóa người dùng thành công."));
        }

        /// <summary>
        /// [Admin] Thu hồi toàn bộ phiên đăng nhập (Refresh Token) đang hoạt động của một người dùng
        /// </summary>
        [HttpPost("users/{id:guid}/revoke-sessions")]
        public async Task<ActionResult<ApiResponse<int>>> RevokeUserSessions(Guid id)
        {
            var revokedCount = await _mediator.Send(new RevokeUserSessionsCommand { UserId = id });
            var message = revokedCount > 0
                ? $"Đã thu hồi {revokedCount} phiên đăng nhập đang hoạt động."
                : "Người dùng hiện không có phiên đăng nhập nào đang hoạt động.";
            return Ok(ApiResponse<int>.Ok(revokedCount, message));
        }

        #endregion

        #region --- 2. Roles Management ---

        /// <summary>
        /// [Admin] Lấy danh sách tất cả các Role trong hệ thống
        /// </summary>
        [HttpGet("roles")]
        public async Task<ActionResult<ApiResponse<List<RoleDto>>>> GetRoles()
        {
            var result = await _mediator.Send(new GetRolesQuery());
            return Ok(ApiResponse<List<RoleDto>>.Ok(result, "Lấy danh sách vai trò thành công."));
        }

        #endregion

        #region --- 3. System Overview, Workspaces & Security ---

        /// <summary>
        /// [Admin] Thống kê tổng quan toàn hệ thống
        /// </summary>
        [HttpGet("overview")]
        public async Task<ActionResult<ApiResponse<AdminOverviewDto>>> GetOverview()
        {
            var result = await _mediator.Send(new GetAdminOverviewQuery());
            return Ok(ApiResponse<AdminOverviewDto>.Ok(result, "Lấy thống kê tổng quan hệ thống thành công."));
        }

        /// <summary>
        /// [Admin] Danh sách tất cả không gian làm việc trên toàn nền tảng (hỗ trợ lọc đang hoạt động / đã xóa mềm)
        /// </summary>
        [HttpGet("workspaces")]
        public async Task<ActionResult<ApiResponse<PagedResult<AdminWorkspaceDto>>>> GetWorkspaces([FromQuery] GetAdminWorkspacesQuery query)
        {
            var result = await _mediator.Send(query);
            return Ok(ApiResponse<PagedResult<AdminWorkspaceDto>>.Ok(result, "Lấy danh sách không gian làm việc thành công."));
        }

        /// <summary>
        /// [Admin] Xem chi tiết một không gian làm việc (Owner, Thành viên, Dự án, Bảng)
        /// </summary>
        [HttpGet("workspaces/{id:guid}")]
        public async Task<ActionResult<ApiResponse<AdminWorkspaceDetailDto>>> GetWorkspaceDetail(Guid id)
        {
            var result = await _mediator.Send(new GetAdminWorkspaceDetailQuery(id));
            return Ok(ApiResponse<AdminWorkspaceDetailDto>.Ok(result, "Lấy chi tiết không gian làm việc thành công."));
        }

        /// <summary>
        /// [Admin] Kiểm tra chỉ-đọc chi tiết một Bảng (Columns và Cards bên trong)
        /// </summary>
        [HttpGet("boards/{boardId:guid}")]
        public async Task<ActionResult<ApiResponse<AdminBoardInspectDto>>> InspectBoard(Guid boardId)
        {
            var result = await _mediator.Send(new GetAdminBoardInspectQuery(boardId));
            return Ok(ApiResponse<AdminBoardInspectDto>.Ok(result, "Lấy dữ liệu kiểm tra bảng thành công."));
        }

        /// <summary>
        /// [Admin] Chỉnh sửa tên và mô tả của không gian làm việc
        /// </summary>
        [HttpPut("workspaces/{id:guid}")]
        public async Task<ActionResult<ApiResponse<AdminWorkspaceDto>>> UpdateWorkspace(Guid id, [FromBody] AdminUpdateWorkspaceCommand command)
        {
            command.WorkspaceId = id;
            var result = await _mediator.Send(command);
            return Ok(ApiResponse<AdminWorkspaceDto>.Ok(result, "Cập nhật không gian làm việc thành công."));
        }

        /// <summary>
        /// [Admin] Chuyển quyền sở hữu không gian làm việc sang thành viên khác
        /// </summary>
        [HttpPatch("workspaces/{id:guid}/owner")]
        public async Task<ActionResult<ApiResponse<bool>>> TransferWorkspaceOwner(Guid id, [FromBody] AdminTransferWorkspaceOwnerCommand command)
        {
            command.WorkspaceId = id;
            await _mediator.Send(command);
            return Ok(ApiResponse<bool>.Ok(true, "Chuyển quyền sở hữu không gian làm việc thành công."));
        }

        /// <summary>
        /// [Admin] Xóa mềm không gian làm việc và toàn bộ dữ liệu trực thuộc
        /// </summary>
        [HttpDelete("workspaces/{id:guid}")]
        public async Task<ActionResult<ApiResponse<bool>>> DeleteWorkspace(Guid id)
        {
            await _mediator.Send(new AdminDeleteWorkspaceCommand { WorkspaceId = id });
            return Ok(ApiResponse<bool>.Ok(true, "Đã xóa mềm không gian làm việc thành công."));
        }

        /// <summary>
        /// [Admin] Khôi phục không gian làm việc đã xóa mềm
        /// </summary>
        [HttpPost("workspaces/{id:guid}/restore")]
        public async Task<ActionResult<ApiResponse<AdminWorkspaceDto>>> RestoreWorkspace(Guid id)
        {
            var result = await _mediator.Send(new AdminRestoreWorkspaceCommand { WorkspaceId = id });
            return Ok(ApiResponse<AdminWorkspaceDto>.Ok(result, "Khôi phục không gian làm việc thành công."));
        }

        /// <summary>
        /// [Admin] Nhật ký lịch sử đăng nhập toàn hệ thống
        /// </summary>
        [HttpGet("security/login-histories")]
        public async Task<ActionResult<ApiResponse<PagedResult<AdminLoginHistoryDto>>>> GetLoginHistories([FromQuery] GetAdminLoginHistoriesQuery query)
        {
            var result = await _mediator.Send(query);
            return Ok(ApiResponse<PagedResult<AdminLoginHistoryDto>>.Ok(result, "Lấy nhật ký đăng nhập hệ thống thành công."));
        }

        #endregion
    }
}
