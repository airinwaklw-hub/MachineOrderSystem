using Newtonsoft.Json;
using System.Xml;
using System.IO; 

namespace MachineOrderSystem.Server;

public class ServerConfig
{
    public string Host { get; set; } = "127.0.0.1";
    public int Port { get; set; } = 8888;

    public static ServerConfig Load(string path)
    {
        if (!File.Exists(path))
        {
            var cfg = new ServerConfig();
            File.WriteAllText(path, JsonConvert.SerializeObject(cfg, (Newtonsoft.Json.Formatting)System.Xml.Formatting.Indented));
            return cfg;
        }
        return JsonConvert.DeserializeObject<ServerConfig>(File.ReadAllText(path))!;
    }
}