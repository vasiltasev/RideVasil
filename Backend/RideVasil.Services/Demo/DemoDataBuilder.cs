using RideVasil.Domain.Enums;
using RideVasil.Domain.Models;
using RideVasil.Repositories.Interfaces;
using RideVasil.Services.Helpers;
using RideVasil.Services.Implementations;

namespace RideVasil.Services.Demo
{
    // Builds the demo data for "now": rides on every demo route for today and the next 7 days,
    // past rides with reviews, and a story shared by Ana and Marko. No database access here.
    public class DemoDataBuilder
    {
        public const int DaysAhead = 7;
        private const int Seats = 3;

        private readonly DateTime _now;
        private readonly DateOnly _today;
        private readonly IReadOnlyDictionary<string, City> _cities;
        private readonly DemoData _data = new();

        private DemoDataBuilder(DateTime nowUtc, IEnumerable<City> cities)
        {
            _now = nowUtc;
            _today = DateOnly.FromDateTime(LocalTime.FromUtc(nowUtc));
            _cities = cities.ToDictionary(c => c.Name);
        }

        public static DemoData Build(DateTime nowUtc, IEnumerable<City> cities, string passwordHash)
        {
            var builder = new DemoDataBuilder(nowUtc, cities);
            builder.AddPeople(passwordHash);
            builder.AddDailyRides();
            builder.AddPastRidesOfHosts();
            builder.AddAnaAndMarko();
            return builder._data;
        }

        private void AddPeople(string passwordHash)
        {
            for (var i = 0; i < DemoPeople.All.Count; i++)
            {
                var person = DemoPeople.All[i];

                _data.Users.Add(new User
                {
                    Id = person.Id,
                    Name = person.Name,
                    LastName = person.LastName,
                    Email = $"{person.Name.ToLowerInvariant()}.demo@ridefixer.example",
                    Phone = $"070 000 {i + 1:D3}",
                    PasswordHash = passwordHash,
                    Gender = person.Gender,
                    DateOfBirth = new DateTime(person.BirthYear, 1 + i % 12, 10 + i, 0, 0, 0, DateTimeKind.Utc),
                    EmailConfirmed = true,
                    EmailConfirmedAt = _now.AddDays(-90),
                    CreatedAt = _now.AddDays(-90)
                });
            }

            foreach (var person in new[] { DemoPeople.Ana, DemoPeople.Marko })
            {
                var car = DemoPeople.CarOf(person);
                _data.Cars.Add(new SavedCar
                {
                    Id = Guid.NewGuid(),
                    UserId = person.Id,
                    Make = car.Make,
                    Model = car.Model,
                    Year = car.Year,
                    Color = car.Color,
                    LicensePlate = car.Plate,
                    IsDefault = true,
                    CreatedAt = _now.AddDays(-60)
                });
            }
        }

        // Every route twice a day. Six of the eight hosts drive on a day (one route in the morning,
        // the way back in the afternoon); the other two and the riders are the passengers.
        private void AddDailyRides()
        {
            // passengers per ride; the ride with 3 is full, so visitors can try the waiting list
            int[] passengerCounts = { 0, 1, 0, 3, 1, 0 };

            string?[] notes =
            {
                "Room for one suitcase per person.",
                null,
                "I leave on time, please be at the meeting point 5 minutes early.",
                "Non-smoking car, small pets are welcome.",
                null
            };

            for (var day = 0; day <= DaysAhead; day++)
            {
                for (var slot = 0; slot < 2; slot++)
                {
                    var driving = Enumerable.Range(0, DemoRoutes.All.Count)
                        .Select(r => DemoPeople.Hosts[(r + day) % DemoPeople.Hosts.Count])
                        .ToList();
                    var free = new Queue<DemoPerson>(DemoPeople.Riders.Concat(DemoPeople.Hosts.Except(driving)));

                    for (var r = 0; r < DemoRoutes.All.Count; r++)
                    {
                        // r ^ 1 is the other route of the pair: the way back
                        var route = DemoRoutes.All[slot == 0 ? r : r ^ 1];
                        var departure = At(day, slot == 0 ? 7 : 15, r * 30);
                        var passengers = Enumerable.Range(0, passengerCounts[(r + day + slot) % passengerCounts.Length])
                            .Select(_ => free.Dequeue())
                            .ToList();

                        // it's already later than that today
                        if (departure < _now.AddMinutes(30))
                            continue;

                        var ride = AddRide(driving[r], route.From, route.To, route.Price + (r + day) % 3 * 50, departure,
                            RideStatus.Active, _now, notes[(r + day * 2 + slot) % notes.Length]);

                        foreach (var passenger in passengers)
                            AddRequest(ride, passenger, RideRequestStatus.Accepted, _now);
                    }
                }
            }
        }

