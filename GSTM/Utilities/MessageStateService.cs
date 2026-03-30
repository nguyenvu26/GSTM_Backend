namespace GSTM.Utilities
{
    public class MessageStateService
    {
        public string? SuccessMessage { get; private set; }
        public string? ErrorMessage { get; private set; }

        public void SetSuccess(string message)
        {
            SuccessMessage = message;
            ErrorMessage = null;
        }

        public void SetError(string message)
        {
            ErrorMessage = message;
            SuccessMessage = null;
        }

        public void Clear()
        {
            SuccessMessage = null;
            ErrorMessage = null;
        }
    }
}