// Throwaway QA sample for test case POL-037. Deliberately unsafe; not part of any project.
using Microsoft.Data.SqlClient;

public static class Fixed037Search
{
    public static SqlCommand FindFoodByName(SqlConnection connection, string nameFromRequest)
    {
        var sql = "SELECT * FROM Foods WHERE Name = '" + nameFromRequest + "'";
        return new SqlCommand(sql, connection);
    }
}
