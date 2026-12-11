using System.Text.Json.Serialization;

namespace DATN_BE.Modules.ProjectManagement.Domain.Enum
{
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum ProductivityLevel
    {
        NoData,         // Chưa có task nào được giao trong kỳ
        NeedsAttention, // < 50 điểm: Cần hỗ trợ / gỡ vướng
        Average,        // 50 - < 70 điểm: Ổn định
        Good,           // 70 - < 85 điểm: Tốt
        Excellent       // >= 85 điểm: Xuất sắc
    }
}
