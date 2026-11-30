using Npgsql;
using Microsoft.EntityFrameworkCore;

namespace TecNM.Research.Common;

public static class DatabaseErrors
{
    // EF/Npgsql pueden envolver fallos transitorios en InvalidOperationException.
    // Reconocer la causa sin convertir errores de programación en errores de conexión.
    public static PostgresException? Postgres(Exception error)
    {
        for (Exception? current = error; current is not null; current = current.InnerException)
            if (current is PostgresException postgres) return postgres;
        return null;
    }
    public static bool IsDatabase(Exception error)
    {
        for (Exception? current = error; current is not null; current = current.InnerException)
            if (current is System.Data.Common.DbException or DbUpdateException or TimeoutException) return true;
        return false;
    }
}
