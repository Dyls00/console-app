using System.Net.Sockets;
using System;
using System.Net;
using System.Text;
using App.serveur;
using App.Dbase;

namespace programme
{
    internal class Program
    {
        static void Main()
        {
            Serveur serveur = new Serveur();
            serveur.Main();
        }
    }
}
