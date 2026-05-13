namespace SmartAttendance.Application.Constants
{
    public static class MessageConstant
    {
        // Save Messages
        public const string SaveSuccess = "The data has been successfully saved.";
        public const string SaveFailure = "An error occurred while saving the data. Please try again later.";

        // Update Messages
        public const string UpdateSuccess = "The data has been successfully updated.";
        public const string UpdateFailure = "An error occurred while updating the data. Please try again later.";

        // Delete Messages
        public const string DeleteSuccess = "The data has been successfully deleted.";
        public const string DeleteFailure = "An error occurred while deleting the data. Please try again later.";

        // Not Found Message
        public const string NotFound = "The requested data could not be found.";

        // Retrieve Messages
        public const string RetrieveSuccess = "The data has been successfully retrieved.";
        public const string RetrieveFailure = "An error occurred while retrieving the data. Please try again later.";


        public const string RecordExists = "This data is already in our records.";

        public const string LoginSuccess = "Login successful. Welcome back!";
        public const string WrongPassword = "The password you entered is incorrect. Please try again.";
        public const string WrongEmail = "The email address you entered is not associated with any account.";

        public const string RefreshTokenSuccess = "Your refresh token has been successfully refreshed. Welcome back!";
        public const string RefreshTokenFail = "Failed to refresh your token. Please try again or log in again.";
    }
}