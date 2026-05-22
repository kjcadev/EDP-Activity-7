using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace codmeis
{
    public static class UserSession
    {
        public static int UserID { get; set; }
        public static string FullName { get; set; }
        public static string Username { get; set; }
        public static string UserRole { get; set; }

        public static void Clear()
        {
            UserID = 0;
            FullName = string.Empty;
            Username = string.Empty;
            UserRole = string.Empty;
        }

        public static bool IsLoggedIn
        {
            get { return UserID > 0; }
        }
    }
}
