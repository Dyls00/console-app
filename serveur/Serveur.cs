using System.Net;
using System.Net.Sockets;
using System.Text;
using MongoDB.Driver;
using MongoDB.Bson;
using System.Diagnostics;

namespace App.serveur
{
    public class Serveur
    {
        public List<ClientInfo> clients = new List<ClientInfo>();
        public bool isRunning = false;
        public TcpListener Listener;
        //public string MongoUri = "mongodb://localhost:27017";
        string dbsename = "service";
        public string collectionname = "message";
        List<string> users = new List<string>();
        public string clientId;

        public Dbase databse;
        // Initialiser la base de données
        Dbase Dabase = new Dbase("mongodb://localhost:27017");


        public void Main()
        {
            try
            {
                // Créer un serveur TCP
                Listener = new TcpListener(IPAddress.Any, 9000);
                Listener.Start();
                isRunning = true;
                Console.WriteLine("Serveur en attente de connexion...");

                Console.WriteLine("Connexion à la base de données MongoDB ...");

                while (isRunning)
                {

                    TcpClient client = Listener.AcceptTcpClient();

                    ClientInfo clientInfo = new ClientInfo { Client = client, Username = null };
                    clients.Add(clientInfo);

                    Thread clientThread = new Thread(() => HandleClient(clientInfo));
                    clientThread.Start();
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("Erreur serveur : " + ex.Message);
            }
            finally
            {
                Listener.Stop();
            }

        }

        public void SendToClient(ClientInfo targetClient, string message)
        {
            try
            {
                var stream = targetClient.Client.GetStream();
                byte[] data = Encoding.UTF8.GetBytes(message);
                stream.Write(data, 0, data.Length);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Erreur en envoyant à {targetClient.Username} : {ex.Message}");
            }
        }

        public void HandleClient(ClientInfo clientInfo)
        {
            TcpClient client = clientInfo.Client;
            NetworkStream stream = client.GetStream();
            byte[] buffer = new byte[1024];
            int bytesRead;

            // Générer un ID unique pour ce client et l’enregistrer
            clientInfo.ClientId = BitConverter.ToString(Guid.NewGuid().ToByteArray())
                                  .Replace("-", "")
                                  .Substring(0, 6);

            try
            {
                while (client.Connected)
                {
                    bytesRead = stream.Read(buffer, 0, buffer.Length);
                    if (bytesRead == 0) break; // déconnexion

                    string msg = Encoding.UTF8.GetString(buffer, 0, bytesRead).Trim();

                    // Premier message : pseudo
                    if (string.IsNullOrEmpty(clientInfo.Username))
                    {
                        clientInfo.Username = msg;
                        Console.WriteLine($"{clientInfo.Username} ({clientInfo.ClientId}) s'est connecté");

                        Broadcast(clientInfo, $"{clientInfo.Username} a rejoint le chat !");
                        SendToClient(clientInfo, $"Bienvenue {clientInfo.Username} ({clientInfo.ClientId}) !");
                    }
                    else
                    {
                        // Vérifie si c'est un message privé
                        if (msg.StartsWith("/msg"))
                        {
                            // Format attendu : /msg Username contenu
                            var parts = msg.Split(' ', 3);
                            if (parts.Length >= 3)
                            {
                                string targetUsername = parts[1];
                                string privateMsg = parts[2];

                                var target = clients.FirstOrDefault(c => c.Username == targetUsername);
                                if (target != null)
                                {
                                    SendToClient(target, $"[Privé de {clientInfo.Username}] {privateMsg}");
                                    SendToClient(clientInfo, $"[Privé à {target.Username}] {privateMsg}");
                                }
                                else
                                {
                                    SendToClient(clientInfo, $" L’utilisateur {targetUsername} n’existe pas ou n’est pas connecté.");
                                }
                            }
                            else
                            {
                                SendToClient(clientInfo, " Format incorrect. Utilise : /msg Username message");
                            }
                        }
                        else
                        {
                            // Sinon → broadcast normal
                            Console.WriteLine($"{clientInfo.Username} ({clientInfo.ClientId}) : {msg}");

                            Broadcast(clientInfo, $"{clientInfo.Username} ({clientInfo.ClientId}) : {msg}");

                            // Sauvegarde dans MongoDB
                            Dabase.addMesssage(dbsename, collectionname, clientInfo.Username, clientInfo.ClientId, msg);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("Erreur avec un client : " + ex.Message);
            }
            finally
            {
                client.Close();
                clients.Remove(clientInfo);
                Console.WriteLine($"Client {clientInfo.Username} ({clientInfo.ClientId}) s'est déconnecté. Total : {clients.Count}");

                Broadcast(clientInfo, $"{clientInfo.Username} ({clientInfo.ClientId}) a quitté le chat.");
            }
        }


        // 🔹 Envoie un message à tous les clients sauf l'expéditeur
        private void Broadcast(ClientInfo sender, string message)
        {
            byte[] data = Encoding.UTF8.GetBytes(message);

            foreach (var c in clients)
            {
                if (c != sender) // ne pas renvoyer au même utilisateur
                {
                    try
                    {
                        NetworkStream ns = c.Client.GetStream();
                        ns.Write(data, 0, data.Length);
                    }
                    catch
                    {
                        // en cas de problème (client déconnecté)
                    }
                }
            }
        }
    }

    public class ClientInfo
    {
        public TcpClient Client { get; set; }
        public string Username { get; set; }
        public string ClientId { get; set; }
    }

    public class Dbase
    {
        public readonly MongoClient _client;

        public Dbase(string MongoUri)
        {
            _client = new MongoClient(MongoUri);
        }

        public IMongoCollection<BsonDocument> Getcollection(string dbname, string collection)
        {
            var db = _client.GetDatabase(dbname);
            return db.GetCollection<BsonDocument>(collection);
        }

        public void addMesssage(string dbname, string collection, string user, string userId, string message)
        {
            try
            {
                var coll = Getcollection(dbname, collection);
                var doc = new BsonDocument
            {
                { "username", user },
                { "userId", userId },
                { "message", message },
                { "timestamp", DateTime.UtcNow }
            };
                coll.InsertOne(doc);
            }
            catch (Exception ex)
            {
                Console.WriteLine("Erreur base de données : " + ex.Message);
            }
        }
        
    }

}
