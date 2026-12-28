namespace Flex.Auth.Models.Users
{
    /// <summary>
    /// Tài khoản mà Deploy dev của flex-k8s dùng để xác nhận sau triển khai (section "ReleaseCheck").
    /// Thiếu Password thì bỏ qua.
    /// </summary>
    public class ReleaseCheckOptions
    {
        public const string SectionName = "ReleaseCheck";
        // Khớp tên đăng nhập trong scripts/release/verify.sh của flex-k8s.
        public const string UserName = "release-check";

        public string Password { get; set; } = string.Empty;
    }
}
