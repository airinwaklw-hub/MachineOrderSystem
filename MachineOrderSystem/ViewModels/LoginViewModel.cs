using System;
using System.IO;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json;
using MachineOrderSystem.DTO; // Убедись, что здесь лежит твой класс ServerResponse

namespace MachineOrderSystem.Services
{
    public class ServerClient
    {
        private readonly string _host = "127.0.0.1";
        private readonly int _port = 9999;

        /// <summary>
        /// Основной метод отправки запроса на сервер
        /// </summary>
        public async Task<string> SendRequestAsync(string action, object payload = null)
        {
            try
            {
                using var client = new TcpClient();
                await client.ConnectAsync(_host, _port);

                using var stream = client.GetStream();
                using var writer = new StreamWriter(stream, Encoding.UTF8) { AutoFlush = true };
                using var reader = new StreamReader(stream, Encoding.UTF8);

                var requestData = new
                {
                    Action = action,
                    Payload = payload
                };

                string jsonRequest = JsonConvert.SerializeObject(requestData);
                await writer.WriteLineAsync(jsonRequest);

                string jsonResponse = await reader.ReadLineAsync();
                return jsonResponse;
            }
            catch (SocketException ex)
            {
                throw new Exception($"Ошибка подключения к серверу: {ex.Message}");
            }
            catch (Exception ex)
            {
                throw new Exception($"Ошибка при обмене данными с сервером: {ex.Message}");
            }
        }

        /// <summary>
        /// Специальный метод авторизации, который ждет LoginViewModel
        /// </summary>
        public async Task<ServerResponse> LoginAsync(string login, string password)
        {
            var payload = new 
            { 
                Login = login, 
                Password = password 
            };

            // Отправляем запрос и получаем JSON-строку от сервера
            string jsonResponse = await SendRequestAsync("LOGIN", payload);

            if (string.IsNullOrEmpty(jsonResponse))
            {
                return new ServerResponse { Success = false, Message = "Пустой ответ от сервера" };
            }

            // Превращаем JSON-строку в объект ответа ServerResponse
            var response = JsonConvert.DeserializeObject<ServerResponse>(jsonResponse);
            return response ?? new ServerResponse { Success = false, Message = "Ошибка десериализации ответа" };
        }

        public async Task<string> SendCommandAsync(string action, object payload = null)
        {
            return await SendRequestAsync(action, payload);
        }

        public async Task<string> SendAsync(string action, object payload = null)
        {
            return await SendRequestAsync(action, payload);
        }
    }
}