using Application.Features.Campaigns.Queries.GetCategories;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers
{
    [Route("api/categories")]
    [ApiController]
    public class CategoriesController(ISender sender) : ControllerBase
    {
        private readonly ISender _sender = sender;

        /// <summary>The 5 fixed categories with their live campaign counts. [offchain, 1a]</summary>
        [HttpGet]
        public async Task<IActionResult> GetCategories(CancellationToken ct)
        {
            var result = await _sender.Send(new GetCategoriesQuery(), ct);
            return Ok(result);
        }
    }
}
