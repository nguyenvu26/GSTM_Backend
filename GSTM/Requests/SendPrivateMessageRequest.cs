namespace GSTM.Requests
{
    public class SendPrivateMessageRequest
    {
        public string ReceiverId { get; set; }
        public string Content { get; set; }
    }
}