using System;
using System.IO;
using System.Net.Sockets;
using System.Text;
using System.Threading;

namespace App.Client
{
    public class Client
    {
        public void Main(string ipAdress)
        {
            try
            {
                Console.Write("Entrez votre pseudo : ");
                string pseudo = Console.ReadLine() ?? "";

                if (string.IsNullOrWhiteSpace(pseudo))
                {
                    Console.WriteLine("Le pseudo ne peut pas être vide.");
                    return;
                }

                Console.WriteLine("Connexion au serveur...");
                TcpClient tcpclnt = new TcpClient(ipAdress, 9000);
                NetworkStream strm = tcpclnt.GetStream();

                // Envoyer le pseudo
                byte[] data = Encoding.UTF8.GetBytes(pseudo);
                strm.Write(data, 0, data.Length);
                Console.WriteLine("Connecté au serveur !");

                //Thread d'écoute des messages entrants
                Thread listener = new Thread(() =>
                {
                    try
                    {
                        while (true)
                        {
                            byte[] buffer = new byte[1024];
                            int k = strm.Read(buffer, 0, buffer.Length);
                            if (k == 0) break; // déconnexion
                            string response = Encoding.UTF8.GetString(buffer, 0, k);
                            Console.WriteLine("\n" + response);
                            Console.Write("_ ");
                        }
                    }
                    catch { }
                });
                listener.Start();

                // Boucle d’envoi des messages
                while (true)
                {
                    //Console.Write("Serveur : ");
                    string message = Console.ReadLine() ?? "";
                    if (string.IsNullOrWhiteSpace(message)) continue;

                    byte[] outBytes = Encoding.UTF8.GetBytes(message);
                    strm.Write(outBytes, 0, outBytes.Length);
                }
            }
            catch (Exception e)
            {
                Console.WriteLine("Erreur : " + e.Message);
            }
        }
    }
}
