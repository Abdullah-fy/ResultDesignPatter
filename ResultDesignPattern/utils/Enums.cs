namespace ResultDesignPattern.utils
{
    public class Enums
    {
        public enum ErrorType
        {
            AuthenticationError = 401,
            ValidationError = 400,
            NotFoundError = 404,
            ServerError = 500,
            BadRequestError = 400,
            FailureError = 422,
            UnExpectedError = 500
        }
    }
}
