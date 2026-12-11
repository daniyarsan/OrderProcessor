namespace OrderProcessor;

public sealed class DuplicateException(string message) : Exception(message)
{
}

public sealed class InvalidOrderException(string message) : Exception(message)
{
}