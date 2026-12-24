using RideVasil.Domain.Enums;

namespace RideVasil.Services.Demo
{
    public record DemoPerson(Guid Id, string Name, string LastName, Gender Gender, int BirthYear);

    public record DemoCar(string Make, string Model, int Year, string Color, string Plate);

    // The made-up people of the demo. Their ids are fixed, so every refresh reuses the same accounts.
    public static class DemoPeople
    {
        private static Guid Id(int number) => Guid.Parse($"de300000-0000-4000-8000-{number:D12}");

        // the two accounts visitors can log in as (without a password, see DemoService.LoginAsync)
        public static readonly DemoPerson Ana = new(Id(1), "Ana", "Petrovska", Gender.Female, 1997);
        public static readonly DemoPerson Marko = new(Id(2), "Marko", "Iliev", Gender.Male, 1994);

        // drivers who fill the search results; nobody can log in as them, so DemoService answers their requests
        public static readonly IReadOnlyList<DemoPerson> Hosts = new[]
        {
            new DemoPerson(Id(11), "Stefan", "Dimitrov", Gender.Male, 1989),
            new DemoPerson(Id(12), "Elena", "Trajkovska", Gender.Female, 1992),
            new DemoPerson(Id(13), "Nikola", "Stojanovski", Gender.Male, 1985),
            new DemoPerson(Id(14), "Ivana", "Kostova", Gender.Female, 1996),
            new DemoPerson(Id(15), "Petar", "Georgiev", Gender.Male, 1979),
            new DemoPerson(Id(16), "Marija", "Nikolovska", Gender.Female, 1990),
            new DemoPerson(Id(17), "Darko", "Ristov", Gender.Male, 1987),
            new DemoPerson(Id(18), "Sara", "Mitrevska", Gender.Female, 1999)
        };

        // people who only ride along
        public static readonly IReadOnlyList<DemoPerson> Riders = new[]
        {
            new DemoPerson(Id(21), "Filip", "Angelov", Gender.Male, 2001),
            new DemoPerson(Id(22), "Teodora", "Jovanova", Gender.Female, 2000),
            new DemoPerson(Id(23), "Viktor", "Pavlov", Gender.Male, 1995),
            new DemoPerson(Id(24), "Simona", "Atanasova", Gender.Female, 1998)
        };

        public static readonly IReadOnlyList<Guid> HostIds = Hosts.Select(p => p.Id).ToList();

        public static readonly IReadOnlyList<DemoPerson> All = new[] { Ana, Marko }.Concat(Hosts).Concat(Riders).ToList();

        // an account that several visitors use at the same time
        public static bool IsShared(Guid userId) => userId == Ana.Id || userId == Marko.Id;

        private static readonly DemoCar[] Cars =
        {
            new("Volkswagen", "Golf", 2019, "Gray", "SK 1001 DE"),
            new("Skoda", "Octavia", 2021, "White", "BT 1002 DE"),
            new("Opel", "Astra", 2016, "Blue", "SK 1003 DE"),
            new("Toyota", "Corolla", 2022, "Silver", "OH 1004 DE"),
            new("Renault", "Clio", 2018, "Red", "SR 1005 DE"),
            new("Peugeot", "308", 2017, "Black", "SK 1006 DE"),
            new("Ford", "Focus", 2020, "Blue", "BT 1007 DE"),
            new("Hyundai", "i30", 2021, "White", "OH 1008 DE"),
            new("Citroen", "C4", 2015, "Gray", "SK 1009 DE"),
            new("Dacia", "Duster", 2023, "Green", "SR 1010 DE")
        };

        public static DemoCar CarOf(DemoPerson driver) =>
            driver == Ana ? Cars[0] : driver == Marko ? Cars[1] : Cars[2 + HostIds.ToList().IndexOf(driver.Id)];
    }

    public record DemoRoute(string From, string To, decimal Price);

    public static class DemoRoutes
    {
        // Routes with rides every day. In pairs (there, back): the driver of a morning ride on one
        // drives the other in the afternoon. The website shows this same list to visitors.
        public static readonly IReadOnlyList<DemoRoute> All = new[]
        {
            new DemoRoute("Skopje", "Ohrid", 450),
            new DemoRoute("Ohrid", "Skopje", 450),
            new DemoRoute("Skopje", "Bitola", 400),
            new DemoRoute("Bitola", "Skopje", 400),
            new DemoRoute("Skopje", "Strumica", 350),
            new DemoRoute("Strumica", "Skopje", 350)
        };
    }
}
