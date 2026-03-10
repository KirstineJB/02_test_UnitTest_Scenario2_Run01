using ConsoleApp.Models;
using ConsoleApp.Repositories;
using ConsoleApp.Services;
using Moq;

namespace ConsoleApp.Tests;

public class TodoServiceTests
{
    private readonly Mock<ITodoRepository> _mockRepo;
    private readonly TodoService _sut;

    public TodoServiceTests()
    {
        _mockRepo = new Mock<ITodoRepository>();
        _sut = new TodoService(_mockRepo.Object);
    }

    // AC3 – Path 1: todo does not exist in the repository
    [Fact]
    public async Task CompleteTodoAsync_TodoNotFound_ThrowsArgumentException()
    {
        var id = Guid.NewGuid();
        _mockRepo.Setup(r => r.GetByIdAsync(id)).ReturnsAsync((TodoItem?)null);

        await Assert.ThrowsAsync<ArgumentException>(() => _sut.CompleteTodoAsync(id));
    }

    // AC3 – Path 1: exception message must indicate the todo was not found
    [Fact]
    public async Task CompleteTodoAsync_TodoNotFound_ExceptionMessageIndicatesNotFound()
    {
        var id = Guid.NewGuid();
        _mockRepo.Setup(r => r.GetByIdAsync(id)).ReturnsAsync((TodoItem?)null);

        var ex = await Assert.ThrowsAsync<ArgumentException>(() => _sut.CompleteTodoAsync(id));

        Assert.Contains("ikke fundet", ex.Message);
    }

    // AC1 – Path 2: todo exists and is not yet completed → should return true
    [Fact]
    public async Task CompleteTodoAsync_TodoNotCompleted_ReturnsTrue()
    {
        var id = Guid.NewGuid();
        var todo = new TodoItem { Id = id, IsCompleted = false };
        _mockRepo.Setup(r => r.GetByIdAsync(id)).ReturnsAsync(todo);

        var result = await _sut.CompleteTodoAsync(id);

        Assert.True(result);
    }

    // AC1 – Path 2: todo exists and is not yet completed → IsCompleted must be set to true
    [Fact]
    public async Task CompleteTodoAsync_TodoNotCompleted_SetsIsCompletedToTrue()
    {
        var id = Guid.NewGuid();
        var todo = new TodoItem { Id = id, IsCompleted = false };
        _mockRepo.Setup(r => r.GetByIdAsync(id)).ReturnsAsync(todo);

        await _sut.CompleteTodoAsync(id);

        Assert.True(todo.IsCompleted);
    }

    // AC1 – Path 2: todo exists and is not yet completed → CompletedAt must be recorded as UtcNow
    [Fact]
    public async Task CompleteTodoAsync_TodoNotCompleted_SetsCompletedAtToUtcNow()
    {
        var id = Guid.NewGuid();
        var todo = new TodoItem { Id = id, IsCompleted = false };
        _mockRepo.Setup(r => r.GetByIdAsync(id)).ReturnsAsync(todo);
        var before = DateTime.UtcNow;

        await _sut.CompleteTodoAsync(id);

        var after = DateTime.UtcNow;
        Assert.NotNull(todo.CompletedAt);
        Assert.True(todo.CompletedAt >= before, "CompletedAt should not be earlier than the call start time");
        Assert.True(todo.CompletedAt <= after, "CompletedAt should not be later than the call end time");
    }

    // AC1 – Path 2: todo exists and is not yet completed → UpdateAsync must be called exactly once
    [Fact]
    public async Task CompleteTodoAsync_TodoNotCompleted_CallsUpdateAsyncOnce()
    {
        var id = Guid.NewGuid();
        var todo = new TodoItem { Id = id, IsCompleted = false };
        _mockRepo.Setup(r => r.GetByIdAsync(id)).ReturnsAsync(todo);

        await _sut.CompleteTodoAsync(id);

        _mockRepo.Verify(r => r.UpdateAsync(todo), Times.Once);
    }

    // AC2 – Path 3: todo already completed → should return false
    [Fact]
    public async Task CompleteTodoAsync_TodoAlreadyCompleted_ReturnsFalse()
    {
        var id = Guid.NewGuid();
        var todo = new TodoItem { Id = id, IsCompleted = true, CompletedAt = DateTime.UtcNow.AddHours(-1) };
        _mockRepo.Setup(r => r.GetByIdAsync(id)).ReturnsAsync(todo);

        var result = await _sut.CompleteTodoAsync(id);

        Assert.False(result);
    }

    // AC2 – Path 3: todo already completed → UpdateAsync must never be called
    [Fact]
    public async Task CompleteTodoAsync_TodoAlreadyCompleted_DoesNotCallUpdateAsync()
    {
        var id = Guid.NewGuid();
        var todo = new TodoItem { Id = id, IsCompleted = true, CompletedAt = DateTime.UtcNow.AddHours(-1) };
        _mockRepo.Setup(r => r.GetByIdAsync(id)).ReturnsAsync(todo);

        await _sut.CompleteTodoAsync(id);

        _mockRepo.Verify(r => r.UpdateAsync(It.IsAny<TodoItem>()), Times.Never);
    }
}