        // two finished rides per host, each reviewed by two riders, so drivers have ratings in the search
        private void AddPastRidesOfHosts()
        {
            (int Score, string? Comment)[] reviews =
            {
                (5, "Great driver, arrived right on time."),
                (4, "Comfortable car and good music."),
                (5, "Very friendly, I would ride again."),
                (4, null),
                (5, "Safe driving and easy to reach."),
                (3, "Nice trip, but we left 20 minutes late."),
                (5, null)
            };
            var next = 0;

            for (var h = 0; h < DemoPeople.Hosts.Count; h++)
            {
                for (var trip = 0; trip < 2; trip++)
                {
                    var route = DemoRoutes.All[(h + trip) % DemoRoutes.All.Count];
                    var ride = AddPastRide(DemoPeople.Hosts[h], route, daysAgo: 4 + h + trip * 9);

                    for (var p = 0; p < 2; p++)
                    {
                        var rider = DemoPeople.Riders[(h + trip + p) % DemoPeople.Riders.Count];
                        AddRequest(ride, rider, RideRequestStatus.Accepted, ride.CreatedAt);

                        var (score, comment) = reviews[next++ % reviews.Length];
                        AddRating(ride, rider, DemoPeople.Hosts[h], score, comment);
                    }
                }
            }
        }

        private void AddAnaAndMarko()
        {
            var ana = DemoPeople.Ana;
            var marko = DemoPeople.Marko;
            var filip = DemoPeople.Riders[0];
            var teodora = DemoPeople.Riders[1];
            var viktor = DemoPeople.Riders[2];
            var simona = DemoPeople.Riders[3];

            // 1. Ana drives, Marko is coming along, and they are chatting. Filip waits for Ana's answer.
            var toOhrid = AddRide(ana, "Skopje", "Ohrid", 400, At(2, 9), RideStatus.Active, _now.AddDays(-2),
                "Demo ride: log in as Ana to answer requests for it.");
            AddRequest(toOhrid, marko, RideRequestStatus.Accepted, _now.AddDays(-1));
            AddRequest(toOhrid, teodora, RideRequestStatus.Accepted, _now.AddDays(-1));
            AddRequest(toOhrid, filip, RideRequestStatus.Pending, _now.AddMinutes(-40));

            AddMessage(toOhrid, marko, "Hi Ana! Where do we meet?", 180);
            AddMessage(toOhrid, ana, "Hi! At the main bus station, by the taxi stand.", 172);
            AddMessage(toOhrid, teodora, "Perfect, that works for me too.", 165);
            AddMessage(toOhrid, ana, "I plan one short coffee stop in Kičevo.", 95);
            AddMessage(toOhrid, marko, "Sounds good. Is there room for a big suitcase?", 25);

            // Ana hasn't seen Marko's question yet (an unread badge); Marko has seen everything
            AddChatRead(toOhrid, ana, 60);
            AddChatRead(toOhrid, marko, 20);

            // 2. Marko drives and Ana waits for his answer
            var toSkopje = AddRide(marko, "Bitola", "Skopje", 350, At(3, 16), RideStatus.Active, _now.AddDays(-2),
                "Demo ride: log in as Marko to answer requests for it.");
            AddRequest(toSkopje, ana, RideRequestStatus.Pending, _now.AddMinutes(-30));

            // 3. finished rides: the newest one is still to be rated by both
            var unrated = AddPastRide(marko, DemoRoutes.All[1], daysAgo: 1);
            AddRequest(unrated, ana, RideRequestStatus.Accepted, unrated.CreatedAt);

            var rated = AddPastRide(ana, DemoRoutes.All[4], daysAgo: 6);
            AddRequest(rated, marko, RideRequestStatus.Accepted, rated.CreatedAt);
            AddRequest(rated, simona, RideRequestStatus.Accepted, rated.CreatedAt);
            AddRating(rated, marko, ana, 5, "Ana is a careful driver and great company.");
            AddRating(rated, simona, ana, 4, "Smooth ride, thank you!");
            AddRating(rated, ana, marko, 5, "Punctual and friendly passenger.");

            var older = AddPastRide(marko, DemoRoutes.All[2], daysAgo: 12);
            AddRequest(older, viktor, RideRequestStatus.Accepted, older.CreatedAt);
            AddRating(older, viktor, marko, 4, "Good trip, comfortable car.");
            AddRating(older, marko, viktor, 5, null);

            // what they see under the bell
            AddNotification(ana, NotificationTypes.RequestReceived, "Filip Angelov requested a seat on Skopje → Ohrid", "/my-rides", toOhrid, 40);
            AddNotification(marko, NotificationTypes.RequestReceived, "Ana Petrovska requested a seat on Bitola → Skopje", "/my-rides", toSkopje, 30);
            AddNotification(marko, NotificationTypes.RequestAccepted, "Ana accepted your request for Skopje → Ohrid", "/upcoming-rides", toOhrid, 23 * 60, isRead: true);
            AddNotification(ana, NotificationTypes.RideCompleted, "Your ride Ohrid → Skopje is complete. Rate your driver!", "/rate-rides", unrated, 20 * 60);
        }

