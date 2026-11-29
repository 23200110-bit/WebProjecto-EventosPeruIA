using EventosPeruIA.CORE.Core.DTOs.CheckIn;
using EventosPeruIA.CORE.Core.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventosPeruIA.API.Controllers;

[ApiController]
[Route("api/tickets")]
[Authorize]
public class CheckInController : ControllerBase
{
	private readonly ICheckInService _checkInService;

	public CheckInController(ICheckInService checkInService)
	{
		_checkInService = checkInService;
	}

	// POST: /api/tickets/validate-qr (US-012)
	[HttpPost("validate-qr")]
	public async Task<IActionResult> ValidateQr([FromBody] ValidateCheckInRequestDTO request, CancellationToken ct)
	{
		if (string.IsNullOrWhiteSpace(request.CodigoTicket))
		{
			return BadRequest(new { success = false, message = "El código o UUID de la entrada es obligatorio." });
		}

		// Extrae el ID del validador de los claims autenticados (claim "UserId")
		var userIdClaim = User.FindFirst("UserId")?.Value;
		if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out int validadoPorId))
		{
			return Unauthorized(new { success = false, message = "No se pudo obtener la identidad del validador desde los claims." });
		}

		var isAdmin = User.IsInRole("Admin");
		var result = await _checkInService.ValidateTicketAsync(request, validadoPorId, isAdmin, ct);

		if (!result.Success)
		{
			if (result.Message.Contains("no existe"))
			{
				return NotFound(result);
			}

			return BadRequest(result);
		}

		return Ok(result);
	}
}