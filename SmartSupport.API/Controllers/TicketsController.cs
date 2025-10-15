using Microsoft.AspNetCore.Mvc;
using SmartSupport.Core.Entities;
using SmartSupport.Core.Interfaces;
using System.Net.Sockets;

namespace SmartSupport.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class TicketsController : ControllerBase
{   
    private readonly ITicketService _ticketService;

    public TicketsController(ITicketService ticketService)
    {
        _ticketService = ticketService;
    }

    [HttpGet]
    public async Task<ActionResult<ApiResponse<List<Ticket>>>> GetTickets()
    {
        var tickets = await _ticketService.GetTicketsAsync();
        return Ok(new ApiResponse<List<Ticket>> { Success = true, Data = tickets });
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<ApiResponse<Ticket>>> GetTicket(string id)
    {
        var ticket = await _ticketService.GetTicketAsync(id);
        if (ticket == null)
            return NotFound(new ApiResponse<Ticket> { Success = false, Message = "Ticket not found" });

        return Ok(new ApiResponse<Ticket> { Success = true, Data = ticket });
    }

    [HttpPost]
    public async Task<ActionResult<ApiResponse<Ticket>>> CreateTicket([FromBody] CreateTicketRequest request)
    {
        var ticket = await _ticketService.CreateTicketAsync(request.Text);
        return Ok(new ApiResponse<Ticket> { Success = true, Data = ticket });
    }

    [HttpPost("{id}/messages")]
    public async Task<ActionResult<ApiResponse<Message>>> AddMessage(string id, [FromBody] AddMessageRequest request)
    {
        var message = await _ticketService.AddMessageAsync(id, request.Text, request.Type);
        return Ok(new ApiResponse<Message> { Success = true, Data = message });
    }

    [HttpGet("{id}/analyze")]
    public async Task<ActionResult<ApiResponse<AnalysisResult>>> AnalyzeTicket(string id)
    {
        try
        {
            var result = await _ticketService.AnalyzeTicketAsync(id);
            return Ok(new ApiResponse<AnalysisResult> { Success = true, Data = result });
        }
        catch (Exception ex)
        {
            return BadRequest(new ApiResponse<AnalysisResult>
            {
                Success = false,
                Message = ex.Message
            });
        }
    }
}

public class CreateTicketRequest
{
    public string Text { get; set; } = string.Empty;
}

public class AddMessageRequest
{
    public string Text { get; set; } = string.Empty;
    public string Type { get; set; } = "operator";
}