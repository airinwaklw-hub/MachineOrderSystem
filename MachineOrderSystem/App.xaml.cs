using MachineOrderSystem.Client.Views;
using MachineOrderSystem.Data;
using MachineOrderSystem.DTO;
using MachineOrderSystem.Server.Services;
using MachineOrderSystem.Shared.Models;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;
using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using System.Windows;

namespace MachineOrderSystem
{
    public partial class App : Application
    {
        private void Application_Startup(object sender, StartupEventArgs e)
        {
            Task.Run(StartServer);
            System.Threading.Thread.Sleep(500);
            new LoginModul().Show(); // <-- Имя вашего окна входа
        }

        private void StartServer()
        {
            // Подбираем свободный порт: 9999, если занят — 10000, 10001 и т.д.
            // Это позволяет запускать несколько копий программы одновременно:
            // первая копия занимает 9999, вторая — следующий свободный порт,
            // и ошибка «разрешается только одно использование адреса сокета» не возникает.
            TcpListener? listener = null;
            for (int port = 9999; port <= 10009 && listener == null; port++)
            {
                try
                {
                    var candidate = new TcpListener(IPAddress.Loopback, port);
                    candidate.Start();
                    listener = candidate;
                }
                catch (SocketException)
                {
                    // Порт занят другой копией программы — пробуем следующий
                }
            }

            // Все порты заняты: работаем без TCP-слушателя. Интерфейс при этом
            // полностью работоспособен, так как клиент обращается к серверной
            // логике напрямую через ProcessRequest в этом же процессе.
            if (listener == null) return;

            try
            {
                var authService = new AuthService();
                while (true)
                {
                    var client = listener.AcceptTcpClient();
                    Task.Run(() => HandleClient(client, authService));
                }
            }
            catch (SocketException)
            {
                // Слушатель остановлен при закрытии программы — это не ошибка
            }
            catch (Exception ex)
            {
                Application.Current.Dispatcher.Invoke(() =>
                    MessageBox.Show("СЕРВЕР УПАЛ! Причина: " + ex.Message, "ОШИБКА СЕРВЕРА"));
            }
        }

        private void HandleClient(TcpClient client, AuthService authService)
        {
            using var stream = client.GetStream();
            using var ms = new MemoryStream();
            byte[] buffer = new byte[8192];
            int n;
            try
            {
                while ((n = stream.Read(buffer, 0, buffer.Length)) > 0)
                {
                    ms.Write(buffer, 0, n);
                }

                if (ms.Length == 0) return;

                var req = JsonConvert.DeserializeObject<ServerRequest>(Encoding.UTF8.GetString(ms.ToArray()));
                var resp = ProcessRequest(req, authService);

                byte[] data = Encoding.UTF8.GetBytes(JsonConvert.SerializeObject(resp));
                stream.Write(data, 0, data.Length);
            }
            catch (Exception ex)
            {
                try
                {
                    var errResp = new ServerResponse { Success = false, Message = "Ошибка сервера: " + ex.Message };
                    byte[] data = Encoding.UTF8.GetBytes(JsonConvert.SerializeObject(errResp));
                    stream.Write(data, 0, data.Length);
                }
                catch { }
            }
            finally { client.Close(); }
        }

