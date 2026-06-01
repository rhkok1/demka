using System;
using TransportCompanyApp.Model;

namespace TransportCompanyApp.Classes
{
    public static class Helper
    {

        public static TransportCompanyDBEntities db;


        public static AppUser CurrentUser;

        public const int InactivityDaysLimit = 30;

        public const int MaxFailedAttempts = 3;

        public static void InitializeDatabase()
        {
            try
            {
                db = new TransportCompanyDBEntities();
            }
            catch (Exception ex)
            {
                throw new Exception("Ошибка подключения к базе данных: " + ex.Message);
            }
        }

        public static void RefreshContext()
        {
            db = new TransportCompanyDBEntities();
        }
    }
}