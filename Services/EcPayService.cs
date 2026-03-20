using EcPayApi.DTOs;
using System.Security.Cryptography;
using System.Text;
using System.Web;

namespace EcPayApi.Services
{
    public class EcPayService
    {
        private readonly string _merchantID;
        private readonly string _hashKey;
        private readonly string _hashIV;
        private readonly string _returnURL;
        private readonly string _orderResultURL;
        private readonly string _clientBackURL;
        private readonly bool _isProduction;

        public string ApiUrl => _isProduction
            ? "https://payment.ecpay.com.tw/Cashier/AioCheckOut/V5"
            : "https://payment-stage.ecpay.com.tw/Cashier/AioCheckOut/V5";

        public EcPayService(IConfiguration config)
        {
            _merchantID = config["EcPay:MerchantID"]!;
            _hashKey = config["EcPay:HashKey"]!;
            _hashIV = config["EcPay:HashIV"]!;
            _returnURL = config["EcPay:ReturnURL"]!;
            _orderResultURL = config["EcPay:OrderResultURL"]!;
            _clientBackURL = config["EcPay:ClientBackURL"]!;
            _isProduction = bool.Parse(config["EcPay:IsProduction"] ?? "false");
        }

        private static string SHA256Encrypt(string originalString)
        {
            using var crypto = SHA256.Create();
            byte[] source = Encoding.Default.GetBytes(originalString);
            byte[] hash = crypto.ComputeHash(source);

            string result = string.Empty;
            for (int i = 0; i < hash.Length; i++)
                result += hash[i].ToString("X2");

            return result.ToUpper();
        }

        public string GenerateCheckMacValue(Dictionary<string, string> parameters)
        {
            var sorted = parameters
                .OrderBy(p => p.Key, StringComparer.OrdinalIgnoreCase)
                .ToList();

            var raw = $"HashKey={_hashKey}&" +
                      string.Join("&", sorted.Select(p => $"{p.Key}={p.Value}")) +
                      $"&HashIV={_hashIV}";

            var encoded = HttpUtility.UrlEncode(raw).ToLower();
            return SHA256Encrypt(encoded);
        }

        public bool VerifyCheckMacValue(Dictionary<string, string> parameters)
        {
            if (!parameters.TryGetValue("CheckMacValue", out var receivedMac))
                return false;

            var paramsWithoutMac = parameters
                .Where(p => p.Key != "CheckMacValue")
                .ToDictionary(p => p.Key, p => p.Value);

            var expected = GenerateCheckMacValue(paramsWithoutMac);
            return string.Equals(expected, receivedMac, StringComparison.OrdinalIgnoreCase);
        }

        public (Dictionary<string, string> formFields, string apiUrl) BuildOrder(EcPayOrderRequest request)
        {
            var parameters = new Dictionary<string, string>
        {
            { "MerchantID",        _merchantID },
            { "MerchantTradeNo",   request.MerchantTradeNo },
            { "MerchantTradeDate", DateTime.Now.ToString("yyyy/MM/dd HH:mm:ss") },
            { "PaymentType",       "aio" },
            { "TotalAmount",       request.TotalAmount.ToString() },
            { "TradeDesc",         request.TradeDesc },
            { "ItemName",          request.ItemName },
            { "ReturnURL",         _returnURL },
            { "OrderResultURL",    _orderResultURL },
            { "ClientBackURL",     _clientBackURL },
            { "ChoosePayment",     request.ChoosePayment },
            { "EncryptType",       "1" },
        };

            parameters["CheckMacValue"] = GenerateCheckMacValue(parameters);

            return (parameters, ApiUrl);
        }
    }
}
