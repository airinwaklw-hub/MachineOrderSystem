using System.Net;
using System.Net.Sockets;
using System.Text;
using Newtonsoft.Json;
using MachineOrderSystem.DTO;
using MachineOrderSystem.Server.Services;

namespace MachineOrderSystem.Server
{
    internal class Program
    {
        private static async Task Main(string[] args)
        {
            var config = ServerConfig.Load("server.config.json");
            var listener = new TcpListener(IPAddress.Parse(config.Host), config.Port);
            listener.Start();
            Console.WriteLine($"Сервер запущен на {config.Host}:{config.Port}");

            var authService = new AuthService();

            while (true)
            {
                var client = await listener.AcceptTcpClientAsync();
                _ = Task.Run(() => HandleClientAsync(client, authService));
            }
        }

        private static async Task HandleClientAsync(TcpClient client, AuthService authService)
        {
            using var stream = client.GetStream();
            var buffer = new byte[8192];

            try
            {
                int bytesRead = await stream.ReadAsync(buffer, 0, buffer.Length);
                if (bytesRead == 0) return;

                string json = Encoding.UTF8.GetString(buffer, 0, bytesRead);

                var request = JsonConvert.DeserializeObject<ServerRequest>(json);
                ServerResponse response;

                switch (request?.Command)
                {
                    case "LOGIN":
                        var loginReq = JsonConvert.DeserializeObject<LoginRequest>(request.Data)!;
                        response = authService.Login(loginReq);
                        break;
                    default:
                        response = new ServerResponse { Success = false, Message = "Неизвестная команда" };
                        break;
                }

                string respJson = JsonConvert.SerializeObject(response);
                byte[] data = Encoding.UTF8.GetBytes(respJson);
                await stream.WriteAsync(data, 0, data.Length);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[Ошибка сервера] {ex.Message}");
            }
            finally
            {
                client.Close();
            }
        }
    }
}