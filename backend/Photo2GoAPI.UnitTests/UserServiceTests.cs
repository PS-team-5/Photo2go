using Microsoft.EntityFrameworkCore;
using Photo2GoAPI.Data;
using Photo2GoAPI.Model;
using Photo2GoAPI.Services;
using Xunit;

namespace Photo2GoAPI.UnitTests;

public class UserServiceTests
{
    [Fact]
    public void Login_ReturnsMatchingUserAfterSkippingOtherUsers()
    {
        using var db = CreateContext();
        var expected = NewUser();
        db.Users.AddRange(NewUser("other@example.com", "other"), expected);
        db.SaveChanges();

        var result = new UserService(db).Login(expected.Email, expected.Password);

        Assert.Same(expected, result);
    }

    [Theory]
    [InlineData("unknown@example.com", "test-password")]
    [InlineData("user@example.com", "wrong-password")]
    [InlineData("USER@example.com", "test-password")]
    [InlineData("user@example.com", "TEST-PASSWORD")]
    [InlineData("", "")]
    public void Login_ReturnsNullWhenCredentialsDoNotMatch(string email, string password)
    {
        using var db = CreateContext();
        db.Users.Add(NewUser());
        db.SaveChanges();

        Assert.Null(new UserService(db).Login(email, password));
    }

    [Fact]
    public void Login_ReturnsNullWhenThereAreNoUsers()
    {
        using var db = CreateContext();

        Assert.Null(new UserService(db).Login("user@example.com", "test-password"));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Register_PersistsUniqueUser(bool hasExistingUser)
    {
        using var db = CreateContext();
        if (hasExistingUser)
        {
            db.Users.Add(NewUser("other@example.com", "other"));
            db.SaveChanges();
        }

        var candidate = NewUser();
        var result = new UserService(db).Register(candidate);

        Assert.Same(candidate, result);
        Assert.True(candidate.Id > 0);
        var stored = db.Users.AsNoTracking().Single(user => user.Id == candidate.Id);
        Assert.Equal(candidate.Email, stored.Email);
        Assert.Equal(candidate.Username, stored.Username);
        Assert.Equal(candidate.Password, stored.Password);
        Assert.Equal(hasExistingUser ? 2 : 1, db.Users.Count());
    }

    [Theory]
    [InlineData("user@example.com", "different")]
    [InlineData("different@example.com", "user")]
    [InlineData("user@example.com", "user")]
    public void Register_RejectsDuplicateWithoutChangingStoredUser(string email, string username)
    {
        using var db = CreateContext();
        var existing = NewUser();
        db.Users.Add(existing);
        db.SaveChanges();
        var candidate = NewUser(email, username);
        candidate.Password = "different-password";

        Assert.Null(new UserService(db).Register(candidate));

        var stored = Assert.Single(db.Users.AsNoTracking());
        Assert.Equal(existing.Id, stored.Id);
        Assert.Equal("user@example.com", stored.Email);
        Assert.Equal("user", stored.Username);
        Assert.Equal("test-password", stored.Password);
        Assert.Equal(EntityState.Detached, db.Entry(candidate).State);
    }

    private static AppDbContext CreateContext() => new(
        new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options);

    private static User NewUser(string email = "user@example.com", string username = "user") =>
        new() { Email = email, Username = username, Password = "test-password" };
}
