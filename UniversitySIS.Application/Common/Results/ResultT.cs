namespace UniversitySIS.Application.Common.Results
{
    public sealed class Result<T> : Result
        where T : notnull
    {
        private readonly T? _value;

        public T Value
        {
            get
            {
                if (IsFailure)
                {
                    throw new InvalidOperationException(
                        "Cannot access the value of a failed result.");
                }

                return _value!;
            }
        }

        private Result(T? value, bool isSuccess, Error error)
            : base(isSuccess, error)
        {
            if (isSuccess)
            {
                ArgumentNullException.ThrowIfNull(value);
            }

            _value = value;
        }

        public static Result<T> Success(T value)
        {
            return new Result<T>(value, true, Error.None);
        }

        public new static Result<T> Failure(Error error)
        {
            return new Result<T>(default, false, error);
        }
    }
}