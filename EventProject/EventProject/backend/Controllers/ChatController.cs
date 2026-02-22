using System.Security.Claims;
using EventProject.Backend.Data;
using EventProject.Backend.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EventProject.Backend.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class ChatController : ControllerBase
    {
        private readonly AppDbContext _context;

        public ChatController(AppDbContext context)
        {
            _context = context;
        }

        [HttpGet("{otherUserId}")]
        public async Task<ActionResult<IEnumerable<Message>>> GetMessages(int otherUserId)
        {
            var userIdStr = User.FindFirst(ClaimTypes.Name)?.Value;
            if (!int.TryParse(userIdStr, out int currentUserId)) return Unauthorized();

            // Fetch messages between current user and the specific other user
            var messages = await _context.Messages
                .Where(m => (m.SenderId == currentUserId && m.ReceiverId == otherUserId) ||
                            (m.SenderId == otherUserId && m.ReceiverId == currentUserId))
                .OrderBy(m => m.Timestamp)
                .ToListAsync();

            return messages;
        }
        
        // Get list of users I have chatted with (for sidebar)
        [HttpGet("conversations")]
        public async Task<ActionResult<IEnumerable<object>>> GetConversations()
        {
             var userIdStr = User.FindFirst(ClaimTypes.Name)?.Value;
             if (!int.TryParse(userIdStr, out int currentUserId)) return Unauthorized();
             
             // Find unique user IDs involved in chats with me
             var sentIds = await _context.Messages.Where(m => m.SenderId == currentUserId).Select(m => m.ReceiverId).Distinct().ToListAsync();
             var receivedIds = await _context.Messages.Where(m => m.ReceiverId == currentUserId).Select(m => m.SenderId).Distinct().ToListAsync();
             
             var allContactIds = sentIds.Union(receivedIds).ToList();
             
             var contacts = await _context.Users
                .Where(u => allContactIds.Contains(u.Id))
                .Select(u => new { u.Id, u.Name, u.Role, u.Email })
                .ToListAsync();
                
             return contacts;
        }

        [HttpPost]
        public async Task<ActionResult<Message>> SendMessage(Message message)
        {
            var userIdStr = User.FindFirst(ClaimTypes.Name)?.Value;
            if (!int.TryParse(userIdStr, out int senderId)) return Unauthorized();

            message.SenderId = senderId;
            message.Timestamp = DateTime.UtcNow;

            _context.Messages.Add(message);
            await _context.SaveChangesAsync();

            return Ok(message);
        }
    }
}
