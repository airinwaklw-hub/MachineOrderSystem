using System.Security.Cryptography;
using System.Text;
using MachineOrderSystem.Data;
using MachineOrderSystem.DTO;

namespace MachineOrderSystem.Server.Services;

public class AuthService
{
    public ServerResponse Login(LoginRequest req)
    {
        using var db = new AppDbContext();
        string hash = Md5(req.Password);
        var user = db.Users.FirstOrDefault(u => u.Login == req.Login && u.PasswordHash == hash);
        if (user == null) return new ServerResponse { Success = false, Message = "Неверный логин или пароль" };
        return new ServerResponse { Success = true, Data = Newtonsoft.Json.JsonConvert.SerializeObject(user) };
    }

    public static string Md5(string input)
    {
        using var md5 = MD5.Create();
        return Convert.ToHexString(md5.ComputeHash(Encoding.UTF8.GetBytes(input))).ToLower();
    }
}