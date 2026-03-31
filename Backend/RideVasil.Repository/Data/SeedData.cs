using RideVasil.Domain.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace RideVasil.Repositories.Data
{
    public static class SeedData
    {
        public static void Initialize(AppDbContext context)
        {
            if (context.Cities.Any())
                return;

            var cities = new[]
{
                new City { Name = "Skopje" },
                new City { Name = "Bitola" },
                new City { Name = "Ohrid" },
                new City { Name = "Strumica" },
                new City { Name = "Tetovo" },
                new City { Name = "Kumanovo" },
                new City { Name = "Prilep" },
                new City { Name = "Štip" },
                new City { Name = "Veles" },
                new City { Name = "Gostivar" },
                new City { Name = "Struga" },
                new City { Name = "Kičevo" },
                new City { Name = "Kavadarci" },
                new City { Name = "Negotino" },
                new City { Name = "Kočani" },
                new City { Name = "Radoviš" },
                new City { Name = "Gevgelija" },
                new City { Name = "Debar" },
                new City { Name = "Kriva Palanka" },
                new City { Name = "Delčevo" },
                new City { Name = "Berovo" },
                new City { Name = "Vinica" },
                new City { Name = "Sveti Nikole" },
                new City { Name = "Probištip" },
                new City { Name = "Kratovo" },
                new City { Name = "Krusevo" },
                new City { Name = "Resen" },
                new City { Name = "Bogdanci" },
                new City { Name = "Valandovo" },
                new City { Name = "Demir Kapija" },
                new City { Name = "Demir Hisar" },
                new City { Name = "Makedonski Brod" },
                new City { Name = "Pehčevo" },
                new City { Name = "Rosoman" }
            };

            context.Cities.AddRange(cities);
            context.SaveChanges();
        }
    }
}
