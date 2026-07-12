using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Xunit;
using Moq;
using Microsoft.Extensions.Logging;
using AllesApp.Services.Tools;

namespace AllesApp.UnitTests.Services.Tools
{
    public class ToolRunnerTests
    {
        [Fact]
        public async Task ExecuteAsync_NullRequest_ThrowsArgumentNullException()
        {
            // Arrange
            var loggerMock = new Mock<ILogger<ToolRunner>>();
            var runner = new ToolRunner(new List<IToolHandler>(), loggerMock.Object);

            // Act & Assert
            await Assert.ThrowsAsync<ArgumentNullException>(() => runner.ExecuteAsync(null!));
        }

        [Fact]
        public async Task ExecuteAsync_EmptyToolName_ReturnsFailedResult()
        {
            // Arrange
            var loggerMock = new Mock<ILogger<ToolRunner>>();
            var runner = new ToolRunner(new List<IToolHandler>(), loggerMock.Object);
            var request = new ToolCallRequest { Tool = "" };

            // Act
            var result = await runner.ExecuteAsync(request);

            // Assert
            Assert.False(result.Success);
            Assert.Equal("Tool name is required.", result.Output);
        }

        [Fact]
        public async Task ExecuteAsync_UnknownTool_ReturnsFailedResult()
        {
            // Arrange
            var loggerMock = new Mock<ILogger<ToolRunner>>();
            var runner = new ToolRunner(new List<IToolHandler>(), loggerMock.Object);
            var request = new ToolCallRequest { Tool = "unknown_tool" };

            // Act
            var result = await runner.ExecuteAsync(request);

            // Assert
            Assert.False(result.Success);
            Assert.Equal("Unknown tool: unknown_tool", result.Output);
        }

        [Fact]
        public async Task ExecuteAsync_KnownTool_ExecutesHandler()
        {
            // Arrange
            var loggerMock = new Mock<ILogger<ToolRunner>>();
            var handlerMock = new Mock<IToolHandler>();
            handlerMock.SetupGet(h => h.SupportedToolNames).Returns(new[] { "known_tool" } as IReadOnlyCollection<string>);
            handlerMock.Setup(h => h.ExecuteAsync(It.IsAny<ToolCallRequest>(), It.IsAny<CancellationToken>()))
                       .ReturnsAsync(new ToolResult { Success = true, Output = "ok" });

            var runner = new ToolRunner(new List<IToolHandler> { handlerMock.Object }, loggerMock.Object);
            var request = new ToolCallRequest { Tool = "known_tool" };

            // Act
            var result = await runner.ExecuteAsync(request);

            // Assert
            Assert.True(result.Success);
            Assert.Equal("ok", result.Output);
            handlerMock.Verify(h => h.ExecuteAsync(request, It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task ToolRunner_IgnoresDuplicateToolHandlers()
        {
            // Arrange
            var loggerMock = new Mock<ILogger<ToolRunner>>();

            var handler1Mock = new Mock<IToolHandler>();
            handler1Mock.SetupGet(h => h.SupportedToolNames).Returns(new[] { "duplicate_tool" } as IReadOnlyCollection<string>);

            var handler2Mock = new Mock<IToolHandler>();
            handler2Mock.SetupGet(h => h.SupportedToolNames).Returns(new[] { "duplicate_tool" } as IReadOnlyCollection<string>);

            // Act
            var runner = new ToolRunner(new List<IToolHandler> { handler1Mock.Object, handler2Mock.Object }, loggerMock.Object);

            // Verify only the first one is used
            var request = new ToolCallRequest { Tool = "duplicate_tool" };
            await runner.ExecuteAsync(request);

            handler1Mock.Verify(h => h.ExecuteAsync(request, It.IsAny<CancellationToken>()), Times.Once);
            handler2Mock.Verify(h => h.ExecuteAsync(request, It.IsAny<CancellationToken>()), Times.Never);
        }
    }
}