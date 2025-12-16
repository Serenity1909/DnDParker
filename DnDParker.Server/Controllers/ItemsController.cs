using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using DnDParker.Server.Data;
using DnDParker.Shared.Models;
using DnDParker.Server.Hubs;
using Microsoft.AspNetCore.SignalR;

namespace DnDParker.Server.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ItemsController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly IHubContext<GameHub> _hub;

    public ItemsController(AppDbContext context, IHubContext<GameHub> hub)
    {
        _context = context;
        _hub = hub;
    }

    [HttpGet]
    public async Task<IEnumerable<Item>> GetItems()
    {
        return await _context.Items.ToListAsync();
    }

    [HttpPost]
    public async Task<IActionResult> AddItem(Item item)
    {
        _context.Items.Add(item);
        await _context.SaveChangesAsync();

        // Envoi temps réel à tous les clients connectés
        await _hub.Clients.All.SendAsync("ItemAdded", item);

        return Ok(item);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateItem(int id, Item item)
    {
        var existing = await _context.Items.FindAsync(id);
        if (existing == null) return NotFound();

        existing.Name = item.Name;
        existing.Value = item.Value;

        await _context.SaveChangesAsync();
        await _hub.Clients.All.SendAsync("ItemUpdated", existing);

        return Ok(existing);
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteItem(int id)
    {
        var existing = await _context.Items.FindAsync(id);
        if (existing == null) return NotFound();

        _context.Items.Remove(existing);
        await _context.SaveChangesAsync();
        await _hub.Clients.All.SendAsync("ItemDeleted", id);

        return Ok(id);
    }
}
