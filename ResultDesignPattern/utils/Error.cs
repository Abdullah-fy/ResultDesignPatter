namespace ResultDesignPattern.utils
{
    public class Error
    {
        public int Code{ get;}
        public string Message { get; }
        public string Description { get; }

        public Error(int code, string message, string description)
        {
            Code = code;
            Message = message;
            Description = description;
        }

        public static Error AuthenticationError(string description)
        {
            return new Error((int)Enums.ErrorType.AuthenticationError, "Authentication Error", description);
        }
        public static Error ValidationError(string description)
        {
            return new Error((int)Enums.ErrorType.ValidationError, "Validation Error", description);
        }
        public static Error NotFoundError(string description)
        {
            return new Error((int)Enums.ErrorType.NotFoundError, "Not Found Error", description);
        }
        public static Error ServerError(string description)
        {
            return new Error((int)Enums.ErrorType.ServerError, "Server Error", description);
        }
        public static Error BadRequestError(string description)
        {
            return new Error((int)Enums.ErrorType.BadRequestError, "Bad Request Error", description);
        }
        public static Error FailureError(string description)
        {
            return new Error((int)Enums.ErrorType.FailureError, "Failure Error", description);
        }
        public static Error UnExpectedError(string description)
        {
            return new Error((int)Enums.ErrorType.UnExpectedError, "UnExpected Error", description);
        }

    }
}
