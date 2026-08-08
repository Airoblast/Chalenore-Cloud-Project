using HeroHubRest.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SharedModels.DTO.GoodsCategories;
using SharedModels.DTO;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace HeroHubRest.Controllers
{
    [Route("GoodsCategory")]
    [Route("api/[controller]")]
    [ApiController]
    public class GoodsCategoryController : ControllerBase
    {
        private readonly IGoodsCategoryInterface _goodsCategoryService;

        public GoodsCategoryController(IGoodsCategoryInterface goodsCategoryService)
        {
            _goodsCategoryService = goodsCategoryService;
        }

        [HttpGet]
        [ProducesResponseType(typeof(ServiceResponse<List<GoodsCategoryDto>>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetCategories()
        {
            var result = await _goodsCategoryService.GetGoodsCategoriesAsync();
            return Ok(result);
        }

        [HttpGet("{id:int}")]
        [ProducesResponseType(typeof(ServiceResponse<GoodsCategoryDto>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetCategoryById(int id)
        {
            var result = await _goodsCategoryService.GetGoodsCategoryByIdAsync(id);
            if (!result.Success) return NotFound(result);
            return Ok(result);
        }

        [HttpPost]
        [ProducesResponseType(typeof(ServiceResponse<GoodsCategoryDto>), StatusCodes.Status200OK)]
        public async Task<IActionResult> CreateCategory([FromBody] CreateGoodsCategoryDto dto)
        {
            var result = await _goodsCategoryService.CreateGoodsCategoryAsync(dto);
            return Ok(result);
        }

        [HttpPut("{id:int}")]
        [ProducesResponseType(typeof(ServiceResponse<GoodsCategoryDto>), StatusCodes.Status200OK)]
        public async Task<IActionResult> UpdateCategory(int id, [FromBody] CreateGoodsCategoryDto dto)
        {
            var result = await _goodsCategoryService.UpdateGoodsCategoryAsync(id, dto);
            return Ok(result);
        }

        [HttpDelete("{id:int}")]
        [ProducesResponseType(typeof(ServiceResponse<bool>), StatusCodes.Status200OK)]
        public async Task<IActionResult> DeleteCategory(int id)
        {
            var result = await _goodsCategoryService.DeleteGoodsCategoryAsync(id);
            return Ok(result);
        }

        [HttpGet("profiles")]
        [ProducesResponseType(typeof(ServiceResponse<List<InterestRateProfileDto>>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetProfiles()
        {
            var result = await _goodsCategoryService.GetInterestRateProfilesAsync();
            return Ok(result);
        }

        [HttpPost("profiles")]
        [ProducesResponseType(typeof(ServiceResponse<InterestRateProfileDto>), StatusCodes.Status200OK)]
        public async Task<IActionResult> CreateProfile([FromBody] InterestRateProfileDto dto)
        {
            var result = await _goodsCategoryService.CreateInterestRateProfileAsync(dto);
            return Ok(result);
        }

        [HttpPut("profiles/{id:int}")]
        [ProducesResponseType(typeof(ServiceResponse<InterestRateProfileDto>), StatusCodes.Status200OK)]
        public async Task<IActionResult> UpdateProfile(int id, [FromBody] InterestRateProfileDto dto)
        {
            var result = await _goodsCategoryService.UpdateInterestRateProfileAsync(id, dto);
            return Ok(result);
        }

        [HttpGet("sources")]
        [ProducesResponseType(typeof(ServiceResponse<List<ApplicationSourceDto>>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetSources()
        {
            var result = await _goodsCategoryService.GetApplicationSourcesAsync();
            return Ok(result);
        }

        [HttpGet("resolve")]
        [ProducesResponseType(typeof(ServiceResponse<GoodsCategoryDto>), StatusCodes.Status200OK)]
        public async Task<IActionResult> ResolveCategory([FromQuery] string dlrCode = null, [FromQuery] string branchId = null, [FromQuery] string partnerOrgId = null, [FromQuery] string userId = null, [FromQuery] string appSource = null)
        {
            var result = await _goodsCategoryService.ResolveGoodsCategoryAsync(dlrCode, branchId, partnerOrgId, userId, appSource);
            return Ok(result);
        }

        [HttpGet("reports/performance")]
        [ProducesResponseType(typeof(ServiceResponse<List<GoodsCategoryPerformanceReportDto>>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetPerformanceReport([FromQuery] DateTime? startDate = null, [FromQuery] DateTime? endDate = null)
        {
            var result = await _goodsCategoryService.GetGoodsCategoryPerformanceReportAsync(startDate, endDate);
            return Ok(result);
        }

        [HttpGet("reports/export-excel")]
        [AllowAnonymous]
        public async Task<IActionResult> ExportPerformanceReportExcel([FromQuery] DateTime? startDate = null, [FromQuery] DateTime? endDate = null)
        {
            var excelBytes = await _goodsCategoryService.ExportPerformanceReportExcelAsync(startDate, endDate);
            string fileName = $"GoodsCategory_Performance_Report_{DateTime.Now:yyyyMMdd_HHmm}.xlsx";
            return File(excelBytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
        }
    }
}
