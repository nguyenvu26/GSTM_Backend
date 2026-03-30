namespace GSTM.Response
{
    public class LoginResponse
    {
        public string AccessToken { get; set; }
        public string RefreshToken { get; set; }
        public string TokenExpired { get; set; }
    }
}