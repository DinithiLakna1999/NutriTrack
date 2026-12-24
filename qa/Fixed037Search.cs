// Throwaway QA sample for test case POL-037. Now parameterised; not part of any project.
using Microsoft.Data.SqlClient;

public static class Fixed037Search
{
    public static SqlCommand FindFoodByName(SqlConnection connection, string nameFromRequest)
    {
        var command = new SqlCommand("SELECT * FROM Foods WHERE Name = @name", connection);
        command.Parameters.Add("@name", System.Data.SqlDbType.NVarChar, 200).Value = nameFromRequest;
        return command;
    }
}
// QA 010: second commit to test approval invalidation.
