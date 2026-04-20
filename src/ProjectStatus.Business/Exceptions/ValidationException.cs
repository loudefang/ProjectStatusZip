namespace ProjectStatus.Business.Exceptions;

public class ValidationException : Exception
{
    public IReadOnlyList<(string Field, string Message)> Errors { get; }
    public ValidationException(IEnumerable<(string Field, string Message)> errors) : base("Validation failed")
    {
        Errors = errors.ToList();
    }
}