        public ServerResponse ProcessRequest(ServerRequest request, AuthService authService)
        {
            try
            {
                using var db = new AppDbContext();
                switch (request.Command)
                {
                    case "LOGIN":
                        return authService.Login(JsonConvert.DeserializeObject<LoginRequest>(request.Data)!);

                    case "GET_PRODUCTS":
                        return new ServerResponse { Success = true, Data = JsonConvert.SerializeObject(db.Products.ToList()) };
                    case "GET_MATERIALS":
                        return new ServerResponse { Success = true, Data = JsonConvert.SerializeObject(db.Materials.ToList()) };
                    case "GET_PROCESSES":
                        return new ServerResponse { Success = true, Data = JsonConvert.SerializeObject(db.ProductionProcesses.ToList()) };
                    case "GET_ORDERS":
                        return new ServerResponse { Success = true, Data = JsonConvert.SerializeObject(db.ProductionOrders.Include(o => o.Product).ToList()) };
                    case "GET_USERS":
                        return new ServerResponse { Success = true, Data = JsonConvert.SerializeObject(db.Users.ToList()) };

                    case "ADD_PRODUCT":
                        db.Products.Add(JsonConvert.DeserializeObject<Product>(request.Data)!); db.SaveChanges(); return new ServerResponse { Success = true };
                    case "ADD_MATERIAL":
                        db.Materials.Add(JsonConvert.DeserializeObject<Material>(request.Data)!); db.SaveChanges(); return new ServerResponse { Success = true };
                    case "ADD_PROCESS":
                        db.ProductionProcesses.Add(JsonConvert.DeserializeObject<ProductionProcess>(request.Data)!); db.SaveChanges(); return new ServerResponse { Success = true };

                    case "UPDATE_USER":
                        var updUser = JsonConvert.DeserializeObject<User>(request.Data)!;
                        var existUser = db.Users.Find(updUser.Id);
                        if (existUser != null)
                        {
                            existUser.FirstName = updUser.FirstName;
                            existUser.LastName = updUser.LastName;
                            existUser.Role = updUser.Role;
                            db.SaveChanges();
                        }
                        return new ServerResponse { Success = true };

                    case "CREATE_ORDER":
                        var o = JsonConvert.DeserializeObject<ProductionOrder>(request.Data)!;
                        o.Product = null;

                        string newOrderNumber;
                        var rand = new Random();
                        do
                        {
                            newOrderNumber = $"ORD-{rand.Next(10000, 99999)}";
                        } while (db.ProductionOrders.Any(x => x.OrderNumber == newOrderNumber));

                        o.OrderNumber = newOrderNumber;
                        db.ProductionOrders.Add(o);
                        db.SaveChanges();
                        return new ServerResponse { Success = true };

                    case "UPDATE_ORDER_STATUS":
                        var uo = JsonConvert.DeserializeObject<ProductionOrder>(request.Data)!;
                        var eo = db.ProductionOrders.Find(uo.Id); if (eo != null) { eo.Status = uo.Status; db.SaveChanges(); }
                        return new ServerResponse { Success = true };

                    case "DELETE_ORDER":
                        if (string.IsNullOrWhiteSpace(request.Data)) return new ServerResponse { Success = false, Message = "Нет ID заказа" };
                        var doo = db.ProductionOrders.Find(JsonConvert.DeserializeObject<int>(request.Data));
                        if (doo != null) { db.ProductionOrders.Remove(doo); db.SaveChanges(); }
                        return new ServerResponse { Success = true };

                    case "GET_PRODUCT_BOM":
                        if (string.IsNullOrWhiteSpace(request.Data)) return new ServerResponse { Success = false, Message = "Нет ID продукта" };
                        int id = JsonConvert.DeserializeObject<int>(request.Data);
                        return new ServerResponse { Success = true, Data = JsonConvert.SerializeObject(db.ProductMaterials.Include(x => x.Material).Where(x => x.ProductId == id).ToList()) };

                    case "ADD_PRODUCT_MATERIAL":
                        db.ProductMaterials.Add(JsonConvert.DeserializeObject<ProductMaterial>(request.Data)!); db.SaveChanges(); return new ServerResponse { Success = true };

                    case "DELETE_PRODUCT_MATERIAL":
                        var pm = JsonConvert.DeserializeObject<ProductMaterial>(request.Data)!;
                        var exPm = db.ProductMaterials.Find(pm.Id); if (exPm != null) { db.ProductMaterials.Remove(exPm); db.SaveChanges(); }
                        return new ServerResponse { Success = true };

                    case "UPDATE_PRODUCT_MATERIAL":
                        var upm = JsonConvert.DeserializeObject<ProductMaterial>(request.Data)!;
                        var expm2 = db.ProductMaterials.Find(upm.Id);
                        if (expm2 != null) { expm2.Quantity = upm.Quantity; db.SaveChanges(); }
                        return new ServerResponse { Success = true };

                    case "GET_PRODUCT_PROCESSES":
                        if (string.IsNullOrWhiteSpace(request.Data)) return new ServerResponse { Success = false, Message = "Нет ID продукта" };
                        int prodId = JsonConvert.DeserializeObject<int>(request.Data);
                        return new ServerResponse { Success = true, Data = JsonConvert.SerializeObject(db.ProductProcesses.Include(x => x.Process).Where(x => x.ProductId == prodId).ToList()) };

                    case "ADD_PRODUCT_PROCESS":
                        var newPp = JsonConvert.DeserializeObject<ProductProcess>(request.Data)!;
                        db.ProductProcesses.Add(newPp); db.SaveChanges(); return new ServerResponse { Success = true };

                    case "DELETE_PRODUCT_PROCESS":
                        var delPp = JsonConvert.DeserializeObject<ProductProcess>(request.Data)!;
                        var exPp = db.ProductProcesses.Find(delPp.Id); if (exPp != null) { db.ProductProcesses.Remove(exPp); db.SaveChanges(); }
                        return new ServerResponse { Success = true };

                    case "GET_SETTINGS":
                        var currentSet = db.CompanySettings.FirstOrDefault();
                        if (currentSet == null)
                        {
                            currentSet = new CompanySettings { OverheadPercent = 15m, AdminPercent = 10m, CommercialPercent = 5m, RentCost = 50000m, UtilityCost = 15000m };
                            db.CompanySettings.Add(currentSet);
                            db.SaveChanges();
                        }
                        return new ServerResponse { Success = true, Data = JsonConvert.SerializeObject(currentSet) };

                    case "UPDATE_SETTINGS":
                        var newSet = JsonConvert.DeserializeObject<CompanySettings>(request.Data)!;
                        var oldSet = db.CompanySettings.FirstOrDefault();
                        if (oldSet != null)
                        {
                            oldSet.OverheadPercent = newSet.OverheadPercent;
                            oldSet.AdminPercent = newSet.AdminPercent;
                            oldSet.CommercialPercent = newSet.CommercialPercent;
                            oldSet.RentCost = newSet.RentCost;
                            oldSet.UtilityCost = newSet.UtilityCost;
                            db.SaveChanges();
                        }
                        return new ServerResponse { Success = true };

                    case "CALCULATE_COST":
                        if (string.IsNullOrWhiteSpace(request.Data)) return new ServerResponse { Success = false, Message = "Нет ID продукта" };
                        int calcProdId = JsonConvert.DeserializeObject<int>(request.Data);
                        var currentProduct = db.Products.Find(calcProdId);
                        if (currentProduct == null) return new ServerResponse { Success = false, Message = "Продукт не найден" };

                        var calcMats = db.ProductMaterials.Include(m => m.Material).Where(m => m.ProductId == calcProdId).ToList();
                        decimal calcMatCost = calcMats.Sum(m => m.Quantity * (m.Material != null ? (m.Material.Price ?? 0m) : 0m));

                        var calcProcs = db.ProductProcesses.Include(p => p.Process).Where(p => p.ProductId == calcProdId).ToList();
                        decimal calcProcCost = calcProcs.Sum(p => (p.Process != null ? (p.Process.StandardTime ?? 0m) * (p.Process.CostPerHour ?? 0m) : 0m));

                        var calcSet = db.CompanySettings.FirstOrDefault() ?? new CompanySettings { OverheadPercent = 15m, AdminPercent = 10m, CommercialPercent = 5m, RentCost = 150000m, UtilityCost = 45000m };

                        decimal directCost = calcMatCost + calcProcCost;
                        decimal overhead = directCost * ((calcSet.OverheadPercent ?? 15m) / 100m);
                        decimal prodCost = directCost + overhead;

                        decimal calcRentPerOrder = (calcSet.RentCost ?? 150000m) / 10m;
                        decimal calcUtilityPerOrder = (calcSet.UtilityCost ?? 45000m) / 10m;

                        decimal admin = (prodCost + calcRentPerOrder + calcUtilityPerOrder) * ((calcSet.AdminPercent ?? 10m) / 100m);
                        decimal comm = (prodCost + calcRentPerOrder + calcUtilityPerOrder) * ((calcSet.CommercialPercent ?? 5m) / 100m);

                        decimal currentFullCost = prodCost + calcRentPerOrder + calcUtilityPerOrder + admin + comm;

                        decimal histCost = currentProduct.HistoricalCost ?? 0m;
                        string priceAnalysis = "";
                        if (histCost > 0)
                        {
                            decimal diff = currentFullCost - histCost;
                            decimal percent = (diff / histCost) * 100m;
                            string status = diff > 0 ? "📈 Подорожание" : "📉 Экономия";
                            priceAnalysis = $"\n--- АНАЛИЗ ЦЕН (ПРОШЛЫЙ ГОД) ---\n" +
                                            $"Себестоимость в прошлом году: {histCost:F2} руб.\n" +
                                            $"Разница: {diff:F2} руб. ({percent:F1}%)\n" +
                                            $"Статус: {status}";
                        }

                        string calcMsg = $"--- ПРЯМЫЕ ЗАТРАТЫ ---\n" +
                                         $"Материалы: {calcMatCost:F2} руб.\n" +
                                         $"Процессы (труд): {calcProcCost:F2} руб.\n" +
                                         $"Итого прямые: {directCost:F2} руб.\n\n" +
                                         $"--- ПРОИЗВОДСТВЕННАЯ СЕБЕСТОИМОСТЬ ---\n" +
                                         $"Общепроизводственные ({calcSet.OverheadPercent ?? 15m}%): {overhead:F2} руб.\n" +
                                         $"Аренда (доля): {calcRentPerOrder:F2} руб.\n" +
                                         $"ЖКХ (доля): {calcUtilityPerOrder:F2} руб.\n" +
                                         $"Производственная: {prodCost + calcRentPerOrder + calcUtilityPerOrder:F2} руб.\n\n" +
                                         $"--- ПОЛНАЯ СЕБЕСТОИМОСТЬ ---\n" +
                                         $"Общехозяйственные ({calcSet.AdminPercent ?? 10m}%): {admin:F2} руб.\n" +
                                         $"Коммерческие ({calcSet.CommercialPercent ?? 5m}%): {comm:F2} руб.\n" +
                                         $"**ИТОГО ПОЛНАЯ: {currentFullCost:F2} руб.**\n" +
                                         priceAnalysis;

                        return new ServerResponse { Success = true, Message = calcMsg };

                    case "GET_FULL_COST_ANALYSIS":
                        if (string.IsNullOrWhiteSpace(request.Data)) return new ServerResponse { Success = false, Message = "Нет ID заказа" };
                        int orderId = JsonConvert.DeserializeObject<int>(request.Data);
                        var order = db.ProductionOrders.Include(o => o.Product).FirstOrDefault(o => o.Id == orderId);
                        if (order == null) return new ServerResponse { Success = false, Message = "Заказ не найден" };

                        var set = db.CompanySettings.FirstOrDefault() ?? new CompanySettings { OverheadPercent = 15m, AdminPercent = 10m, CommercialPercent = 5m, RentCost = 150000m, UtilityCost = 45000m };

                        var mats = db.ProductMaterials.Include(m => m.Material).Where(m => m.ProductId == order.ProductId).ToList();
                        decimal planMat = mats.Sum(m => m.Quantity * (m.Material != null ? (m.Material.Price ?? 0m) : 0m)) * order.Quantity;

                        var procs = db.ProductProcesses.Include(p => p.Process).Where(p => p.ProductId == order.ProductId).ToList();
                        decimal planLab = procs.Sum(p => (p.Process != null ? (p.Process.StandardTime ?? 0m) * (p.Process.CostPerHour ?? 0m) : 0m)) * order.Quantity;

                        decimal planOver = (planMat + planLab) * ((set.OverheadPercent ?? 15m) / 100m);
                        decimal rentPerOrder2 = (set.RentCost ?? 150000m) / 10m;
                        decimal utilityPerOrder2 = (set.UtilityCost ?? 45000m) / 10m;

                        decimal productionCost = planMat + planLab + planOver + rentPerOrder2 + utilityPerOrder2;
                        decimal planAdmin = productionCost * ((set.AdminPercent ?? 10m) / 100m);
                        decimal planComm = productionCost * ((set.CommercialPercent ?? 5m) / 100m);
                        decimal planTotal = productionCost + planAdmin + planComm;

                        decimal revenue = planTotal * 1.2m;
                        decimal margin = revenue - planTotal;

                        decimal histPerUnit = order.Product != null ? (order.Product.HistoricalCost ?? 0m) : 0m;
                        decimal totalHistCost = histPerUnit * order.Quantity;
                        decimal costDiff = planTotal - totalHistCost;
                        decimal diffPercent = totalHistCost > 0 ? (costDiff / totalHistCost) * 100m : 0m;

                        decimal productPlanned = (order.Product?.PlannedCost ?? 0m) * order.Quantity;

                        decimal factTotal = db.ActualCosts.Where(a => a.ProductionOrderId == order.Id).Sum(a => a.Amount);
                        if (factTotal == 0) factTotal = planTotal;

                        var result = new CostAnalysisResult
                        {
                            OrderNumber = order.OrderNumber ?? "Б/Н",
                            ProductName = order.Product != null ? order.Product.Name : "Неизвестно",
                            Quantity = order.Quantity,
                            TotalPlan = planTotal,
                            TotalFact = factTotal,
                            TotalDeviation = factTotal - planTotal,
                            TotalRevenue = revenue,
                            TotalMargin = margin,
                            HistoricalCost = totalHistCost,
                            CostDifference = costDiff,
                            DifferencePercent = diffPercent,
                            ProductPlannedCost = productPlanned,
                            Items = new System.Collections.Generic.List<CostAnalysisItem> {
                                new() { Name = "Сырье и материалы", PlanAmount = planMat, FactAmount = planMat },
                                new() { Name = "Зарплата рабочим", PlanAmount = planLab, FactAmount = planLab },
                                new() { Name = "Общепроизводственные", PlanAmount = planOver, FactAmount = planOver },
                                new() { Name = "Арендная плата", PlanAmount = rentPerOrder2, FactAmount = rentPerOrder2 },
                                new() { Name = "Коммунальные услуги", PlanAmount = utilityPerOrder2, FactAmount = utilityPerOrder2 },
                                new() { Name = "Общехозяйственные", PlanAmount = planAdmin, FactAmount = planAdmin },
                                new() { Name = "Коммерческие", PlanAmount = planComm, FactAmount = planComm }
                            }
                        };
                        return new ServerResponse { Success = true, Data = JsonConvert.SerializeObject(result) };

                    default:
                        return new ServerResponse { Success = false, Message = "Неизвестная команда: " + request.Command };
                }
            }
            catch (Exception ex)
            {
                return new ServerResponse { Success = false, Message = "Ошибка: " + ex.Message };
            }
        }
    }
}