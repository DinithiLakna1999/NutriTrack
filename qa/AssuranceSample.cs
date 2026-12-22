// QA test file for Code Assurance - intentionally flawed, never merge to main.
using System.Data.SqlClient;

public class AssuranceSample
{
    public string FindFood(string name, string connectionString)
    {
        var connection = new SqlConnection(connectionString);
        connection.Open();
        var command = new SqlCommand("SELECT Name FROM Foods WHERE Name = '" + name + "'", connection);
        return (string)command.ExecuteScalar();
    }

    public int AverageCalories(int[] values)
    {
        var total = 0;
        for (var i = 0; i <= values.Length; i++) total += values[i];
        return total / values.Length;
    }
}
// QA: second commit to make the assurance run stale.
// QA: push to check the run-on-push trigger.
