namespace MessMate.BLL.DTOs.Mess
{
    // One small result for all four mess actions: most actions only need Success and Message,
    // while create also fills Token and ExpiresAt so the client can replace the old JWT.
    // It lives in DTOs because a controller is allowed to return it: the service wrapper
    // itself must never leave the BLL as a raw service class.
    public class MessResult
    {
        public bool Success { get; set; }

        public string Message { get; set; } = string.Empty;

        public MessDto? Mess { get; set; }

        // Only CreateMessAsync fills these two; the MessId claim changed, so a new token is needed.
        public string Token { get; set; } = string.Empty;

        public DateTime ExpiresAt { get; set; }
    }
}
