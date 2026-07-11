using System;
using System.Linq;
using System.Threading.Tasks;
using Xunit;
using AllesApp.Models;
using AllesApp.Services.Chat;

namespace AllesApp.UnitTests.Services.Chat
{
    public class ChatServiceTests
    {
        [Fact]
        public async Task SendMessageAsync_WithValidData_ReturnsMessageWithNewId()
        {
            // Arrange
            var chatService = new ChatService(null);
            var message = new ChatMessage
            {
                SenderId = Guid.NewGuid(),
                RecipientUserId = Guid.NewGuid(),
                Text = "Hello"
            };

            // Act
            var result = await chatService.SendMessageAsync(message, "recipient_key");

            // Assert
            Assert.NotEqual(Guid.Empty, result.Id);
            Assert.Equal("Hello", result.Text);

            // Check that it was saved inside local store when repo is null
            var allMessages = await chatService.GetAllAsync();
            Assert.Contains(allMessages, m => m.Id == result.Id);
        }

        [Fact]
        public async Task SendMessageAsync_MissingSender_ThrowsArgumentException()
        {
            // Arrange
            var chatService = new ChatService(null);
            var message = new ChatMessage
            {
                SenderId = Guid.Empty,
                RecipientUserId = Guid.NewGuid(),
                Text = "Hello"
            };

            // Act & Assert
            var exception = await Assert.ThrowsAsync<ArgumentException>(() => chatService.SendMessageAsync(message, "recipient_key"));
            Assert.Equal("SenderId fehlt.", exception.Message);
        }

        [Fact]
        public async Task SendMessageAsync_MissingRecipient_ThrowsArgumentException()
        {
            // Arrange
            var chatService = new ChatService(null);
            var message = new ChatMessage
            {
                SenderId = Guid.NewGuid(),
                RecipientUserId = Guid.Empty,
                Text = "Hello"
            };

            // Act & Assert
            var exception = await Assert.ThrowsAsync<ArgumentException>(() => chatService.SendMessageAsync(message, "recipient_key"));
            Assert.Equal("RecipientUserId fehlt.", exception.Message);
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData(null)]
        public async Task SendMessageAsync_MissingText_ThrowsArgumentException(string text)
        {
            // Arrange
            var chatService = new ChatService(null);
            var message = new ChatMessage
            {
                SenderId = Guid.NewGuid(),
                RecipientUserId = Guid.NewGuid(),
                Text = text
            };

            // Act & Assert
            var exception = await Assert.ThrowsAsync<ArgumentException>(() => chatService.SendMessageAsync(message, "recipient_key"));
            Assert.Equal("Text fehlt.", exception.Message);
        }

        [Fact]
        public async Task GetConversationAsync_FiltersAndOrdersConversation()
        {
            // Arrange
            var chatService = new ChatService(null);
            var userA = Guid.NewGuid();
            var userB = Guid.NewGuid();
            var otherUser = Guid.NewGuid();

            // Populate some mock data.
            await chatService.SendMessageAsync(new ChatMessage { SenderId = userA, RecipientUserId = userB, Text = "Hi User B", SentAt = DateTime.UtcNow.AddMinutes(-5) }, "recipient_key");
            await chatService.SendMessageAsync(new ChatMessage { SenderId = userB, RecipientUserId = userA, Text = "Hello User A", SentAt = DateTime.UtcNow.AddMinutes(-4) }, "recipient_key");
            await chatService.SendMessageAsync(new ChatMessage { SenderId = userB, RecipientUserId = otherUser, Text = "Not part of conversation", SentAt = DateTime.UtcNow }, "recipient_key");
            await chatService.SendMessageAsync(new ChatMessage { SenderId = userA, RecipientUserId = userB, Text = "How are you?", SentAt = DateTime.UtcNow.AddMinutes(-3) }, "recipient_key");

            // Act
            var conversation = (await chatService.GetConversationAsync(userA, userB)).ToList();

            // Assert
            Assert.Equal(3, conversation.Count);

            // Should be ordered by SentAt, so A->B, B->A, A->B
            Assert.Equal("Hi User B", conversation[0].Text);
            Assert.Equal("Hello User A", conversation[1].Text);
            Assert.Equal("How are you?", conversation[2].Text);
        }
    }
}