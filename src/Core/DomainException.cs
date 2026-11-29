namespace Core;

// Порушення бізнес-правила (на відміну від некоректного аргументу чи технічної помилки).
public sealed class DomainException : Exception
{
    public DomainException(string message) : base(message) { }

    public DomainException(string message, Exception inner) : base(message, inner) { }
}
