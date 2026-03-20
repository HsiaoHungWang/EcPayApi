namespace EcPayApi.DTOs
{
    public class EcPayOrder
    {
    }

    public class EcPayOrderRequest
    {
        public string MerchantTradeNo { get; set; } = string.Empty;
        public int TotalAmount { get; set; }
        public string TradeDesc { get; set; } = string.Empty;
        public string ItemName { get; set; } = string.Empty;
        public string ChoosePayment { get; set; } = "ALL";
    }

    public class EcPayReturnResult
    {
        public string MerchantID { get; set; } = string.Empty;
        public string MerchantTradeNo { get; set; } = string.Empty;
        public string TradeNo { get; set; } = string.Empty;
        public string RtnCode { get; set; } = string.Empty;
        public string RtnMsg { get; set; } = string.Empty;
        public string PaymentType { get; set; } = string.Empty;
        public string TradeAmt { get; set; } = string.Empty;
        public string PaymentDate { get; set; } = string.Empty;
        public string CheckMacValue { get; set; } = string.Empty;
    }
}