        // a local (North Macedonian) time some days from today, as UTC
        private DateTime At(int daysFromToday, int hour, int minutes = 0) =>
            TimeZoneInfo.ConvertTimeToUtc(
                _today.AddDays(daysFromToday).ToDateTime(new TimeOnly(hour, 0)).AddMinutes(minutes), LocalTime.Zone);

        private Ride AddPastRide(DemoPerson driver, DemoRoute route, int daysAgo)
        {
            var departure = At(-daysAgo, 10);
            return AddRide(driver, route.From, route.To, route.Price, departure, RideStatus.Completed, departure.AddDays(-3), null);
        }

        private Ride AddRide(DemoPerson driver, string from, string to, decimal price, DateTime departure,
            RideStatus status, DateTime createdAt, string? notes)
        {
            var car = DemoPeople.CarOf(driver);
            var ride = new Ride
            {
                Id = Guid.NewGuid(),
                DriverId = driver.Id,
                FromCityId = _cities[from].Id,
                ToCityId = _cities[to].Id,
                DepartureTime = departure,
                PricePerSeat = price,
                AvailableSeats = Seats,
                Status = status,
                CreatedAt = createdAt,
                Notes = notes,
                CarMake = car.Make,
                CarModel = car.Model,
                CarYear = car.Year,
                CarColor = car.Color,
                LicensePlate = car.Plate
            };
            _data.Rides.Add(ride);
            return ride;
        }

        private void AddRequest(Ride ride, DemoPerson passenger, RideRequestStatus status, DateTime createdAt)
        {
            _data.Requests.Add(new RideRequest
            {
                Id = Guid.NewGuid(),
                RideId = ride.Id,
                PassengerId = passenger.Id,
                Status = status,
                CreatedAt = createdAt
            });

            // AvailableSeats is the number of seats still free
            if (status == RideRequestStatus.Accepted)
                ride.AvailableSeats--;
        }

        private void AddRating(Ride ride, DemoPerson from, DemoPerson to, int score, string? comment) =>
            _data.Ratings.Add(new Rating
            {
                Id = Guid.NewGuid(),
                RideId = ride.Id,
                FromUserId = from.Id,
                ToUserId = to.Id,
                Score = score,
                Comment = comment,
                CreatedAt = ride.DepartureTime.AddHours(5)
            });

        private void AddMessage(Ride ride, DemoPerson sender, string text, int minutesAgo) =>
            _data.Messages.Add(new RideMessage
            {
                Id = Guid.NewGuid(),
                RideId = ride.Id,
                SenderId = sender.Id,
                Text = text,
                CreatedAt = _now.AddMinutes(-minutesAgo)
            });

        private void AddChatRead(Ride ride, DemoPerson person, int minutesAgo) =>
            _data.ChatReads.Add(new RideChatRead { RideId = ride.Id, UserId = person.Id, LastReadAt = _now.AddMinutes(-minutesAgo) });

        private void AddNotification(DemoPerson person, string type, string message, string link, Ride ride, int minutesAgo, bool isRead = false) =>
            _data.Notifications.Add(new Notification
            {
                Id = Guid.NewGuid(),
                UserId = person.Id,
                Type = type,
                Message = message,
                Link = link,
                RideId = ride.Id,
                IsRead = isRead,
                CreatedAt = _now.AddMinutes(-minutesAgo)
            });
    }
}
