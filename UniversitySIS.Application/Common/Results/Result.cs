namespace UniversitySIS.Application.Common.Results
{
    public class Result
    {
        public bool IsSuccess { get; }

        public bool IsFailure => !IsSuccess;

        public Error Error { get; }

        protected Result(bool isSuccess, Error error)
        {
            ArgumentNullException.ThrowIfNull(error);

            if (isSuccess && error != Error.None)
            {
                throw new ArgumentException(
                    "A successful result cannot contain an error.",
                    nameof(error));
            }

            if (!isSuccess && error == Error.None)
            {
                throw new ArgumentException(
                    "A failed result must contain an error.",
                    nameof(error));
            }

            IsSuccess = isSuccess;
            Error = error;
        }

        public static Result Success()
        {
            return new Result(true, Error.None);
        }

        public static Result Failure(Error error)
        {
            return new Result(false, error);
        }
    }
}