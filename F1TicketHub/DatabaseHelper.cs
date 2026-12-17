using System.Data.SqlClient;

namespace F1TicketHub
{
    public static class DatabaseHelper
    {
        private const string ConnectionString =
            "Server=.;Database=F1TicketDB;Trusted_Connection=True;TrustServerCertificate=True;";

        public static SqlConnection OpenConnection()
        {
            var connection = new SqlConnection(ConnectionString);
            connection.Open();
            return connection;
        }
    }
}
