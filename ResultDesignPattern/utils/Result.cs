using Microsoft.AspNetCore.Mvc.Infrastructure;

namespace ResultDesignPattern.utils
{
    public class Result
    {
        protected List<Error> _errors { get; } = [];
        public bool IsSuccess => _errors.Count == 0 ;
        public bool IsFailure => !IsSuccess;
        public IReadOnlyList<Error> Errors => _errors;

        protected Result() { }

        protected Result(Error error) 
        {
            _errors.Add(error);
        }
        protected Result(List<Error> errors)
        {
            _errors.AddRange(errors);
        }

        public static Result Ok()
        {
            return new Result();
        }
        public static Result Failure(Error error)
        {
            return new Result(error);
        }
        public static Result Failure(List<Error> errors)
        {
            return new Result(errors);
        }
    }
    public class Result<TValue> : Result
    {
        private readonly TValue _value;
        public TValue Value => IsSuccess ? _value : throw new InvalidOperationException("Can Not Access The Value Of Failed Result");

        private Result(TValue value)
        {
            _value = value; 
        }
        private Result(Error error) : base(error) 
        {
            _value = default;
        }
        private Result(List<Error> errors) : base(errors) {
            _value = default;
        }

        public static Result<TValue> Ok(TValue value) => new(value);
        public static new Result<TValue> Fail(Error error) => new(error);
        public static new Result<TValue> Fail(List<Error> errors) => new(errors);
    }
}
