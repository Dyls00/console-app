using System;
using System.Net.Sockets;
using System.Text;
using App.Client;

internal class Program
{
    static void Main(string[] args)
    {
        Client cli1 = new Client();
        cli1.Main("10.255.230.249");
    }
}

