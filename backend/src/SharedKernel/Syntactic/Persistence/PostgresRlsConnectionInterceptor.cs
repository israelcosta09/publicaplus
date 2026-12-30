using System.Data.Common;
using Microsoft.EntityFrameworkCore.Diagnostics;
using PublicaPlus.SharedKernel.Application.Identity;
using PublicaPlus.SharedKernel.Domain.Identity;

namespace PublicaPlus.SharedKernel.Syntactic.Persistence;

public sealed class PostgresRlsConnectionInterceptor(StudentContext studentContext) : DbConnectionInterceptor
{
    public override void ConnectionOpened(DbConnection connection, ConnectionEndEventData eventData)
    {
        if (studentContext.CurrentStudentId is { } studentId)
        {
            using var command = CreateSetConfigCommand(connection, studentId);
            command.ExecuteNonQuery();
        }

        base.ConnectionOpened(connection, eventData);
    }

    public override async Task ConnectionOpenedAsync(
        DbConnection connection,
        ConnectionEndEventData eventData,
        CancellationToken cancellationToken = default)
    {
        if (studentContext.CurrentStudentId is { } studentId)
        {
            await using var command = CreateSetConfigCommand(connection, studentId);
            await command.ExecuteNonQueryAsync(cancellationToken);
        }

        await base.ConnectionOpenedAsync(connection, eventData, cancellationToken);
    }

    public static DbCommand CreateSetConfigCommand(DbConnection connection, StudentId studentId)
    {
        var command = connection.CreateCommand();
        command.CommandText = "SELECT set_config('app.current_student_id', @studentId, false);";

        var parameter = command.CreateParameter();
        parameter.ParameterName = "@studentId";
        parameter.Value = studentId.Value.ToString();
        command.Parameters.Add(parameter);

        return command;
    }
}
