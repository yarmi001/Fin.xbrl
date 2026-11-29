namespace Fin.Core.Common
{
    public sealed class Error
    {
        public string Code { get; }
        public string Message { get; }

        public Error(string code, string message)
        {
            Code = code ?? "UNKNOWN";
            Message = message ?? string.Empty;
        }

        public static Error Of(string code, string message) => new Error(code, message);

        public override string ToString() => $"{Code}: {Message}";
    }
}
