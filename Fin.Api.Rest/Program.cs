using System;
using Microsoft.Owin.Hosting;

namespace Fin.Api.Rest
{
    public static class Program
    {
        public static void Main(string[] args)
        {
            const string baseAddress = "http://localhost:8080";
            using (WebApp.Start<Startup>(baseAddress))
            {
                Console.WriteLine("Fin.Api.Rest listening at " + baseAddress);
                Console.WriteLine("Swagger UI: " + baseAddress + "/swagger");
                Console.WriteLine("Press Enter to stop...");
                Console.ReadLine();
            }
        }
    }
}
