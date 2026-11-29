using System;

namespace Fin.Core.Common
{
    public class Result
    {
        public bool IsSuccess { get; }
        public Error Error { get; }

        protected Result(bool isSuccess, Error error)
        {
            if (isSuccess && error != null)
                throw new InvalidOperationException("Successful result cannot have an error.");
            if (!isSuccess && error == null)
                throw new InvalidOperationException("Failed result must have an error.");

            IsSuccess = isSuccess;
            Error = error;
        }

        public static Result Ok() => new Result(true, null);
        public static Result Fail(Error error) => new Result(false, error);
        public static Result Fail(string code, string message) => Fail(Error.Of(code, message));

        public static Result<T> Ok<T>(T value) => Result<T>.Ok(value);
        public static Result<T> Fail<T>(Error error) => Result<T>.Fail(error);
        public static Result<T> Fail<T>(string code, string message) => Result<T>.Fail(Error.Of(code, message));
    }

    public sealed class Result<T> : Result
    {
        public T Value { get; }

        private Result(T value, bool isSuccess, Error error) : base(isSuccess, error)
        {
            Value = value;
        }

        public new static Result<T> Ok(T value) => new Result<T>(value, true, null);
        public new static Result<T> Fail(Error error) => new Result<T>(default(T), false, error);
        public new static Result<T> Fail(string code, string message) => Fail(Error.Of(code, message));

        public Result<TOut> Map<TOut>(Func<T, TOut> map)
        {
            if (!IsSuccess) return Result<TOut>.Fail(Error);
            return Result<TOut>.Ok(map(Value));
        }

        public Result<TOut> Bind<TOut>(Func<T, Result<TOut>> bind)
        {
            if (!IsSuccess) return Result<TOut>.Fail(Error);
            return bind(Value);
        }
    }
}
