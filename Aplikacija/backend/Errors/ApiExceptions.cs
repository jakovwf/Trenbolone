using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace TrenboloneAPI.Errors;

public abstract class ApiException : Exception
{
    protected ApiException(string message) : base(message) { }

    public abstract int StatusCode { get; }
    public abstract string Title { get; }
}

public sealed class ConflictException : ApiException
{
    public ConflictException(string message) : base(message) { }

    public override int StatusCode => StatusCodes.Status409Conflict;
    public override string Title => "Conflict";
}

public sealed class BadRequestException : ApiException
{
    public BadRequestException(string message) : base(message) { }

    public override int StatusCode => StatusCodes.Status400BadRequest;
    public override string Title => "Bad Request";
}

public sealed class NotFoundException : ApiException
{
    public NotFoundException(string message) : base(message) { }

    public override int StatusCode => StatusCodes.Status404NotFound;
    public override string Title => "Not Found";
}

public static class DatabaseExceptionClassifier
{
    public const string UniqueViolationSqlState = "23505";
    public const string ExclusionViolationSqlState = "23P01";

    public static bool IsConstraint(DbUpdateException exception, params string[] constraintNames)
    {
        if (exception.InnerException is not PostgresException postgresException)
            return false;

        return constraintNames.Contains(postgresException.ConstraintName, StringComparer.Ordinal);
    }

    public static bool IsConflict(DbUpdateException exception)
    {
        return exception.InnerException is PostgresException postgresException &&
               postgresException.SqlState is UniqueViolationSqlState or ExclusionViolationSqlState;
    }
}
