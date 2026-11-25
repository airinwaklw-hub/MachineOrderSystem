using System;
using System.Threading.Tasks;
using Newtonsoft.Json;
using MachineOrderSystem.DTO;
using MachineOrderSystem.Shared.Models;
using System.Windows;

namespace MachineOrderSystem.Client.Services
{
    public class ServerClient
    {
        public async Task<ServerResponse> SendAsync(ServerRequest request)
        {
            try
            {
                // Небольшая задержка, чтобы интерфейс не зависал
                await Task.Delay(50);

                // Находим наше приложение и вызываем серверный метод напрямую (без портов!)
                if (Application.Current is App app)
                {
                    var authService = new MachineOrderSystem.Server.Services.AuthService();
                    return app.ProcessRequest(request, authService);
                }

                return new ServerResponse { Success = false, Message = "Приложение не запущено" };
            }
            catch (Exception ex)
            {
                return new ServerResponse { Success = false, Message = "Ошибка: " + ex.Message };
            }
        }

        public async Task<LoginResponse> LoginAsync(string login, string password)
        {
            var req = new ServerRequest
            {
                Command = "LOGIN",
                Data = JsonConvert.SerializeObject(new LoginRequest { Login = login, Password = password })
            };

            var resp = await SendAsync(req);
            if (resp == null || !resp.Success)
                return new LoginResponse { Success = false, Message = resp?.Message ?? "Ошибка сервера" };

            return new LoginResponse { Success = true, User = JsonConvert.DeserializeObject<User>(resp.Data) };
        }

        public async Task<string> SendCommandAsync(string command, object? data = null)
        {
            var req = new ServerRequest
            {
                Command = command,
                Data = data != null ? JsonConvert.SerializeObject(data) : ""
            };

            var resp = await SendAsync(req);
            if (resp == null) throw new Exception("Сервер не ответил.");
            if (!resp.Success) throw new Exception(resp.Message);
            return resp.Data;
        }
    }
}