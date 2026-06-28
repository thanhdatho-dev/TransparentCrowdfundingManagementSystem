namespace Domain.Constants
{
    /// <summary>
    /// User-facing Vietnamese messages for cross-cutting failures mapped by the global exception
    /// handler. These are business-oriented and intentionally free of technical detail — the raw
    /// exception/stack is logged server-side, never returned to the client.
    /// </summary>
    public static class ErrorMessages
    {
        public const string Validation = "Dữ liệu nhập vào không hợp lệ. Vui lòng kiểm tra lại.";
        public const string BlockchainUnavailable =
            "Hiện không thể kết nối tới mạng blockchain. Vui lòng thử lại sau ít phút.";
        public const string TransactionReverted =
            "Giao dịch không thể thực hiện trên blockchain. Vui lòng kiểm tra lại điều kiện và thử lại.";
        public const string Conflict =
            "Dữ liệu vừa được thay đổi bởi một thao tác khác. Vui lòng tải lại và thử lại.";
        public const string BadRequest = "Yêu cầu không hợp lệ. Vui lòng kiểm tra lại dữ liệu gửi lên.";
        public const string Internal = "Đã xảy ra lỗi không mong muốn. Vui lòng thử lại sau.";
    }
}
