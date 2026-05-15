using Xunit;
using CleanArchWithCQRS.Application.Common.Interfaces;
using CleanArchWithCQRS.Application.Features.Users.Commands;
using CleanArchWithCQRS.Domain.Entities;
using FluentAssertions;
using Moq;
using System.Linq.Expressions;

namespace UnitTests.Application;

public class RegisterUserCommandHandlerTests
{
    private readonly Mock<IUnitOfWork>     _uow     = new();
    private readonly Mock<IPasswordHasher> _hasher  = new();
    private readonly Mock<IRepository<User>> _repo  = new();

    public RegisterUserCommandHandlerTests()
    {
        _uow.Setup(u => u.Users).Returns(_repo.Object);
        _hasher.Setup(h => h.Hash(It.IsAny<string>())).Returns("hashed_password");
    }

    [Fact]
    public async Task Handle_ValidCommand_CreatesUser()
    {
        // Arrange
        _repo.Setup(r => r.ExistsAsync(It.IsAny<Expression<Func<User, bool>>>(), default))
             .ReturnsAsync(false);
        _repo.Setup(r => r.AddAsync(It.IsAny<User>(), default))
             .Returns(Task.CompletedTask);
        _uow.Setup(u => u.SaveChangesAsync(default)).ReturnsAsync(1);

        var handler = new RegisterUserCommandHandler(_uow.Object, _hasher.Object);
        var cmd = new RegisterUserCommand("John", "Doe", "john@example.com", "Password1");

        // Act
        var result = await handler.Handle(cmd, default);

        // Assert
        result.Should().NotBeNull();
        result.Email.Should().Be("john@example.com");
        result.FullName.Should().Be("John Doe");
        result.UserId.Should().NotBeEmpty();
        _repo.Verify(r => r.AddAsync(It.IsAny<User>(), default), Times.Once);
    }
}

public class UserDomainTests
{
    [Fact]
    public void Create_ValidData_ReturnsSuccess()
    {
        var result = User.Create("Jane", "Doe", "jane@example.com", "hash");
        result.IsSuccess.Should().BeTrue();
        result.Value!.FullName.Should().Be("Jane Doe");
        result.Value.DomainEvents.Should().HaveCount(1);
    }

    [Fact]
    public void Create_InvalidEmail_ReturnsFailure()
    {
        var result = User.Create("Jane", "Doe", "not-an-email", "hash");
        result.IsFailure.Should().BeTrue();
    }

    [Fact]
    public void Create_EmptyFirstName_ReturnsFailure()
    {
        var result = User.Create("", "Doe", "jane@example.com", "hash");
        result.IsFailure.Should().BeTrue();
        result.Error.Should().Contain("First name");
    }

    [Fact]
    public void Deactivate_RaisesDomainEvent()
    {
        var user = User.Create("Jane", "Doe", "jane@example.com", "hash").Value!;
        user.ClearDomainEvents();

        user.Deactivate();

        user.IsActive.Should().BeFalse();
        user.DomainEvents.Should().HaveCount(1);
    }
}
