namespace Flex.Auth.Models.Users
{
    /// <summary>
    /// Cấu hình tạo admin đầu tiên khi khởi động (section "BootstrapAdmin").
    /// Thiếu Password thì bỏ qua việc tạo admin.
    /// </summary>
    public class BootstrapAdminOptions
    {
        public const string SectionName = "BootstrapAdmin";
        public const string AdminRoleName = "Admin";

        public string UserName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
    }
}
