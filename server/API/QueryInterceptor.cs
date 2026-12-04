using System.Data.Common;
using LinqToDB.Interceptors;

namespace API;

public class QueryInterceptor : CommandInterceptor
{
    public override DbCommand CommandInitialized(
        CommandEventData eventData,
        DbCommand command)
    {
        Console.WriteLine("SQL QUERY:");
        Console.WriteLine(command.CommandText);
        Console.WriteLine("-----------------------------");

        return command;
    }
}