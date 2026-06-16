namespace WebSiteBanLinhKienMayTinh.Helpers
{
    public static class AuthHelper
    {
        public static bool IsLoggedIn(ISession session) =>
            session.GetInt32("MaUser") != null;

        public static int? GetUserId(ISession session) =>
            session.GetInt32("MaUser");

        public static string? GetUserName(ISession session) =>
            session.GetString("UserName");

        public static string? GetUserRole(ISession session) =>
            session.GetString("UserRole");

        public static bool IsAdmin(ISession session) =>
            string.Equals(session.GetString("UserRole"), "Admin", StringComparison.OrdinalIgnoreCase);
    }
}