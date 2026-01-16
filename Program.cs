using LecturaLeadsFacebook.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using System.Net.Http;
using System.IO;

class Program
{
    static async Task Main(string[] args)
    {
        // Configuración de inyección de dependencias y lectura de appsettings
        var serviceProvider = new ServiceCollection()
            .AddSingleton<HttpClient>()
            .AddSingleton<IConfiguration>(provider =>
            {
                return new ConfigurationBuilder()
                    .SetBasePath(Directory.GetCurrentDirectory())
                    .AddJsonFile("appsettings.json", optional: false)
                    .Build();
            })
            .AddSingleton<FacebookLeadService>()
            .BuildServiceProvider();

        var facebookService = serviceProvider.GetService<FacebookLeadService>();

        Console.WriteLine("Obteniendo leads de Facebook...");
        var leads = await facebookService.GetLeadsAsync();

        foreach (var form in leads)
        {
            Console.WriteLine($"\n=== Página: {form.PageName} ({form.PageId}) ===");
            Console.WriteLine($"Formulario: {form.FormName} ({form.FormId})");

            if (form.Leads == null || !form.Leads.Any())
            {
                Console.WriteLine("  → Este formulario no tiene leads.");
                continue;
            }

            foreach (var lead in form.Leads)
            {
                Console.WriteLine($"\n  → Lead ID: {lead.Id}");
                Console.WriteLine($"    Creado: {lead.CreatedTime}");

                foreach (var field in lead.FieldData)
                {
                    Console.WriteLine($"    {field.Name}: {string.Join(", ", field.Values)}");
                }
            }
        }

        Console.WriteLine("\nProceso finalizado.");
    }
}