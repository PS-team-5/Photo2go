using Photo2GoAPI.Data;
using Photo2GoAPI.Model;

namespace Photo2GoAPI.Services;

public class UserService
{
    private readonly AppDbContext _db;

    public UserService(AppDbContext db)
    {
        _db = db;
    }

    public User? Login(string email, string password)
    {
        return _db.Users.AsEnumerable()
            .FirstOrDefault(user => user.Email == email && user.Password == password);
    }

    public User? Register(User newUser)
    {
        if (_db.Users.AsEnumerable().Any(user =>
                user.Email == newUser.Email || user.Username == newUser.Username))
        {
            return null;
        }

        _db.Users.Add(newUser);
        _db.SaveChanges();

        return newUser;
    }
}
