namespace Arcanic.Endpoints.Responses;

/// <summary>
/// The envelope every response is written in by default: whether the request succeeded, a message, the data of a
/// success and the error messages of a failure.
/// </summary>
/// <remarks>
/// <c>DefaultEndpointResponseFactory</c> writes it: a success carries its value in <see cref="Data"/> (<see langword="null"/>
/// when there is none) and no <see cref="Errors"/>; a failure's <see cref="Message"/> is the problem's title and its
/// <see cref="Errors"/> are the problem's error messages, with no <see cref="Data"/>.
/// </remarks>
/// <typeparam name="TData">The type of the data.</typeparam>
public sealed class ApiResponse<TData>
{
    /// <summary>
    /// Gets a value indicating whether the request succeeded.
    /// </summary>
    public bool IsSuccess { get; init; }

    /// <summary>
    /// Gets a short, human-readable message: the success message, or the failure's title, for example <c>NotFound</c>
    /// or <c>Validation failed.</c>
    /// </summary>
    public string Message { get; init; } = string.Empty;

    /// <summary>
    /// Gets the data of a success, or <see langword="null"/> for a failure or a success without data.
    /// </summary>
    public TData? Data { get; init; }

    /// <summary>
    /// Gets the error messages of a failure, in the order they were reported, or <see langword="null"/> for a success.
    /// </summary>
    public IReadOnlyList<string>? Errors { get; init; }

    /// <summary>
    /// Gets when the response was written, in UTC.
    /// </summary>
    public DateTime Timestamp { get; init; }

    /// <summary>
    /// Creates a successful response.
    /// </summary>
    /// <param name="data">The data, or <see langword="null"/> when there is none.</param>
    /// <param name="message">The success message.</param>
    /// <param name="timestamp">When the response is written, in UTC.</param>
    /// <returns>The response.</returns>
    public static ApiResponse<TData> Success(TData? data, string message, DateTime timestamp) =>
        new() { IsSuccess = true, Message = message, Data = data, Timestamp = timestamp };

    /// <summary>
    /// Creates a failed response.
    /// </summary>
    /// <param name="message">The failure's title.</param>
    /// <param name="errors">The error messages.</param>
    /// <param name="timestamp">When the response is written, in UTC.</param>
    /// <returns>The response.</returns>
    public static ApiResponse<TData> Failure(string message, IReadOnlyList<string> errors, DateTime timestamp) =>
        new() { IsSuccess = false, Message = message, Errors = errors, Timestamp = timestamp };
}
