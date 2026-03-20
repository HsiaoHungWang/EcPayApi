using EcPayApi.DTOs;
using EcPayApi.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace EcPayApi.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class EcPayController : ControllerBase
    {
        private readonly EcPayService _ecPayService;
        private readonly ILogger<EcPayController> _logger;

        public EcPayController(EcPayService ecPayService, ILogger<EcPayController> logger)
        {
            _ecPayService = ecPayService;
            _logger = logger;
        }

        /// <summary>
        /// 建立綠界訂單，回傳 HTML 自動送出表單
        /// </summary>
        [HttpPost("checkout")]
        public IActionResult Checkout([FromBody] EcPayOrderRequest request)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var (formFields, apiUrl) = _ecPayService.BuildOrder(request);

            // 回傳自動送出的 HTML 表單，由前端直接呈現
            var html = BuildAutoSubmitForm(apiUrl, formFields);
            return Content(html, "text/html");
        }

        /// <summary>
        /// 綠界後端回傳付款結果 (ReturnURL) - Server POST
        /// </summary>
        [HttpPost("return")]
        public IActionResult Return([FromForm] IFormCollection form)
        {
            var parameters = form.Keys.ToDictionary(k => k, k => form[k].ToString());

            if (!_ecPayService.VerifyCheckMacValue(parameters))
            {
                _logger.LogWarning("CheckMacValue 驗證失敗: {TradeNo}", form["MerchantTradeNo"]!);
                return Content("0|CheckMacValue Error");
            }

            var rtnCode = form["RtnCode"].ToString();
            var tradeNo = form["MerchantTradeNo"].ToString();

            _logger.LogInformation("收到付款通知 - 訂單: {TradeNo}, 結果: {RtnCode}", tradeNo, rtnCode);

            if (rtnCode == "1")
            {
                // TODO: 更新資料庫訂單狀態為已付款
            }

            // 必須回傳 1|OK 給綠界
            return Content("1|OK");
        }

        /// <summary>
        /// 消費者付款後前端導回 (OrderResultURL) - Client POST
        /// </summary>
        [HttpPost("result")]
        public IActionResult Result([FromForm] IFormCollection form)
        {
            var parameters = form.Keys.ToDictionary(k => k, k => form[k].ToString());

            if (!_ecPayService.VerifyCheckMacValue(parameters))
                return BadRequest(new { message = "CheckMacValue 驗證失敗" });

            var result = new EcPayReturnResult
            {
                MerchantTradeNo = form["MerchantTradeNo"].ToString(),
                TradeNo = form["TradeNo"].ToString(),
                RtnCode = form["RtnCode"].ToString(),
                RtnMsg = form["RtnMsg"].ToString(),
                PaymentType = form["PaymentType"].ToString(),
                TradeAmt = form["TradeAmt"].ToString(),
                PaymentDate = form["PaymentDate"].ToString(),
            };

            return Ok(result);
        }

        private static string BuildAutoSubmitForm(string apiUrl, Dictionary<string, string> fields)
        {
            var inputs = string.Join("\n", fields.Select(f =>
                $"""<input type="hidden" name="{f.Key}" value="{f.Value}" />"""));

            return $$"""
            <!DOCTYPE html>
            <html>
            <body>
                <p>正在轉導至綠界付款頁面，請稍候...</p>
                <form id="ecpayForm" method="POST" action="{{apiUrl}}">
                    {{inputs}}
                </form>
               <script>
                document.getElementById("ecpayForm").submit();
            </script>
            </body>
            </html>
            """;
        }
    }
}
