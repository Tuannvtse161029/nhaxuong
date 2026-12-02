using Microsoft.AspNetCore.Mvc;
using Nhaxuong.SERVICE.DTOs;
using Nhaxuong.SERVICE.Services;

namespace Nhaxuong.API.CONTROLLER
{
    [ApiController]
    [Route("api/finance")]
    [Route("finance")]
    public class FinanceController : ControllerBase
    {
        private readonly IFinanceService _financeService;

        public FinanceController(IFinanceService financeService)
        {
            _financeService = financeService;
        }

        [HttpGet("overview")]
        public async Task<IActionResult> GetOverview([FromQuery] string? date, [FromQuery] string? month)
        {
            var targetDate = string.IsNullOrWhiteSpace(date)
                ? DateTime.UtcNow.AddHours(7).ToString("yyyy-MM-dd")
                : date;
            var res = await _financeService.GetOverviewAsync(targetDate, month);
            return Ok(res);
        }

        [HttpPut("ledger")]
        public async Task<IActionResult> UpdateLedger([FromBody] UpdateDailyLedgerRequest request)
        {
            var updated = await _financeService.UpdateDailyLedgerAsync(request);
            return Ok(updated);
        }

        [HttpPost("bills")]
        public async Task<IActionResult> CreateBill([FromBody] CreateFinanceBillRequest request)
        {
            try
            {
                var created = await _financeService.CreateBillAsync(request);
                return Ok(created);
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpPut("bills/{id:int}")]
        public async Task<IActionResult> UpdateBill(int id, [FromBody] UpdateFinanceBillRequest request)
        {
            try
            {
                var updated = await _financeService.UpdateBillAsync(id, request);
                return Ok(updated);
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpPost("bills/{id:int}/recover")]
        public async Task<IActionResult> RecoverBill(int id, [FromBody] RecoverBillRequest? request)
        {
            try
            {
                var updated = await _financeService.RecoverBillAsync(id, request);
                return Ok(updated);
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { message = ex.Message });
            }
        }

        [HttpPost("bills/{id:int}/discount-collect")]
        public async Task<IActionResult> CollectDiscount(int id, [FromBody] CollectDiscountRequest? request)
        {
            try
            {
                var updated = await _financeService.CollectDiscountAsync(id, request);
                return Ok(updated);
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { message = ex.Message });
            }
        }

        [HttpDelete("bills/{id:int}")]
        public async Task<IActionResult> DeleteBill(int id)
        {
            var ok = await _financeService.DeleteBillAsync(id);
            if (!ok) return NotFound(new { message = "Không tìm thấy bill" });
            return Ok(new { message = "Đã xóa bill" });
        }

        [HttpPost("other-expenses")]
        public async Task<IActionResult> CreateOtherExpense([FromBody] CreateOtherExpenseRequest request)
        {
            try
            {
                var created = await _financeService.CreateOtherExpenseAsync(request);
                return Ok(created);
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpPost("other-expenses/{id:int}/toggle-return")]
        public async Task<IActionResult> ToggleOtherExpenseReturn(int id)
        {
            try
            {
                var updated = await _financeService.ToggleOtherExpenseReturnAsync(id);
                return Ok(updated);
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { message = ex.Message });
            }
        }

        [HttpDelete("other-expenses/{id:int}")]
        public async Task<IActionResult> DeleteOtherExpense(int id)
        {
            var ok = await _financeService.DeleteOtherExpenseAsync(id);
            if (!ok) return NotFound(new { message = "Không tìm thấy khoản chi khác" });
            return Ok(new { message = "Đã xóa khoản chi khác" });
        }

        [HttpPost("channels")]
        public async Task<IActionResult> CreateChannel([FromBody] UpsertFinanceChannelRequest request)
        {
            var created = await _financeService.UpsertChannelAsync(null, request);
            return Ok(created);
        }

        [HttpPut("channels/{id:int}")]
        public async Task<IActionResult> UpdateChannel(int id, [FromBody] UpsertFinanceChannelRequest request)
        {
            var updated = await _financeService.UpsertChannelAsync(id, request);
            return Ok(updated);
        }

        [HttpDelete("channels/{id:int}")]
        public async Task<IActionResult> DeleteChannel(int id)
        {
            var ok = await _financeService.DeleteChannelAsync(id);
            if (!ok) return NotFound(new { message = "Không tìm thấy danh mục" });
            return Ok(new { message = "Đã xóa danh mục" });
        }

        [HttpPost("stores")]
        public async Task<IActionResult> CreateStore([FromBody] UpsertFinanceStoreRequest request)
        {
            var created = await _financeService.UpsertStoreAsync(null, request);
            return Ok(created);
        }

        [HttpPut("stores/{id:int}")]
        public async Task<IActionResult> UpdateStore(int id, [FromBody] UpsertFinanceStoreRequest request)
        {
            var updated = await _financeService.UpsertStoreAsync(id, request);
            return Ok(updated);
        }

        [HttpDelete("stores/{id:int}")]
        public async Task<IActionResult> DeleteStore(int id)
        {
            var ok = await _financeService.DeleteStoreAsync(id);
            if (!ok) return NotFound(new { message = "Không tìm thấy cửa hàng" });
            return Ok(new { message = "Đã xóa cửa hàng" });
        }
    }
}
